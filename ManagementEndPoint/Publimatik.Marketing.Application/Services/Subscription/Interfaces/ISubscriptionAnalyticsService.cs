using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour les statistiques et rapports d'abonnement
/// </summary>
public interface ISubscriptionAnalyticsService
{
    // Statistiques générales
    Task<SubscriptionStatsDto> GetSubscriptionStatsAsync(DateTime? startDate = null, DateTime? endDate = null);
    
    // Analytics de revenus
    Task<List<RevenueAnalyticsDto>> GetRevenueAnalyticsAsync(DateTime startDate, DateTime endDate, string groupBy = "month");
    Task<Dictionary<string, decimal>> GetRecurringRevenueAsync();
    
    // Analytics des plans
    Task<List<PlanPopularityDto>> GetPlanPopularityAsync();
    
    // Analytics de churn
    Task<ChurnAnalysisDto> GetChurnAnalysisAsync(DateTime startDate, DateTime endDate);
    Task<double> CalculateChurnRateAsync(DateTime startDate, DateTime endDate);
    
    // Analytics comportementales
    Task<UserBehaviorAnalysisDto> GetUserBehaviorAnalysisAsync(Guid userId);
    
    // Prévisions
    Task<List<SubscriptionForecastDto>> GetSubscriptionForecastAsync(int monthsAhead = 6);
    
    // Calculs spécialisés
    Task<decimal> CalculateProrationAmountAsync(Guid userId, string newPlanId);
}
