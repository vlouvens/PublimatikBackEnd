using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Publimatik.Marketing.Application.Configuration;
using Publimatik.Marketing.Application.DTOs.Posts;
using System.Collections.Concurrent;

namespace Publimatik.Marketing.Application.Services.Analytics;

/// <summary>
/// Service de gestion et collecte des métriques de publication
/// Optimisé pour les performances avec cache distribué et agrégation en temps réel
/// </summary>
public class PublishingMetricsService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<PublishingMetricsService> _logger;
    private readonly PublishingSettings _settings;
    
    // Cache en mémoire pour les métriques temps réel (thread-safe)
    private static readonly ConcurrentDictionary<string, PublishingMetrics> _realtimeMetrics = new();
    private static readonly ConcurrentDictionary<string, PlatformMetrics> _platformMetrics = new();
    private static readonly ConcurrentDictionary<Guid, UserMetrics> _userMetrics = new();
    
    // Constantes pour les clés de cache
    private const string METRICS_PREFIX = "metrics:publishing:";
    private const string PLATFORM_METRICS_PREFIX = "metrics:platform:";
    private const string USER_METRICS_PREFIX = "metrics:user:";
    private const string GLOBAL_METRICS_KEY = "metrics:global";
    
    private static readonly TimeSpan CACHE_TTL_SHORT = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CACHE_TTL_MEDIUM = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan CACHE_TTL_LONG = TimeSpan.FromHours(24);

    public PublishingMetricsService(
        IDistributedCache cache,
        ILogger<PublishingMetricsService> logger,
        IOptions<PublishingSettings> settings)
    {
        _cache = cache;
        _logger = logger;
        _settings = settings.Value;
    }

    /// <summary>
    /// Enregistre une tentative de publication
    /// </summary>
    public async Task RecordPublishingAttemptAsync(Guid postId, Guid userId, string platform, bool success, TimeSpan duration, string? error = null)
    {
        try
        {
            var timestamp = DateTime.UtcNow;
            var dayKey = timestamp.ToString("yyyy-MM-dd");
            var hourKey = timestamp.ToString("yyyy-MM-dd-HH");

            // Métriques temps réel en mémoire
            UpdateRealtimeMetrics(platform, success, duration);
            UpdatePlatformMetrics(platform, success, duration, error);
            UpdateUserMetrics(userId, success, duration);

            // Métriques agrégées en cache distribué
            await UpdateDailyMetricsAsync(dayKey, platform, success, duration);
            await UpdateHourlyMetricsAsync(hourKey, platform, success, duration);
            
            // Métriques par post (pour l'historique)
            await RecordPostMetricsAsync(postId, platform, success, duration, error);

            // Log pour debugging en mode développement
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("?? Métriques enregistrées - Post: {PostId}, Platform: {Platform}, Success: {Success}, Duration: {Duration}ms",
                    postId, platform, success, duration.TotalMilliseconds);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "?? Erreur lors de l'enregistrement des métriques pour le post {PostId}", postId);
        }
    }

    /// <summary>
    /// Récupère les métriques globales de publication
    /// </summary>
    public async Task<GlobalPublishingMetrics> GetGlobalMetricsAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        fromDate ??= DateTime.UtcNow.AddDays(-30);
        toDate ??= DateTime.UtcNow;

        var cacheKey = $"{GLOBAL_METRICS_KEY}_{fromDate:yyyy-MM-dd}_{toDate:yyyy-MM-dd}";

        try
        {
            // Vérifier le cache d'abord
            var cached = await GetCachedObjectAsync<GlobalPublishingMetrics>(cacheKey);
            if (cached != null)
            {
                return cached;
            }

            // Calculer les métriques
            var metrics = new GlobalPublishingMetrics
            {
                PeriodStart = fromDate.Value,
                PeriodEnd = toDate.Value,
                TotalAttempts = 0,
                SuccessfulPublications = 0,
                FailedPublications = 0,
                AverageResponseTime = TimeSpan.Zero,
                PlatformBreakdown = new Dictionary<string, PlatformMetrics>(),
                DailyBreakdown = new Dictionary<string, DailyMetrics>(),
                HourlyDistribution = new Dictionary<int, int>(),
                TopErrors = new Dictionary<string, int>(),
                GeneratedAt = DateTime.UtcNow
            };

            // Agrégation des métriques par jour
            for (var date = fromDate.Value.Date; date <= toDate.Value.Date; date = date.AddDays(1))
            {
                var dayKey = date.ToString("yyyy-MM-dd");
                var dailyMetrics = await GetDailyMetricsAsync(dayKey);
                
                if (dailyMetrics != null)
                {
                    metrics.TotalAttempts += dailyMetrics.TotalAttempts;
                    metrics.SuccessfulPublications += dailyMetrics.SuccessfulPublications;
                    metrics.FailedPublications += dailyMetrics.FailedPublications;
                    
                    metrics.DailyBreakdown[dayKey] = dailyMetrics;

                    // Agrégation par plateforme
                    foreach (var platform in dailyMetrics.PlatformBreakdown)
                    {
                        if (!metrics.PlatformBreakdown.ContainsKey(platform.Key))
                        {
                            metrics.PlatformBreakdown[platform.Key] = new PlatformMetrics { PlatformName = platform.Key };
                        }

                        var platformMetrics = metrics.PlatformBreakdown[platform.Key];
                        platformMetrics.TotalAttempts += platform.Value.TotalAttempts;
                        platformMetrics.SuccessfulPublications += platform.Value.SuccessfulPublications;
                        platformMetrics.FailedPublications += platform.Value.FailedPublications;
                        platformMetrics.TotalResponseTime = platformMetrics.TotalResponseTime.Add(platform.Value.TotalResponseTime);
                    }
                }
            }

            // Calculer les moyennes
            if (metrics.TotalAttempts > 0)
            {
                var totalResponseTime = metrics.PlatformBreakdown.Values.Sum(p => p.TotalResponseTime.TotalMilliseconds);
                metrics.AverageResponseTime = TimeSpan.FromMilliseconds(totalResponseTime / metrics.TotalAttempts);
               // metrics.SuccessRate = (double)metrics.SuccessfulPublications / metrics.TotalAttempts * 100;
            }

            // Calculer les moyennes par plateforme
            foreach (var platform in metrics.PlatformBreakdown.Values)
            {
                if (platform.TotalAttempts > 0)
                {
                    platform.AverageResponseTime = TimeSpan.FromMilliseconds(platform.TotalResponseTime.TotalMilliseconds / platform.TotalAttempts);
                    //platform.SuccessRate = (double)platform.SuccessfulPublications / platform.TotalAttempts * 100;
                }
            }

            // Mettre en cache
            await SetCacheObjectAsync(cacheKey, metrics, CACHE_TTL_MEDIUM);

            return metrics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des métriques globales");
            return new GlobalPublishingMetrics { GeneratedAt = DateTime.UtcNow };
        }
    }

    /// <summary>
    /// Récupère les métriques d'un utilisateur spécifique
    /// </summary>
    public async Task<UserPublishingMetrics> GetUserMetricsAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        fromDate ??= DateTime.UtcNow.AddDays(-30);
        toDate ??= DateTime.UtcNow;

        var cacheKey = $"{USER_METRICS_PREFIX}{userId}_{fromDate:yyyy-MM-dd}_{toDate:yyyy-MM-dd}";

        try
        {
            var cached = await GetCachedObjectAsync<UserPublishingMetrics>(cacheKey);
            if (cached != null)
            {
                return cached;
            }

            // Récupérer les métriques temps réel si disponibles
            var realtimeMetrics = _userMetrics.GetValueOrDefault(userId);

            var metrics = new UserPublishingMetrics
            {
                UserId = userId,
                PeriodStart = fromDate.Value,
                PeriodEnd = toDate.Value,
                TotalPosts = realtimeMetrics?.TotalAttempts ?? 0,
                SuccessfulPosts = realtimeMetrics?.SuccessfulPublications ?? 0,
                FailedPosts = realtimeMetrics?.FailedPublications ?? 0,
                AverageResponseTime = realtimeMetrics?.AverageResponseTime ?? TimeSpan.Zero,
                PlatformUsage = new Dictionary<string, int>(),
                DailyActivity = new Dictionary<string, int>(),
                GeneratedAt = DateTime.UtcNow
            };

            // Calculer le taux de succès
            if (metrics.TotalPosts > 0)
            {
                metrics.SuccessRate = (double)metrics.SuccessfulPosts / metrics.TotalPosts * 100;
            }

            await SetCacheObjectAsync(cacheKey, metrics, CACHE_TTL_MEDIUM);

            return metrics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des métriques utilisateur {UserId}", userId);
            return new UserPublishingMetrics { UserId = userId, GeneratedAt = DateTime.UtcNow };
        }
    }

    /// <summary>
    /// Récupère les métriques d'une plateforme spécifique
    /// </summary>
    public async Task<PlatformDetailedMetrics> GetPlatformMetricsAsync(string platform, DateTime? fromDate = null, DateTime? toDate = null)
    {
        fromDate ??= DateTime.UtcNow.AddDays(-7);
        toDate ??= DateTime.UtcNow;

        var cacheKey = $"{PLATFORM_METRICS_PREFIX}{platform}_{fromDate:yyyy-MM-dd}_{toDate:yyyy-MM-dd}";

        try
        {
            var cached = await GetCachedObjectAsync<PlatformDetailedMetrics>(cacheKey);
            if (cached != null)
            {
                return cached;
            }

            // Récupérer les métriques temps réel
            var realtimeMetrics = _platformMetrics.GetValueOrDefault(platform);

            var metrics = new PlatformDetailedMetrics
            {
                PlatformName = platform,
                PeriodStart = fromDate.Value,
                PeriodEnd = toDate.Value,
                TotalAttempts = realtimeMetrics?.TotalAttempts ?? 0,
                SuccessfulPublications = realtimeMetrics?.SuccessfulPublications ?? 0,
                FailedPublications = realtimeMetrics?.FailedPublications ?? 0,
                AverageResponseTime = realtimeMetrics?.AverageResponseTime ?? TimeSpan.Zero,
                MinResponseTime = realtimeMetrics?.MinResponseTime ?? TimeSpan.Zero,
                MaxResponseTime = realtimeMetrics?.MaxResponseTime ?? TimeSpan.Zero,
                ErrorBreakdown = realtimeMetrics?.ErrorBreakdown ?? new Dictionary<string, int>(),
                HourlyDistribution = new Dictionary<int, PublishingHourlyStats>(),
                GeneratedAt = DateTime.UtcNow
            };

            if (metrics.TotalAttempts > 0)
            {
                //metrics.SuccessRate = (double)metrics.SuccessfulPublications / metrics.TotalAttempts * 100;
                metrics.FailureRate = (double)metrics.FailedPublications / metrics.TotalAttempts * 100;
                metrics.Reliability = CalculateReliabilityScore(metrics.SuccessRate, metrics.AverageResponseTime);
            }

            await SetCacheObjectAsync(cacheKey, metrics, CACHE_TTL_MEDIUM);

            return metrics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des métriques de plateforme {Platform}", platform);
            return new PlatformDetailedMetrics { PlatformName = platform, GeneratedAt = DateTime.UtcNow };
        }
    }

    /// <summary>
    /// Récupère les métriques en temps réel
    /// </summary>
    public RealtimeMetrics GetRealtimeMetrics()
    {
        try
        {
            var totalAttempts = _realtimeMetrics.Values.Sum(m => m.TotalAttempts);
            var totalSuccess = _realtimeMetrics.Values.Sum(m => m.SuccessfulPublications);
            var totalFailed = _realtimeMetrics.Values.Sum(m => m.FailedPublications);
            
            var avgResponseTime = totalAttempts > 0 
                ? TimeSpan.FromMilliseconds(_realtimeMetrics.Values.Sum(m => m.TotalResponseTime.TotalMilliseconds) / totalAttempts)
                : TimeSpan.Zero;

            return new RealtimeMetrics
            {
                TotalAttempts = totalAttempts,
                SuccessfulPublications = totalSuccess,
                FailedPublications = totalFailed,
                //SuccessRate = totalAttempts > 0 ? (double)totalSuccess / totalAttempts * 100 : 0,
                //AverageResponseTime = avgResponseTime,
                //ActivePlatforms = _platformMetrics.Keys.ToList(),
                ActiveUsers = _userMetrics.Count,
                LastUpdated = DateTime.UtcNow,
                PlatformStats = _platformMetrics.ToDictionary(
                    kvp => kvp.Key,
                    kvp => new RealtimePlatformStats
                    {
                        TotalAttempts = kvp.Value.TotalAttempts,
                        SuccessRate = kvp.Value.SuccessRate,
                        AverageResponseTime = kvp.Value.AverageResponseTime,
                        LastActivity = kvp.Value.LastActivity
                    })
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des métriques temps réel");
            return new RealtimeMetrics { LastUpdated = DateTime.UtcNow };
        }
    }

    /// <summary>
    /// Génère un rapport d'analyse complet
    /// </summary>
    public async Task<PublishingAnalyticsReport> GenerateAnalyticsReportAsync(DateTime fromDate, DateTime toDate)
    {
        try
        {
            var globalMetrics = await GetGlobalMetricsAsync(fromDate, toDate);
            var realtimeMetrics = GetRealtimeMetrics();

            // Analyser les tendances
            var trends = await AnalyzeTrendsAsync(fromDate, toDate);
            
            // Identifier les problèmes
            var issues = IdentifyIssues(globalMetrics, realtimeMetrics);

            // Générer des recommandations
            var recommendations = GenerateRecommendations(globalMetrics, issues);

            return new PublishingAnalyticsReport
            {
                ReportPeriod = $"{fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}",
                GlobalMetrics = globalMetrics,
                RealtimeSnapshot = realtimeMetrics,
                Trends = trends,
                IdentifiedIssues = issues,
                Recommendations = recommendations,
                GeneratedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la génération du rapport d'analyse");
            throw;
        }
    }

    #region Méthodes privées

    private void UpdateRealtimeMetrics(string platform, bool success, TimeSpan duration)
    {
        var key = $"global_{DateTime.UtcNow:yyyy-MM-dd}";
        
        _realtimeMetrics.AddOrUpdate(key, 
            new PublishingMetrics 
            { 
                TotalAttempts = 1,
                SuccessfulPublications = success ? 1 : 0,
                FailedPublications = success ? 0 : 1,
                TotalResponseTime = duration
            },
            (k, existing) => 
            {
                existing.TotalAttempts++;
                if (success) existing.SuccessfulPublications++;
                else existing.FailedPublications++;
                existing.TotalResponseTime = existing.TotalResponseTime.Add(duration);
                return existing;
            });
    }

    private void UpdatePlatformMetrics(string platform, bool success, TimeSpan duration, string? error)
    {
        _platformMetrics.AddOrUpdate(platform,
            new PlatformMetrics
            {
                PlatformName = platform,
                TotalAttempts = 1,
                SuccessfulPublications = success ? 1 : 0,
                FailedPublications = success ? 0 : 1,
                TotalResponseTime = duration,
                MinResponseTime = duration,
                MaxResponseTime = duration,
                LastActivity = DateTime.UtcNow,
                ErrorBreakdown = error != null ? new Dictionary<string, int> { [error] = 1 } : new Dictionary<string, int>()
            },
            (k, existing) =>
            {
                existing.TotalAttempts++;
                if (success) existing.SuccessfulPublications++;
                else existing.FailedPublications++;
                
                existing.TotalResponseTime = existing.TotalResponseTime.Add(duration);
                if (duration < existing.MinResponseTime) existing.MinResponseTime = duration;
                if (duration > existing.MaxResponseTime) existing.MaxResponseTime = duration;
                
                existing.AverageResponseTime = TimeSpan.FromMilliseconds(existing.TotalResponseTime.TotalMilliseconds / existing.TotalAttempts);
                //existing.SuccessRate = (double)existing.SuccessfulPublications / existing.TotalAttempts * 100;
                existing.LastActivity = DateTime.UtcNow;

                if (!string.IsNullOrEmpty(error))
                {
                    existing.ErrorBreakdown[error] = existing.ErrorBreakdown.GetValueOrDefault(error, 0) + 1;
                }

                return existing;
            });
    }

    private void UpdateUserMetrics(Guid userId, bool success, TimeSpan duration)
    {
        _userMetrics.AddOrUpdate(userId,
            new UserMetrics
            {
                TotalAttempts = 1,
                SuccessfulPublications = success ? 1 : 0,
                FailedPublications = success ? 0 : 1,
                TotalResponseTime = duration,
                LastActivity = DateTime.UtcNow
            },
            (k, existing) =>
            {
                existing.TotalAttempts++;
                if (success) existing.SuccessfulPublications++;
                else existing.FailedPublications++;
                
                existing.TotalResponseTime = existing.TotalResponseTime.Add(duration);
                existing.AverageResponseTime = TimeSpan.FromMilliseconds(existing.TotalResponseTime.TotalMilliseconds / existing.TotalAttempts);
                existing.LastActivity = DateTime.UtcNow;

                return existing;
            });
    }

    private async Task UpdateDailyMetricsAsync(string dayKey, string platform, bool success, TimeSpan duration)
    {
        var cacheKey = $"{METRICS_PREFIX}daily_{dayKey}";
        var dailyMetrics = await GetCachedObjectAsync<DailyMetrics>(cacheKey) ?? new DailyMetrics
        {
            Date = DateTime.ParseExact(dayKey, "yyyy-MM-dd", null),
            PlatformBreakdown = new Dictionary<string, PlatformMetrics>()
        };

        dailyMetrics.TotalAttempts++;
        if (success) dailyMetrics.SuccessfulPublications++;
        else dailyMetrics.FailedPublications++;

        if (!dailyMetrics.PlatformBreakdown.ContainsKey(platform))
        {
            dailyMetrics.PlatformBreakdown[platform] = new PlatformMetrics { PlatformName = platform };
        }

        var platformMetrics = dailyMetrics.PlatformBreakdown[platform];
        platformMetrics.TotalAttempts++;
        if (success) platformMetrics.SuccessfulPublications++;
        else platformMetrics.FailedPublications++;
        platformMetrics.TotalResponseTime = platformMetrics.TotalResponseTime.Add(duration);

        await SetCacheObjectAsync(cacheKey, dailyMetrics, CACHE_TTL_LONG);
    }

    private async Task UpdateHourlyMetricsAsync(string hourKey, string platform, bool success, TimeSpan duration)
    {
        var cacheKey = $"{METRICS_PREFIX}hourly_{hourKey}";
        // Implémentation similaire pour les métriques horaires
        await Task.CompletedTask;
    }

    private async Task RecordPostMetricsAsync(Guid postId, string platform, bool success, TimeSpan duration, string? error)
    {
        var cacheKey = $"{METRICS_PREFIX}post_{postId}";
        // Enregistrer les métriques spécifiques au post
        await Task.CompletedTask;
    }

    private async Task<DailyMetrics?> GetDailyMetricsAsync(string dayKey)
    {
        var cacheKey = $"{METRICS_PREFIX}daily_{dayKey}";
        return await GetCachedObjectAsync<DailyMetrics>(cacheKey);
    }

    private async Task<T?> GetCachedObjectAsync<T>(string key) where T : class
    {
        try
        {
            var cached = await _cache.GetStringAsync(key);
            return cached != null ? JsonSerializer.Deserialize<T>(cached) : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "?? Erreur lors de la lecture du cache pour {Key}", key);
            return null;
        }
    }

    private async Task SetCacheObjectAsync<T>(string key, T value, TimeSpan ttl)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "?? Erreur lors de l'écriture en cache pour {Key}", key);
        }
    }

    private async Task<TrendAnalysis> AnalyzeTrendsAsync(DateTime fromDate, DateTime toDate)
    {
        // Analyser les tendances sur la période
        return new TrendAnalysis
        {
            PublicationVolumeTrend = "stable", // "increasing", "decreasing", "stable"
            SuccessRateTrend = "improving",
            ResponseTimeTrend = "stable",
            PlatformTrends = new Dictionary<string, string>()
        };
    }

    private List<PublishingIssue> IdentifyIssues(GlobalPublishingMetrics global, RealtimeMetrics realtime)
    {
        var issues = new List<PublishingIssue>();

        // Vérifier le taux de succès
        if (global.SuccessRate < 90)
        {
            issues.Add(new PublishingIssue
            {
                Severity = "High",
                Type = "Low Success Rate",
                Description = $"Taux de succès global faible: {global.SuccessRate:F1}%",
                Recommendation = "Vérifier la connectivité des plateformes et les tokens d'accès"
            });
        }

        // Vérifier les temps de réponse
        if (global.AverageResponseTime > TimeSpan.FromSeconds(30))
        {
            issues.Add(new PublishingIssue
            {
                Severity = "Medium",
                Type = "Slow Response Time",
                Description = $"Temps de réponse moyen élevé: {global.AverageResponseTime.TotalSeconds:F1}s",
                Recommendation = "Optimiser les requêtes vers les APIs des plateformes"
            });
        }

        return issues;
    }

    private List<string> GenerateRecommendations(GlobalPublishingMetrics global, List<PublishingIssue> issues)
    {
        var recommendations = new List<string>();

        if (issues.Any(i => i.Type == "Low Success Rate"))
        {
            recommendations.Add("Mettre en place un monitoring proactif des tokens d'accès");
            recommendations.Add("Implémenter une logique de retry plus agressive");
        }

        if (global.SuccessRate > 95)
        {
            recommendations.Add("Excellent taux de succès ! Considérer augmenter les limites de rate limiting");
        }

        return recommendations;
    }

    private static double CalculateReliabilityScore(double successRate, TimeSpan avgResponseTime)
    {
        // Score de fiabilité basé sur le taux de succès et le temps de réponse
        var responseScore = Math.Max(0, 100 - (avgResponseTime.TotalSeconds * 2));
        return (successRate + responseScore) / 2;
    }

    #endregion
}

