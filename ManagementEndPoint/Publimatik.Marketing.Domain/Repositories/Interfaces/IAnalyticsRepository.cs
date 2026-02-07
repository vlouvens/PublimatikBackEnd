using Publimatik.Marketing.Domain.Entities;
using System.Linq.Expressions;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour les données analytics avec sécurité et performance optimisées
/// </summary>
public interface IAnalyticsRepository : IGenericRepository<AnalyticsData>
{
    /// <summary>
    /// Enregistre des données analytics en lot pour de meillUSes performances
    /// </summary>
    Task<int> AddBatchAsync(IEnumerable<AnalyticsData> analyticsData);
    
    /// <summary>
    /// Récupère les données analytics par utilisatUS avec pagination
    /// </summary>
    Task<(IEnumerable<AnalyticsData> Data, int TotalCount)> GetByUserIdAsync(
        Guid userId, 
        int page = 1, 
        int pageSize = 50, 
        DateTime? startDate = null, 
        DateTime? endDate = null);
    
    /// <summary>
    /// Récupère les données analytics par type de métrique
    /// </summary>
    Task<IEnumerable<AnalyticsData>> GetByMetricTypeAsync(
        string metricType, 
        Guid? userId = null, 
        DateTime? startDate = null, 
        DateTime? endDate = null);
    
    /// <summary>
    /// Récupère les données analytics agrégées
    /// </summary>
    Task<Dictionary<string, double>> GetAggregatedDataAsync(
        string metricType,
        string aggregationType, // Sum, Count, Avg, Min, Max
        string timeGranularity, // Hour, Day, Week, Month
        DateTime startDate,
        DateTime endDate,
        Guid? userId = null);
    
    /// <summary>
    /// Récupère les métriques de performance par entité
    /// </summary>
    Task<Dictionary<string, object>> GetEntityMetricsAsync(
        string entityType, 
        Guid entityId, 
        DateTime? startDate = null, 
        DateTime? endDate = null);
    
    /// <summary>
    /// Récupère le top des entités par métrique
    /// </summary>
    Task<IEnumerable<(Guid EntityId, double Value)>> GetTopEntitiesByMetricAsync(
        string metricType, 
        string entityType, 
        int count = 10, 
        DateTime? startDate = null, 
        DateTime? endDate = null);
    
    /// <summary>
    /// Récupère les données de géolocalisation
    /// </summary>
    Task<Dictionary<string, int>> GetGeographicDataAsync(
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        string groupBy = "Country"); // Country or City
    
    /// <summary>
    /// Récupère les statistiques des sessions utilisatUS
    /// </summary>
    Task<Dictionary<string, object>> GetSessionStatisticsAsync(
        Guid? userId = null, 
        DateTime? startDate = null, 
        DateTime? endDate = null);
    
    /// <summary>
    /// Supprime les données analytics anciennes selon la politique de rétention
    /// </summary>
    Task<int> CleanupOldDataAsync(int retentionDays = 90);
    
    /// <summary>
    /// Génère des données agrégées pour les rapports
    /// </summary>
    Task<int> GenerateAggregationsAsync(
        DateTime startDate, 
        DateTime endDate, 
        string[] metricTypes, 
        string[] timeGranularities);
    
    /// <summary>
    /// Récupère les données agrégées existantes
    /// </summary>
    Task<IEnumerable<AnalyticsAggregation>> GetAggregationsAsync(
        string metricType,
        string timeGranularity,
        DateTime startDate,
        DateTime endDate);
    
    /// <summary>
    /// Récupère les configurations des métriques
    /// </summary>
    Task<IEnumerable<AnalyticsMetricConfig>> GetMetricConfigsAsync(bool activeOnly = true);
    
    /// <summary>
    /// Ajoute ou met à jour une configuration de métrique
    /// </summary>
    Task<AnalyticsMetricConfig> UpsertMetricConfigAsync(AnalyticsMetricConfig config);
    
    /// <summary>
    /// Récupère les tendances (évolution temporelle) d'une métrique
    /// </summary>
    Task<Dictionary<DateTime, double>> GetTrendsAsync(
        string metricType,
        string aggregationType,
        string timeGranularity,
        DateTime startDate,
        DateTime endDate,
        Guid? userId = null);
    
    /// <summary>
    /// Récupère les métriques en temps réel (dernières 24h)
    /// </summary>
    Task<Dictionary<string, object>> GetRealTimeMetricsAsync(Guid? userId = null);
}