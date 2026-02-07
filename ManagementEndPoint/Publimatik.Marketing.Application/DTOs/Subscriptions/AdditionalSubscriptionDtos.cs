using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Subscriptions;

/// <summary>
/// DTO pour les demandes de création d'abonnement
/// </summary>
public class CreateSubscriptionRequest
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    public string PlanId { get; set; } = string.Empty;
    
    public string? Plan { get; set; }
    public string? PaymentMethodId { get; set; }
    public string? PromoCode { get; set; }
    public bool StartTrial { get; set; } = false;
    public int? TrialDays { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
    public decimal? Amount { get; internal set; }
    public string Currency { get; internal set; } = "USD";
    public string StripeSubscriptionId { get; internal set; } = string.Empty;
}

/// <summary>
/// DTO pour les réponses de statut d'abonnement
/// </summary>
public class SubscriptionStatusResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? NextBillingDate { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// DTO pour les réponses d'opérations d'abonnement
/// </summary>
public class SubscriptionOperationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? SubscriptionId { get; set; }
    public List<string> Errors { get; set; } = new();
    
    public SubscriptionOperationResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors ?? new List<string>();
    }
}

/// <summary>
/// DTO pour les demandes d'annulation d'abonnement
/// </summary>
public class CancelSubscriptionDto
{
    public string? Reason { get; set; }
    public bool ImmediateCancellation { get; set; } = false;
    public bool ImmediateCancel => ImmediateCancellation;
    public DateTime? CancellationDate { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

/// <summary>
/// DTO pour les demandes de changement de plan
/// </summary>
public class ChangePlanDto
{
    [Required]
    public Guid NewPlanId { get; set; }
    public string? NewPlan { get; set; }    
    public bool ImmediateUpgrade { get; set; } = true;
    public string? PromoCode { get; set; }
    public string? Reason { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

/// <summary>
/// DTO pour les demandes de changement de fréquence de facturation
/// </summary>
public class ChangeBillingFrequencyDto
{
    [Required]
    public string NewFrequency { get; set; } = string.Empty; // "monthly", "yearly"
    
    public string? NewBillingInterval { get; set; }
    public bool ApplyImmediately { get; set; } = true;
    public string? PromoCode { get; set; }
    public string? Reason { get; set; }
}

/// <summary>
/// DTO pour les créations d'abonnement Stripe
/// </summary>
public class CreateStripeSubscriptionDto
{
    [Required]
    public string CustomerId { get; set; } = string.Empty;
    
    [Required]
    public string PriceId { get; set; } = string.Empty;
    
    public Guid PlanId { get; set; }
    public string? PaymentMethodId { get; set; }
    public bool StartTrial { get; set; } = false;
    public int? TrialDays { get; set; }
    public int? TrialPeriodDays { get; set; }
    public string? PromoCode { get; set; }
    public string? PromoCodeId { get; set; }
    public decimal? CustomAmount { get; set; }
    public string? BillingInterval { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
    public bool AutoRenew { get; set; } = true;
}

/// <summary>
/// DTO pour les factures
/// </summary>
public class InvoiceDto
{
    public string Id { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string? SubscriptionId { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime CreatedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public List<InvoiceLineDto> LineItems { get; set; } = new();
    public string? PaymentMethodId { get; set; }
    public string? DownloadUrl { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
   // public string InvoiceUrl => DownloadUrl ?? string.Empty;
    public string? InvoicePdf { get; set; }
    public string? InvoiceUrl { get; set; }
}

/// <summary>
/// DTO principal pour les abonnements
/// </summary>
public class SubscriptionDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public string? Plan { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? TrialEndDate { get; set; }
    public decimal? Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string BillingFrequency { get; set; } = "monthly";
    public DateTime? NextBillingDate { get; set; }
    public bool AutoRenew { get; set; } = true;
    public string? PaymentMethodId { get; set; }
    public string? StripeSubscriptionId { get; set; }
    public string? StripeCustomerId { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }   
  
}

/// <summary>
/// DTO pour les notifications d'abonnement
/// </summary>
public class SubscriptionNotificationDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string Priority { get; set; } = "normal";
    public Dictionary<string, object>? Data { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}

/// <summary>
/// DTO pour les status avec détails
/// </summary>
public class SubscriptionStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string Plan { get; set; } = string.Empty;
    public DateTime? NextBillingDate { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public bool IsActive { get; set; }
    public bool IsTrial { get; set; }
    public DateTime? TrialEndDate { get; set; }
    public int DaysRemaining { get; set; }
    
    public SubscriptionStatusDto(string status, string plan, DateTime? nextBillingDate,
                               decimal amount, string currency, bool isActive = true)
    {
        Status = status;
        Plan = plan;
        NextBillingDate = nextBillingDate;
        Amount = amount;
        Currency = currency;
        IsActive = isActive;
    }

    
   
}

public class PromotionDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal DiscountPercentage { get; set; }
    public bool IsActive { get; set; }
    //=> DateTime.UtcNow >= StartDate && DateTime.UtcNow <= EndDate;
    public Guid Id { get; internal set; }
    public string Code { get; internal set; }
    public string Name { get; internal set; }
    public string DiscountType { get; internal set; }
    public decimal DiscountValue { get; internal set; }
    public string Currency { get; internal set; }
    public decimal? MinimumAmount { get; internal set; }
    public DateTime? ExpiresAt { get; internal set; }
    public decimal? MaximumDiscount { get; internal set; }
    public string? CreatedBy { get; internal set; }
    public int MaxUsagePerUser { get; internal set; }
    public int? UsageLimit { get; internal set; }
    public DateTime? UpdatedAt { get; internal set; }
    public DateTime CreatedAt { get; internal set; }
}
