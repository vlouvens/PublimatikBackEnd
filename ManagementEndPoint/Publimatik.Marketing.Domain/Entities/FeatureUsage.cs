using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour tracker l'utilisation des fonctionnalités par les utilisateurs
/// </summary>
public class FeatureUsage
{
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string FeatureCode { get; set; } = string.Empty;
    
    public int UsageCount { get; set; }
    
    public DateTime PeriodStart { get; set; }
    
    public DateTime PeriodEnd { get; set; }
    
    public LimitPeriod Period { get; set; } = LimitPeriod.Monthly;
    
    public DateTime LastUsed { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime UpdatedAt { get; set; }
    
    // Navigation properties
    public User User { get; set; } = null!;
    
    // Metadata additionnelle
    public string? Metadata { get; set; }
    
    public string? IpAddress { get; set; }
    
    public string? UserAgent { get; set; }
}