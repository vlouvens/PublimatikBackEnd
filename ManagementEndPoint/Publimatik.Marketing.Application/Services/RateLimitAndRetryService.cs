using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using Publimatik.Marketing.Application.Interfaces;

namespace Publimatik.Marketing.Application.Services;

//public interface IRetryPolicyService
//{
//    Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> action, string operationName, string? platform = null);
//    Task ExecuteWithRetryAsync(Func<Task> action, string operationName, string? platform = null);
//    Task<HttpResponseMessage> SendWithRetryAsync(HttpClient httpClient, HttpRequestMessage request, string platform, CancellationToken cancellationToken = default);
//}

public class RateLimitService : IRateLimitService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<RateLimitService> _logger;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _semaphores = new();
    
    // Configuration par plateforme
    private readonly Dictionary<string, PlatformRateLimit> _platformLimits = new()
    {
        ["facebook"] = new PlatformRateLimit { RequestsPerHour = 600, BurstLimit = 20 },
        ["instagram"] = new PlatformRateLimit { RequestsPerHour = 240, BurstLimit = 10 },
        ["linkedin"] = new PlatformRateLimit { RequestsPerHour = 180, BurstLimit = 8 },
        ["googlemybusiness"] = new PlatformRateLimit { RequestsPerHour = 120, BurstLimit = 5 },
        ["tiktok"] = new PlatformRateLimit { RequestsPerHour = 100, BurstLimit = 3 }
    };

    public RateLimitService(IMemoryCache cache, ILogger<RateLimitService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<bool> CanMakeRequestAsync(string platform, string endpoint)
    {
        var key = GetCacheKey(platform, endpoint);
        var semaphore = _semaphores.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));

        await semaphore.WaitAsync();
        try
        {
            var rateLimitInfo = _cache.Get<RateLimitInfo>(key);
            var now = DateTime.UtcNow;

            if (rateLimitInfo == null)
            {
                // Premier appel - créer les informations de rate limit
                var platformLimit = _platformLimits.GetValueOrDefault(platform, 
                    new PlatformRateLimit { RequestsPerHour = 60, BurstLimit = 5 });
                
                rateLimitInfo = new RateLimitInfo
                {
                    Platform = platform,
                    Endpoint = endpoint,
                    RequestsThisHour = 0,
                    RequestsThisMinute = 0,
                    LastRequestTime = now,
                    HourlyResetTime = now.AddHours(1),
                    MinuteResetTime = now.AddMinutes(1),
                    IsRateLimited = false,
                    RateLimitResetTime = null,
                    PlatformLimit = platformLimit
                };
            }

            // Reset des compteurs si nécessaire
            if (now >= rateLimitInfo.HourlyResetTime)
            {
                rateLimitInfo.RequestsThisHour = 0;
                rateLimitInfo.HourlyResetTime = now.AddHours(1);
                _logger.LogDebug("Compteur horaire réinitialisé pour {Platform}:{Endpoint}", platform, endpoint);
            }

            if (now >= rateLimitInfo.MinuteResetTime)
            {
                rateLimitInfo.RequestsThisMinute = 0;
                rateLimitInfo.MinuteResetTime = now.AddMinutes(1);
            }

            // Vérifier si le rate limit est actif
            if (rateLimitInfo.IsRateLimited && now < rateLimitInfo.RateLimitResetTime)
            {
                var waitTime = rateLimitInfo.RateLimitResetTime.Value - now;
                _logger.LogWarning("Rate limit actif pour {Platform}:{Endpoint}, attendre {WaitTime}", 
                    platform, endpoint, waitTime);
                return false;
            }

            // Réinitialiser le rate limit si le délai est écoulé
            if (rateLimitInfo.IsRateLimited && now >= rateLimitInfo.RateLimitResetTime)
            {
                rateLimitInfo.IsRateLimited = false;
                rateLimitInfo.RateLimitResetTime = null;
                _logger.LogInformation("Rate limit levé pour {Platform}:{Endpoint}", platform, endpoint);
            }

            // Vérifier les limites
            var canMakeRequest = rateLimitInfo.RequestsThisHour < rateLimitInfo.PlatformLimit.RequestsPerHour &&
                               rateLimitInfo.RequestsThisMinute < rateLimitInfo.PlatformLimit.BurstLimit;

            if (canMakeRequest)
            {
                rateLimitInfo.RequestsThisHour++;
                rateLimitInfo.RequestsThisMinute++;
                rateLimitInfo.LastRequestTime = now;

                // Mettre en cache avec expiration intelligente
                var cacheExpiration = rateLimitInfo.HourlyResetTime.AddMinutes(5);
                _cache.Set(key, rateLimitInfo, cacheExpiration);

                _logger.LogDebug("Requête autorisée pour {Platform}:{Endpoint} ({Hourly}/{BurstCount})", 
                    platform, endpoint, rateLimitInfo.RequestsThisHour, rateLimitInfo.RequestsThisMinute);
            }
            else
            {
                _logger.LogWarning("Limite de requêtes atteinte pour {Platform}:{Endpoint}", platform, endpoint);
            }

            return canMakeRequest;
        }
        finally
        {
            semaphore.Release();
        }
    }

    public Task RecordRequestAsync(string platform, string endpoint, int remainingRequests, TimeSpan resetTime)
    {
        var key = GetCacheKey(platform, endpoint);
        var rateLimitInfo = _cache.Get<RateLimitInfo>(key);
        
        if (rateLimitInfo != null)
        {
            // Mettre à jour avec les informations réelles de l'API
            if (remainingRequests >= 0)
            {
                var estimatedUsed = rateLimitInfo.PlatformLimit.RequestsPerHour - remainingRequests;
                rateLimitInfo.RequestsThisHour = Math.Max(rateLimitInfo.RequestsThisHour, estimatedUsed);
            }

            if (resetTime > TimeSpan.Zero)
            {
                rateLimitInfo.HourlyResetTime = DateTime.UtcNow.Add(resetTime);
            }

            _cache.Set(key, rateLimitInfo, rateLimitInfo.HourlyResetTime.AddMinutes(5));
            
            _logger.LogDebug("Informations de rate limit mises à jour pour {Platform}:{Endpoint} - Remaining: {Remaining}", 
                platform, endpoint, remainingRequests);
        }

        return Task.CompletedTask;
    }

    public Task<TimeSpan> GetWaitTimeAsync(string platform, string endpoint)
    {
        var key = GetCacheKey(platform, endpoint);
        var rateLimitInfo = _cache.Get<RateLimitInfo>(key);

        if (rateLimitInfo?.IsRateLimited == true && rateLimitInfo.RateLimitResetTime.HasValue)
        {
            var waitTime = rateLimitInfo.RateLimitResetTime.Value - DateTime.UtcNow;
            return Task.FromResult(waitTime > TimeSpan.Zero ? waitTime : TimeSpan.Zero);
        }

        // Si proche des limites, suggérer un délai préventif
        if (rateLimitInfo != null)
        {
            var hourlyPercentage = (double)rateLimitInfo.RequestsThisHour / rateLimitInfo.PlatformLimit.RequestsPerHour;
            var burstPercentage = (double)rateLimitInfo.RequestsThisMinute / rateLimitInfo.PlatformLimit.BurstLimit;

            if (hourlyPercentage > 0.9 || burstPercentage > 0.8)
            {
                // Délai préventif basé sur le pourcentage d'utilisation
                var preventiveDelay = TimeSpan.FromMinutes(Math.Max(1, 5 * burstPercentage));
                _logger.LogInformation("Délai préventif suggéré pour {Platform}:{Endpoint}: {Delay}", 
                    platform, endpoint, preventiveDelay);
                return Task.FromResult(preventiveDelay);
            }
        }

        return Task.FromResult(TimeSpan.Zero);
    }

    public Task HandleRateLimitAsync(string platform, string endpoint, int retryAfterSeconds)
    {
        var key = GetCacheKey(platform, endpoint);
        var rateLimitInfo = _cache.Get<RateLimitInfo>(key) ?? new RateLimitInfo
        {
            Platform = platform,
            Endpoint = endpoint,
            RequestsThisHour = 0,
            RequestsThisMinute = 0,
            LastRequestTime = DateTime.UtcNow,
            HourlyResetTime = DateTime.UtcNow.AddHours(1),
            MinuteResetTime = DateTime.UtcNow.AddMinutes(1),
            PlatformLimit = _platformLimits.GetValueOrDefault(platform, 
                new PlatformRateLimit { RequestsPerHour = 60, BurstLimit = 5 })
        };

        // Marquer comme rate limited
        rateLimitInfo.IsRateLimited = true;
        rateLimitInfo.RateLimitResetTime = DateTime.UtcNow.AddSeconds(Math.Max(retryAfterSeconds, 60));

        // Prolonger le cache pour couvrir la période de rate limit
        var cacheExpiration = rateLimitInfo.RateLimitResetTime.Value.AddMinutes(5);
        _cache.Set(key, rateLimitInfo, cacheExpiration);

        _logger.LogWarning("Rate limit détecté pour {Platform}:{Endpoint}, blocage jusqu'à {ResetTime}", 
            platform, endpoint, rateLimitInfo.RateLimitResetTime);

        return Task.CompletedTask;
    }

    private static string GetCacheKey(string platform, string endpoint) => $"rate_limit:{platform.ToLower()}:{endpoint}";
}

// Classes utilitaires
public class RateLimitInfo
{
    public string Platform { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public int RequestsThisHour { get; set; }
    public int RequestsThisMinute { get; set; }
    public DateTime LastRequestTime { get; set; }
    public DateTime HourlyResetTime { get; set; }
    public DateTime MinuteResetTime { get; set; }
    public bool IsRateLimited { get; set; }
    public DateTime? RateLimitResetTime { get; set; }
    public PlatformRateLimit PlatformLimit { get; set; } = new();
}

public class PlatformRateLimit
{
    public int RequestsPerHour { get; set; }
    public int BurstLimit { get; set; } // Requêtes par minute
}