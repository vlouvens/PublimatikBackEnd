using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Domain.Interfaces.Security; // ✅ Référence Domain au lieu d'Application
using Publimatik.Marketing.Domain.Entities.Security;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Stores;

/// <summary>
/// Implémentation Entity Framework du store de révocation de tokens.
/// ✅ CORRECTEMENT PLACÉE dans la couche Infrastructure
/// Responsable de la persistance sécurisée des tokens révoqués avec optimisations de performance.
/// </summary>
public class EfTokenRevocationStore : ITokenRevocationStore
{
    private readonly PublimatikDbContext _context;
    private readonly ILogger<EfTokenRevocationStore> _logger;

    public EfTokenRevocationStore(
        PublimatikDbContext context,
        ILogger<EfTokenRevocationStore> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ajoute un token révoqué de manière sécurisée
    /// </summary>
    public async Task AddRevokedTokenAsync(string token, string? jti, Guid? userId, DateTime? expiresAtUtc)
    {
        try
        {
            var tokenHash = HashToken(token);

            // Vérifier si le token existe déjà pour éviter les doublons
            var exists = await _context.TokenRevocationEntries
                .AnyAsync(e => e.TokenHash == tokenHash);

            if (!exists)
            {
                var entry = new TokenRevocationEntry
                {
                    Id = Guid.NewGuid(),
                    TokenHash = tokenHash,
                    Jti = jti,
                    UserId = userId,
                    ExpiresAtUtc = expiresAtUtc,
                    RevokedAtUtc = DateTime.UtcNow,
                    Reason = "reason not provided" // TODO: Ajouter un paramètre pour la raison si nécessaire
                };

                _context.TokenRevocationEntries.Add(entry);
                await _context.SaveChangesAsync();

                _logger.LogInformation("✅ Token révoqué et sauvegardé: JTI={Jti}, UserId={UserId}",
                    jti, userId);
            }
            else
            {
                _logger.LogDebug("ℹ️ Token déjà révoqué: JTI={Jti}", jti);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la sauvegarde du token révoqué: JTI={Jti}", jti);
            throw;
        }
    }

    /// <summary>
    /// Vérifie si un token est révoqué avec nettoyage automatique
    /// </summary>
    public async Task<bool> IsTokenRevokedAsync(string token)
    {
        try
        {
            // Nettoyage automatique des tokens expirés
            await PurgeExpiredTokensAsync();

            var tokenHash = HashToken(token);

            var isRevoked = await _context.TokenRevocationEntries
                .AnyAsync(e => e.TokenHash == tokenHash);

            _logger.LogDebug("🔍 Vérification token: Hash={TokenHash}, Révoqué={IsRevoked}",
                tokenHash[..8] + "...", isRevoked);

            return isRevoked;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la vérification du token");
            // En cas d'erreur, considérer le token comme révoqué pour la sécurité
            return true;
        }
    }

    /// <summary>
    /// Vérifie si un JTI est révoqué
    /// </summary>
    public async Task<bool> IsJtiRevokedAsync(string jti)
    {
        try
        {
            await PurgeExpiredTokensAsync();

            var isRevoked = await _context.TokenRevocationEntries
                .AnyAsync(e => e.Jti == jti);

            _logger.LogDebug("🔍 Vérification JTI: {Jti}, Révoqué={IsRevoked}", jti, isRevoked);

            return isRevoked;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la vérification du JTI: {Jti}", jti);
            return true;
        }
    }

    /// <summary>
    /// Révoque tous les tokens d'un utilisateur
    /// </summary>
    public async Task RevokeAllUserTokensAsync(Guid userId)
    {
        try
        {
            // Marquer symboliquement la révocation générale pour l'utilisateur
            var userRevocationEntry = new TokenRevocationEntry
            {
                Id = Guid.NewGuid(),
                TokenHash = $"USER_REVOCATION:{userId}:{DateTime.UtcNow.Ticks}",
                UserId = userId,
                RevokedAtUtc = DateTime.UtcNow,
                Reason = "user-wide-revocation",
                // Pas d'expiration pour les révocations générales
                ExpiresAtUtc = null
            };

            _context.TokenRevocationEntries.Add(userRevocationEntry);
            await _context.SaveChangesAsync();

            _logger.LogWarning("⚠️ Tous les tokens de l'utilisateur {UserId} ont été révoqués", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la révocation des tokens utilisateur: {UserId}", userId);
            throw;
        }
    }

    /// <summary>
    /// Nettoie automatiquement les tokens expirés pour optimiser les performances
    /// </summary>
    private async Task PurgeExpiredTokensAsync()
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddHours(-1); // Marge de sécurité d'1 heure

            var expiredTokens = await _context.TokenRevocationEntries
                .Where(e => e.ExpiresAtUtc != null && e.ExpiresAtUtc < cutoffDate)
                .Take(100) // Limiter pour éviter de surcharger la DB
                .ToListAsync();

            if (expiredTokens.Any())
            {
                _context.TokenRevocationEntries.RemoveRange(expiredTokens);
                await _context.SaveChangesAsync();

                _logger.LogDebug("🧹 Nettoyage automatique: {Count} tokens expirés supprimés",
                    expiredTokens.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors du nettoyage des tokens expirés");
            // Ne pas faire échouer l'opération principale en cas d'erreur de nettoyage
        }
    }

    /// <summary>
    /// Nettoyage manuel pour la maintenance (optionnel)
    /// </summary>
    public async Task<int> PurgeExpiredTokensManualAsync()
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddMinutes(-30);

            var expiredTokens = await _context.TokenRevocationEntries
                .Where(e => e.ExpiresAtUtc != null && e.ExpiresAtUtc < cutoffDate)
                .ToListAsync();

            if (expiredTokens.Any())
            {
                _context.TokenRevocationEntries.RemoveRange(expiredTokens);
                await _context.SaveChangesAsync();

                _logger.LogInformation("🧹 Nettoyage manuel terminé: {Count} tokens expirés supprimés",
                    expiredTokens.Count);

                return expiredTokens.Count;
            }

            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors du nettoyage manuel");
            throw;
        }
    }

    /// <summary>
    /// Obtient les statistiques du store pour le monitoring
    /// </summary>
    public async Task<TokenRevocationStoreStats> GetStatsAsync()
    {
        try
        {
            var now = DateTime.UtcNow;

            var stats = new TokenRevocationStoreStats
            {
                TotalRevokedTokens = await _context.TokenRevocationEntries.CountAsync(),
                ExpiredTokens = await _context.TokenRevocationEntries
                    .CountAsync(e => e.ExpiresAtUtc != null && e.ExpiresAtUtc < now),
                UserRevocations = await _context.TokenRevocationEntries
                    .CountAsync(e => e.Reason == "user-wide-revocation"),
                LastCleanup = now,
                ActiveRevocations = await _context.TokenRevocationEntries
                    .CountAsync(e => e.ExpiresAtUtc == null || e.ExpiresAtUtc > now)
            };

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la récupération des statistiques");
            throw;
        }
    }
    
    /// <summary>
    /// Hash sécurisé des tokens pour éviter le stockage en clair
    /// </summary>
    private static string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(bytes);
    }
}

/// <summary>
/// Statistiques du store de révocation pour le monitoring
/// </summary>
public class TokenRevocationStoreStats
{
    public int TotalRevokedTokens { get; set; }
    public int ExpiredTokens { get; set; }
    public int UserRevocations { get; set; }
    public int ActiveRevocations { get; set; }
    public DateTime LastCleanup { get; set; }
}
