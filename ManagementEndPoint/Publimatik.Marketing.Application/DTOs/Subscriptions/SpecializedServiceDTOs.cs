namespace Publimatik.Marketing.Application.DTOs.Subscriptions;

// DTOs pour Stripe Integration Service
public class StripeSubscriptionDto
{
    public string Id { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CurrentPeriodStart { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public List<StripeSubscriptionItemDto> Items { get; set; } = new();
}

public class StripeSubscriptionItemDto
{
    public string Id { get; set; } = string.Empty;
    public string PriceId { get; set; } = string.Empty;
    public long Quantity { get; set; }
}

public class StripeCustomerDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
    public DateTime Created { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new();
}

public class UpdateStripeSubscriptionDto
{
    public string? NewPriceId { get; set; }
    public DateTime? TrialEnd { get; set; }
    public ProrationBehavior? ProrationBehavior { get; set; }
}

public enum ProrationBehavior
{
    None,
    CreateProrations,
    AlwaysInvoice
}

// DTOs pour Payment Method Service
public class AddPaymentMethodRequest
{
    public string PaymentMethodId { get; set; } = string.Empty;
    public bool SetAsDefault { get; set; }
}

public class PaymentMethodOperationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string>? Errors { get; set; }

    public PaymentMethodOperationResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }
}

public class SetupIntentResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? SetupIntentId { get; set; }
    public string? ClientSecret { get; set; }
    public List<string>? Errors { get; set; }

    public SetupIntentResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }
}

public class PaymentMethodValidationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public PaymentMethodValidationDto? ValidationDetails { get; set; }
    public List<string>? Errors { get; set; }

    public PaymentMethodValidationResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }
}

public class PaymentMethodValidationDto
{
    public bool IsValid { get; set; }
    public string PaymentMethodId { get; set; } = string.Empty;
    public string? Type { get; set; }
    public string? Last4 { get; set; }
    public DateTime? ExpirationDate { get; set; }
}

// DTOs pour Invoice Management Service
public class InvoiceOperationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? InvoiceId { get; set; }
    public List<string>? Errors { get; set; }

    public InvoiceOperationResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }
}

public class InvoiceLineDto
{
    public string Id { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public int Quantity { get; set; } = 1;
    public string? PriceId { get; set; }
}

public class InvoiceStatsDto
{
    public decimal TotalPaid { get; set; }
    public decimal TotalPending { get; set; }
    public decimal TotalOverdue { get; set; }
    public int InvoiceCount { get; set; }
    public int PaidCount { get; set; }
    public int PendingCount { get; set; }
    public int OverdueCount { get; set; }
    public DateTime LastInvoiceDate { get; set; }
    public decimal AverageAmount { get; set; }
    
    // Propriétés supplémentaires pour compatibilité
    public int TotalInvoices { get; set; }
    public int PaidInvoices { get; set; }
    public int UnpaidInvoices { get; set; }
    public int VoidInvoices { get; set; }
    public decimal TotalAmountPaid { get; set; }
    public decimal TotalAmountDue { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime? NextDueDate { get; set; }
}

// DTOs pour Promotion Management Service
public class PromoCodeDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = "percentage"; // "percentage" ou "fixed"
    public decimal DiscountValue { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime? ExpiresAt { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public decimal? MinimumAmount { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public int? MaxUses { get; set; }
    public int? UsageLimit { get; set; }
    public int UsageCount { get; set; }
    public int UsedCount { get; set; }
    public bool IsActive { get; set; }
    public List<string>? ApplicablePlans { get; set; }
}

public class PromoCodeValidationResponse
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
    public PromoCodeDto? PromoCode { get; set; }
    public decimal? DiscountAmount { get; set; }
    public List<string>? ValidationErrors { get; set; }
    public PromoCodeDetailsDto? PromoDetails { get; set; }

    public PromoCodeValidationResponse(bool isValid, string message)
    {
        IsValid = isValid;
        Message = message;
    }
}

public class PromoCodeOperationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public PromoCodeDto? PromoCode { get; set; }
    public List<string>? Errors { get; set; }

    public PromoCodeOperationResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }
}

public class CreatePromoCodeRequest
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DiscountType { get; set; } = "percentage"; // "percentage" ou "fixed"
    public decimal DiscountValue { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal? MinimumAmount { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public int? UsageLimit { get; set; }
    public int MaxUsagePerUser { get; set; }
    public int? MaxUses { get; set; }
    public List<string>? ApplicablePlans { get; set; }
    public string? CreatedBy { get; set; }
    public bool IsActive { get; set; } = true;
}

public class PromoCodeStatsDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int TotalUsages { get; set; }
    public int TotalUses { get; set; }
    public int? UsageLimit { get; set; }
    public int UniqueUsers { get; set; }
    public decimal TotalDiscountApplied { get; set; }
    public decimal TotalDiscount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; }
    public DateTime? FirstUsedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime? LastUsed { get; set; }
    public List<PromoCodeUsageDto> RecentUsages { get; set; } = new();
}

