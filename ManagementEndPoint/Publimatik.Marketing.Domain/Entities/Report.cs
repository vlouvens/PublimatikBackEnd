using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les rapports générés
/// </summary>
public class Report
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Analytics, Performance, Social, etc.
    public string Status { get; set; } = "Pending"; // Pending, Processing, Completed, Failed
    public Dictionary<string, object>? Parameters { get; set; } // Report parameters
    public string? ReportData { get; set; } // JSON data
    public string? FilePath { get; set; } // Path to generated file (PDF, Excel, etc.)
    public string? FileFormat { get; set; } // PDF, Excel, CSV, JSON
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? ErrorMessage { get; set; }
    public TimeSpan? GenerationTime { get; set; }
    public long? FileSizeBytes { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;
    public string? Description { get; set; }
    
    // Fixed: Add default value for required property
    public string Filters { get; set; } = string.Empty;
}