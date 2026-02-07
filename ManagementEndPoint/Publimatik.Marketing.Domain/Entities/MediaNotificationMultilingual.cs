namespace Publimatik.Marketing.Domain.Entities;

// Extension de MediaUpload pour le multilingue
public class MediaUploadMultilingual
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; } = 0;
    public int? Width { get; set; } // pour images/vid�os
    public int? Height { get; set; } // pour images/vid�os
    public int? Duration { get; set; } // pour vid�os/audio (secondes)
    public string? StoragePath { get; set; }
    public string? ThumbnailPath { get; set; }
    public string? OptimizedPath { get; set; }
    public string Status { get; set; } = "uploading"; // uploading, processing, completed, failed
    public int ProcessingProgress { get; set; } = 0;
    public string? UploadSessionId { get; set; }
    public int? ChunkCount { get; set; }
    public int ChunksUploaded { get; set; } = 0;
    public string? Metadata { get; set; } // JSON
    public string? ErrorMessage { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;
    public ICollection<MediaTranslation> Translations { get; set; } = new List<MediaTranslation>();
    public ICollection<MediaProcessingJobMultilingual> ProcessingJobs { get; set; } = new List<MediaProcessingJobMultilingual>();
}

// Traductions/Descriptions des m�dias
public class MediaTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MediaId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? AltText { get; set; } // texte alternatif pour accessibilit�

    // Navigation properties
    public MediaUploadMultilingual Media { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}

// Jobs de traitement des m�dias
public class MediaProcessingJobMultilingual
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MediaUploadId { get; set; }
    public string JobType { get; set; } = string.Empty; // thumbnail, optimize, transcode
    public string Status { get; set; } = "pending";
    public string? Parameters { get; set; } // JSON
    public string? Result { get; set; } // JSON
    public string? ErrorMessage { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public MediaUploadMultilingual MediaUpload { get; set; } = null!;
}

// Notifications multilingues
public class NotificationMultilingual
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty; // info, warning, error, success
    public string Channel { get; set; } = "in_app"; // in_app, email, push
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }
    public string? Data { get; set; } // JSON: donn�es suppl�mentaires
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;
    public ICollection<NotificationTranslation> Translations { get; set; } = new List<NotificationTranslation>();
}

// Traductions des notifications
public class NotificationTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NotificationId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    // Navigation properties
    public NotificationMultilingual Notification { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}

// Pr�f�rences de notification
public class NotificationPreference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Channel { get; set; } = string.Empty; // email, push, sms, in_app
    public string Type { get; set; } = string.Empty; // marketing, security, updates, etc.
    public bool IsEnabled { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public User User { get; set; } = null!;
}