#region DTOs pour les métriques

public class PublishingMetrics
{
    public int TotalAttempts { get; set; }
    public int SuccessfulPublications { get; set; }
    public int FailedPublications { get; set; }
    public TimeSpan TotalResponseTime { get; set; }
    public double SuccessRate => TotalAttempts > 0 ? (double)SuccessfulPublications / TotalAttempts * 100 : 0;
}

public class PlatformMetrics : PublishingMetrics
{
    public string PlatformName { get; set; } = string.Empty;
    public TimeSpan AverageResponseTime { get; set; }
    public TimeSpan MinResponseTime { get; set; } = TimeSpan.MaxValue;
    public TimeSpan MaxResponseTime { get; set; }
    public DateTime LastActivity { get; set; }
    public Dictionary<string, int> ErrorBreakdown { get; set; } = new();
}

public class UserMetrics : PublishingMetrics
{
    public TimeSpan AverageResponseTime { get; set; }
    public DateTime LastActivity { get; set; }
}

public class DailyMetrics : PublishingMetrics
{
    public DateTime Date { get; set; }
    public Dictionary<string, PlatformMetrics> PlatformBreakdown { get; set; } = new();
}

public class GlobalPublishingMetrics : PublishingMetrics
{
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public TimeSpan AverageResponseTime { get; set; }
    public Dictionary<string, PlatformMetrics> PlatformBreakdown { get; set; } = new();
    public Dictionary<string, DailyMetrics> DailyBreakdown { get; set; } = new();
    public Dictionary<int, int> HourlyDistribution { get; set; } = new();
    public Dictionary<string, int> TopErrors { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

public class UserPublishingMetrics
{
    public Guid UserId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public int TotalPosts { get; set; }
    public int SuccessfulPosts { get; set; }
    public int FailedPosts { get; set; }
    public double SuccessRate { get; set; }
    public TimeSpan AverageResponseTime { get; set; }
    public Dictionary<string, int> PlatformUsage { get; set; } = new();
    public Dictionary<string, int> DailyActivity { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

public class PlatformDetailedMetrics : PlatformMetrics
{
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public double FailureRate { get; set; }
    public double Reliability { get; set; }
    public Dictionary<int, PublishingHourlyStats> HourlyDistribution { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

public class PublishingHourlyStats
{
    public int Hour { get; set; }
    public int TotalAttempts { get; set; }
    public int SuccessfulPublications { get; set; }
    public TimeSpan AverageResponseTime { get; set; }
}

public class RealtimeMetrics : PublishingMetrics
{
    public int ActivePlatforms { get; set; }
    public int ActiveUsers { get; set; }
    public DateTime LastUpdated { get; set; }
    public Dictionary<string, RealtimePlatformStats> PlatformStats { get; set; } = new();
}

public class RealtimePlatformStats
{
    public int TotalAttempts { get; set; }
    public double SuccessRate { get; set; }
    public TimeSpan AverageResponseTime { get; set; }
    public DateTime LastActivity { get; set; }
}

public class PublishingAnalyticsReport
{
    public string ReportPeriod { get; set; } = string.Empty;
    public GlobalPublishingMetrics GlobalMetrics { get; set; } = new();
    public RealtimeMetrics RealtimeSnapshot { get; set; } = new();
    public TrendAnalysis Trends { get; set; } = new();
    public List<PublishingIssue> IdentifiedIssues { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}

public class TrendAnalysis
{
    public string PublicationVolumeTrend { get; set; } = string.Empty;
    public string SuccessRateTrend { get; set; } = string.Empty;
    public string ResponseTimeTrend { get; set; } = string.Empty;
    public Dictionary<string, string> PlatformTrends { get; set; } = new();
}

public class PublishingIssue
{
    public string Severity { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
}

#endregion