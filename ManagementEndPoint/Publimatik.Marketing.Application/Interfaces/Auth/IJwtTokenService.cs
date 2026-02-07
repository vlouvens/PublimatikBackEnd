namespace Publimatik.Marketing.Application.Interfaces.Auth;

/// <summary>
/// Interface pour la gestion des tokens JWT
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Génère un token JWT pour un utilisateur
    /// </summary>
    string GenerateJwtToken(Guid userId, string email, string name, string role);

    /// <summary>
    /// Valide un token JWT
    /// </summary>
    Task<bool> ValidateTokenAsync(string token);

    /// <summary>
    /// Extrait les claims d'un token JWT
    /// </summary>
    Dictionary<string, string> ExtractClaimsFromToken(string token);

    /// <summary>
    /// Révoque un token
    /// </summary>
    Task RevokeTokenAsync(string token);

    /// <summary>
    /// Révoque tous les tokens d'un utilisateur
    /// </summary>
    Task RevokeAllUserTokensAsync(Guid userId);
}
