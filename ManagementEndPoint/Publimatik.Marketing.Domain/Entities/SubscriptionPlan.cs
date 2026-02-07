using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    // Code unique business utilisé dans la configuration
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Price { get; set; }

    [StringLength(10)]
    public string Currency { get; set; } = "USD";

    // Conserver l'ancien champ billing_cycle mais offrir un alias string BillingInterval attendu
    public int BillingCycle { get; set; } = 1; // 1 = monthly, 12 = yearly

    [NotMapped]
    public string BillingInterval
    {
        get => BillingCycle == 12 ? "yearly" : "monthly";
        set => BillingCycle = value == "yearly" ? 12 : 1;
    }

    public int? MaxUsers { get; set; }

    public int? MaxProjects { get; set; }

    public long? StorageLimit { get; set; }
    public int? TrialDays { get; set; }
    public bool IsPopular { get; set; }
    public string? StripePriceId { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDefault { get; set; } = false;

    public int SortOrder { get; set; } = 0;

    // Navigation properties
    public virtual ICollection<SubscriptionPlanTranslation> Translations { get; set; } = new List<SubscriptionPlanTranslation>();
    public virtual ICollection<SubscriptionMultilingual> Subscriptions { get; set; } = new List<SubscriptionMultilingual>();
    public virtual ICollection<PlanFeature> PlanFeatures { get; set; } = new List<PlanFeature>();
    //public virtual ICollection<Trial> Trials { get; set; } = new List<Trial>();
    public string? StripeProductId { get; set; }
}
