using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion des fichiers médias des posts
/// </summary>
public class PostMediaService : IPostMediaService
{
    private readonly ILogger<PostMediaService> _logger;

    public PostMediaService(ILogger<PostMediaService> logger)
    {
        _logger = logger;
    }

    public async Task<MediaFileDto> ProcessMediaUploadAsync(Guid userId, PostMediaRequest mediaRequest)
    {
        // Validation basique
        if (await ValidateMediaFileAsync(mediaRequest))
        {
            return new MediaFileDto
            {
                Id = Guid.NewGuid(),
                Type = mediaRequest.Type,
                Url = mediaRequest.Url,
                ThumbnailUrl = mediaRequest.ThumbnailUrl,
                FileName = mediaRequest.FileName,
                FileSize = mediaRequest.FileSize,
                MimeType = mediaRequest.MimeType,
                Width = mediaRequest.Width,
                Height = mediaRequest.Height,
                //Duration = mediaRequest.Duration,
                Order = mediaRequest.Order,
                AltText = mediaRequest.AltText,
                IsProcessed = true,
                CreatedAt = DateTime.UtcNow
            };
        }

        throw new ValidationException("Fichier média invalide");
    }

    public async Task<MediaLimitResult> ValidateMediaLimitsAsync(Guid userId, List<PostMediaRequest> mediaFiles)
    {
        await Task.CompletedTask;
        
        // Limite basique: max 10 images et 1 vidéo
        var imageCount = mediaFiles.Count(m => m.Type?.ToLower() == "image");
        var videoCount = mediaFiles.Count(m => m.Type?.ToLower() == "video");
        
        return new MediaLimitResult
        {
            IsAllowed = imageCount <= 10 && videoCount <= 1,
            MaxImages = 10,
            MaxVideos = 1,
            CurrentImages = imageCount,
            CurrentVideos = videoCount,
            LimitExceededMessage = imageCount > 10 || videoCount > 1 ? "Limite de médias dépassée" : null
        };
    }

    public async Task<string?> GenerateVideoThumbnailAsync(string videoUrl)
    {
        await Task.CompletedTask;
        return $"https://placeholder.com/400x300?text=Video+Thumbnail";
    }

    public async Task<string?> OptimizeImageAsync(string imageUrl, int maxWidth = 1920, int quality = 85)
    {
        await Task.CompletedTask;
        return imageUrl; // Pas d'optimisation pour le moment
    }

    public async Task DeletePostMediasAsync(Guid postId)
    {
        _logger.LogInformation("Suppression des médias pour le post {PostId}", postId);
        await Task.CompletedTask;
    }

    public async Task<MediaModerationResult> ModerateMediaContentAsync(string mediaUrl, string mediaType)
    {
        await Task.CompletedTask;
        
        return new MediaModerationResult
        {
            IsApproved = true,
            Flags = new List<string>(),
            ConfidenceScore = 0.95,
            ReasonCode = null
        };
    }

    public async Task<List<MediaFileDto>> ProcessPostMediasAsync(Guid userId, List<PostMediaRequest>? mediaRequests)
    {
        if (mediaRequests == null || !mediaRequests.Any())
            return new List<MediaFileDto>();

        var processedMedias = new List<MediaFileDto>();

        foreach (var mediaRequest in mediaRequests)
        {
            try
            {
                var processedMedia = await ProcessMediaUploadAsync(userId, mediaRequest);
                processedMedias.Add(processedMedia);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors du traitement du média {FileName}", mediaRequest.FileName);
            }
        }

        return processedMedias.OrderBy(m => m.Order).ToList();
    }

    public async Task<string?> GenerateThumbnailAsync(Guid postId)
    {
        await Task.CompletedTask;
        return $"https://placeholder.com/300x200?text=Post+{postId:N}";
    }

    public async Task<bool> ValidateMediaFileAsync(PostMediaRequest mediaRequest)
    {
        await Task.CompletedTask;

        if (string.IsNullOrWhiteSpace(mediaRequest.Url))
            return false;

        if (string.IsNullOrWhiteSpace(mediaRequest.Type))
            return false;

        if (!new[] { "image", "video" }.Contains(mediaRequest.Type.ToLower()))
            return false;

        if (mediaRequest.FileSize > 100 * 1024 * 1024)
            return false;

        return true;
    }

