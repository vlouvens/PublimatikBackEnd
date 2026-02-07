using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.Services.Posts.Implementations;

/// <summary>
/// Service de validation des posts - Implémentation sécurisée et robuste
/// </summary>
public class PostValidationService : IPostValidationService
{
    private readonly IPostRepository _postRepository;
    private readonly ISubscriptionLimitService _subscriptionService;
    private readonly ILogger<PostValidationService> _logger;
    
    private readonly int _maxPostsPerUser;
    private readonly int _maxContentLength;
    private readonly int _maxTitleLength;
    private readonly HashSet<string> _allowedPlatforms;
    private readonly HashSet<string> _blockedKeywords;
    private readonly TimeSpan _maxSchedulingAdvance;
    private readonly TimeSpan _minSchedulingDelay;

    public PostValidationService(
        IPostRepository postRepository,
        ISubscriptionLimitService subscriptionService,
        ILogger<PostValidationService> logger,
        IConfiguration configuration)
    {
        _postRepository = postRepository;
        _subscriptionService = subscriptionService;
        _logger = logger;
        
        // Configuration sécurisée
        _maxPostsPerUser = configuration.GetValue<int>("Post:MaxPostsPerUser", 1000);
        _maxContentLength = configuration.GetValue<int>("Post:MaxContentLength", 10000);
        _maxTitleLength = configuration.GetValue<int>("Post:MaxTitleLength", 200);
        _blockedKeywords = configuration.GetSection("Post:BlockedKeywords").Get<HashSet<string>>() ?? 
            new HashSet<string> { "spam", "hack", "illegal", "phishing", "malware" };
        _maxSchedulingAdvance = TimeSpan.FromDays(configuration.GetValue<int>("Post:MaxSchedulingAdvanceDays", 365));
        _minSchedulingDelay = TimeSpan.FromMinutes(configuration.GetValue<int>("Post:MinSchedulingDelayMinutes", 5));
    }

    public async Task<bool> ValidateUserPostLimitAsync(Guid userId)
    {
        try
        {
            var postCount = await _postRepository.CountPostsByStatusAndPlatformAsync(userId);
            if (postCount >= _maxPostsPerUser)
            {
                _logger.LogWarning("User {UserId} has reached post limit: {PostCount}/{MaxPosts}", 
                    userId, postCount, _maxPostsPerUser);
                throw new InvalidOperationException($"Limite de posts atteinte ({_maxPostsPerUser})");
            }
            
            _logger.LogDebug("User {UserId} post count validation passed: {PostCount}/{MaxPosts}", 
                userId, postCount, _maxPostsPerUser);
            return true;
        }
        catch (Exception ex) when (!(ex is InvalidOperationException))
        {
            _logger.LogError(ex, "Error validating user post limit for user {UserId}", userId);
            throw new InvalidOperationException("Erreur lors de la validation des limites utilisateur", ex);
        }
    }

    public bool ValidatePostContent(string title, string content)
    {
        // Validation du titre
        ValidateInput(title, "titre", _maxTitleLength);
        
        // Validation du contenu
        ValidateInput(content, "contenu", _maxContentLength);
        
        // Vérification des mots-clés bloqués
        var fullText = $"{title} {content}".ToLower();
        var foundBlockedKeywords = _blockedKeywords
            .Where(keyword => fullText.Contains(keyword.ToLower(), StringComparison.OrdinalIgnoreCase))
            .ToList();
            
        if (foundBlockedKeywords.Any())
        {
            _logger.LogWarning("Blocked keywords found in post content: {Keywords}", 
                string.Join(", ", foundBlockedKeywords));
            throw new ValidationException($"Contenu bloqué. Mots interdits détectés: {string.Join(", ", foundBlockedKeywords)}");
        }
        
        // Validation de la structure HTML basique
        if (ContainsDangerousHtml(fullText))
        {
            _logger.LogWarning("Dangerous HTML content detected in post");
            throw new ValidationException("Le contenu contient des éléments HTML dangereux");
        }
        
        _logger.LogDebug("Post content validation passed for title length {TitleLength} and content length {ContentLength}", 
            title.Length, content.Length);
        return true;
    }

    public bool ValidateScheduledDate(DateTime? scheduledDate, DateTime? scheduledFor)
    {
        var dateToCheck = scheduledFor ?? scheduledDate;
        if (!dateToCheck.HasValue)
        {
            _logger.LogDebug("No scheduled date provided - validation skipped");
            return false;
        }

        var now = DateTime.UtcNow;
        
        // Vérification du délai minimum
        if (dateToCheck.Value <= now.Add(_minSchedulingDelay))
        {
            _logger.LogWarning("Scheduled date {ScheduledDate} is too soon (minimum delay: {MinDelay})", 
                dateToCheck.Value, _minSchedulingDelay);
            throw new ValidationException($"La date de programmation doit être dans au moins {_minSchedulingDelay.TotalMinutes} minutes");
        }

        // Vérification du délai maximum
        if (dateToCheck.Value > now.Add(_maxSchedulingAdvance))
        {
            _logger.LogWarning("Scheduled date {ScheduledDate} is too far in the future (max advance: {MaxAdvance})", 
                dateToCheck.Value, _maxSchedulingAdvance);
            throw new ValidationException($"La date de programmation ne peut pas dépasser {_maxSchedulingAdvance.Days} jours dans le futur");
        }

        _logger.LogDebug("Scheduled date validation passed for {ScheduledDate}", dateToCheck.Value);
        return true;
    }

    public bool CanPostBeModified(string status, bool isPublished)
    {
        var allowedStatuses = new[] { "Draft", "Scheduled", "Failed" };
        var canModify = !isPublished && allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase);
        
        _logger.LogDebug("Post modification check: Status={Status}, IsPublished={IsPublished}, CanModify={CanModify}", 
            status, isPublished, canModify);
            
        return canModify;
    }

    public bool CanPostBePublished(string status, bool isPublished)
    {
        var allowedStatuses = new[] { "Draft", "Scheduled", "Failed" };
        var canPublish = !isPublished && allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase);
        
        _logger.LogDebug("Post publishing check: Status={Status}, IsPublished={IsPublished}, CanPublish={CanPublish}", 
            status, isPublished, canPublish);
            
        return canPublish;
    }

    public bool CanPostBeScheduled(string status, bool isPublished)
    {
        var allowedStatuses = new[] { "Draft", "Failed" };
        var canSchedule = !isPublished && allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase);
        
        _logger.LogDebug("Post scheduling check: Status={Status}, IsPublished={IsPublished}, CanSchedule={CanSchedule}", 
            status, isPublished, canSchedule);
            
        return canSchedule;
    }

    // Méthodes privées utilitaires

    private static void ValidateInput(string input, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ValidationException($"Le {fieldName} est requis");
        
        if (input.Length > maxLength)
            throw new ValidationException($"Le {fieldName} ne peut pas dépasser {maxLength} caractères");
    }

    private static bool ContainsDangerousHtml(string content)
    {
        var dangerousTags = new[] { "<script", "<iframe", "<object", "<embed", "<link", "<meta" };
        var dangerousAttributes = new[] { "javascript:", "vbscript:", "onload=", "onerror=", "onclick=" };
        
        var contentLower = content.ToLower();
        
        return dangerousTags.Any(tag => contentLower.Contains(tag)) ||
               dangerousAttributes.Any(attr => contentLower.Contains(attr));
    }

    public Task<bool> ValidateUserPlanLimitsAsync(Guid userId, CreatePostRequest request)
    {
        throw new NotImplementedException();
    }
}
