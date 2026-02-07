namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour les statistiques de posts
/// </summary>
public class PostStatsDto
{
    /// <summary>
    /// Nombre total de posts
    /// </summary>
    public int TotalPosts { get; set; }

    /// <summary>
    /// Nombre de posts publiés
    /// </summary>
    public int PublishedPosts { get; set; }

    /// <summary>
    /// Nombre de posts programmés
    /// </summary>
    public int ScheduledPosts { get; set; }

    /// <summary>
    /// Nombre de posts en brouillon
    /// </summary>
    public int DraftPosts { get; set; }

    /// <summary>
    /// Nombre de posts en échec
    /// </summary>
    public int FailedPosts { get; set; }

    /// <summary>
    /// Nombre de posts partiellement publiés
    /// </summary>
    public int PartiallyPublishedPosts { get; set; }

    /// <summary>
    /// Nombre de posts en tentative de republication
    /// </summary>
    public int RetryingPosts { get; set; }

    /// <summary>
    /// Statistiques par plateforme
    /// </summary>
    public Dictionary<string, int> PlatformStats { get; set; } = new();

    /// <summary>
    /// Statistiques par statut
    /// </summary>
    public Dictionary<string, int> StatusStats { get; set; } = new();

    /// <summary>
    /// Date de début de la période analysée
    /// </summary>
    public DateTime? PeriodStart { get; set; }

    /// <summary>
    /// Date de fin de la période analysée
    /// </summary>
    public DateTime? PeriodEnd { get; set; }

    /// <summary>
    /// Taux de réussite global
    /// </summary>
    public double SuccessRate => TotalPosts > 0 ? (double)PublishedPosts / TotalPosts * 100 : 0;
}
