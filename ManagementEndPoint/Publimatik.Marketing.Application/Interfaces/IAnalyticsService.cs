using Publimatik.Marketing.Application.DTOs.Analytics;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface du service Analytics - Statistiques et métriques avancées
/// </summary>
public interface IAnalyticsService
{
    /// <summary>
    /// Récupère le tableau de bord analytics complet
    /// </summary>
    Task<AnalyticsDashboardDto> GetDashboardAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Statistiques des publications par période
    /// </summary>
    Task<PostAnalyticsDto> GetPostStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string? platform = null);

    /// <summary>
    /// Analytics d'engagement par plateforme
    /// </summary>
    Task<EngagementAnalyticsDto> GetEngagementAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string? platform = null);

    /// <summary>
    /// Métriques de conversion et ROI
    /// </summary>
    Task<ConversionAnalyticsDto> GetConversionsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Analytics par période (heure, jour, semaine, mois)
    /// </summary>
    Task<TrendAnalyticsDto> GetTrendsAsync(Guid userId, string period = "day", DateTime? startDate = null, DateTime? endDate = null, string? metric = null);

    /// <summary>
    /// Analytics géographiques 
    /// </summary>
    Task<GeographicAnalyticsDto> GetGeographicStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Analytics par tranche horaire
    /// </summary>
    Task<TimeAnalyticsDto> GetTimeAnalysisAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Top contenu performant
    /// </summary>
    Task<TopContentDto> GetTopContentAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string metric = "engagement", int limit = 10);

    /// <summary>
    /// Comparaison de performance entre périodes
    /// </summary>
    Task<ComparisonAnalyticsDto> ComparePerformanceAsync(Guid userId, DateTime startDate1, DateTime endDate1, DateTime startDate2, DateTime endDate2);

    /// <summary>
    /// Export analytics en différents formats
    /// </summary>
    Task<ExportAnalyticsResultDto> ExportAnalyticsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string format = "csv", string[]? metrics = null);

    /// <summary>
    /// Analytics personnalisées par objectifs
    /// </summary>
    Task<GoalAnalyticsDto> GetGoalAnalyticsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Analytics temps réel
    /// </summary>
    Task<RealtimeAnalyticsDto> GetRealtimeAnalyticsAsync(Guid userId);
}
