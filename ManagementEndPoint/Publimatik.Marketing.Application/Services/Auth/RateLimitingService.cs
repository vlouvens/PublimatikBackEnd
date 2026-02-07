using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces.Auth;
using System.Collections.Concurrent;

namespace Publimatik.Marketing.Application.Services.Auth;

/// <summary>
/// Service de limitation du taux de requêtes
/// </summary>
public class RateLimitingService : IRateLimitingService
{
    private readonly ILogger<RateLimitingService> _logger;

    // Cache des tentatives (en production, utiliser Redis)
    private static readonly ConcurrentDictionary<string, List<DateTime>> _attempts = new();

    public RateLimitingService(ILogger<RateLimitingService> logger)
    {
        _logger = logger;
    }

    public Task<bool> IsRequestAllowedAsync(string key, string clientIp, int maxAttempts = 5, TimeSpan? window = null)
    {
        try
        {
            var windowSize = window ?? TimeSpan.FromMinutes(15);
            var cacheKey = $"{key}:{clientIp}";
            var now = DateTime.UtcNow;

            if (!_attempts.TryGetValue(cacheKey, out var attempts))
            {
                attempts = new List<DateTime>();
                _attempts[cacheKey] = attempts;
            }

            // Nettoyer les anciennes tentatives
            lock (attempts)
            {
                attempts.RemoveAll(attempt => now - attempt > windowSize);

                if (attempts.Count >= maxAttempts)
                {
                    _logger.LogWarning("Rate limit dépassé pour {Key} depuis {IP}: {Count}/{Max} tentatives", 
                        key, clientIp, attempts.Count, maxAttempts);
                    return Task.FromResult(false);
                }
            }

            // Nettoyer périodiquement le cache global
            CleanupOldAttempts();

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification du rate limiting pour {Key}", key);
            // En cas d'erreur, autoriser par défaut pour éviter de bloquer les utilisateurs légitimes
            return Task.FromResult(true);
        }
    }

    public Task IncrementAttemptAsync(string key, string clientIp)
    {
        try
        {
            var cacheKey = $"{key}:{clientIp}";
            var now = DateTime.UtcNow;

            if (!_attempts.TryGetValue(cacheKey, out var attempts))
            {
                attempts = new List<DateTime>();
                _attempts[cacheKey] = attempts;
            }

            lock (attempts)
            {
                attempts.Add(now);
            }

            _logger.LogDebug("Tentative enregistrée pour {Key} depuis {IP}", key, clientIp);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'incrémentation des tentatives pour {Key}", key);
            return Task.CompletedTask;
        }
    }

    public Task ResetAttemptsAsync(string key, string clientIp)
    {
        try
        {
            var cacheKey = $"{key}:{clientIp}";
            _attempts.TryRemove(cacheKey, out _);

            _logger.LogDebug("Tentatives remises à zéro pour {Key} depuis {IP}", key, clientIp);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la remise à zéro des tentatives pour {Key}", key);
            return Task.CompletedTask;
        }
    }

    public async Task<bool> CheckEmailRateLimitAsync(string email, string clientIp)
    {
        // Limite: 3 emails par heure par adresse email
        var emailAllowed = await IsRequestAllowedAsync($"email:{email}", clientIp, 3, TimeSpan.FromHours(1));
        
        // Limite: 10 emails par heure par IP
        var ipAllowed = await IsRequestAllowedAsync($"email_ip", clientIp, 10, TimeSpan.FromHours(1));

        return emailAllowed && ipAllowed;
    }

    public async Task<bool> CheckLoginRateLimitAsync(string email, string clientIp)
    {
        // Limite: 5 tentatives de connexion par 15 minutes par email
        var emailAllowed = await IsRequestAllowedAsync($"login:{email}", clientIp, 5, TimeSpan.FromMinutes(15));
        
        // Limite: 20 tentatives de connexion par 15 minutes par IP
        var ipAllowed = await IsRequestAllowedAsync($"login_ip", clientIp, 20, TimeSpan.FromMinutes(15));

        return emailAllowed && ipAllowed;
    }

    /// <summary>
    /// Nettoie les anciennes tentatives pour éviter une fuite mémoire
    /// </summary>
    private void CleanupOldAttempts()
    {
        try
        {
            if (_attempts.Count > 1000) // Nettoyage périodique
            {
                var cutoff = DateTime.UtcNow.AddHours(-2); // Garder seulement les 2 dernières heures
                var keysToRemove = new List<string>();

                foreach (var kvp in _attempts)
                {
                    lock (kvp.Value)
                    {
                        kvp.Value.RemoveAll(attempt => attempt < cutoff);
                        if (kvp.Value.Count == 0)
                        {
                            keysToRemove.Add(kvp.Key);
                        }
                    }
                }

                foreach (var key in keysToRemove)
                {
                    _attempts.TryRemove(key, out _);
                }

                if (keysToRemove.Count > 0)
                {
                    _logger.LogDebug("Nettoyage de {Count} entrées de rate limiting expirées", keysToRemove.Count);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage du cache de rate limiting");
        }
    }
}
