using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Posts.Implementations;

/// <summary>
/// Gestionnaire de workflow des posts - Gestion des états et transitions
/// </summary>
public class PostWorkflowService : IPostWorkflowService
{
    private readonly IPostRepository _postRepository;
    private readonly IPostPublishingService _publishingService;
    private readonly ILogger<PostWorkflowService> _logger;

    // États valides et leurs transitions autorisées
    private static readonly Dictionary<string, List<string>> AllowedTransitions = new()
    {
        ["Draft"] = new() { "Scheduled", "Publishing", "Pending", "Cancelled" },
        ["Scheduled"] = new() { "Publishing", "Cancelled", "Draft" },
        ["Publishing"] = new() { "Published", "Failed", "Partial" },
        ["Pending"] = new() { "Publishing", "Cancelled", "Draft" },
        ["Published"] = new() { "Archived" },
        ["Failed"] = new() { "Retrying", "Draft", "Cancelled" },
        ["Partial"] = new() { "Retrying", "Published", "Failed" },
        ["Retrying"] = new() { "Publishing", "Failed", "Cancelled" },
        ["Cancelled"] = new() { "Draft", "Scheduled" },
        ["Archived"] = new() { "Draft" }
    };

    public PostWorkflowService(
        IPostRepository postRepository,
        IPostPublishingService publishingService,
        ILogger<PostWorkflowService> logger)
    {
        _postRepository = postRepository;
        _publishingService = publishingService;
        _logger = logger;
    }

    public string DetermineInitialStatus(string action, DateTime? scheduledFor)
    {
        var status = action.ToLower() switch
        {
            "publish_now" => "Pending",
            "schedule" when scheduledFor.HasValue && scheduledFor.Value > DateTime.UtcNow => "Scheduled",
            "schedule" => "Draft", // Date invalide ou passée
            "save_draft" => "Draft",
            _ => "Draft"
        };

        _logger.LogDebug("Determined initial status {Status} for action {Action} and scheduled date {ScheduledFor}", 
            status, action, scheduledFor);

        return status;
    }

    public string DeterminePostStatus(DateTime? scheduledDate, DateTime? scheduledFor)
    {
        var dateToCheck = scheduledFor ?? scheduledDate;
        
        if (!dateToCheck.HasValue)
        {
            _logger.LogDebug("No scheduled date provided - returning Draft status");
            return "Draft";
        }

        var status = dateToCheck.Value > DateTime.UtcNow ? "Scheduled" : "Draft";
        
        _logger.LogDebug("Determined status {Status} for scheduled date {ScheduledDate}", 
            status, dateToCheck.Value);

        return status;
    }

