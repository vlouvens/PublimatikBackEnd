using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour l'historique des modifications d'abonnements
/// </summary>
public class SubscriptionHistory
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid SubscriptionId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty; // created, updated, plan_changed, canceled, etc.
    
    [MaxLength(500)]
    public string? OldValue { get; set; }
    
    [MaxLength(500)]
    public string? NewValue { get; set; }
    
    [Required]
    [MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
    
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    public decimal? AmountChanged { get; set; }
    
    [MaxLength(50)]
    public string? ChangedBy { get; set; } // User ID ou système
    
    // Propriétés additionnelles pour traçabilité
    [MaxLength(500)]
    public string? Details { get; set; }
    
    [MaxLength(45)]
    public string? IpAddress { get; set; }
    
    [MaxLength(500)]
    public string? UserAgent { get; set; }
    
    // Navigation properties
    public Subscription Subscription { get; set; } = null!;
}