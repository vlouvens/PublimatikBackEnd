using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.DTOs.Features;

/// <summary>
/// DTO pour afficher les fonctionnalités d'un plan
/// </summary>
public record PlanFeatureDto(
    Guid Id,
    PlanType PlanType,
    string FeatureCode,
    string FeatureName, 
    string Description,
    FeatureCategory Category,
    bool IsEnabled,
    int Limit,
    LimitPeriod LimitPeriod,
    string? Configuration,
    int DisplayOrder,
    string? Icon,
    bool IsHighlight,
    int? CurrentUsage = null,
    bool? HasAccess = null
);

/// <summary>
/// DTO pour créer/modifier une fonctionnalité
/// </summary>
public record CreatePlanFeatureRequest(
    PlanType PlanType,
    string FeatureCode,
    string FeatureName,
    string Description,
    FeatureCategory Category,
    bool IsEnabled,
    int Limit,
    LimitPeriod LimitPeriod,
    string? Configuration = null,
    int DisplayOrder = 0,
    string? Icon = null,
    bool IsHighlight = false
);

/// <summary>
/// DTO pour mettre à jour une fonctionnalité
/// </summary>
public record UpdatePlanFeatureRequest(
    string? FeatureName = null,
    string? Description = null,
    FeatureCategory? Category = null,
    bool? IsEnabled = null,
    int? Limit = null,
    LimitPeriod? LimitPeriod = null,
    string? Configuration = null,
    int? DisplayOrder = null,
    string? Icon = null,
    bool? IsHighlight = null
);

/// <summary>
/// DTO pour les comparaisons de plans
/// </summary>
public record PlanComparisonDto(
    PlanType PlanType,
    string PlanName,
    decimal? Price,
    string Currency,
    List<PlanFeatureDto> Features,
    bool IsPopular = false,
    bool IsCurrentPlan = false,
    Dictionary<string, object>? Metadata = null
);

/// <summary>
/// DTO pour l'utilisation des fonctionnalités
/// </summary>
public record FeatureUsageDto(
    Guid UserId,
    string FeatureCode,
    string FeatureName,
    int UsageCount,
    int? Limit,
    LimitPeriod Period,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    double UsagePercentage,
    bool IsLimitReached,
    DateTime LastUsed
);

/// <summary>
/// DTO pour créer/incrémenter l'utilisation
/// </summary>
public record CreateFeatureUsageRequest(
    string FeatureCode,
    int IncrementBy = 1,
    Dictionary<string, object>? Metadata = null
);

/// <summary>
/// DTO pour le tableau de bord des fonctionnalités
/// </summary>
public record FeatureDashboardDto(
    PlanType CurrentPlan,
    string PlanName,
    List<FeatureUsageDto> FeatureUsages,
    List<PlanFeatureDto> AvailableFeatures,
    Dictionary<FeatureCategory, int> UsageByCategory,
    List<string> LimitWarnings,
    DateTime LastUpdated
);

/// <summary>
/// DTO pour vérifier l'accès à une fonctionnalité
/// </summary>
public class FeatureAccessDto
{
    public string FeatureCode { get; set; } = string.Empty;
    public bool HasAccess { get; set; }
    public string? Reason { get; set; }
    public int? RemainingQuota { get; set; }
    public int? RemainingUsage { get; set; }
    public bool IsUnlimited { get; set; }
    public DateTime? ResetDate { get; set; }
    public PlanType? RequiredPlan { get; set; }
    public bool? CanUpgrade { get; set; }
}

/// <summary>
/// DTO pour les statistiques d'utilisation globales (SuperAdmin)
/// </summary>
public record GlobalFeatureStatsDto(
    string FeatureCode,
    string FeatureName,
    Dictionary<PlanType, int> UsageByPlan,
    int TotalUsage,
    double AverageUsagePerUser,
    List<TopUserDto> TopUsers,
    DateTime PeriodStart,
    DateTime PeriodEnd
);

public record TopUserDto(
    Guid UserId,
    string UserEmail,
    PlanType PlanType,
    int UsageCount
);

/// <summary>
/// DTO pour la configuration en masse des fonctionnalités
/// </summary>
public record BulkFeatureConfigRequest(
    PlanType PlanType,
    Dictionary<string, FeatureConfigDto> Features
);

public record FeatureConfigDto(
    bool IsEnabled,
    int Limit,
    LimitPeriod LimitPeriod,
    string? Configuration = null
);

/// <summary>
/// DTO pour dupliquer un plan avec modifications
/// </summary>
public record DuplicatePlanRequest(
    PlanType SourcePlan,
    PlanType TargetPlan,
    Dictionary<string, FeatureConfigDto>? Overrides = null
);

/// <summary>
/// DTO pour les alertes de limite - Utilise l'enum du Domain
/// </summary>
public record FeatureLimitAlertDto(
    Guid UserId,
    string UserEmail,
    PlanType PlanType,
    string FeatureCode,
    string FeatureName,
    int CurrentUsage,
    int Limit,
    double UsagePercentage,
    DateTime AlertTime,
    Publimatik.Marketing.Domain.Entities.AlertSeverity Severity
);