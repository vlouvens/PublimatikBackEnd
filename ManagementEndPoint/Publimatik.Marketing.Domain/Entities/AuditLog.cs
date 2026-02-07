namespace Publimatik.Marketing.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? TargetEntityType { get; set; }
    public string? TargetEntityId { get; set; }
    public string? Details { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? EntityType { get; set; } // Ajout de la propri�t� EntityType
    public string? Changes { get; set; } // Ajout de la propri�t� Changes
    public DateTime? Timestamp { get; set; } // Ajout de la propri�t� Timestamp
    
    // Navigation properties
    public User User { get; set; } = null!;
    public string? EntityId { get; set; }
}