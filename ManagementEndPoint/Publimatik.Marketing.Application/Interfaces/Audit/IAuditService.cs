namespace Publimatik.Marketing.Application.Interfaces.Audit;

/// <summary>
/// Interface pour le service d'audit des actions utilisateur
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Enregistre une action d'audit pour la création d'un utilisateur
    /// </summary>
    Task LogUserCreatedAsync(Guid userId, string email, string? ipAddress, string? userAgent);

    /// <summary>
    /// Enregistre une action d'audit pour la connexion d'un utilisateur
    /// </summary>
    Task LogUserLoginAsync(Guid userId, string email, string? ipAddress, string? userAgent, bool success);

    /// <summary>
    /// Enregistre une action d'audit pour la déconnexion d'un utilisateur
    /// </summary>
    Task LogUserLogoutAsync(Guid userId, string email, string? ipAddress, string? userAgent);

    /// <summary>
    /// Enregistre une action d'audit pour l'échec de connexion
    /// </summary>
    Task LogLoginFailureAsync(string email, string? ipAddress, string? userAgent, string reason);

    /// <summary>
    /// Enregistre une action d'audit pour la réinitialisation de mot de passe
    /// </summary>
    Task LogPasswordResetAsync(Guid userId, string email, string? ipAddress, string? userAgent);

    /// <summary>
    /// Enregistre une action d'audit pour la vérification d'email
    /// </summary>
    Task LogEmailVerifiedAsync(Guid userId, string email, string? ipAddress, string? userAgent);

    /// <summary>
    /// Enregistre une action d'audit générique
    /// </summary>
    Task LogActionAsync(string action, Guid? userId, string? details, string? ipAddress, string? userAgent);
}
