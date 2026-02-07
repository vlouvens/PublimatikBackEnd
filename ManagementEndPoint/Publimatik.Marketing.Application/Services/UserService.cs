using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Users;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Interfaces.Security;
using Publimatik.Marketing.Application.Interfaces.Validation;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion des utilisateurs - Application Layer
/// Refactorisé selon les principes SOLID avec séparation des responsabilités
/// </summary>
public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly IUserSecurityService _userSecurityService;
    private readonly IUserValidationService _userValidationService;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IUserRepository userRepository,
        IPasswordHashingService passwordHashingService,
        IUserSecurityService userSecurityService,
        IUserValidationService userValidationService,
        ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _passwordHashingService = passwordHashingService;
        _userSecurityService = userSecurityService;
        _userValidationService = userValidationService;
        _logger = logger;
    }

    public async Task<UserDto> GetUserByIdAsync(Guid userId)
    {
        try
        {
            // Validation des paramètres d'entrée
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                _logger.LogWarning("Tentative d'accès à un utilisateur inexistant: {UserId}", userId);
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            // Vérification de la sécurité - utilisateur supprimé
            if (user.IsDeleted)
            {
                _logger.LogWarning("Tentative d'accès à un utilisateur supprimé: {UserId}", userId);
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            return MapToUserDto(user);
        }
        catch (ArgumentException)
        {
            throw; // Relancer sans wrapper
        }
        catch (KeyNotFoundException)
        {
            throw; // Relancer sans wrapper
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'utilisateur {UserId}", userId);
            throw new InvalidOperationException("Erreur lors de la récupération de l'utilisateur", ex);
        }
    }

    /// <summary>
    /// Enregistre un nouvel utilisateur avec les meilleures pratiques de sécurité
    /// </summary>
    /// <param name="request">Données de création de l'utilisateur</param>
    /// <returns>L'utilisateur créé</returns>
    public async Task<UserDto> CreateUserAsync(CreateUserRequest request)
    {
        try
        {
            // Validation des paramètres d'entrée
            ArgumentNullException.ThrowIfNull(request, nameof(request));

            _logger.LogInformation("Début de l'enregistrement d'un nouvel utilisateur avec l'email {Email}", request.Email);

            // Validation complète des données d'entrée
            var validationResult = _userValidationService.ValidateCreateUserRequest(request);
            if (!validationResult.IsValid)
            {
                var errors = string.Join(", ", validationResult.Errors);
                _logger.LogWarning("Données d'enregistrement invalides pour {Email}: {Errors}", request.Email, errors);
                throw new ArgumentException($"Données d'enregistrement invalides: {errors}");
            }

            // Vérification de l'unicité de l'email
            var existingUser = await _userRepository.FirstOrDefaultAsync(u => 
                u.Email.ToLower() == request.Email.ToLowerInvariant() && !u.IsDeleted);
            if (existingUser != null)
            {
                _logger.LogWarning("Tentative d'enregistrement avec un email déjà existant: {Email}", request.Email);
                throw new InvalidOperationException("Un utilisateur avec cet email existe déjà");
            }

            // Validation de la robustesse du mot de passe
            var passwordValidation = _passwordHashingService.ValidatePasswordStrength(request.Password);
            if (!passwordValidation.IsValid)
            {
                var errors = string.Join(", ", passwordValidation.Errors);
                _logger.LogWarning("Mot de passe non conforme aux critères de sécurité pour {Email}: {Errors}", 
                    request.Email, errors);
                throw new ArgumentException($"Le mot de passe ne respecte pas les critères de sécurité: {errors}");
            }

            // Création de l'utilisateur avec sécurité renforcée
            var now = DateTime.UtcNow;
            var securityStamp = _userSecurityService.GenerateSecurityStamp();

            var newUser = new User
            {
                Id = Guid.NewGuid(),
                Name = request.Name?.Trim(),
                Email = request.Email.ToLowerInvariant().Trim(),
                Company = request.Company?.Trim(),
                Role = "User", // Rôle par défaut
                
                // Sécurité des mots de passe
                PasswordHash = _passwordHashingService.HashPassword(request.Password),
                SecurityStamp = securityStamp,
                LastPasswordChangeAt = now,
                MustChangePassword = false,
                
                // Vérification email
                IsEmailVerified = false,
                EmailVerificationToken = _userSecurityService.GenerateSecurityStamp(), // Token de vérification
                EmailVerificationTokenExpiresAt = now.AddHours(24), // Token valide 24h
                
                // Authentification à deux facteurs
                IsTwoFactorEnabled = false,
                
                // Verrouillage de compte - utiliser les propriétés existantes
                IsLocked = false,
                LockedAt = null,
                FailedLoginAttempts = 0,
                LockedUntil = null,
                
                // Dates de création et mise à jour
                CreatedAt = now,
                UpdatedAt = now,
                LastLoginAt = null,
                
                // État de suppression
                IsDeleted = false,
                DeletedAt = null,
                
                // Configuration par défaut
                ProfilePictureUrl = null,
                Language = "fr", // Langue par défaut
                TimeZone = "Europe/Paris" // Fuseau horaire par défaut
            };

            // Sauvegarde en base de données
            var createdUser = await _userRepository.AddAsync(newUser);

            // Log de sécurité simplifié (log standard)
            _logger.LogInformation(
                "Utilisateur créé avec succès: ID={UserId}, Email={Email}, Nom={Name}", 
                createdUser.Id, createdUser.Email, createdUser.Name);

            // TODO: Envoyer l'email de vérification (à implémenter avec un service d'email)
            // await _emailService.SendEmailVerificationAsync(createdUser.Email, createdUser.EmailVerificationToken);

            return MapToUserDto(createdUser);
        }
        catch (ArgumentException)
        {
            throw; // Relancer les exceptions d'arguments sans les wrapper
        }
        catch (InvalidOperationException)
        {
            throw; // Relancer les exceptions d'opération invalide sans les wrapper
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de l'enregistrement de l'utilisateur {Email}", request?.Email ?? "unknown");
            throw new InvalidOperationException("Erreur lors de l'enregistrement de l'utilisateur", ex);
        }
    }

    public async Task<UserProfileDto> GetUserProfileAsync(Guid userId)
    {
        try
        {
            // Validation des paramètres d'entrée
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                _logger.LogWarning("Tentative d'accès au profil d'un utilisateur inexistant ou supprimé: {UserId}", userId);
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            return MapToUserProfileDto(user);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du profil utilisateur {UserId}", userId);
            throw new InvalidOperationException("Erreur lors de la récupération du profil utilisateur", ex);
        }
    }

    public async Task<UserProfileDto> UpdateUserAsync(Guid userId, UpdateUserRequest request)
    {
        try
        {
            // Validation des paramètres d'entrée
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
            }

            ArgumentNullException.ThrowIfNull(request, nameof(request));

            // Validation des données de mise à jour
            var validationResult = _userValidationService.ValidateUpdateUserRequest(request);
            if (!validationResult.IsValid)
            {
                var errors = string.Join(", ", validationResult.Errors);
                throw new ArgumentException($"Données de mise à jour invalides: {errors}");
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            // Vérification du verrouillage
            if (_userSecurityService.IsUserLocked(user))
            {
                throw new InvalidOperationException("L'utilisateur est actuellement verrouillé");
            }

            // Mise à jour des champs
            var hasChanges = false;

            if (request.Name != null && request.Name != user.Name)
            {
                user.Name = request.Name;
                hasChanges = true;
            }

            if (request.Company != null && request.Company != user.Company)
            {
                user.Company = request.Company;
                hasChanges = true;
            }

            // if (request.ProfileImageUrl != null && request.ProfileImageUrl != user.ProfilePictureUrl)
            // {
            //     user.ProfilePictureUrl = request.ProfileImageUrl;
            //     hasChanges = true;
            // }

            if (hasChanges)
            {
                user.UpdatedAt = DateTime.UtcNow;
                user.SecurityStamp = _userSecurityService.GenerateSecurityStamp();

                await _userRepository.UpdateAsync(user);

                _logger.LogInformation("Utilisateur {UserId} mis à jour avec succès", userId);
            }

            return MapToUserProfileDto(user);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de l'utilisateur {UserId}", userId);
            throw new InvalidOperationException("Erreur lors de la mise à jour de l'utilisateur", ex);
        }
    }

    public async Task<bool> DeleteUserAsync(Guid userId)
    {
        try
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                return false;
            }

            // Soft delete pour préserver l'intégrité des données
            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
            user.SecurityStamp = _userSecurityService.GenerateSecurityStamp();

            await _userRepository.UpdateAsync(user);

            _logger.LogInformation("Utilisateur {UserId} supprimé (soft delete) avec succès", userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de l'utilisateur {UserId}", userId);
            throw new InvalidOperationException("Erreur lors de la suppression de l'utilisateur", ex);
        }
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        try
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
            }

            ArgumentNullException.ThrowIfNull(request, nameof(request));

            if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
            {
                throw new ArgumentException("Les mots de passe actuels et nouveaux sont obligatoires");
            }

            // Validation de la robustesse du nouveau mot de passe
            var passwordValidation = _passwordHashingService.ValidatePasswordStrength(request.NewPassword);
            if (!passwordValidation.IsValid)
            {
                var errors = string.Join(", ", passwordValidation.Errors);
                throw new ArgumentException($"Le nouveau mot de passe ne respecte pas les critères de sécurité: {errors}");
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                return false;
            }

            // Vérification du verrouillage
            if (_userSecurityService.IsUserLocked(user))
            {
                throw new InvalidOperationException("L'utilisateur est actuellement verrouillé");
            }

            // Vérifier l'ancien mot de passe
            if (!_passwordHashingService.VerifyPassword(request.CurrentPassword, user.PasswordHash))
            {
                // Incrémenter les tentatives échouées
                await _userSecurityService.IncrementFailedLoginAttemptsAsync(userId);
                throw new UnauthorizedAccessException("Mot de passe actuel incorrect");
            }

            // Hasher le nouveau mot de passe
            user.PasswordHash = _passwordHashingService.HashPassword(request.NewPassword);
            user.LastPasswordChangeAt = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
            user.SecurityStamp = _userSecurityService.GenerateSecurityStamp();
            user.MustChangePassword = false; // L'utilisateur a changé son mot de passe

            await _userRepository.UpdateAsync(user);

            // Réinitialiser les tentatives de connexion échouées après un changement de mot de passe réussi
            await _userSecurityService.ResetFailedLoginAttemptsAsync(userId);

            _logger.LogInformation("Mot de passe changé avec succès pour l'utilisateur {UserId}", userId);
            return true;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du changement de mot de passe pour l'utilisateur {UserId}", userId);
            throw new InvalidOperationException("Erreur lors du changement de mot de passe", ex);
        }
    }

    public async Task<bool> UpdateUserRoleAsync(Guid userId, string newRole)
    {
        try
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(newRole))
            {
                throw new ArgumentException("Le rôle ne peut pas être vide", nameof(newRole));
            }

            if (!_userValidationService.IsValidRole(newRole))
            {
                throw new ArgumentException($"Le rôle '{newRole}' n'est pas valide");
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                return false;
            }

            // Vérification du verrouillage
            if (_userSecurityService.IsUserLocked(user))
            {
                throw new InvalidOperationException("L'utilisateur est actuellement verrouillé");
            }

            if (user.Role == newRole)
            {
                return true; // Aucun changement nécessaire
            }

            user.Role = newRole;
            user.UpdatedAt = DateTime.UtcNow;
            user.SecurityStamp = _userSecurityService.GenerateSecurityStamp();

            await _userRepository.UpdateAsync(user);

            _logger.LogInformation("Rôle de l'utilisateur {UserId} changé de {OldRole} vers {NewRole}", 
                userId, user.Role, newRole);
            return true;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du changement de rôle pour l'utilisateur {UserId}", userId);
            throw new InvalidOperationException("Erreur lors du changement de rôle", ex);
        }
    }

    public async Task<UserStatsDto> GetUserStatsAsync(Guid userId)
    {
        try
        {
            // Validation de l'ID utilisateur
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
            }

            _logger.LogInformation("Calcul des statistiques pour l'utilisateur {UserId}", userId);

            // Vérification de l'existence de l'utilisateur (requête optimisée)
            var userExists = await _userRepository.ExistsAsync(u => u.Id == userId && !u.IsDeleted);
            if (!userExists)
            {
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé ou supprimé");
            }

            // Récupération des informations utilisateur de base
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            // Calcul sécurisé des statistiques
            var stats = await CalculateUserStatsAsync(user);

            _logger.LogInformation(
                "Statistiques calculées pour l'utilisateur {UserId}: {TotalPosts} posts total, {PublishedPosts} publiés, {DraftPosts} brouillons",
                userId, stats.TotalPosts, stats.PublishedPosts, stats.DraftPosts);

            return stats;
        }
        catch (ArgumentException)
        {
            throw; // Relancer les exceptions d'arguments sans les wrapper
        }
        catch (KeyNotFoundException)
        {
            throw; // Relancer les exceptions de clés introuvables sans les wrapper
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors du calcul des statistiques pour l'utilisateur {UserId}", userId);
            throw new InvalidOperationException($"Impossible de calculer les statistiques pour l'utilisateur {userId}", ex);
        }
    }

    public async Task<List<UserDto>> SearchUsersAsync(string searchTerm, int maxResults = 20)
    {
        try
        {
            // Validation des paramètres d'entrée
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                _logger.LogWarning("Tentative de recherche avec un terme vide ou null");
                return new List<UserDto>();
            }

            if (maxResults <= 0 || maxResults > 100) // Limitation de sécurité
            {
                maxResults = Math.Clamp(maxResults, 1, 100);
                _logger.LogInformation("Nombre de résultats ajusté à {MaxResults}", maxResults);
            }

            var searchTermLower = searchTerm.Trim().ToLowerInvariant();
            
            var users = await _userRepository.FindAsync(u => 
                !u.IsDeleted &&
                ((u.Name != null && u.Name.ToLower().Contains(searchTermLower)) || 
                 u.Email.ToLower().Contains(searchTermLower)));

            var filteredUsers = users
                .Take(maxResults)
                .Select(MapToUserDto)
                .ToList();

            _logger.LogInformation("Recherche d'utilisateurs avec le terme '{SearchTerm}' - {Count} résultats trouvés", 
                searchTerm, filteredUsers.Count);

            return filteredUsers;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche d'utilisateurs avec le terme {SearchTerm}", searchTerm);
            throw new InvalidOperationException("Erreur lors de la recherche d'utilisateurs", ex);
        }
    }

    #region Private Helper Methods

    /// <summary>
    /// Mappe une entité User vers un UserDto
    /// </summary>
    private static UserDto MapToUserDto(User user)
    {
        return new UserDto(
            user.Id,
            user.Name,
            user.Email,
            user.Company,
            user.Role,
            user.CreatedAt,
            user.UpdatedAt,
            user.LastLoginAt,
            user.IsDeleted
        );
    }

    /// <summary>
    /// Mappe une entité User vers un UserProfileDto
    /// </summary>
    private static UserProfileDto MapToUserProfileDto(User user)
    {
        return new UserProfileDto(
            user.Id,
            user.Name ?? string.Empty,
            user.Email,
            user.Company,
            user.Role,
            user.CreatedAt,
            user.UpdatedAt,
            user.LastLoginAt,
            user.IsTwoFactorEnabled,
            user.ProfilePictureUrl
        );
    }

    /// <summary>
    /// Calcule les statistiques d'un utilisateur de manière sécurisée
    /// </summary>
    private Task<UserStatsDto> CalculateUserStatsAsync(User user)
    {
        int publishedPosts = 0;
        int draftPosts = 0;
        int totalPostsCount = 0;

        try
        {
            // Utilisation de la navigation property si disponible
            if (user.Posts != null && user.Posts.Any())
            {
                var activePosts = user.Posts.Where(p => !p.IsDeleted);
                totalPostsCount = activePosts.Count();
                publishedPosts = activePosts.Count(p => 
                    p.Status.Equals("Published", StringComparison.OrdinalIgnoreCase) || 
                    p.IsPublished);
                draftPosts = activePosts.Count(p => 
                    p.Status.Equals("Draft", StringComparison.OrdinalIgnoreCase));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de récupérer les statistiques de posts pour l'utilisateur {UserId}", user.Id);
        }

        // Calcul de l'activité par mois (derniers 12 mois)
        var activityByMonth = new Dictionary<string, int>();
        try
        {
            var twelveMonthsAgo = DateTime.UtcNow.AddMonths(-12);
            
            if (user.Posts != null && user.Posts.Any())
            {
                var recentPosts = user.Posts
                    .Where(p => !p.IsDeleted && p.CreatedAt >= twelveMonthsAgo)
                    .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month })
                    .ToDictionary(
                        g => $"{g.Key.Year}-{g.Key.Month:D2}", 
                        g => g.Count()
                    );

                activityByMonth = recentPosts;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erreur lors du calcul de l'activité mensuelle pour l'utilisateur {UserId}", user.Id);
            activityByMonth = new Dictionary<string, int>();
        }

        return Task.FromResult(new UserStatsDto(
            TotalPosts: totalPostsCount,
            PublishedPosts: publishedPosts,
            DraftPosts: draftPosts,
            LastLoginAt: user.LastLoginAt,
            MemberSince: user.CreatedAt,
            TotalConnections: 0, // Sera calculé quand le repository des comptes sociaux sera disponible
            ActivityByMonth: activityByMonth
        ));
    }

    #endregion
}
