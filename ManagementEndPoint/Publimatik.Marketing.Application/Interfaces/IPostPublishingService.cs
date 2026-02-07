using Publimatik.Marketing.Application.DTOs.Posts;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface pour la gestion de la publication automatique des posts
/// Gère le scheduling, les retries et l'intégration avec les plateformes
/// </summary>
public interface IPostPublishingService
{
    /// <summary>
    /// Publie immédiatement un post sur les plateformes sélectionnées
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <param name="platforms">Plateformes spécifiques (optionnel)</param>
    /// <returns>Résultat de publication</returns>
    Task<PostPublishingResult> PublishPostNowAsync(Guid postId, Guid userId, List<string>? platforms = null);

    /// <summary>
    /// Programme un post pour publication future
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <param name="scheduledFor">Date et heure de publication</param>
    /// <param name="platforms">Plateformes spécifiques (optionnel)</param>
    /// <returns>Résultat de programmation</returns>
    Task<PostSchedulingResult> SchedulePostAsync(Guid postId, Guid userId, DateTime scheduledFor, List<string>? platforms = null);

    /// <summary>
    /// Annule la programmation d'un post
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <returns>True si succès</returns>
    Task<bool> CancelScheduledPostAsync(Guid postId, Guid userId);

    /// <summary>
    /// Reprend les publications échouées (retry logic)
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <param name="platforms">Plateformes spécifiques à retry</param>
    /// <returns>Résultat de retry</returns>
    Task<PostPublishingResult> RetryFailedPublishingAsync(Guid postId, Guid userId, List<string>? platforms = null);

    /// <summary>
    /// Récupère les posts programmés pour publication
    /// </summary>
    /// <param name="fromDate">Date de début</param>
    /// <param name="toDate">Date de fin</param>
    /// <returns>Liste des posts programmés</returns>
    Task<List<ScheduledPostInfo>> GetScheduledPostsAsync(DateTime fromDate, DateTime toDate);

    /// <summary>
    /// Traite la queue de publication (appelé par le job scheduler)
    /// </summary>
    /// <returns>Nombre de posts traités</returns>
    Task<int> ProcessPublishingQueueAsync();

    /// <summary>
    /// Vérifie les limites de publication selon le plan utilisateur
    /// </summary>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <param name="platforms">Plateformes à vérifier</param>
    /// <returns>True si dans les limites</returns>
    Task<bool> CheckPublishingLimitsAsync(Guid userId, List<string> platforms);

    /// <summary>
    /// Met à jour les métriques d'un post publié
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <param name="platform">Plateforme</param>
    /// <returns>Métriques mises à jour</returns>
    Task<PlatformMetricsDto?> UpdatePostMetricsAsync(Guid postId, string platform);
}

/// <summary>
/// Résultat de publication de post
/// </summary>
public record PostPublishingResult
{
    public bool Success { get; set; }
    public int TotalPlatforms { get; set; }
    public int SuccessfulPublications { get; set; }
    public int FailedPublications { get; set; }
    public List<PlatformPublishingResult> PlatformResults { get; set; } = new();
    public string? GeneralError { get; set; }
}

/// <summary>
/// Résultat de publication par plateforme
/// </summary>
public record PlatformPublishingResult
{
    public string Platform { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? ExternalPostId { get; set; }
    public string? ExternalUrl { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime AttemptedAt { get; set; }
    public int RetryCount { get; set; }
}

/// <summary>
/// Résultat de programmation de post
/// </summary>
public record PostSchedulingResult
{
    public bool Success { get; set; }
    public DateTime ScheduledFor { get; set; }
    public List<string> ScheduledPlatforms { get; set; } = new();
    public List<string> FailedPlatforms { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Informations sur un post programmé
/// </summary>
public record ScheduledPostInfo
{
    public Guid PostId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime ScheduledFor { get; set; }
    public List<string> Platforms { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public int RetryCount { get; set; }
    public DateTime? LastAttempt { get; set; }
    public DateTime? NextRetry { get; set; }
}
