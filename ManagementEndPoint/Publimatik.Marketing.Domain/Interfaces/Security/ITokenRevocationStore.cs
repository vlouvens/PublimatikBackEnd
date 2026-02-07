using System;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Domain.Interfaces.Security;

/// <summary>
/// Abstraction pour persister l'état de révocation des JWT (tokens & JTIs).
/// ✅ CORRECTEMENT PLACÉE dans Domain selon Clean Architecture
/// </summary>
public interface ITokenRevocationStore
{
    /// <summary>
    /// Ajoute un token révoqué de manière sécurisée
    /// </summary>
    Task AddRevokedTokenAsync(string token, string? jti, Guid? userId, DateTime? expiresAtUtc);
    
    /// <summary>
    /// Vérifie si un token est révoqué
    /// </summary>
    Task<bool> IsTokenRevokedAsync(string token);
    
    /// <summary>
    /// Vérifie si un JTI est révoqué
    /// </summary>
    Task<bool> IsJtiRevokedAsync(string jti);
    
    /// <summary>
    /// Révoque tous les tokens d'un utilisateur
    /// </summary>
    Task RevokeAllUserTokensAsync(Guid userId);
}