public class PromoCodeUsageDto
{
    public Guid UserId { get; set; }
    public DateTime UsedAt { get; set; }
    public decimal DiscountApplied { get; set; }
    public string PlanUsedOn { get; set; } = string.Empty;
}

// DTOs pour Trial Management Service
public class TrialOperationResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public TrialStatusDto? TrialStatus { get; set; }
    public List<string>? Errors { get; set; }
    public DateTime TrialDetails { get; set; }

    public TrialOperationResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }
}

public class TrialStatusDto
{
    public bool IsInTrial { get; set; }
    public DateTime? TrialStartDate { get; set; }
    public DateTime? TrialEndDate { get; set; }
    public int DaysRemaining { get; set; }
    public bool IsExpired { get; set; }
    public bool WillExpireSoon { get; set; }
    public Guid PlanId { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid UserId { get; internal set; }
    public DateTime StartDate { get; internal set; }
    public DateTime EndDate { get; internal set; }
    public int DurationDays { get; internal set; }
    public int HoursRemaining { get; internal set; }
    public Guid Id { get; internal set; }
}

public class TrialConversionResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? SubscriptionId { get; set; }
    public List<string>? Errors { get; set; }
    public string NewSubscriptionStatus { get; internal set; }

    public TrialConversionResponse(bool success, string message, List<string>? errors = null)
    {
        Success = success;
        Message = message;
        Errors = errors;
    }
}

