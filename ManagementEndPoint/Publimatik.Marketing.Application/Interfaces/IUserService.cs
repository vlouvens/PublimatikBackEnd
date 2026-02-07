using Publimatik.Marketing.Application.DTOs.Users;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface de service de gestion des utilisateurs
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Enregistre un nouvel utilisateur
    /// </summary>
    Task<UserDto> CreateUserAsync(CreateUserRequest request);

    /// <summary>
    /// Récupère un utilisateur par son ID
    /// </summary>
    Task<UserDto> GetUserByIdAsync(Guid userId);

    /// <summary>
    /// Récupère le profil d'un utilisateur
    /// </summary>
    Task<UserProfileDto> GetUserProfileAsync(Guid userId);

    /// <summary>
    /// Met à jour un utilisateur
    /// </summary>
    Task<UserProfileDto> UpdateUserAsync(Guid userId, UpdateUserRequest request);

    /// <summary>
    /// Supprime un utilisateur (soft delete)
    /// </summary>
    Task<bool> DeleteUserAsync(Guid userId);

    /// <summary>
    /// Change le mot de passe d'un utilisateur
    /// </summary>
    Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request);

    /// <summary>
    /// Met à jour le rôle d'un utilisateur
    /// </summary>
    Task<bool> UpdateUserRoleAsync(Guid userId, string newRole);

    /// <summary>
    /// Récupère les statistiques d'un utilisateur
    /// </summary>
    Task<UserStatsDto> GetUserStatsAsync(Guid userId);

    /// <summary>
    /// Recherche des utilisateurs par terme de recherche
    /// </summary>
    Task<List<UserDto>> SearchUsersAsync(string searchTerm, int maxResults = 20);
}