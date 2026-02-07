namespace Publimatik.Marketing.Domain.Entities;

public class MediaUpload
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public MediaType MediaType { get; set; }
    public UploadStatus Status { get; set; } = UploadStatus.Pending;
    public string? StoragePath { get; set; }
    public string? ThumbnailPath { get; set; }
    // Chemin principal du média optimisé / transformé
    public string? ProcessedPath { get; set; }
    public int ProcessingProgress { get; set; } // 0-100%
    public string? ErrorMessage { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new(); // Dur�e vid�o, r�solution, etc.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    
    // Propri�t�s pour les uploads par chunks
    public int TotalChunks { get; set; }
    public int UploadedChunks { get; set; }
    public string? UploadSessionId { get; set; }
    
    // Navigation properties
    public User User { get; set; } = null!;
    public List<MediaProcessingJob> ProcessingJobs { get; set; } = new();
    
    // Fixed: Add default values for required properties
    public string? OptimizedPath { get; set; } // Alias éventuel si différent dans schéma
    public string ProcessingStatus { get; set; } = "Pending"; // Redondant avec Status, conservé pour compat
    public string? FilePath { get; set; }
    public List<string> ThumbnailUrls { get; set; } = new(); // Sera sérialisé en JSON
    public DateTime? ProcessedAt { get; set; }
}

public class MediaProcessingJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MediaUploadId { get; set; }
    public string JobType { get; set; } = string.Empty; // Thumbnail, Compress, Convert, etc.
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Queued;
    public string? Parameters { get; set; } // JSON des param�tres de traitement
    public string? Result { get; set; } // Chemin du fichier r�sultat
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    
    // Navigation properties
    public MediaUpload MediaUpload { get; set; } = null!;
}

public enum MediaType
{
    Image,
    Video,
    Audio,
    Document
}

public enum UploadStatus
{
    Pending,
    Uploading,
    Processing,
    Completed,
    Failed,
    Cancelled
}

public enum ProcessingStatus
{
    Queued,
    Processing,
    Completed,
    Failed,
    Cancelled
}