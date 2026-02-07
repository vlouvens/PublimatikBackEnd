using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les codes promotionnels
/// </summary>
public class PromoCode : BaseEntity
{
    [Required]
    [StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    [Required]
    [StringLength(20)]
    public string DiscountType { get; set; } = string.Empty; // "percentage" ou "fixed"

    [Range(0, double.MaxValue)]
    public decimal DiscountValue { get; set; }

    [Required]
    [StringLength(3)]
    public string Currency { get; set; } = "USD";

    [Range(0, double.MaxValue)]
    public decimal? MinimumAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? MaximumDiscount { get; set; }

    public DateTime? ExpiresAt { get; set; }

    [Range(1, int.MaxValue)]
    public int? UsageLimit { get; set; }

    [Range(1, int.MaxValue)]
    public int MaxUsagePerUser { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    [Range(0, int.MaxValue)]
    public int UsageCount { get; set; } = 0;

    [StringLength(100)]
    public string? CreatedBy { get; set; }

    [StringLength(1000)]
    public string? TargetPlans { get; set; } // JSON string pour les plans applicables

    // Propriété calculée pour compatibilité avec les DTOs existants
    [NotMapped]
    public string Name => Description ?? Code;
}