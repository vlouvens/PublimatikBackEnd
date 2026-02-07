using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Publimatik.Marketing.Domain.Entities;

public class SubscriptionPlanTranslation : BaseEntity
{
    [Required]
    public Guid SubscriptionPlanId { get; set; }

    [Required]
    [StringLength(10)]
    public string LanguageCode { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public string? FeaturesDescription { get; set; }

    // Navigation properties
    [ForeignKey(nameof(SubscriptionPlanId))]
    public virtual SubscriptionPlan SubscriptionPlan { get; set; } = null!;

    [ForeignKey(nameof(LanguageCode))]
    public virtual SupportedLanguage SupportedLanguage { get; set; } = null!;

    // Compatibilité avec le DbContext
    [NotMapped]
    public Guid PlanId { get => SubscriptionPlanId; set => SubscriptionPlanId = value; }
    [NotMapped]
    public string Locale { get => LanguageCode; set => LanguageCode = value; }
}