    public async Task ProcessPostActionAsync(Post post, string action)
    {
        try
        {
            _logger.LogInformation("Processing post action {Action} for post {PostId}", action, post.Id);

            switch (action.ToLower())
            {
                case "publish_now":
                    await ProcessPublishNowAction(post);
                    break;
                    
                case "schedule":
                    await ProcessScheduleAction(post);
                    break;
                    
                case "save_draft":
                    await ProcessSaveDraftAction(post);
                    break;
                    
                case "cancel":
                    await ProcessCancelAction(post);
                    break;
                    
                default:
                    _logger.LogWarning("Unknown action {Action} for post {PostId}", action, post.Id);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing action {Action} for post {PostId}", action, post.Id);
            
            // Mettre le post en état d'erreur
            await TransitionPostStatusAsync(post.Id, post.Status, "Failed");
            throw;
        }
    }

    public async Task<bool> TransitionPostStatusAsync(Guid postId, string fromStatus, string toStatus)
    {
        try
        {
            if (!IsValidStatusTransition(fromStatus, toStatus))
            {
                _logger.LogWarning("Invalid status transition for post {PostId}: {FromStatus} -> {ToStatus}", 
                    postId, fromStatus, toStatus);
                return false;
            }

            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null)
            {
                _logger.LogWarning("Post {PostId} not found for status transition", postId);
                return false;
            }

            var oldStatus = post.Status;
            post.Status = toStatus;
            post.UpdatedAt = DateTime.UtcNow;

            // Actions spécifiques selon le statut
            switch (toStatus)
            {
                case "Published":
                    post.IsPublished = true;
                    post.PublishedAt = DateTime.UtcNow;
                    break;
                    
                case "Failed":
                    // Incrémenter les tentatives sur les statuts de plateforme
                    foreach (var platformStatus in post.PlatformStatuses.Where(ps => ps.Status != "Published"))
                    {
                        platformStatus.PublishingAttempts++;
                        platformStatus.UpdatedAt = DateTime.UtcNow;
                    }
                    break;
                    
                case "Cancelled":
                    post.ScheduledFor = null;
                    break;
                    
                case "Archived":
                    post.IsDeleted = true;
                    break;
            }

            await _postRepository.UpdateAsync(post);

            _logger.LogInformation("Post {PostId} status transition successful: {FromStatus} -> {ToStatus}", 
                postId, oldStatus, toStatus);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error transitioning post {PostId} status from {FromStatus} to {ToStatus}", 
                postId, fromStatus, toStatus);
            return false;
        }
    }

    public bool IsValidStatusTransition(string fromStatus, string toStatus)
    {
        if (string.IsNullOrWhiteSpace(fromStatus) || string.IsNullOrWhiteSpace(toStatus))
        {
            _logger.LogDebug("Invalid status values: from='{FromStatus}', to='{ToStatus}'", fromStatus, toStatus);
            return false;
        }

        if (!AllowedTransitions.TryGetValue(fromStatus, out var allowedTargets))
        {
            _logger.LogDebug("Unknown source status: {FromStatus}", fromStatus);
            return false;
        }

        var isValid = allowedTargets.Contains(toStatus, StringComparer.OrdinalIgnoreCase);
        
        _logger.LogDebug("Status transition validation: {FromStatus} -> {ToStatus} = {IsValid}", 
            fromStatus, toStatus, isValid);

        return isValid;
    }

    public async Task HandlePostRetryAsync(Guid postId, string error)
    {
        try
        {
            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null)
            {
                _logger.LogWarning("Post {PostId} not found for retry handling", postId);
                return;
            }

            // Travailler avec les statuts de plateforme plutôt que directement sur Post
            var failedPlatformStatuses = post.PlatformStatuses.Where(ps => ps.Status == "Failed").ToList();
            
            foreach (var platformStatus in failedPlatformStatuses)
            {
                platformStatus.PublishingAttempts++;
                platformStatus.PublishingError = error;
                platformStatus.UpdatedAt = DateTime.UtcNow;

                if (platformStatus.PublishingAttempts < platformStatus.MaxRetryAttempts)
                {
                    // Programmer un nouveau essai avec délai exponentiel
                    var retryDelay = TimeSpan.FromMinutes(Math.Pow(2, platformStatus.PublishingAttempts));
                    platformStatus.NextRetryAt = DateTime.UtcNow.Add(retryDelay);
                    platformStatus.Status = "Retrying";
                    
                    _logger.LogInformation("Platform {Platform} for post {PostId} scheduled for retry {Attempt}/{MaxAttempts} at {RetryAt}", 
                        platformStatus.PlatformId, postId, platformStatus.PublishingAttempts, platformStatus.MaxRetryAttempts, platformStatus.NextRetryAt);
                }
                else
                {
                    // Nombre maximum d'essais atteint pour cette plateforme
                    platformStatus.Status = "Failed";
                    platformStatus.NextRetryAt = null;
                    
                    _logger.LogWarning("Platform {Platform} for post {PostId} failed permanently after {Attempts} attempts", 
                        platformStatus.PlatformId, postId, platformStatus.PublishingAttempts);
                }
            }

            // Déterminer le statut global du post
            var allStatuses = post.PlatformStatuses.Select(ps => ps.Status).Distinct().ToList();
            if (allStatuses.All(s => s == "Failed"))
            {
                post.Status = "Failed";
            }
            else if (allStatuses.Any(s => s == "Retrying"))
            {
                post.Status = "Retrying";
            }

            post.UpdatedAt = DateTime.UtcNow;
            await _postRepository.UpdateAsync(post);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling retry for post {PostId}", postId);
        }
    }

    private async Task ProcessPublishNowAction(Post post)
    {
        _logger.LogDebug("Processing publish now action for post {PostId}", post.Id);
        
        if (!post.CanBePublished())
        {
            throw new InvalidOperationException("Ce post ne peut pas être publié dans son état actuel");
        }

        post.Status = "Pending";
        await _postRepository.UpdateAsync(post);

        // Déclencher la publication asynchrone
        _ = Task.Run(async () =>
        {
            try
            {
                await _publishingService.PublishPostNowAsync(post.Id, post.UserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in background publishing for post {PostId}", post.Id);
                await HandlePostRetryAsync(post.Id, ex.Message);
            }
        });
    }

    private async Task ProcessScheduleAction(Post post)
    {
        _logger.LogDebug("Processing schedule action for post {PostId}", post.Id);
        
        if (!post.ScheduledFor.HasValue)
        {
            throw new InvalidOperationException("Date de programmation requise");
        }

        if (post.ScheduledFor.Value <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("La date de programmation doit être dans le futur");
        }

        post.Status = "Scheduled";
        await _postRepository.UpdateAsync(post);

        // Programmer la publication
        await _publishingService.SchedulePostAsync(post.Id, post.UserId, post.ScheduledFor.Value);
    }

    private async Task ProcessSaveDraftAction(Post post)
    {
        _logger.LogDebug("Processing save draft action for post {PostId}", post.Id);
        
        post.Status = "Draft";
        post.ScheduledFor = null;
        await _postRepository.UpdateAsync(post);
    }

    private async Task ProcessCancelAction(Post post)
    {
        _logger.LogDebug("Processing cancel action for post {PostId}", post.Id);
        
        if (post.Status == "Scheduled")
        {
            // Annuler la programmation
            await _publishingService.CancelScheduledPostAsync(post.Id, post.UserId);
        }

        post.Status = "Cancelled";
        post.ScheduledFor = null;
        await _postRepository.UpdateAsync(post);
    }
}
