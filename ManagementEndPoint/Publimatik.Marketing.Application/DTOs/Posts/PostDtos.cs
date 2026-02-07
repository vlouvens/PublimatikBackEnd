using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Posts
{
    /// <summary>
    /// DTO amélioré pour la création de posts avec support multi-médias
    /// </summary>
    public record CreatePostMultiMediaRequest
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
    
        [Required]
        [MaxLength(10000)]
        public string Content { get; set; } = string.Empty;

        public List<string>? Tags { get; set; }

        public DateTime? ScheduledDate { get; set; }

        public DateTime? ScheduledFor { get; set; }

        /// <summary>
        /// Liste des fichiers média à associer au post
        /// </summary>
        public List<PostMediaRequest>? MediaFiles { get; set; }

        /// <summary>
        /// URL de l'image du post (pour compatibilité)
        /// </summary>
        public string? ImagUrl { get; set; }

        public List<string>? TargetPlatforms { get; set; }

        /// <summary>
        /// Priorité du post (0 = plus haute priorité)
        /// </summary>
        public int Priority { get; set; } = 0;

        /// <summary>
        /// Identifiant de campagne associée (optionnel)
        /// </summary>
        public string? CampaignId { get; set; }

        /// <summary>
        /// Indique si le post nécessite une approbation avant publication
        /// </summary>
        public bool RequiresApproval { get; set; } = false;

        /// <summary>
        /// Action à effectuer: save_draft, schedule, publish_now
        /// </summary>
        public string Action { get; set; } = "save_draft";
    }

    /// <summary>
    /// DTO pour les médias associés à un post
    /// </summary>
    public class PostMediaRequest
    {
        [Required]
        [MaxLength(500)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FileType { get; set; } = string.Empty; // image/jpeg, video/mp4, etc.

        [Required]
        public long FileSize { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Url { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? AltText { get; set; }

        [MaxLength(1000)]
        public string? Caption { get; set; }

        public int Order { get; set; } = 0;
        
        // Propriétés ajoutées pour compatibilité
        public string Type { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public string? MimeType { get; set; }
        public int? Width { get; set; }
        public int? Height { get; set; }
        public TimeSpan? Duration { get; set; }
    }

    /// <summary>
    /// DTO pour la mise à jour de posts
    /// </summary>
    public class UpdatePostRequest
    {
        [MaxLength(200)]
        public string? Title { get; set; }

        [MaxLength(10000)]
        public string? Content { get; set; }

        public List<string>? Tags { get; set; }

        public DateTime? ScheduledDate { get; set; }
        public DateTime? ScheduledFor { get; set; }

        public string? Status { get; set; }

        public List<PostMediaRequest>? MediaFiles { get; set; }

        public string? ImagUrl { get; set; }

        public List<string>? TargetPlatforms { get; set; }
        public List<string>? Platforms { get; set; }

        public int? Priority { get; set; }

        public string? CampaignId { get; set; }

        public bool? RequiresApproval { get; set; }
        
        // Propriétés ajoutées pour compatibilité
        public string? Action { get; set; }
    }

    /// <summary>
    /// DTO pour la duplication de post
    /// </summary>
    public record DuplicatePostRequest
    {
        [Required]
        [MaxLength(200)]
        public string NewTitle { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO pour la pagination des posts
    /// </summary>
    public record PostsPagedResponse
    {
        public List<PostDto> Posts { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasNextPage => Page < TotalPages;
        public bool HasPreviousPage => Page > 1;
    }

    /// <summary>
    /// DTO pour les options d'export de posts
    /// </summary>
    public record ExportPostsDto
    {
        public List<Guid>? PostIds { get; set; }
        public PostSearchFilterDto? Filters { get; set; }
        public string Format { get; set; } = "json"; // json, csv, excel
        public bool IncludeContent { get; set; } = true;
        public bool IncludeMetrics { get; set; } = false;
    }

    /// <summary>
    /// DTO pour les métriques de publication par plateforme (Legacy)
    /// </summary>
    public record PlatformPublishingMetricsDto
    {
        public string Platform { get; set; } = string.Empty;
        public int TotalPosts { get; set; }
        public int SuccessfulPosts { get; set; }
        public int FailedPosts { get; set; }
        public double SuccessRate => TotalPosts > 0 ? (double)SuccessfulPosts / TotalPosts * 100 : 0;
        public DateTime LastPublished { get; set; }
        public TimeSpan AverageProcessingTime { get; set; }
    }

    /// <summary>
    /// DTO pour les métriques globales de publication
    /// </summary>
    public record GlobalPublishingMetricsDto
    {
        public int TotalPosts { get; set; }
        public int TotalSuccessful { get; set; }
        public int TotalFailed { get; set; }
        public double GlobalSuccessRate => TotalPosts > 0 ? (double)TotalSuccessful / TotalPosts * 100 : 0;
        public List<PlatformPublishingMetricsDto> PlatformMetrics { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }

    /// <summary>
    /// DTO pour les métriques de performance par période
    /// </summary>
    public record PostsPerformanceDto
    {
        public string Period { get; set; } = string.Empty; // daily, weekly, monthly
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int PostsCreated { get; set; }
        public int PostsPublished { get; set; }
        public int PostsFailed { get; set; }
        public double SuccessRate => PostsCreated > 0 ? (double)PostsPublished / PostsCreated * 100 : 0;
    }

    /// <summary>
    /// DTO pour les tendances des posts
    /// </summary>
    public record PostTrendsDto
    {
        public List<PostsPerformanceDto> DailyMetrics { get; set; } = new();
        public List<PostsPerformanceDto> WeeklyMetrics { get; set; } = new();
        public List<PostsPerformanceDto> MonthlyMetrics { get; set; } = new();
        public Dictionary<string, int> PopularTags { get; set; } = new();
        public Dictionary<string, int> PlatformDistribution { get; set; } = new();
    }
}
