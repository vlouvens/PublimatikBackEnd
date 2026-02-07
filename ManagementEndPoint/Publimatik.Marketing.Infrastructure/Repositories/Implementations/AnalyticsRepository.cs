using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;
using System.Globalization;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation du repository Analytics avec optimisations de performance et sécurité
/// </summary>
public class AnalyticsRepository : GenericRepository<AnalyticsData>,   IAnalyticsRepository
{
    public AnalyticsRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<int> AddBatchAsync(IEnumerable<AnalyticsData> analyticsData)
    {
        var dataList = analyticsData.ToList();
        if (!dataList.Any())
            return 0;

        // Validation de sécurité - limite la taille des batches
        if (dataList.Count > 1000)
        {
            throw new ArgumentException("Batch size cannot exceed 1000 records for security reasons");
        }

        await _context.AnalyticsData.AddRangeAsync(dataList);
        return await _context.SaveChangesAsync();
    }

    public async Task<(IEnumerable<AnalyticsData> Data, int TotalCount)> GetByUserIdAsync(
        Guid userId, 
        int page = 1, 
        int pageSize = 50, 
        DateTime? startDate = null, 
        DateTime? endDate = null)
    {
        // Validation de sécurité pour éviter les requêtes trop larges
        pageSize = Math.Min(pageSize, 200);
        
        var query = _context.AnalyticsData.Where(ad => ad.UserId == userId);
        
        if (startDate.HasValue)
            query = query.Where(ad => ad.Timestamp >= startDate.Value);
            
        if (endDate.HasValue)
            query = query.Where(ad => ad.Timestamp <= endDate.Value);

        var totalCount = await query.CountAsync();
        
        var data = await query
            .OrderByDescending(ad => ad.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (data, totalCount);
    }

    public async Task<IEnumerable<AnalyticsData>> GetByMetricTypeAsync(
        string metricType, 
        Guid? userId = null, 
        DateTime? startDate = null, 
        DateTime? endDate = null)
    {
        var query = _context.AnalyticsData.Where(ad => ad.MetricType == metricType);
        
        if (userId.HasValue)
            query = query.Where(ad => ad.UserId == userId.Value);
            
        if (startDate.HasValue)
            query = query.Where(ad => ad.Timestamp >= startDate.Value);
            
        if (endDate.HasValue)
            query = query.Where(ad => ad.Timestamp <= endDate.Value);

        return await query
            .OrderByDescending(ad => ad.Timestamp)
            .Take(1000) // Limite de sécurité
            .ToListAsync();
    }

    public async Task<Dictionary<string, double>> GetAggregatedDataAsync(
        string metricType,
        string aggregationType,
        string timeGranularity,
        DateTime startDate,
        DateTime endDate,
        Guid? userId = null)
    {
        var query = _context.AnalyticsData
            .Where(ad => ad.MetricType == metricType && 
                        ad.Timestamp >= startDate && 
                        ad.Timestamp <= endDate);
        
        if (userId.HasValue)
            query = query.Where(ad => ad.UserId == userId.Value);

        // Groupement par période selon la granularité
        var groupedData = aggregationType.ToLower() switch
        {
            "sum" => await GroupAndSumAsync(query, timeGranularity),
            "count" => await GroupAndCountAsync(query, timeGranularity),
            "avg" => await GroupAndAverageAsync(query, timeGranularity),
            "min" => await GroupAndMinAsync(query, timeGranularity),
            "max" => await GroupAndMaxAsync(query, timeGranularity),
            _ => new Dictionary<string, double>()
        };

        return groupedData;
    }

    public async Task<Dictionary<string, object>> GetEntityMetricsAsync(
        string entityType, 
        Guid entityId, 
        DateTime? startDate = null, 
        DateTime? endDate = null)
    {
        var query = _context.AnalyticsData
            .Where(ad => ad.EntityType == entityType && ad.EntityId == entityId);
        
        if (startDate.HasValue)
            query = query.Where(ad => ad.Timestamp >= startDate.Value);
            
        if (endDate.HasValue)
            query = query.Where(ad => ad.Timestamp <= endDate.Value);

        var metrics = new Dictionary<string, object>();
        
        // Métriques de base
        metrics["TotalEvents"] = await query.CountAsync();
        metrics["TotalValue"] = await query.SumAsync(ad => ad.Value);
        metrics["AverageValue"] = await query.AverageAsync(ad => ad.Value);
        metrics["MaxValue"] = await query.MaxAsync(ad => ad.Value);
        metrics["MinValue"] = await query.MinAsync(ad => ad.Value);
        
        // Métriques par type
        var metricsByType = await query
            .GroupBy(ad => ad.MetricType)
            .Select(g => new { MetricType = g.Key, Count = g.Count(), Sum = g.Sum(x => x.Value) })
            .ToListAsync();
            
        metrics["MetricsByType"] = metricsByType.ToDictionary(m => m.MetricType, m => new { m.Count, m.Sum });

        return metrics;
    }

    public async Task<IEnumerable<(Guid EntityId, double Value)>> GetTopEntitiesByMetricAsync(
        string metricType, 
        string entityType, 
        int count = 10, 
        DateTime? startDate = null, 
        DateTime? endDate = null)
    {
        var query = _context.AnalyticsData
            .Where(ad => ad.MetricType == metricType && 
                        ad.EntityType == entityType && 
                        ad.EntityId.HasValue);
        
        if (startDate.HasValue)
            query = query.Where(ad => ad.Timestamp >= startDate.Value);
            
        if (endDate.HasValue)
            query = query.Where(ad => ad.Timestamp <= endDate.Value);

        return await query
            .GroupBy(ad => ad.EntityId!.Value)
            .Select(g => new { EntityId = g.Key, Value = g.Sum(x => x.Value) })
            .OrderByDescending(x => x.Value)
            .Take(Math.Min(count, 50)) // Limite de sécurité
            .Select(x => ValueTuple.Create(x.EntityId, x.Value))
            .ToListAsync();
    }

    public async Task<Dictionary<string, int>> GetGeographicDataAsync(
        DateTime? startDate = null, 
        DateTime? endDate = null, 
        string groupBy = "Country")
    {
        var query = _context.AnalyticsData.AsQueryable();
        
        if (startDate.HasValue)
            query = query.Where(ad => ad.Timestamp >= startDate.Value);
            
        if (endDate.HasValue)
            query = query.Where(ad => ad.Timestamp <= endDate.Value);

        return groupBy.ToLower() switch
        {
            "country" => await query
                .Where(ad => !string.IsNullOrEmpty(ad.Country))
                .GroupBy(ad => ad.Country!)
                .Select(g => new { Location = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(50)
                .ToDictionaryAsync(x => x.Location, x => x.Count),
                
            "city" => await query
                .Where(ad => !string.IsNullOrEmpty(ad.City))
                .GroupBy(ad => ad.City!)
                .Select(g => new { Location = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(50)
                .ToDictionaryAsync(x => x.Location, x => x.Count),
                
            _ => new Dictionary<string, int>()
        };
    }

    public async Task<Dictionary<string, object>> GetSessionStatisticsAsync(
        Guid? userId = null, 
        DateTime? startDate = null, 
        DateTime? endDate = null)
    {
        var query = _context.AnalyticsData
            .Where(ad => !string.IsNullOrEmpty(ad.SessionId));
        
        if (userId.HasValue)
            query = query.Where(ad => ad.UserId == userId.Value);
            
        if (startDate.HasValue)
            query = query.Where(ad => ad.Timestamp >= startDate.Value);
            
        if (endDate.HasValue)
            query = query.Where(ad => ad.Timestamp <= endDate.Value);

        var stats = new Dictionary<string, object>
        {
            ["TotalSessions"] = await query.Select(ad => ad.SessionId).Distinct().CountAsync(),
            ["TotalEvents"] = await query.CountAsync(),
            ["UniqueUsers"] = await query.Where(ad => ad.UserId.HasValue).Select(ad => ad.UserId).Distinct().CountAsync()
        };

        // Calcul de la durée moyenne de session (approximative)
        var sessionDurations = await query
            .GroupBy(ad => ad.SessionId)
            .Select(g => new { 
                SessionId = g.Key, 
                Duration = g.Max(x => x.Timestamp).Subtract(g.Min(x => x.Timestamp)).TotalMinutes 
            })
            .Where(s => s.Duration > 0 && s.Duration < 480) // Filtrer les sessions aberrantes (max 8h)
            .ToListAsync();
            
        if (sessionDurations.Any())
        {
            stats["AverageSessionDurationMinutes"] = Math.Round(sessionDurations.Average(s => s.Duration), 2);
        }

        return stats;
    }

    public async Task<int> CleanupOldDataAsync(int retentionDays = 90)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
        
        var oldData = await _context.AnalyticsData
            .Where(ad => ad.Timestamp < cutoffDate)
            .ToListAsync();

        if (oldData.Any())
        {
            _context.AnalyticsData.RemoveRange(oldData);
            await _context.SaveChangesAsync();
        }

        return oldData.Count;
    }

    public async Task<int> GenerateAggregationsAsync(
        DateTime startDate, 
        DateTime endDate, 
        string[] metricTypes, 
        string[] timeGranularities)
    {
        // Cette méthode serait normalement implémentée avec un job en arrière-plan
        // Pour la simplicité, on retourne 0 ici
        await Task.CompletedTask;
        return 0;
    }

    public async Task<IEnumerable<AnalyticsAggregation>> GetAggregationsAsync(
        string metricType,
        string timeGranularity,
        DateTime startDate,
        DateTime endDate)
    {
        return await _context.AnalyticsAggregations
            .Where(aa => aa.MetricType == metricType && 
                        aa.TimeGranularity == timeGranularity &&
                        aa.PeriodStart >= startDate &&
                        aa.PeriodEnd <= endDate)
            .OrderBy(aa => aa.PeriodStart)
            .ToListAsync();
    }

    public async Task<IEnumerable<AnalyticsMetricConfig>> GetMetricConfigsAsync(bool activeOnly = true)
    {
        var query = _context.AnalyticsMetricConfigs.AsQueryable();
        
        if (activeOnly)
            query = query.Where(amc => amc.IsActive);
            
        return await query
            .OrderBy(amc => amc.Name)
            .ToListAsync();
    }

    public async Task<AnalyticsMetricConfig> UpsertMetricConfigAsync(AnalyticsMetricConfig config)
    {
        var existing = await _context.AnalyticsMetricConfigs
            .FirstOrDefaultAsync(amc => amc.Name == config.Name);
            
        if (existing != null)
        {
            existing.Description = config.Description;
            existing.IsActive = config.IsActive;
            existing.RetentionDays = config.RetentionDays;
            existing.EnableAggregation = config.EnableAggregation;
            existing.AggregationTypes = config.AggregationTypes;
            existing.TimeGranularities = config.TimeGranularities;
            existing.Configuration = config.Configuration;
            existing.UpdatedAt = DateTime.UtcNow;
            
            return existing;
        }
        else
        {
            await _context.AnalyticsMetricConfigs.AddAsync(config);
            await _context.SaveChangesAsync();
            return config;
        }
    }

    public async Task<Dictionary<DateTime, double>> GetTrendsAsync(
        string metricType,
        string aggregationType,
        string timeGranularity,
        DateTime startDate,
        DateTime endDate,
        Guid? userId = null)
    {
        var aggregatedData = await GetAggregatedDataAsync(
            metricType, aggregationType, timeGranularity, startDate, endDate, userId);
            
        // Convertir les clés string en DateTime pour les tendances
        var trends = new Dictionary<DateTime, double>();
        
        foreach (var kvp in aggregatedData)
        {
            if (DateTime.TryParse(kvp.Key, out var date))
            {
                trends[date] = kvp.Value;
            }
        }
        
        return trends.OrderBy(t => t.Key).ToDictionary(t => t.Key, t => t.Value);
    }

    public async Task<Dictionary<string, object>> GetRealTimeMetricsAsync(Guid? userId = null)
    {
        var last24Hours = DateTime.UtcNow.AddHours(-24);
        var query = _context.AnalyticsData.Where(ad => ad.Timestamp >= last24Hours);
        
        if (userId.HasValue)
            query = query.Where(ad => ad.UserId == userId.Value);

        var metrics = new Dictionary<string, object>
        {
            ["TotalEvents"] = await query.CountAsync(),
            ["UniqueUsers"] = await query.Where(ad => ad.UserId.HasValue).Select(ad => ad.UserId).Distinct().CountAsync(),
            ["TopMetrics"] = await query
                .GroupBy(ad => ad.MetricType)
                .Select(g => new { MetricType = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToListAsync()
        };

        return metrics;
    }

    // Méthodes privées pour l'agrégation
    private async Task<Dictionary<string, double>> GroupAndSumAsync(IQueryable<AnalyticsData> query, string timeGranularity)
    {
        return timeGranularity.ToLower() switch
        {
            "hour" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month, ad.Timestamp.Day, ad.Timestamp.Hour })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}-{g.Key.Day:00}T{g.Key.Hour:00}:00:00", Value = g.Sum(x => x.Value) })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            "day" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month, ad.Timestamp.Day })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}-{g.Key.Day:00}", Value = g.Sum(x => x.Value) })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            "week" => await query
                .GroupBy(ad => new { 
                    Year = ad.Timestamp.Year, 
                    Week = (ad.Timestamp.DayOfYear - 1) / 7 + 1 
                })
                .Select(g => new { Key = $"{g.Key.Year}-W{g.Key.Week:00}", Value = g.Sum(x => x.Value) })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            "month" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}", Value = g.Sum(x => x.Value) })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            _ => new Dictionary<string, double>()
        };
    }

