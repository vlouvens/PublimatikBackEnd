using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.GestionMarketing.Api.Models
{
    /// <summary>
    /// DTO simple pour les données de base d'un post
    /// </summary>
    public class PostDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? ScheduledFor { get; set; }
        public DateTime? PublishedAt { get; set; }
        public List<string> Platforms { get; set; } = new List<string>();
        public List<string> Tags { get; set; } = new List<string>();
        public int Priority { get; set; }
        public bool RequiresApproval { get; set; }
        public Guid UserId { get; set; }
        public List<MediaFileDto>? MediaFiles { get; set; }
    }

    /// <summary>
    /// DTO pour la création d'un post
    /// </summary>
    public class CreatePostRequest
    {
        [Required(ErrorMessage = "Le contenu est requis")]
        [StringLength(5000, ErrorMessage = "Le contenu ne peut pas dépasser 5000 caractères")]
        public string Content { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Le titre ne peut pas dépasser 200 caractères")]
        public string? Title { get; set; }

        public List<string>? Platforms { get; set; }
        public List<string>? Tags { get; set; }

        [Range(1, 5, ErrorMessage = "La priorité doit être entre 1 et 5")]
        public int Priority { get; set; } = 3;

        public bool RequiresApproval { get; set; } = false;
        public DateTime? ScheduledFor { get; set; }
    }

    /// <summary>
    /// DTO pour la mise à jour d'un post
    /// </summary>
    public class UpdatePostRequest
    {
        [StringLength(5000, ErrorMessage = "Le contenu ne peut pas dépasser 5000 caractères")]
        public string? Content { get; set; }

        [StringLength(200, ErrorMessage = "Le titre ne peut pas dépasser 200 caractères")]
        public string? Title { get; set; }

        public List<string>? Platforms { get; set; }
        public List<string>? Tags { get; set; }

        [Range(1, 5, ErrorMessage = "La priorité doit être entre 1 et 5")]
        public int? Priority { get; set; }

        public bool? RequiresApproval { get; set; }
        public DateTime? ScheduledFor { get; set; }
        public string? Status { get; set; }
    }

    /// <summary>
    /// DTO pour la duplication d'un post
    /// </summary>
    public class DuplicatePostRequest
    {
        [Required(ErrorMessage = "Le nouveau titre est requis")]
        [StringLength(200, ErrorMessage = "Le titre ne peut pas dépasser 200 caractères")]
        public string NewTitle { get; set; } = string.Empty;

        public bool CopyMediaFiles { get; set; } = true;
        public bool KeepScheduling { get; set; } = false;
        public string? Status { get; set; } = "Draft";
    }

    /// <summary>
    /// DTO pour les fichiers média
    /// </summary>
    public class MediaFileDto
    {
        public Guid Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public DateTime UploadedAt { get; set; }
        public string? Description { get; set; }
        public List<string>? Tags { get; set; }
    }

    /// <summary>
    /// DTO pour les statistiques de post
    /// </summary>
    public class PostStatsDto
    {
        public Guid PostId { get; set; }
        public int ViewCount { get; set; }
        public int LikeCount { get; set; }
        public int ShareCount { get; set; }
        public int CommentCount { get; set; }
        public Dictionary<string, PlatformStatsDto> PlatformStats { get; set; } = new Dictionary<string, PlatformStatsDto>();
        public DateTime LastUpdated { get; set; }
    }

    /// <summary>
    /// DTO pour les statistiques par plateforme
    /// </summary>
    public class PlatformStatsDto
    {
        public string Platform { get; set; } = string.Empty;
        public int Impressions { get; set; }
        public int Engagements { get; set; }
        public int Clicks { get; set; }
        public double EngagementRate { get; set; }
        public DateTime LastSynced { get; set; }
    }

    /// <summary>
    /// DTO pour les filtres de recherche
    /// </summary>
    public class PostSearchFilterDto
    {
        [StringLength(1000, ErrorMessage = "Le terme de recherche ne peut pas dépasser 1000 caractères")]
        public string? SearchTerm { get; set; }
        
        public string? Search { get; set; } // Alias pour SearchTerm
        public List<string>? Statuses { get; set; }
        public string? Status { get; set; } // Statut unique
        public List<string>? Platforms { get; set; }
        public string? Platform { get; set; } // Plateforme unique
        public List<string>? Tags { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public DateTime? StartDate { get; set; } // Alias pour DateFrom
        public DateTime? EndDate { get; set; } // Alias pour DateTo

        [Range(1, 5, ErrorMessage = "La priorité doit être entre 1 et 5")]
        public int? Priority { get; set; }

        public bool? RequiresApproval { get; set; }
        public Guid? UserId { get; set; }
        
        // Tri
        public string? SortBy { get; set; } = "CreatedAt";
        public string? SortDirection { get; set; } = "desc";
    }

    /// <summary>
    /// DTO pour les actions en lot
    /// </summary>
    public class BulkPostActionDto
    {
        [Required(ErrorMessage = "L'action est requise")]
        [AllowedValues("publish", "delete", "archive", "schedule", ErrorMessage = "Action non autorisée")]
        public string Action { get; set; } = string.Empty;

        [Required(ErrorMessage = "Au moins un ID de post est requis")]
        [MinLength(1, ErrorMessage = "Au moins un ID de post est requis")]
        [MaxLength(50, ErrorMessage = "Maximum 50 posts autorisés")]
        public List<Guid> PostIds { get; set; } = new List<Guid>();

        public DateTime? ScheduledFor { get; set; }

        [StringLength(500, ErrorMessage = "La raison ne peut pas dépasser 500 caractères")]
        public string? Reason { get; set; }
        
        // Paramètres additionnels pour les actions
        public Dictionary<string, object>? Parameters { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat des actions en lot
    /// </summary>
    public class BulkPostActionResultDto
    {
        public bool Success { get; set; }
        public string Action { get; set; } = string.Empty;
        public int TotalRequested { get; set; }
        public int TotalPosts { get; set; } // Alias pour TotalRequested
        public int SuccessCount { get; set; }
        public int ProcessedPosts { get; set; } // Alias pour SuccessCount
        public int FailureCount { get; set; }
        public int FailedPosts { get; set; } // Alias pour FailureCount
        public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
        public Dictionary<Guid, string> Results { get; set; } = new Dictionary<Guid, string>();
        public List<string> Errors { get; set; } = new List<string>();
    }

    /// <summary>
    /// DTO pour programmer un post
    /// </summary>
    public class SchedulePostDto
    {
        [Required(ErrorMessage = "La date de programmation est requise")]
        [FutureDate(ErrorMessage = "La date de programmation doit être dans le futur")]
        public DateTime ScheduledFor { get; set; }

        public List<string>? Platforms { get; set; }
        public List<string>? TargetPlatforms { get; set; } // Alias pour Platforms

        [StringLength(280, ErrorMessage = "Le message personnalisé ne peut pas dépasser 280 caractères")]
        public string? CustomMessage { get; set; }

        public bool SendNotification { get; set; } = true;
        public string? TimeZone { get; set; }
    }
}
