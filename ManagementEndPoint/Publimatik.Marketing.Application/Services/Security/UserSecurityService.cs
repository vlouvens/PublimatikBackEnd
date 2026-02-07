using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces.Security;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Security;

/// <summary>
/// Service de sécurité pour la gestion des utilisateurs
/// </summary>
public class UserSecurityService : IUserSecurityService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<UserSecurityService> _logger;
    
    private const int MaxFailedLoginAttempts = 5;
    private const int LockoutDurationMinutes = 30;

    // Hiérarchie des rôles (plus le nombre est élevé, plus le rôle est puissant)
    private static readonly Dictionary<string, int> RoleHierarchy = new()
    {
        { "User", 1 },
        { "Admin", 2 },
        { "SuperAdmin", 3 }
    };

    public UserSecurityService(IUserRepository userRepository, ILogger<UserSecurityService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<bool> CanModifyUserAsync(Guid currentUserId, Guid targetUserId, string currentUserRole)
    {
        // Un utilisateur peut toujours modifier son propre profil
        if (currentUserId == targetUserId)
            return true;

        // Seuls les admins et super admins peuvent modifier d'autres utilisateurs
        if (!IsAdminRole(currentUserRole))
            return false;

        // Un Super Admin peut modifier n'importe qui
        if (currentUserRole == "SuperAdmin")
            return true;

        // Un Admin ne peut pas modifier un autre Admin ou Super Admin
        if (currentUserRole == "Admin")
        {
            var targetUser = await _userRepository.GetByIdAsync(targetUserId);
            if (targetUser == null)
                return false;

            return !IsAdminRole(targetUser.Role);
        }

        return false;
    }

    public bool CanAssignRole(string currentUserRole, string targetRole)
    {
        if (!RoleHierarchy.ContainsKey(currentUserRole) || !RoleHierarchy.ContainsKey(targetRole))
            return false;

        // Un utilisateur ne peut assigner que des rôles de niveau inférieur ou égal au sien
        return RoleHierarchy[currentUserRole] >= RoleHierarchy[targetRole];
    }

    public bool IsUserLocked(Domain.Entities.User user)
    {
        if (!user.IsLocked)
            return false;

        // Vérifier si le verrouillage temporaire a expiré
        if (user.LockedUntil.HasValue && user.LockedUntil.Value <= DateTime.UtcNow)
        {
            // Le verrouillage a expiré, mais nous ne le déverrouillons pas ici
            // pour éviter les modifications non intentionnelles
            return false;
        }

        return true;
    }

    public async Task<bool> IncrementFailedLoginAttemptsAsync(Guid userId)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
                return false;

            user.FailedLoginAttempts++;
            user.UpdatedAt = DateTime.UtcNow;

            // Verrouiller l'utilisateur si trop de tentatives échouées
            if (user.FailedLoginAttempts >= MaxFailedLoginAttempts)
            {
                user.IsLocked = true;
                user.LockedAt = DateTime.UtcNow;
                user.LockedUntil = DateTime.UtcNow.AddMinutes(LockoutDurationMinutes);
                user.LockReason = $"Trop de tentatives de connexion échouées ({user.FailedLoginAttempts})";

                _logger.LogWarning("Utilisateur {UserId} verrouillé après {Attempts} tentatives échouées", 
                    userId, user.FailedLoginAttempts);

                await _userRepository.UpdateAsync(user);
                return true; // L'utilisateur a été verrouillé
            }

            await _userRepository.UpdateAsync(user);
            return false; // L'utilisateur n'a pas été verrouillé
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'incrémentation des tentatives échouées pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task ResetFailedLoginAttemptsAsync(Guid userId)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
                return;

            if (user.FailedLoginAttempts > 0 || user.IsLocked)
            {
                user.FailedLoginAttempts = 0;
                user.IsLocked = false;
                user.LockedAt = null;
                user.LockedUntil = null;
                user.LockReason = null;
                user.UpdatedAt = DateTime.UtcNow;

                await _userRepository.UpdateAsync(user);
                
                _logger.LogInformation("Tentatives de connexion échouées réinitialisées pour l'utilisateur {UserId}", userId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la réinitialisation des tentatives échouées pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public string GenerateSecurityStamp()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[32];
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }

    private static bool IsAdminRole(string role)
    {
        return role == "Admin" || role == "SuperAdmin";
    }
}
