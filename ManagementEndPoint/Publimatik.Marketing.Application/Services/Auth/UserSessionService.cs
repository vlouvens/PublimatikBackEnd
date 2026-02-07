using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces.Auth;
using System.Collections.Concurrent;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services.Auth;

/// <summary>
/// Service de gestion des sessions utilisateur
/// </summary>
public class UserSessionService : IUserSessionService
{
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IGeolocationService _geolocationService;
    private readonly ILogger<UserSessionService> _logger;

    // Storage des sessions utilisateurs (en production, utiliser une DB ou Redis)
    private static readonly ConcurrentDictionary<Guid, List<UserSessionData>> _userSessions = new();

    private class UserSessionData
    {
        public string SessionId { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;
        public string JwtToken { get; set; } = string.Empty;
    }

    public UserSessionService(
        IJwtTokenService jwtTokenService,
        IGeolocationService geolocationService,
        ILogger<UserSessionService> logger)
    {
        _jwtTokenService = jwtTokenService;
        _geolocationService = geolocationService;
        _logger = logger;
    }

    public async Task<string> CreateSessionAsync(Guid userId, string jwtToken, string userAgent, string ipAddress)
    {
        try
        {
            var locationInfo = await _geolocationService.GetLocationFromIpAsync(ipAddress);
            var sessionId = Guid.NewGuid().ToString();

            var session = new UserSessionData
            {
                SessionId = sessionId,
                DeviceInfo = ExtractDeviceInfo(userAgent),
                IpAddress = ipAddress,
                Location = locationInfo.Display,
                CreatedAt = DateTime.UtcNow,
                LastActivityAt = DateTime.UtcNow,
                JwtToken = jwtToken
            };

            if (!_userSessions.TryGetValue(userId, out var sessions))
            {
                sessions = new List<UserSessionData>();
                _userSessions[userId] = sessions;
            }

            UserSessionData? oldestSession = null;

            lock (sessions)
            {
                // Limiter le nombre de sessions simultanées par utilisateur (max 5)
                if (sessions.Count >= 5)
                {
                    // Supprimer la session la plus ancienne
                    oldestSession = sessions.OrderBy(s => s.LastActivityAt).First();
                    sessions.Remove(oldestSession);
                    
                    _logger.LogInformation("Session la plus ancienne supprimée pour l'utilisateur {UserId}", userId);
                }

                sessions.Add(session);
            }

            // Révoquer le token associé en dehors du lock
            if (oldestSession != null)
            {
                await _jwtTokenService.RevokeTokenAsync(oldestSession.JwtToken);
            }

            _logger.LogDebug("Session créée pour l'utilisateur {UserId}: {SessionId}", userId, sessionId);
            return sessionId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de session pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public Task UpdateSessionAsync(Guid userId, string sessionId, string newToken, string ipAddress)
    {
        try
        {
            if (_userSessions.TryGetValue(userId, out var sessions))
            {
                lock (sessions)
                {
                    var session = sessions.FirstOrDefault(s => s.SessionId == sessionId);
                    if (session != null)
                    {
                        session.JwtToken = newToken;
                        session.LastActivityAt = DateTime.UtcNow;
                        session.IpAddress = ipAddress;
                        
                        _logger.LogDebug("Session mise à jour pour l'utilisateur {UserId}: {SessionId}", userId, sessionId);
                    }
                }
            }

            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de session {SessionId} pour l'utilisateur {UserId}", sessionId, userId);
            throw;
        }
    }

    public async Task<List<UserSessionInfo>> GetActiveSessionsAsync(Guid userId)
    {
        try
        {
            if (!_userSessions.TryGetValue(userId, out var sessions))
            {
                return new List<UserSessionInfo>();
            }

            // Nettoyer les sessions expirées
            await CleanupExpiredSessionsAsync(userId);

            lock (sessions)
            {
                return sessions.Select(session => new UserSessionInfo(
                    session.SessionId,
                    session.DeviceInfo,
                    session.IpAddress,
                    session.Location,
                    session.CreatedAt,
                    session.LastActivityAt,
                    false // IsCurrentSession sera déterminé par le contrôleur
                )).ToList();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des sessions pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> RevokeSessionAsync(Guid userId, string sessionId)
    {
        try
        {
            if (!_userSessions.TryGetValue(userId, out var sessions))
            {
                return false;
            }

            UserSessionData? sessionToRevoke = null;

            lock (sessions)
            {
                sessionToRevoke = sessions.FirstOrDefault(s => s.SessionId == sessionId);
                if (sessionToRevoke != null)
                {
                    sessions.Remove(sessionToRevoke);
                }
            }

            if (sessionToRevoke != null)
            {
                // Révoquer le token associé
                await _jwtTokenService.RevokeTokenAsync(sessionToRevoke.JwtToken);

                // Si c'était la dernière session, supprimer l'entrée de l'utilisateur
                if (sessions.Count == 0)
                {
                    _userSessions.TryRemove(userId, out _);
                }

                _logger.LogInformation("Session {SessionId} révoquée pour l'utilisateur {UserId}", sessionId, userId);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation de la session {SessionId} pour l'utilisateur {UserId}", sessionId, userId);
            throw;
        }
    }

    public async Task RevokeAllUserSessionsAsync(Guid userId)
    {
        try
        {
            if (_userSessions.TryGetValue(userId, out var sessions))
            {
                // Révoquer tous les tokens
                foreach (var session in sessions)
                {
                    await _jwtTokenService.RevokeTokenAsync(session.JwtToken);
                }

                // Supprimer toutes les sessions
                _userSessions.TryRemove(userId, out _);

                _logger.LogInformation("Toutes les sessions révoquées pour l'utilisateur {UserId}", userId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation de toutes les sessions pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task CleanupExpiredSessionsAsync()
    {
        try
        {
            var expiredSessionsCount = 0;
            var cutoff = DateTime.UtcNow.AddDays(-30); // Sessions inactives depuis plus de 30 jours

            var usersToClean = _userSessions.Keys.ToList();
            
            foreach (var userId in usersToClean)
            {
                expiredSessionsCount += await CleanupExpiredSessionsAsync(userId, cutoff);
            }

            if (expiredSessionsCount > 0)
            {
                _logger.LogInformation("Nettoyage de {Count} sessions expirées", expiredSessionsCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des sessions expirées");
        }
    }

    /// <summary>
    /// Nettoie les sessions expirées pour un utilisateur spécifique
    /// </summary>
    private async Task<int> CleanupExpiredSessionsAsync(Guid userId, DateTime? cutoff = null)
    {
        var cleanupCutoff = cutoff ?? DateTime.UtcNow.AddDays(-30);
        var cleanedCount = 0;

        if (_userSessions.TryGetValue(userId, out var sessions))
        {
            List<UserSessionData> expiredSessions;

            lock (sessions)
            {
                expiredSessions = sessions.Where(s => s.LastActivityAt < cleanupCutoff).ToList();
                foreach (var expiredSession in expiredSessions)
                {
                    sessions.Remove(expiredSession);
                }
                cleanedCount = expiredSessions.Count;
            }

            // Révoquer les tokens des sessions expirées
            foreach (var expiredSession in expiredSessions)
            {
                await _jwtTokenService.RevokeTokenAsync(expiredSession.JwtToken);
            }

            // Si plus de sessions, supprimer l'entrée utilisateur
            if (sessions.Count == 0)
            {
                _userSessions.TryRemove(userId, out _);
            }
        }

        return cleanedCount;
    }

    /// <summary>
    /// Extrait les informations du device à partir du User-Agent
    /// </summary>
    private string ExtractDeviceInfo(string userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
        {
            return "Appareil inconnu";
        }

        try
        {
            // Logique simple d'extraction (en production, utiliser une librairie spécialisée)
            if (userAgent.Contains("Mobile"))
            {
                if (userAgent.Contains("iPhone"))
                    return "iPhone";
                if (userAgent.Contains("Android"))
                    return "Android Mobile";
                return "Mobile";
            }

            if (userAgent.Contains("iPad"))
                return "iPad";

            if (userAgent.Contains("Chrome"))
                return "Chrome Desktop";
            if (userAgent.Contains("Firefox"))
                return "Firefox Desktop";
            if (userAgent.Contains("Safari") && !userAgent.Contains("Chrome"))
                return "Safari Desktop";
            if (userAgent.Contains("Edge"))
                return "Edge Desktop";

            return "Navigateur Desktop";
        }
        catch
        {
            return "Appareil inconnu";
        }
    }
}
