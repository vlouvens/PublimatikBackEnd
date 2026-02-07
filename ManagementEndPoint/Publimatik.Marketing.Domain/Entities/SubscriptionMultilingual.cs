using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les souscriptions utilisateurs multilingues
/// </summary>
public class SubscriptionMultilingual : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    public Guid PlanId { get; set; }
    
    [StringLength(50)]
    public string Status { get; set; } = "active"; // active, canceled, expired, trial
    
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? CanceledAt { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    
    [StringLength(50)]
    public string? PaymentMethod { get; set; }
    
    [StringLength(255)]
    public string? StripeCustomerId { get; set; }
    
    [StringLength(255)]
    public string? StripeSubscriptionId { get; set; }

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual SubscriptionPlan Plan { get; set; } = null!;
}

/// <summary>
/// Entité pour les fonctionnalités par plan multilingues
/// </summary>
public class PlanFeatureMultilingual : BaseEntity
{
    [Required]
    public Guid PlanId { get; set; }
    
    [Required, StringLength(100)]
    public string FeatureCode { get; set; } = string.Empty;
    
    public bool IsEnabled { get; set; } = true;
    public int Limit { get; set; } = -1; // -1 = illimité
    
    [StringLength(20)]
    public string LimitPeriod { get; set; } = "monthly"; // daily, weekly, monthly
    
    public string? Configuration { get; set; } // JSON

    // Navigation properties
    public virtual SubscriptionPlan Plan { get; set; } = null!;
    public virtual ICollection<PlanFeatureTranslation> Translations { get; set; } = new List<PlanFeatureTranslation>();
}

/// <summary>
/// Entité pour les traductions des fonctionnalités
/// </summary>
public class PlanFeatureTranslation : BaseEntity
{
    [Required]
    public Guid PlanFeatureId { get; set; }
    
    [Required, StringLength(10)]
    public string Locale { get; set; } = string.Empty;
    
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;
    
    public string? Description { get; set; }

    // Navigation properties
    public virtual PlanFeatureMultilingual PlanFeature { get; set; } = null!;
    public virtual SupportedLanguage Language { get; set; } = null!;
}

/// <summary>
/// Entité pour le suivi d'utilisation des fonctionnalités
/// </summary>
public class FeatureUsageMultilingual : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required, StringLength(100)]
    public string FeatureCode { get; set; } = string.Empty;
    
    public int UsageCount { get; set; } = 0;
    
    [StringLength(20)]
    public string Period { get; set; } = "monthly";
    
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DateTime LastUsed { get; set; } = DateTime.UtcNow;

    // Navigation property
    public virtual User User { get; set; } = null!;
}