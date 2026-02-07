using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces.Auth;
using Publimatik.Marketing.Domain.Entities;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Publimatik.Marketing.Application.Services.Auth;

/// <summary>
/// Service de gestion des tokens de vérification
/// </summary>
public class VerificationTokenService : IVerificationTokenService
{
    private readonly ILogger<VerificationTokenService> _logger;

    // Caches pour les tokens (en production, utiliser Redis)
    private static readonly ConcurrentDictionary<string, (Guid UserId, DateTime Expiry, TokenType Type)> _verificationTokens = new();

    private enum TokenType
    {
        EmailVerification,
        PasswordReset
    }

    public VerificationTokenService(ILogger<VerificationTokenService> logger)
    {
        _logger = logger;
    }

    public async Task<string> GenerateEmailVerificationTokenAsync(Guid userId)
    {
        try
        {
            var token = GenerateSecureToken();
            var expiry = DateTime.UtcNow.AddDays(3); // Valide 3 jours

            _verificationTokens[token] = (userId, expiry, TokenType.EmailVerification);

            // Nettoyer les anciens tokens
            await CleanupExpiredTokensAsync();

            _logger.LogDebug("Token de vérification email généré pour l'utilisateur {UserId}", userId);
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération du token de vérification email pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public Task<Guid?> ValidateEmailVerificationTokenAsync(string token)
    {
        try
        {
            if (string.IsNullOrEmpty(token))
            {
                return Task.FromResult<Guid?>(null);
            }

            if (!_verificationTokens.TryGetValue(token, out var tokenData))
            {
                _logger.LogWarning("Token de vérification email invalide");
                return Task.FromResult<Guid?>(null);
            }

            if (tokenData.Type != TokenType.EmailVerification)
            {
                _logger.LogWarning("Type de token incorrect pour la vérification email");
                return Task.FromResult<Guid?>(null);
            }

            if (tokenData.Expiry < DateTime.UtcNow)
            {
                _verificationTokens.TryRemove(token, out _);
                _logger.LogWarning("Token de vérification email expiré");
                return Task.FromResult<Guid?>(null);
            }

            // Supprimer le token utilisé
            _verificationTokens.TryRemove(token, out _);

            _logger.LogDebug("Token de vérification email validé avec succès pour l'utilisateur {UserId}", tokenData.UserId);
            return Task.FromResult<Guid?>(tokenData.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du token de vérification email");
            return Task.FromResult<Guid?>(null);
        }
    }

    public async Task<string> GeneratePasswordResetTokenAsync(Guid userId)
    {
        try
        {
            var token = GenerateSecureToken();
            var expiry = DateTime.UtcNow.AddHours(1); // Valide 1 heure

            _verificationTokens[token] = (userId, expiry, TokenType.PasswordReset);

            // Nettoyer les anciens tokens
            await CleanupExpiredTokensAsync();

            _logger.LogDebug("Token de réinitialisation de mot de passe généré pour l'utilisateur {UserId}", userId);
            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération du token de réinitialisation pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public Task<Guid?> ValidatePasswordResetTokenAsync(string token)
    {
        try
        {
            if (string.IsNullOrEmpty(token))
            {
                return Task.FromResult<Guid?>(null);
            }

            if (!_verificationTokens.TryGetValue(token, out var tokenData))
            {
                _logger.LogWarning("Token de réinitialisation de mot de passe invalide");
                return Task.FromResult<Guid?>(null);
            }

            if (tokenData.Type != TokenType.PasswordReset)
            {
                _logger.LogWarning("Type de token incorrect pour la réinitialisation de mot de passe");
                return Task.FromResult<Guid?>(null);
            }

            if (tokenData.Expiry < DateTime.UtcNow)
            {
                _verificationTokens.TryRemove(token, out _);
                _logger.LogWarning("Token de réinitialisation de mot de passe expiré");
                return Task.FromResult<Guid?>(null);
            }

            // Supprimer le token utilisé
            _verificationTokens.TryRemove(token, out _);

            _logger.LogDebug("Token de réinitialisation validé avec succès pour l'utilisateur {UserId}", tokenData.UserId);
            return Task.FromResult<Guid?>(tokenData.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du token de réinitialisation");
            return Task.FromResult<Guid?>(null);
        }
    }

    public Task RevokeVerificationTokenAsync(string token)
    {
        try
        {
            if (!string.IsNullOrEmpty(token))
            {
                _verificationTokens.TryRemove(token, out _);
                _logger.LogDebug("Token de vérification révoqué");
            }
            
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation du token de vérification");
            throw;
        }
    }

    /// <summary>
    /// Génère un token cryptographiquement sécurisé
    /// </summary>
    private string GenerateSecureToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber)
            .Replace("/", "_")
            .Replace("+", "-")
            .Replace("=", "")
            .Substring(0, 24);
    }

    /// <summary>
    /// Nettoie les tokens expirés
    /// </summary>
    private Task CleanupExpiredTokensAsync()
    {
        try
        {
            var now = DateTime.UtcNow;
            var expiredTokens = _verificationTokens
                .Where(kvp => kvp.Value.Expiry < now)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var expiredToken in expiredTokens)
            {
                _verificationTokens.TryRemove(expiredToken, out _);
            }

            if (expiredTokens.Count > 0)
            {
                _logger.LogDebug("Nettoyage de {Count} tokens expirés", expiredTokens.Count);
            }

            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des tokens expirés");
            return Task.CompletedTask;
        }
    }
}
