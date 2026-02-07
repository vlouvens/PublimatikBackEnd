namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO de représentation d'un post avec toutes ses propriétés
/// </summary>
public class PostDto
{
    /// <summary>
    /// Identifiant unique du post
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Identifiant de l'utilisateur créateur
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Titre du post
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Contenu du post
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Plateformes cibles pour la publication
    /// </summary>
    public List<string> Platforms { get; set; } = new();

    /// <summary>
    /// Statut actuel du post
    /// </summary>
    public string Status { get; set; } = "Draft";

    /// <summary>
    /// Date de programmation
    /// </summary>
    public DateTime? ScheduledFor { get; set; }

    /// <summary>
    /// Fichiers média attachés
    /// </summary>
    public List<MediaFileDto> MediaFiles { get; set; } = new();

    /// <summary>
    /// Tags associés au post
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// Priorité du post (0-10)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// ID de la campagne associée
    /// </summary>
    public string? CampaignId { get; set; }

    /// <summary>
    /// Indique si le post nécessite une approbation
    /// </summary>
    public bool RequiresApproval { get; set; } = false;

    /// <summary>
    /// Indique si le post est publié
    /// </summary>
    public bool IsPublished { get; set; } = false;

    /// <summary>
    /// Date de publication réelle
    /// </summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>
    /// Indique si le post est approuvé
    /// </summary>
    public bool IsApproved { get; set; } = false;

    /// <summary>
    /// ID de l'utilisateur qui a approuvé
    /// </summary>
    public Guid? ApprovedBy { get; set; }

    /// <summary>
    /// Date d'approbation
    /// </summary>
    public DateTime? ApprovedAt { get; set; }

    /// <summary>
    /// Commentaire d'approbation/rejet
    /// </summary>
    public string? ApprovalComment { get; set; }

    /// <summary>
    /// Nombre de tentatives de publication
    /// </summary>
    public int PublishingAttempts { get; set; } = 0;

    /// <summary>
    /// Nombre maximum de tentatives autorisées
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Erreur de publication si applicable
    /// </summary>
    public string? PublishingError { get; set; }

    /// <summary>
    /// Prochaine tentative de publication
    /// </summary>
    public DateTime? NextRetryAt { get; set; }

    /// <summary>
    /// Indique si le post est supprimé (suppression logique)
    /// </summary>
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// Date de création
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Date de dernière mise à jour
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Statuts par plateforme
    /// </summary>
    public Dictionary<string, string> PlatformStatuses { get; set; } = new();

    /// <summary>
    /// URLs externes par plateforme 
    /// </summary>
    public Dictionary<string, string> ExternalUrls { get; set; } = new();

    /// <summary>
    /// IDs externes par plateforme
    /// </summary>
    public Dictionary<string, string> ExternalIds { get; set; } = new();

    /// <summary>
    /// Date de programmation (alias pour ScheduledFor) - Version modifiable
    /// </summary>
    public DateTime? ScheduledDate { get; set; }

    /// <summary>
    /// Canal principal de publication - Version modifiable
    /// </summary>
    public string Channel { get; set; } = string.Empty;

    /// <summary>
    /// Plateformes cibles - Version modifiable
    /// </summary>
    public List<string> TargetPlatforms { get; set; } = new();

    /// <summary>
    /// URL de la miniature
    /// </summary>
    public string? ThumbnailUrl { get; set; }

    /// <summary>
    /// URL de l'image principale
    /// </summary>
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Métriques du post
    /// </summary>
    public PostMetricsDto? Metrics { get; set; }

    /// <summary>
    /// Indique si le contenu a été modéré
    /// </summary>
    public bool IsContentModerated { get; set; }

    /// <summary>
    /// Notes de modération
    /// </summary>
    public string? ModerationNotes { get; set; }
}