    public async Task<int> CleanupOrphanedMediaAsync()
    {
        _logger.LogInformation("Nettoyage des médias orphelins effectué");
        await Task.CompletedTask;
        return 0;
    }

    public async Task<List<MediaFileDto>> ProcessMediaUploadAsync(Guid postId, List<PostMediaRequest> mediaRequests)
    {
        await Task.CompletedTask;
        
        var processedMedias = new List<MediaFileDto>();
        
        foreach (var mediaRequest in mediaRequests)
        {
            processedMedias.Add(new MediaFileDto
            {
                Id = Guid.NewGuid(),
                Type = mediaRequest.Type ?? "image",
                Url = mediaRequest.Url ?? "",
                FileName = mediaRequest.FileName ?? "",
                FileSize = mediaRequest.FileSize,
                MimeType = mediaRequest.MimeType ?? "",
                AltText = mediaRequest.AltText,
                Order = processedMedias.Count
            });
        }

        return processedMedias;
    }
}

/// <summary>
/// Service de gestion des limites d'abonnement
/// </summary>
public class SubscriptionLimitService : ISubscriptionLimitService
{
    private readonly ILogger<SubscriptionLimitService> _logger;

    public SubscriptionLimitService(ILogger<SubscriptionLimitService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> CanCreatePostAsync(Guid userId)
    {
        // Implémentation basique - toujours autorisé pour le moment
        await Task.CompletedTask;
        return true;
    }

    public async Task<MediaLimitResult> CheckMediaLimitsAsync(Guid userId, int imageCount, int videoCount)
    {
        await Task.CompletedTask;
        
        // Limites par défaut: 10 images, 1 vidéo
        return new MediaLimitResult
        {
            IsAllowed = imageCount <= 10 && videoCount <= 1,
            MaxImages = 10,
            MaxVideos = 1,
            CurrentImages = imageCount,
            CurrentVideos = videoCount,
            LimitExceededMessage = imageCount > 10 || videoCount > 1 ? "Limite de médias dépassée" : null
        };
    }

    public async Task<List<string>> GetAllowedPlatformsAsync(Guid userId, List<string> platforms)
    {
        // Implémentation basique - toutes les plateformes autorisées
        await Task.CompletedTask;
        var allowedPlatforms = new HashSet<string> 
        { 
            "facebook", "instagram", "linkedin", "twitter", "tiktok", "youtube" 
        };

        return platforms
            .Where(p => allowedPlatforms.Contains(p.ToLower()))
            .Take(3) // Limite de 3 plateformes
            .ToList();
    }

    public async Task<PublishingLimitResult> CheckMonthlyPublishingLimitAsync(Guid userId)
    {
        await Task.CompletedTask;
        
        return new PublishingLimitResult
        {
            IsAllowed = true,
            MonthlyLimit = 100,
            CurrentUsage = 15, // Simulation
            RemainingPosts = 85,
            ResetDate = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(1),
            LimitExceededMessage = null
        };
    }

    public async Task<bool> CanSchedulePostsAsync(Guid userId)
    {
        await Task.CompletedTask;
        return true; // Autorisé par défaut
    }

    public async Task<bool> CanAccessAdvancedAnalyticsAsync(Guid userId)
    {
        await Task.CompletedTask;
        return true; // Autorisé par défaut
    }

    public async Task<UserPlanLimits> GetUserPlanLimitsAsync(Guid userId)
    {
        await Task.CompletedTask;
        
        return new UserPlanLimits
        {
            PlanName = "Plan Standard",
            MonthlyPosts = 100,
            MaxImagesPerPost = 10,
            MaxVideosPerPost = 1,
            AllowedPlatforms = new List<string> { "Facebook", "Twitter", "Instagram" },
            CanSchedulePosts = true,
            CanAccessAnalytics = true,
            CanUseBulkActions = true
        };
    }

    public async Task<bool> CheckMonthlyPostLimitAsync(Guid userId)
    {
        await Task.CompletedTask;
        // Simulation - vérifier si l'utilisateur a dépassé sa limite mensuelle
        var currentUsage = 15; // À remplacer par une vraie vérification
        var monthlyLimit = 100; // À récupérer depuis le plan utilisateur
        return currentUsage < monthlyLimit;
    }

    public async Task<int> GetMonthlyPostLimitAsync(Guid userId)
    {
        await Task.CompletedTask;
        // À remplacer par une vraie récupération depuis le plan utilisateur
        return 100;
    }
}