    private async Task<Dictionary<string, double>> GroupAndCountAsync(IQueryable<AnalyticsData> query, string timeGranularity)
    {
        return timeGranularity.ToLower() switch
        {
            "hour" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month, ad.Timestamp.Day, ad.Timestamp.Hour })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}-{g.Key.Day:00}T{g.Key.Hour:00}:00:00", Value = (double)g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            "day" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month, ad.Timestamp.Day })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}-{g.Key.Day:00}", Value = (double)g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            _ => new Dictionary<string, double>()
        };
    }

    private async Task<Dictionary<string, double>> GroupAndAverageAsync(IQueryable<AnalyticsData> query, string timeGranularity)
    {
        return timeGranularity.ToLower() switch
        {
            "day" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month, ad.Timestamp.Day })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}-{g.Key.Day:00}", Value = g.Average(x => x.Value) })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            _ => new Dictionary<string, double>()
        };
    }

    private async Task<Dictionary<string, double>> GroupAndMinAsync(IQueryable<AnalyticsData> query, string timeGranularity)
    {
        return timeGranularity.ToLower() switch
        {
            "day" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month, ad.Timestamp.Day })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}-{g.Key.Day:00}", Value = g.Min(x => x.Value) })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            _ => new Dictionary<string, double>()
        };
    }

    private async Task<Dictionary<string, double>> GroupAndMaxAsync(IQueryable<AnalyticsData> query, string timeGranularity)
    {
        return timeGranularity.ToLower() switch
        {
            "day" => await query
                .GroupBy(ad => new { ad.Timestamp.Year, ad.Timestamp.Month, ad.Timestamp.Day })
                .Select(g => new { Key = $"{g.Key.Year}-{g.Key.Month:00}-{g.Key.Day:00}", Value = g.Max(x => x.Value) })
                .ToDictionaryAsync(x => x.Key, x => x.Value),
                
            _ => new Dictionary<string, double>()
        };
    }
}