using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.Messaging.Contracts;

/// <summary>
/// Contrat pour publier un post sur les réseaux sociaux
/// </summary>
public record PublishSocialMediaPostCommand
{
    public Guid PostId { get; init; }
    public Guid UserId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public List<string> TargetPlatforms { get; init; } = new();
    public string? ImageUrl { get; init; }
    public DateTime ScheduledFor { get; init; }
    public int MaxRetryAttempts { get; init; } = 3;
    public int Priority { get; init; } = 1; // 1=Normal, 2=High, 3=Critical
    public Dictionary<string, object> Metadata { get; init; } = new();
    
    // Trace et audit
    public string CorrelationId { get; init; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public string CreatedBy { get; init; } = string.Empty;
}

/// <summary>
/// Événement publié quand un post est publié avec succès
/// </summary>
public record SocialMediaPostPublishedEvent
{
    public Guid PostId { get; init; }
    public Guid UserId { get; init; }
    public string Platform { get; init; } = string.Empty;
    public string ExternalPostId { get; init; } = string.Empty;
    public DateTime PublishedAt { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
    public Dictionary<string, object> PlatformResponse { get; init; } = new();
}

/// <summary>
/// Événement publié quand une publication échoue
/// </summary>
public record SocialMediaPostFailedEvent
{
    public Guid PostId { get; init; }
    public Guid UserId { get; init; }
    public string Platform { get; init; } = string.Empty;
    public string ErrorMessage { get; init; } = string.Empty;
    public string ErrorCode { get; init; } = string.Empty;
    public int AttemptNumber { get; init; }
    public int MaxRetryAttempts { get; init; }
    public DateTime FailedAt { get; init; }
    public DateTime? NextRetryAt { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
    public bool IsRetryable { get; init; }
}

/// <summary>
/// Commande pour traiter un fichier média
/// </summary>
public record ProcessMediaCommand
{
    public Guid MediaId { get; init; }
    public Guid UserId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public string StoragePath { get; init; } = string.Empty;
    public List<MediaProcessingTask> Tasks { get; init; } = new();
    public int Priority { get; init; } = 1;
    public string CorrelationId { get; init; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

public record MediaProcessingTask
{
    public string TaskType { get; init; } = string.Empty; // "Thumbnail", "Compress", "ExtractMetadata"
    public Dictionary<string, object> Parameters { get; init; } = new();
}

/// <summary>
/// Événement publié quand le traitement média est terminé
/// </summary>
public record MediaProcessingCompletedEvent
{
    public Guid MediaId { get; init; }
    public Guid UserId { get; init; }
    public string Status { get; init; } = string.Empty; // "Completed", "Failed", "PartiallyCompleted"
    public List<ProcessedMediaFile> ProcessedFiles { get; init; } = new();
    public Dictionary<string, object> ExtractedMetadata { get; init; } = new();
    public DateTime CompletedAt { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
    public TimeSpan ProcessingDuration { get; init; }
}

public record ProcessedMediaFile
{
    public string Type { get; init; } = string.Empty; // "Original", "Thumbnail", "Compressed"
    public string Path { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public string? Quality { get; init; }
    public Dictionary<string, object> Properties { get; init; } = new();
}

/// <summary>
/// Commande pour envoyer une notification
/// </summary>
public record SendNotificationCommand
{
    public Guid UserId { get; init; }
    public string Type { get; init; } = string.Empty; // "Email", "Push", "InApp", "SMS"
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public Dictionary<string, object> Data { get; init; } = new();
    public NotificationPriority Priority { get; init; } = NotificationPriority.Normal;
    public List<string> Channels { get; init; } = new(); // "email", "push", "sms"
    public DateTime? ScheduledFor { get; init; }
    public string CorrelationId { get; init; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

public enum NotificationPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Critical = 4
}

/// <summary>
/// Événement publié quand une notification est envoyée
/// </summary>
public record NotificationSentEvent
{
    public Guid UserId { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Channel { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty; // "Sent", "Failed", "Bounced"
    public DateTime SentAt { get; init; }
    public string? ExternalId { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
}

/// <summary>
/// Commande pour tâches système (nettoyage, audit, etc.)
/// </summary>
public record SystemTaskCommand
{
    public string TaskType { get; init; } = string.Empty; // "Cleanup", "Audit", "Analytics", "Backup"
    public Dictionary<string, object> Parameters { get; init; } = new();
    public DateTime? ScheduledFor { get; init; }
    public int Priority { get; init; } = 1;
    public string CorrelationId { get; init; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Commande pour gérer les retry de posts échoués
/// </summary>
public record RetryFailedPostCommand
{
    public Guid PostId { get; init; }
    public Guid UserId { get; init; }
    public string Platform { get; init; } = string.Empty;
    public int AttemptNumber { get; init; }
    public string OriginalError { get; init; } = string.Empty;
    public DateTime OriginalFailureTime { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}