using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour la gestion des plans et fonctionnalités
/// </summary>
public interface IPlanManagementService
{
    // Gestion des plans
    Task<List<SubscriptionPlanDto>> GetAvailablePlansAsync();
    Task<SubscriptionPlanDetailsDto?> GetPlanDetailsAsync(Guid planId);
    Task<SubscriptionPlanDetailsDto?> GetPlanAsync(Guid planId);
    Task<SubscriptionPlanDetailsDto> CreateCustomPlanAsync(SubscriptionPlanDetailsDto planDetails);
    
    // Gestion des fonctionnalités
    Task<List<FeatureDto>> GetPlanFeaturesAsync(Guid planId);
    Task<bool> HasFeatureAsync(Guid userId, string featureName);
    Task<int?> GetFeatureLimitAsync(Guid userId, string featureName);
    Task<List<SubscriptionUsageDto>> GetFeatureUsageAsync(Guid userId);
    Task UpdateFeatureUsageAsync(Guid userId, string featureName, int increment = 1);
    Task<bool> CanUseFeatureAsync(Guid userId, string featureName);
    Task<Dictionary<string, int>> GetPlanLimitsAsync(Guid userId);
    
    // Comparaison et changements de plans
    Task<PlanComparisonDto> ComparePlansAsync(List<Guid> planIds);
    Task<List<string>> GetUserAvailableUpgradesAsync(Guid userId);
    Task<List<string>> GetUserAvailableDowngradesAsync(Guid userId);
    Task<decimal> CalculateProratedAmountAsync(Guid userId, Guid newPlanId, DateTime changeDate);
    Task<bool> ValidatePlanChangeAsync(Guid userId, Guid newPlanId);
}
