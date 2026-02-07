using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Subscriptions;

/// <summary>
/// DTO pour les détails d'un plan d'abonnement
/// </summary>
public class SubscriptionPlanDetailsDto
{
    public string? StripeProductId { get; set; }
    public string? StripePriceId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Interval { get; set; } = "month";
    public int? TrialPeriodDays { get; set; }
    public bool IsActive { get; set; } = true;
    public List<FeatureDto> Features { get; set; } = new();
    public Dictionary<string, object> AdditionalData { get; set; } = new();
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int BillingCycle { get; set; }
    public int? TrialDays { get; set; }
    public DateTime CreatedAt { get; set; }
    public Dictionary<string, int> Limits { get; set; }
}

public class SubscriptionBillingDto
{
    public DateTime CurrentPeriodStart { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public decimal CurrentPeriodAmount { get; set; }
}

/// <summary>
/// DTO pour les détails d'abonnement Stripe
/// </summary>
public class StripeSubscriptionDetailsDto
{
    public required string StripeSubscriptionId { get; set; }
    public required string StripeCustomerId { get; set; }
    public required SubscriptionPlanDetailsDto Plan { get; set; }
    public required BillingDetailsDto Billing { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? TrialEnd { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    public DateTime CurrentPeriodStart { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public Guid Id { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// DTO pour les détails de facturation
/// </summary>
public class BillingDetailsDto
{
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Interval { get; set; } = "month";
    public DateTime NextBillingDate { get; set; }
    public PaymentMethodDto? PaymentMethod { get; set; }
}

/// <summary>
/// DTO pour les méthodes de paiement
/// </summary>
public class PaymentMethodDto
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Last4 { get; set; }
    public string? Brand { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public bool IsDefault { get; set; }
    public CardDetailsDto Card { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO pour les informations de trial
/// </summary>
public class TrialInfoDto
{
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DaysRemaining { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasConverted { get; set; }
    public DateTime? ConvertedAt { get; set; }
}

// Les DTOs TrialHistoryDto et TrialConversionResponse sont déjà définis dans SpecializedServiceDTOs.cs

/// <summary>
/// DTO pour les statistiques d'abonnement
/// </summary>
public class SubscriptionStatsDto
{
    public int ActiveSubscriptions { get; set; }
    public int CancelledSubscriptions { get; set; }
    public int PendingSubscriptions { get; set; }
    public int TrialSubscriptions { get; set; }
    public int NewSubscriptionsInPeriod { get; set; }
    public int CancellationsInPeriod { get; set; }
    public decimal MonthlyRecurringRevenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal AverageRevenuePerUser { get; set; }
    public double ChurnRate { get; set; }
    public double ConversionRate { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public int TotalSubscriptions { get; set; }
}

public class TrialDetailsDto
{
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DaysRemaining { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasConverted { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public int DurationDays { get; set; }
    public Guid Id { get; set; }
}

/// <summary>
/// DTO pour les plans d'abonnement
/// </summary>
public class SubscriptionPlanDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public int BillingCycle { get; set; } = 1;
    public int? TrialDays { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; }
    public int SortOrder { get; set; }
    public List<FeatureDto> Features { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? BillingInterval { get; set; }
    public Dictionary<string, int>? Limits { get; set; }
    public bool IsPopular { get; set; }
    public string? StripePriceId { get; set; }
    public string PlanName { get; internal set; }
    public Guid PlanCode { get; internal set; }
}

/// <summary>
/// DTO pour l'utilisation d'abonnement
/// </summary>
public class SubscriptionUsageDto
{
    public required Guid UserId { get; set; }
    public Guid SubscriptionId { get; set; }
    public string PlanCode { get; set; } = string.Empty;
    public int PostsUsed { get; set; }
    public int PostsLimit { get; set; }
    public int AccountsUsed { get; set; }
    public int AccountsLimit { get; set; }
    public DateTime BillingPeriodStart { get; set; }
    public DateTime BillingPeriodEnd { get; set; }
    public DateTime LastResetDate { get; set; }
    public Dictionary<string, int> FeatureUsage { get; set; } = new();
    // Ajout des propriétés manquantes pour compatibilité
    public string FeatureName { get; set; } = string.Empty;
    public int CurrentUsage { get; set; }
    public int Limit { get; set; }
    public double UsagePercentage { get; set; }
}

/// <summary>
/// DTO pour les détails de code promo
/// </summary>
public class PromoCodeDetailsDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = string.Empty;
    public decimal DiscountValue { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal? MinimumAmount { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int? UsageLimit { get; set; }
    public int? MaxUsagePerUser { get; set; }
    public int UsageCount { get; set; }
    public List<string>? ApplicablePlans { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
}

/// <summary>
/// DTO pour les demandes de notification
/// </summary>
public class NotificationRequest
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    public string Type { get; set; } = string.Empty;
    
    [Required]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    public string Message { get; set; } = string.Empty;
    
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public Dictionary<string, object>? Data { get; set; }
    
    public bool SendEmail { get; set; } = false;
    public bool SendPush { get; set; } = true;
    
    public DateTime? ScheduledFor { get; set; }
}

/// <summary>
/// DTO pour l'analyse du churn mensuel
/// </summary>
public class MonthlyChurnDto
{
    public DateTime Month { get; set; }
    public double ChurnRate { get; set; }
    public int Cancellations { get; set; }
    public int ActiveSubscriptions { get; set; }
    public Dictionary<string, double> ChurnByPlan { get; set; } = new();
}

/// <summary>
/// DTO pour l'historique des trials d'utilisateur
/// </summary>
public class UserTrialHistoryDto
{
    public Guid TrialId { get; set; }
    public Guid PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool Converted { get; set; }
    public DateTime? ConvertedAt { get; set; }
}

/// <summary>
/// DTO pour l'historique d'abonnement
/// </summary>
public class SubscriptionHistoryDto
{
    public Guid SubscriptionId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal MonthlyAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Action { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Reason { get; set; }
    public DateTime Timestamp { get; set; }
    public decimal? AmountChanged { get; internal set; }
    public string? ChangedBy { get; internal set; }
    public string Plan { get; internal set; }
    public decimal? Amount { get; internal set; }
}

/// <summary>
/// DTO détail carte
/// </summary>
public class CardDetailsDto
{
    public Guid CardId { get; set; }
    public string? CardName { get; set; }
    public string? CardType { get; set; }
    public string? CardDescription { get; set; }
    public string? CardTypeDescription { get; set; }
    public string Last4 { get; internal set; } = string.Empty;
    public string Brand { get; internal set; } = string.Empty;
    public int ExpMonth { get; internal set; }
    public int ExpYear { get; internal set; }
    public string Country { get; internal set; } = string.Empty;
}

/// <summary>
/// SubscriptionBillingDto