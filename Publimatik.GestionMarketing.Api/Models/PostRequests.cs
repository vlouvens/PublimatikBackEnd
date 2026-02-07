using System.ComponentModel.DataAnnotations;

namespace Publimatik.GestionMarketing.Api.Models
{
    /// <summary>
    /// Requête pour créer un post avec un état spécifique
    /// </summary>
    public class CreatePostWithStateRequest
    {
        [Required(ErrorMessage = "Le contenu est requis")]
        [StringLength(10000, ErrorMessage = "Le contenu ne peut pas dépasser 10000 caractères")]
        public string Content { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Le titre ne peut pas dépasser 200 caractères")]
        public string? Title { get; set; }

        [Required(ErrorMessage = "L'état est requis")]
        [AllowedValues("Draft", "Schedule", "Publish", ErrorMessage = "L'état doit être 'Draft', 'Schedule' ou 'Publish'")]
        public string State { get; set; } = "Draft";

        public List<string>? Platforms { get; set; }

        public List<MediaFileRequest>? MediaFiles { get; set; }

        public List<string>? Tags { get; set; }

        [Range(1, 5, ErrorMessage = "La priorité doit être entre 1 et 5")]
        public int Priority { get; set; } = 3;

        public bool RequiresApproval { get; set; } = false;

        [FutureDate(ErrorMessage = "La date de programmation doit être dans le futur")]
        public DateTime? ScheduledFor { get; set; }
    }

    /// <summary>
    /// Requête pour l'upload de fichiers média
    /// </summary>
    public class MediaUploadRequest
    {
        [Required(ErrorMessage = "Au moins un fichier est requis")]
        public IFormFileCollection Files { get; set; } = default!;

        [StringLength(500, ErrorMessage = "La description ne peut pas dépasser 500 caractères")]
        public string? Description { get; set; }

        public List<string>? Tags { get; set; }
    }

    /// <summary>
    /// Modèle pour les fichiers média dans les requêtes
    /// </summary>
    public class MediaFileRequest
    {
        [Required(ErrorMessage = "Le nom du fichier est requis")]
        [StringLength(255, ErrorMessage = "Le nom du fichier ne peut pas dépasser 255 caractères")]
        public string FileName { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'URL est requise")]
        [Url(ErrorMessage = "L'URL doit être valide")]
        public string Url { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le type de fichier est requis")]
        [AllowedValues("image/jpeg", "image/png", "image/gif", "video/mp4", "video/avi", "video/mov", 
                       ErrorMessage = "Type de fichier non autorisé")]
        public string FileType { get; set; } = string.Empty;

        [Range(1, 52428800, ErrorMessage = "La taille du fichier doit être entre 1 byte et 50MB")]
        public long FileSize { get; set; }
    }

    /// <summary>
    /// Requête pour la publication avancée
    /// </summary>
    public class AdvancedPublishRequest
    {
        public List<string>? Platforms { get; set; }

        [StringLength(280, ErrorMessage = "Le message personnalisé ne peut pas dépasser 280 caractères")]
        public string? CustomMessage { get; set; }

        public bool NotifyFollowers { get; set; } = true;

        public bool IncludeAnalytics { get; set; } = true;

        public Dictionary<string, object>? PlatformSpecificSettings { get; set; }
    }

    /// <summary>
    /// Requête pour la programmation avancée
    /// </summary>
    public class AdvancedScheduleRequest
    {
        [Required(ErrorMessage = "La date de programmation est requise")]
        [FutureDate(ErrorMessage = "La date de programmation doit être dans le futur")]
        public DateTime ScheduledFor { get; set; }

        public List<string>? Platforms { get; set; }

        [StringLength(280, ErrorMessage = "Le message personnalisé ne peut pas dépasser 280 caractères")]
        public string? CustomMessage { get; set; }

        public bool SendNotification { get; set; } = true;

        public string? TimeZone { get; set; }

        public bool RecurringPost { get; set; } = false;

        [StringLength(50, ErrorMessage = "La fréquence ne peut pas dépasser 50 caractères")]
        public string? RecurrencePattern { get; set; }
    }

    /// <summary>
    /// Requête pour les actions en lot sécurisées
    /// </summary>
    public class SecureBulkActionRequest
    {
        [Required(ErrorMessage = "L'action est requise")]
        [AllowedValues("publish", "delete", "archive", "schedule", ErrorMessage = "Action non autorisée")]
        public string Action { get; set; } = string.Empty;

        [Required(ErrorMessage = "Au moins un ID de post est requis")]
        [MinLength(1, ErrorMessage = "Au moins un ID de post est requis")]
        [MaxLength(50, ErrorMessage = "Maximum 50 posts autorisés")]
        public List<Guid> PostIds { get; set; } = new List<Guid>();

        [StringLength(500, ErrorMessage = "La raison ne peut pas dépasser 500 caractères")]
        public string? Reason { get; set; }

        public DateTime? ScheduledFor { get; set; }

        public bool ConfirmAction { get; set; } = false;
    }

    /// <summary>
    /// Attribut de validation pour les dates futures
    /// </summary>
    public class FutureDateAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value is DateTime dateTime)
            {
                return dateTime > DateTime.UtcNow.AddMinutes(1);
            }
            return true; // Null values are handled by [Required] if needed
        }
    }
}
