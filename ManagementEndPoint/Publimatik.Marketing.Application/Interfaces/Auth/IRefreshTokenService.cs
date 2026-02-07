namespace Publimatik.Marketing.Application.Interfaces.Auth;

/// <summary>
/// Interface pour la gestion des refresh tokens
/// </summary>
public interface IRefreshTokenService
{
    /// <summary>
    /// Génère un nouveau refresh token
    /// </summary>
    string GenerateRefreshToken();

    /// <summary>
    /// Valide un refresh token
    /// </summary>
    Task<bool> ValidateRefreshTokenAsync(Guid userId, string refreshToken);

    /// <summary>
    /// Met à jour le refresh token d'un utilisateur
    /// </summary>
    Task UpdateUserRefreshTokenAsync(Guid userId, string refreshToken, DateTime expiry);

    /// <summary>
    /// Révoque un refresh token
    /// </summary>
    Task RevokeRefreshTokenAsync(Guid userId);
}
