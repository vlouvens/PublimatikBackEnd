using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les sauvegardes système
/// </summary>
public class Backup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "Full"; // Full, Incremental, Differential
    public string Status { get; set; } = "Pending"; // Pending, Running, Completed, Failed
    public string? Description { get; set; }
    public string? FilePath { get; set; } // Path to backup file
    public string? StorageLocation { get; set; } // Local, S3, Azure, etc.
    public long? FileSizeBytes { get; set; }
    public string? Checksum { get; set; } // For integrity verification
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? ErrorMessage { get; set; }
    public Dictionary<string, object>? Metadata { get; set; } // Additional backup info
    public bool IsEncrypted { get; set; } = false;
    public string? EncryptionAlgorithm { get; set; }
    public int RetentionDays { get; set; } = 30;
    public Guid? CreatedByUserId { get; set; } // Who initiated the backup

    // Navigation properties  
    public User? CreatedByUser { get; set; }
}

/// <summary>
/// Configuration des sauvegardes automatiques
/// </summary>
public class BackupSchedule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string CronExpression { get; set; } = string.Empty; // Cron schedule
    public string BackupType { get; set; } = "Full";
    public bool IsEnabled { get; set; } = true;
    public string? StorageLocation { get; set; }
    public int RetentionDays { get; set; } = 30;
    public int MaxBackupsToKeep { get; set; } = 10;
    public bool EncryptBackup { get; set; } = true;
    public Dictionary<string, object>? Configuration { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastRunAt { get; set; }
    public DateTime? NextRunAt { get; set; }
    public string? LastStatus { get; set; }
    public Guid CreatedByUserId { get; set; }

    // Navigation properties
    public User CreatedByUser { get; set; } = null!;
    public ICollection<Backup> Backups { get; set; } = new List<Backup>();
}