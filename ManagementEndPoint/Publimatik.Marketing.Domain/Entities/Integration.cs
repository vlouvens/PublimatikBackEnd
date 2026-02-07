using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les intégrations externes
/// </summary>
public class Integration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Stripe, Mailchimp, Zapier, etc.
    public string Status { get; set; } = "Inactive"; // Active, Inactive, Error, Expired
    public Dictionary<string, string>? Configuration { get; set; } // Integration-specific config
    public Dictionary<string, string>? Credentials { get; set; } // Encrypted credentials
    public bool IsActive { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSyncAt { get; set; }
    public DateTime? ExpiresAt { get; set; } // For OAuth tokens, etc.
    public string? LastError { get; set; }
    public int SyncCount { get; set; } = 0;
    public int ErrorCount { get; set; } = 0;

    // Navigation properties
    public User User { get; set; } = null!;
    public ICollection<IntegrationLog> IntegrationLogs { get; set; } = new List<IntegrationLog>();
}

/// <summary>
/// Log des synchronisations d'intégration
/// </summary>
public class IntegrationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IntegrationId { get; set; }
    public string Action { get; set; } = string.Empty; // Sync, Send, Receive, etc.
    public string Status { get; set; } = string.Empty; // Success, Error, Warning, Running, Completed, Failed, Cancelled
    public string? Details { get; set; }
    public string? ErrorMessage { get; set; }
    public int ItemsProcessed { get; set; } = 0;
    public int? ItemsSynced { get; set; } // Items successfully synced
    public TimeSpan? Duration { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow; // When sync started
    public DateTime? CompletedAt { get; set; } // When sync completed
    public string? Direction { get; set; } // Bidirectional, Import, Export, FullSync
    public List<string>? Errors { get; set; } // List of error messages

    // Navigation properties
    public Integration Integration { get; set; } = null!;
}