public class TrialHistoryDto
{
    public Guid Id { get; set; }
    public Guid PlanId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DurationDays { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ConversionResult { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public Guid UserId { get; set; }
    public string? CancellationReason { get; set; }
}

// DTOs pour Plan Management Service
public class FeatureDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int? Limit { get; set; }
    public bool IsUnlimited { get; set; }
    public string Category { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public int DisplayOrder { get; set; }
    public Guid Id { get; set; }
    public string FeatureType { get; set; } = string.Empty;
    public int? LimitValue { get; set; }
}

public class PlanComparisonDto
{
    public List<SubscriptionPlanDetailsDto> Plans { get; set; } = new();
    public List<FeatureComparisonDto> FeatureComparisons { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public List<string> AllFeatures { get; set; } = new();
    public Dictionary<string, Dictionary<string, FeatureAvailabilityDto>> FeatureMatrix { get; set; } = new();
}

public class FeatureComparisonDto
{
    public string FeatureName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public Dictionary<string, FeatureAvailabilityDto> PlanAvailability { get; set; } = new();
}

public class FeatureAvailabilityDto
{
    public bool IsAvailable { get; set; }
    public int? Limit { get; set; }
    public bool IsUnlimited { get; set; }
    public string Description { get; set; } = string.Empty;
}

// DTOs pour Notification Service
public class NotificationDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
    public object? Category { get; internal set; }
    public object? Priority { get; internal set; }
    public object? Data { get; internal set; }
}

// DTOs pour Analytics Service
public class RevenueAnalyticsDto
{
    public DateTime Period { get; set; }
    public decimal Revenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal RecurringRevenue { get; set; }
    public decimal OneTimeRevenue { get; set; }
    public int NewSubscriptions { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int CancelledSubscriptions { get; set; }
    public decimal AverageRevenuePerUser { get; set; }
    public string PeriodType { get; set; } = string.Empty;
}

public class PlanPopularityDto
{
    public Guid PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public int TotalSubscriptions { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int TrialSubscriptions { get; set; }
    public int CancelledSubscriptions { get; set; }
    public int SubscriberCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal AverageRevenue { get; set; }
    public decimal Revenue { get; set; }
    public decimal Percentage { get; set; }
    public double ConversionRate { get; set; }
    public int NewSubscriptionsThisMonth { get; set; }
    public int CancellationsThisMonth { get; set; }
}

public class ChurnAnalysisDto
{
    public double ChurnRate { get; set; }
    public int TotalCancellations { get; set; }
    public int TotalActiveSubscriptions { get; set; }
    public double AverageLifetime { get; set; }
    public Dictionary<string, double> ChurnByPlan { get; set; } = new();
    public Dictionary<string, int> ChurnReasons { get; set; } = new();
    public Dictionary<string, int> CancellationsByReason { get; set; } = new();
    public Dictionary<string, double> ChurnRateByPlan { get; set; } = new();
    public List<MonthlyChurnDto> MonthlyChurnRates { get; set; } = new();
    public List<ChurnTrendDto> MonthlyTrends { get; set; } = new();
}

public class ChurnTrendDto
{
    public DateTime Month { get; set; }
    public double ChurnRate { get; set; }
    public int Cancellations { get; set; }
    public int ActiveSubscriptions { get; set; }
}
public class UserSubscriptionHistoryDto
{
    public Guid SubscriptionId { get; internal set; }
    public string Plan { get; internal set; }
    public string Status { get; internal set; }
    public DateTime StartDate { get; internal set; }
    public DateTime? EndDate { get; internal set; }
    public decimal? Amount { get; internal set; }
}

public class UserBehaviorAnalysisDto
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public int TotalSubscriptions { get; set; }
    public int SubscriptionCount { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
    public decimal AverageMonthlySpent { get; set; }
    public decimal TotalSpent { get; set; }
    public string CurrentPlan { get; set; } = string.Empty;
    public List<SubscriptionHistoryDto> SubscriptionHistory { get; set; } = new();
    public List<UserTrialHistoryDto> TrialHistory { get; set; } = new();
    public DateTime FirstSubscriptionDate { get; set; }
    public int DaysAsCustomer { get; set; }
    public string ChurnRisk { get; set; } = string.Empty;
    public List<string> RecommendedActions { get; set; } = new();
    public List<string> PlanHistory { get; set; } = new();
    public Dictionary<string, object> UsageMetrics { get; set; } = new();
    public string CustomerSegment { get; set; } = string.Empty;
}

public class SubscriptionForecastDto
{
    public DateTime Month { get; set; }
    public DateTime Period { get; set; }
    public decimal ProjectedRevenue { get; set; }
    public decimal PredictedRevenue { get; set; }
    public int ProjectedSubscriptions { get; set; }
    public int PredictedNewSubscriptions { get; set; }
    public int PredictedCancellations { get; set; }
    public int PredictedActiveSubscriptions { get; set; }
    public double GrowthRate { get; set; }
    public double ConfidenceLevel { get; set; }
    public string Methodology { get; set; } = string.Empty;
    public string ForecastModel { get; set; } = string.Empty;
    public Dictionary<string, object> Parameters { get; set; } = new();
    public string? Status { get; set; }
    public List<string> Errors { get; set; } = new();
}
