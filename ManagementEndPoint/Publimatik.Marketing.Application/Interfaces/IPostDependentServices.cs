using Publimatik.Marketing.Application.DTOs.Posts;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface pour la gestion des fichiers médias des posts
/// </summary>
public interface IPostMediaService
{
    /// <summary>
    /// Traite et valide les fichiers médias d'un post
    /// </summary>
    Task<List<MediaFileDto>> ProcessPostMediasAsync(Guid userId, List<PostMediaRequest>? mediaRequests);

    /// <summary>
    /// Supprime tous les médias d'un post
    /// </summary>
    Task DeletePostMediasAsync(Guid postId);

    /// <summary>
    /// Génère une miniature pour un post à partir de ses médias
    /// </summary>
    Task<string?> GenerateThumbnailAsync(Guid postId);

    /// <summary>
    /// Valide un fichier média
    /// </summary>
    Task<bool> ValidateMediaFileAsync(PostMediaRequest mediaRequest);

    /// <summary>
    /// Valide les limites de médias pour un post
    /// </summary>
    Task<MediaLimitResult> ValidateMediaLimitsAsync(Guid userId, List<PostMediaRequest> mediaRequests);

    /// <summary>
    /// Traite l'upload de médias pour un post
    /// </summary>
    Task<List<MediaFileDto>> ProcessMediaUploadAsync(Guid postId, List<PostMediaRequest> mediaRequests);

    /// <summary>
    /// Nettoie les médias orphelins
    /// </summary>
    Task<int> CleanupOrphanedMediaAsync();
}

/// <summary>
/// Interface pour la gestion des limites d'abonnement
/// </summary>
public interface ISubscriptionLimitService
{
    /// <summary>
    /// Vérifie si l'utilisateur peut créer un nouveau post
    /// </summary>
    Task<bool> CanCreatePostAsync(Guid userId);

    /// <summary>
    /// Vérifie si l'utilisateur peut programmer des posts
    /// </summary>
    Task<bool> CanSchedulePostsAsync(Guid userId);

    /// <summary>
    /// Vérifie si l'utilisateur peut accéder aux analyses avancées
    /// </summary>
    Task<bool> CanAccessAdvancedAnalyticsAsync(Guid userId);

    /// <summary>
    /// Récupère les limites du plan utilisateur
    /// </summary>
    Task<UserPlanLimits> GetUserPlanLimitsAsync(Guid userId);

    /// <summary>
    /// Vérifie les limites de publication mensuelle
    /// </summary>
    Task<PublishingLimitResult> CheckMonthlyPublishingLimitAsync(Guid userId);

    /// <summary>
    /// Vérifie les limites de médias
    /// </summary>
    Task<MediaLimitResult> CheckMediaLimitsAsync(Guid userId, int imageCount, int videoCount);

    /// <summary>
    /// Récupère les plateformes autorisées pour l'utilisateur
    /// </summary>
    Task<List<string>> GetAllowedPlatformsAsync(Guid userId, List<string> requestedPlatforms);

    /// <summary>
    /// Vérifie les limites de posts par mois
    /// </summary>
    Task<bool> CheckMonthlyPostLimitAsync(Guid userId);

    /// <summary>
    /// Récupère le nombre maximum de posts autorisés par mois
    /// </summary>
    Task<int> GetMonthlyPostLimitAsync(Guid userId);
}

/// <summary>
/// Résultat de la modération de contenu
/// </summary>
public record MediaModerationResult
{
    public bool IsApproved { get; set; }
    public List<string> Flags { get; set; } = new();
    public double ConfidenceScore { get; set; }
    public string? ReasonCode { get; set; }
}

/// <summary>
/// Résultat de vérification des limites de médias
/// </summary>
public record MediaLimitResult
{
    public bool IsAllowed { get; set; }
    public int MaxImages { get; set; }
    public int MaxVideos { get; set; }
    public int CurrentImages { get; set; }
    public int CurrentVideos { get; set; }
    public string? LimitExceededMessage { get; set; }
}

/// <summary>
/// Résultat de vérification des limites de publication
/// </summary>
public record PublishingLimitResult
{
    public bool IsAllowed { get; set; }
    public int MonthlyLimit { get; set; }
    public int CurrentUsage { get; set; }
    public int RemainingPosts { get; set; }
    public DateTime ResetDate { get; set; }
    public string? LimitExceededMessage { get; set; }
}

/// <summary>
/// Limites complètes du plan utilisateur
/// </summary>
public record UserPlanLimits
{
    public string PlanName { get; set; } = string.Empty;
    public int MonthlyPosts { get; set; }
    public int MaxImagesPerPost { get; set; }
    public int MaxVideosPerPost { get; set; }
    public List<string> AllowedPlatforms { get; set; } = new();
    public bool CanSchedulePosts { get; set; }
    public bool CanAccessAnalytics { get; set; }
    public bool CanUseBulkActions { get; set; }
}
