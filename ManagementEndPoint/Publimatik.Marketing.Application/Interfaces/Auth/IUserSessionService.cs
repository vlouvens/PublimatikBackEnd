using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.Interfaces.Auth;

/// <summary>
/// Interface pour la gestion des sessions utilisateur
/// </summary>
public interface IUserSessionService
{
    /// <summary>
    /// Crée une nouvelle session utilisateur
    /// </summary>
    Task<string> CreateSessionAsync(Guid userId, string jwtToken, string userAgent, string ipAddress);

    /// <summary>
    /// Met à jour une session existante
    /// </summary>
    Task UpdateSessionAsync(Guid userId, string sessionId, string newToken, string ipAddress);

    /// <summary>
    /// Récupère les sessions actives d'un utilisateur
    /// </summary>
    Task<List<UserSessionInfo>> GetActiveSessionsAsync(Guid userId);

    /// <summary>
    /// Révoque une session spécifique
    /// </summary>
    Task<bool> RevokeSessionAsync(Guid userId, string sessionId);

    /// <summary>
    /// Révoque toutes les sessions d'un utilisateur
    /// </summary>
    Task RevokeAllUserSessionsAsync(Guid userId);

    /// <summary>
    /// Nettoie les sessions expirées
    /// </summary>
    Task CleanupExpiredSessionsAsync();
}

/// <summary>
/// Informations de session utilisateur
/// </summary>
public record UserSessionInfo(
    string SessionId,
    string DeviceInfo,
    string IpAddress,
    string Location,
    DateTime CreatedAt,
    DateTime LastActivityAt,
    bool IsCurrentSession
);
