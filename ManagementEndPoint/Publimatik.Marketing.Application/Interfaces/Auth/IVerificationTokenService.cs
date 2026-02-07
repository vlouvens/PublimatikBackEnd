namespace Publimatik.Marketing.Application.Interfaces.Auth;

/// <summary>
/// Interface pour la gestion des tokens de vérification (email, reset password)
/// </summary>
public interface IVerificationTokenService
{
    /// <summary>
    /// Génère un token de vérification email
    /// </summary>
    Task<string> GenerateEmailVerificationTokenAsync(Guid userId);

    /// <summary>
    /// Valide un token de vérification email
    /// </summary>
    Task<Guid?> ValidateEmailVerificationTokenAsync(string token);

    /// <summary>
    /// Génère un token de réinitialisation de mot de passe
    /// </summary>
    Task<string> GeneratePasswordResetTokenAsync(Guid userId);

    /// <summary>
    /// Valide un token de réinitialisation de mot de passe
    /// </summary>
    Task<Guid?> ValidatePasswordResetTokenAsync(string token);

    /// <summary>
    /// Révoque un token de vérification
    /// </summary>
    Task RevokeVerificationTokenAsync(string token);
}
