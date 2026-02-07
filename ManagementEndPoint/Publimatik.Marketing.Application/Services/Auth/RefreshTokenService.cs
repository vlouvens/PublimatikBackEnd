using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces.Auth;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Security.Cryptography;

namespace Publimatik.Marketing.Application.Services.Auth;

/// <summary>
/// Service de gestion des refresh tokens
/// </summary>
public class RefreshTokenService : IRefreshTokenService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<RefreshTokenService> _logger;

    public RefreshTokenService(IUserRepository userRepository, ILogger<RefreshTokenService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public string GenerateRefreshToken()
    {
        try
        {
            var randomNumber = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération du refresh token");
            throw;
        }
    }

    public async Task<bool> ValidateRefreshTokenAsync(Guid userId, string refreshToken)
    {
        try
        {
            if (string.IsNullOrEmpty(refreshToken))
            {
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                _logger.LogWarning("Validation de refresh token échouée - utilisateur {UserId} introuvable", userId);
                return false;
            }

            // Vérifier si l'utilisateur est verrouillé
            if (user.IsLocked || (user.LockedUntil.HasValue && user.LockedUntil > DateTime.UtcNow))
            {
                _logger.LogWarning("Validation de refresh token échouée - utilisateur {UserId} verrouillé", userId);
                return false;
            }

            // Vérifier le refresh token
            var providedHash = refreshToken;
            if (user.RefreshToken != providedHash)
            {
                _logger.LogWarning("Refresh token invalide pour l'utilisateur {UserId}", userId);
                return false;
            }

            // Vérifier l'expiration
            if (user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            {
                _logger.LogWarning("Refresh token expiré pour l'utilisateur {UserId}", userId);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du refresh token pour l'utilisateur {UserId}", userId);
            return false;
        }
    }

    public async Task UpdateUserRefreshTokenAsync(Guid userId, string refreshToken, DateTime expiry)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = expiry;
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);

            _logger.LogDebug("Refresh token mis à jour pour l'utilisateur {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du refresh token pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task RevokeRefreshTokenAsync(Guid userId)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                _logger.LogWarning("Tentative de révocation de refresh token pour un utilisateur inexistant {UserId}", userId);
                return;
            }

            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddMinutes(-1); // Expirer immédiatement
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);

            _logger.LogInformation("Refresh token révoqué pour l'utilisateur {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation du refresh token pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    private static string Hash(string token)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(bytes);
    }
}
