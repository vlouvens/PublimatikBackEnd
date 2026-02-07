namespace Publimatik.Marketing.Application.Interfaces.Auth;

/// <summary>
/// Interface pour la limitation du taux de requêtes (rate limiting)
/// </summary>
public interface IRateLimitingService
{
    /// <summary>
    /// Vérifie si une requête est autorisée selon les limites définies
    /// </summary>
    Task<bool> IsRequestAllowedAsync(string key, string clientIp, int maxAttempts = 5, TimeSpan? window = null);

    /// <summary>
    /// Incrémente le compteur pour une clé donnée
    /// </summary>
    Task IncrementAttemptAsync(string key, string clientIp);

    /// <summary>
    /// Remet à zéro les tentatives pour une clé donnée
    /// </summary>
    Task ResetAttemptsAsync(string key, string clientIp);

    /// <summary>
    /// Vérifie les limites pour l'envoi d'emails
    /// </summary>
    Task<bool> CheckEmailRateLimitAsync(string email, string clientIp);

    /// <summary>
    /// Vérifie les limites pour les tentatives de connexion
    /// </summary>
    Task<bool> CheckLoginRateLimitAsync(string email, string clientIp);
}
