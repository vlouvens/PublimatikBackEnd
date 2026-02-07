using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Auth;
using Publimatik.Marketing.Application.DTOs.Users;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Interfaces.Auth;
using Publimatik.Marketing.Application.Interfaces.Audit;
using Publimatik.Marketing.Application.Interfaces.Security;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service d'authentification refactorisé selon les principes SOLID
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly IUserSecurityService _userSecurityService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly Interfaces.Auth.IRefreshTokenService _refreshTokenService;
    private readonly Interfaces.Auth.IUserSessionService _userSessionService;
    private readonly Interfaces.Auth.IVerificationTokenService _verificationTokenService;
    private readonly IRateLimitingService _rateLimitingService;
    private readonly IAuditService _auditService;
    private readonly ILogger<AuthService> _logger;
    private static readonly Prometheus.Counter RefreshReuseCounter = Prometheus.Metrics.CreateCounter(
        "auth_refresh_token_reuse_total",
        "Compteur de détections de réutilisation / compromission de refresh token");

    public AuthService(
        IUserRepository userRepository,
        IPasswordHashingService passwordHashingService,
        IUserSecurityService userSecurityService,
        IJwtTokenService jwtTokenService,
        IRefreshTokenService refreshTokenService,
        IUserSessionService userSessionService,
        IVerificationTokenService verificationTokenService,
        IRateLimitingService rateLimitingService,
        IAuditService auditService,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHashingService = passwordHashingService;
        _userSecurityService = userSecurityService;
        _jwtTokenService = jwtTokenService;
        _refreshTokenService = refreshTokenService;
        _userSessionService = userSessionService;
        _verificationTokenService = verificationTokenService;
        _rateLimitingService = rateLimitingService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Tentative de connexion pour l'utilisateur: {Email}", request.Email);

            // Vérification du rate limiting
            if (!await _rateLimitingService.CheckLoginRateLimitAsync(request.Email, request.IpAddress ?? "unknown"))
            {
                _logger.LogWarning("Rate limit dépassé pour l'email {Email} depuis {IP}", request.Email, request.IpAddress);
                return new AuthResponse(false, "Trop de tentatives de connexion. Veuillez réessayer plus tard.");
            }

            // Récupération de l'utilisateur
            var user = await GetUserByEmailAsync(request.Email);
            if (user == null)
            {
                await _rateLimitingService.IncrementAttemptAsync($"login:{request.Email}", request.IpAddress ?? "unknown");
                await _auditService.LogLoginFailureAsync(request.Email, request.IpAddress, request.UserAgent, "Utilisateur inexistant");
                _logger.LogWarning("Tentative de connexion échouée - utilisateur introuvable: {Email}", request.Email);
                return new AuthResponse(false, "Identifiants invalides");
            }

            // Vérification du verrouillage du compte
            if (_userSecurityService.IsUserLocked(user))
            {
                var lockTime = user.LockedUntil?.Subtract(DateTime.UtcNow).Minutes ?? 0;
                await _auditService.LogLoginFailureAsync(request.Email, request.IpAddress, request.UserAgent, "Compte verrouillé");
                _logger.LogWarning("Tentative de connexion sur un compte verrouillé: {Email}", request.Email);
                return new AuthResponse(false, $"Compte temporairement verrouillé. Réessayez dans {lockTime} minutes");
            }

            // Vérification du mot de passe
            if (!_passwordHashingService.VerifyPassword(request.Password, user.PasswordHash))
            {
                await HandleFailedLoginAttemptAsync(user);
                await _rateLimitingService.IncrementAttemptAsync($"login:{request.Email}", request.IpAddress ?? "unknown");
                await _auditService.LogLoginFailureAsync(request.Email, request.IpAddress, request.UserAgent, "Mot de passe incorrect");
                _logger.LogWarning("Tentative de connexion échouée - mot de passe incorrect: {Email}", request.Email);
                return new AuthResponse(false, "Identifiants invalides");
            }

            // Connexion réussie - réinitialiser les échecs
            await ResetFailedLoginAttemptsAsync(user);
            await _rateLimitingService.ResetAttemptsAsync($"login:{request.Email}", request.IpAddress ?? "unknown");

            // Audit de la connexion réussie
            await _auditService.LogUserLoginAsync(user.Id, user.Email, request.IpAddress, request.UserAgent, true);

            // Mise à jour des informations de connexion
            await UpdateUserLoginInfoAsync(user, request.IpAddress);

            // Génération des tokens
            var jwtToken = _jwtTokenService.GenerateJwtToken(user.Id, user.Email, user.Name ?? "", user.Role);
            var refreshToken = _refreshTokenService.GenerateRefreshToken();
            
            // Mise à jour du refresh token
            await _refreshTokenService.UpdateUserRefreshTokenAsync(user.Id, refreshToken, DateTime.UtcNow.AddDays(7));

            // Création de la session
            var sessionId = await _userSessionService.CreateSessionAsync(user.Id, jwtToken, request.UserAgent ?? "", request.IpAddress ?? "");

            _logger.LogInformation("Connexion réussie pour l'utilisateur: {Email}", request.Email);

            return new AuthResponse(
                Success: true,
                Token: jwtToken,
                RefreshToken: refreshToken,
                User: MapToAuthUserDto(user),
                Message: "Connexion réussie !!!"
            );
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la connexion pour l'utilisateur: {Email}", request?.Email);
            return new AuthResponse(false, "Erreur serveur lors de la connexion");
        }
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Tentative d'inscription pour l'utilisateur: {Email}", request.Email);

            // Vérification du rate limiting
            if (!await _rateLimitingService.CheckEmailRateLimitAsync(request.Email, request.IpAddress ?? "unknown"))
            {
                _logger.LogWarning("Rate limit dépassé pour l'inscription {Email} depuis {IP}", request.Email, request.IpAddress);
                return new AuthResponse(false, "Trop de tentatives d'inscription. Veuillez réessayer plus tard.");
            }

            // Vérification si l'utilisateur existe déjà
            var existingUser = await GetUserByEmailAsync(request.Email);
            if (existingUser != null && !existingUser.IsDeleted)
            {
                _logger.LogWarning("Tentative d'inscription échouée - email déjà utilisé: {Email}", request.Email);
                return new AuthResponse(false, "Un compte existe déjà avec cet email");
            }

            // Validation de la robustesse du mot de passe
            var passwordValidation = _passwordHashingService.ValidatePasswordStrength(request.Password);
            if (!passwordValidation.IsValid)
            {
                var errors = string.Join(", ", passwordValidation.Errors);
                _logger.LogWarning("Mot de passe non conforme pour {Email}: {Errors}", request.Email, errors);
                return new AuthResponse(false, $"Le mot de passe ne respecte pas les critères de sécurité: {errors}");
            }

            // Création de l'utilisateur
            var user = await CreateNewUserAsync(request);

            // Audit de la création d'utilisateur
            await _auditService.LogUserCreatedAsync(user.Id, user.Email, request.IpAddress, request.UserAgent);

            // Génération des tokens
            var jwtToken = _jwtTokenService.GenerateJwtToken(user.Id, user.Email, user.Name ?? "", user.Role);
            var refreshToken = _refreshTokenService.GenerateRefreshToken();

            // Mise à jour du refresh token
            await _refreshTokenService.UpdateUserRefreshTokenAsync(user.Id, refreshToken, DateTime.UtcNow.AddDays(7));

            // Création de la session
            var sessionId = await _userSessionService.CreateSessionAsync(user.Id, jwtToken, request.UserAgent ?? "", request.IpAddress ?? "");

            // Génération du token de vérification d'email
            //var emailToken = await _verificationTokenService.GenerateEmailVerificationTokenAsync(user.Id);

            // TODO: Envoyer l'email de vérification
            // await _emailService.SendVerificationEmailAsync(user.Email, user.Name, emailToken);

            _logger.LogInformation("Inscription réussie pour l'utilisateur: {Email}", request.Email);

            return new AuthResponse(
                Success: true,
                Token: jwtToken,
                RefreshToken: refreshToken,
                User: MapToAuthUserDto(user),
                Message: "Compte créé avec succès. Un email de vérification a été envoyé."
            );
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'inscription pour l'utilisateur: {Email}", request?.Email);
            return new AuthResponse(false, "Erreur serveur lors de l'inscription");
        }
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        try
        {
            return await _jwtTokenService.ValidateTokenAsync(token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du token");
            return false;
        }
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Tentative de rafraîchissement de token");
            if (string.IsNullOrEmpty(request.RefreshToken))
            {
                return new AuthResponse(false, "Refresh token manquant");
            }

            Guid userId = Guid.Empty;
            if (!string.IsNullOrEmpty(request.Token))
            {
                // Mode legacy: on a un access token envoyé dans le body
                try
                {
                    var claims = _jwtTokenService.ExtractClaimsFromToken(request.Token);
                    if (claims.TryGetValue("sub", out var userIdStr) && Guid.TryParse(userIdStr, out var parsed))
                        userId = parsed;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Impossible d'extraire les claims de l'ancien access token fourni.");
                }
            }
            if (userId == Guid.Empty)
            {
                // Fallback: retrouver l'utilisateur via le refresh token (hash stocké)
                var userFromRefresh = await _userRepository.GetByRefreshTokenAsync(request.RefreshToken);
                if (userFromRefresh == null)
                {
                    return new AuthResponse(false, "Refresh token invalide");
                }
                userId = userFromRefresh.Id;
            }

            // Validation explicite & détection reuse
            var refreshValid = await _refreshTokenService.ValidateRefreshTokenAsync(userId, request.RefreshToken);
            if (!refreshValid)
            {
                // Possibilité de reuse -> vérifier si l'utilisateur a déjà un refresh token stocké différent
                var userForReuse = await _userRepository.GetByIdAsync(userId);
                if (userForReuse != null && userForReuse.RefreshToken != null)
                {
                    // Compromission potentielle: révoquer tous les tokens + sessions
                    _logger.LogError("DETECTION REUSE REFRESH TOKEN - COMPROMISSION POTENTIELLE user {UserId}", userId);
                    RefreshReuseCounter.Inc();
                    await _jwtTokenService.RevokeAllUserTokensAsync(userId);
                    await _refreshTokenService.RevokeRefreshTokenAsync(userId);
                    await _userSessionService.RevokeAllUserSessionsAsync(userId);
                    await _auditService.LogLoginFailureAsync(userForReuse.Email, request.IpAddress, request.UserAgent, "Refresh token reuse détecté - toutes les sessions révoquées");
                    return new AuthResponse(false, "Refresh token réutilisé ou compromis. Nouvelle authentification requise.");
                }
                _logger.LogWarning("Refresh token invalide pour l'utilisateur: {UserId}", userId);
                return new AuthResponse(false, "Refresh token invalide");
            }

            // Récupération de l'utilisateur
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                _logger.LogWarning("Utilisateur introuvable pour refresh token: {UserId}", userId);
                return new AuthResponse(false, "Utilisateur introuvable");
            }

            // Vérification du verrouillage
            if (_userSecurityService.IsUserLocked(user))
            {
                _logger.LogWarning("Tentative de refresh token pour un compte verrouillé: {UserId}", userId);
                return new AuthResponse(false, "Compte temporairement verrouillé");
            }

            // Révoquer l'ancien access token si fourni (mode legacy). Ignoré sinon.
            if (!string.IsNullOrWhiteSpace(request.Token))
            {
                try { await _jwtTokenService.RevokeTokenAsync(request.Token); } catch { /* best effort */ }
            }

            // Générer de nouveaux tokens
            var newJwtToken = _jwtTokenService.GenerateJwtToken(user.Id, user.Email, user.Name ?? "", user.Role);
            var newRefreshToken = _refreshTokenService.GenerateRefreshToken();

            // Mise à jour du refresh token
            await _refreshTokenService.UpdateUserRefreshTokenAsync(user.Id, newRefreshToken, DateTime.UtcNow.AddDays(7));

            // Mise à jour des informations de connexion
            await UpdateUserLoginInfoAsync(user, request.IpAddress);

            // Mettre à jour la session
            var sessionInfo = await _userSessionService.GetActiveSessionsAsync(userId);
            var currentSession = sessionInfo.FirstOrDefault(); // Simplification - en pratique, identifier la session courante
            if (currentSession != null)
            {
                await _userSessionService.UpdateSessionAsync(userId, currentSession.SessionId, newJwtToken, request.IpAddress ?? "");
            }

            _logger.LogInformation("Token rafraîchi avec succès pour l'utilisateur: {UserId}", userId);

            return new AuthResponse(
                Success: true,
                Token: newJwtToken,
                RefreshToken: newRefreshToken,
                User: MapToAuthUserDto(user),
                Message: "Token rafraîchi avec succès"
            );
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du rafraîchissement du token");
            return new AuthResponse(false, "Erreur serveur lors du rafraîchissement");
        }
    }

    public async Task<bool> RevokeTokenAsync(string refreshToken)
    {
        try
        {
            if (string.IsNullOrEmpty(refreshToken))
            {
                return false;
            }

            await _jwtTokenService.RevokeTokenAsync(refreshToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation du token");
            return false;
        }
    }

    public async Task<bool> RevokeTokenAsync(string token, string? jwtIdentifier)
    {
        try
        {
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            // Révoquer le token - le JTI est extrait automatiquement par le service
            await _jwtTokenService.RevokeTokenAsync(token);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation du token avec JTI");
            return false;
        }
    }

    public async Task RevokeAllUserTokensAsync(Guid userId)
    {
        try
        {
            await _jwtTokenService.RevokeAllUserTokensAsync(userId);
            await _refreshTokenService.RevokeRefreshTokenAsync(userId);
            await _userSessionService.RevokeAllUserSessionsAsync(userId);

            _logger.LogInformation("Tous les tokens révoqués pour l'utilisateur: {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation de tous les tokens pour l'utilisateur: {UserId}", userId);
            throw;
        }
    }

    public async Task SendVerificationEmailAsync(SendVerificationEmailRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Demande d'envoi d'email de vérification pour: {Email}", request.Email);

            // Vérification du rate limiting
            if (!await _rateLimitingService.CheckEmailRateLimitAsync(request.Email, request.clientIp ?? "unknown"))
            {
                _logger.LogWarning("Rate limit dépassé pour l'email de vérification {Email}", request.Email);
                return;
            }

            var user = await GetUserByEmailAsync(request.Email);
            if (user == null)
            {
                _logger.LogWarning("Email de vérification demandé pour un utilisateur inexistant: {Email}", request.Email);
                return; // Ne pas révéler l'inexistence de l'utilisateur
            }

            // Générer un token de vérification
            var token = await _verificationTokenService.GenerateEmailVerificationTokenAsync(user.Id);

            // TODO: Envoyer l'email de vérification
            // await _emailService.SendVerificationEmailAsync(user.Email, user.Name, token);

            await _rateLimitingService.IncrementAttemptAsync($"email:{request.Email}", request.clientIp ?? "unknown");

            _logger.LogInformation("Email de vérification envoyé à: {Email}", request.Email);
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de l'email de vérification pour: {Email}", request?.Email);
        }
    }

    public async Task<bool> VerifyEmailAsync(VerifyEmailRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Tentative de vérification d'email avec token");

            var userId = await _verificationTokenService.ValidateEmailVerificationTokenAsync(request.Token);
            if (userId == null)
            {
                _logger.LogWarning("Token de vérification d'email invalide");
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId.Value);
            if (user == null)
            {
                _logger.LogWarning("Utilisateur introuvable pour le token de vérification d'email");
                return false;
            }

            // Marquer l'email comme vérifié
            user.IsEmailVerified = true;
            user.EmailVerifiedAt = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);

            // Audit de la vérification d'email
            await _auditService.LogEmailVerifiedAsync(user.Id, user.Email, null, null);

            _logger.LogInformation("Email vérifié avec succès pour l'utilisateur: {UserId}", user.Id);
            return true;
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification d'email");
            return false;
        }
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Demande de réinitialisation de mot de passe pour: {Email}", request.Email);

            // Vérification du rate limiting
            if (!await _rateLimitingService.CheckEmailRateLimitAsync(request.Email, request.clientIp ?? "unknown"))
            {
                _logger.LogWarning("Rate limit dépassé pour la réinitialisation {Email}", request.Email);
                return;
            }

            var user = await GetUserByEmailAsync(request.Email);
            if (user == null)
            {
                _logger.LogWarning("Réinitialisation demandée pour un utilisateur inexistant: {Email}", request.Email);
                return; // Ne pas révéler l'existence de l'utilisateur
            }

            // Générer un token de réinitialisation
            var token = await _verificationTokenService.GeneratePasswordResetTokenAsync(user.Id);

            // TODO: Envoyer l'email de réinitialisation
            // await _emailService.SendPasswordResetEmailAsync(user.Email, user.Name, token);

            await _rateLimitingService.IncrementAttemptAsync($"email:{request.Email}", request.clientIp ?? "unknown");

            _logger.LogInformation("Email de réinitialisation envoyé à: {Email}", request.Email);
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de l'email de réinitialisation pour: {Email}", request?.Email);
        }
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Tentative de réinitialisation de mot de passe");

            var userId = await _verificationTokenService.ValidatePasswordResetTokenAsync(request.Token);
            if (userId == null)
            {
                _logger.LogWarning("Token de réinitialisation invalide");
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId.Value);
            if (user == null)
            {
                _logger.LogWarning("Utilisateur introuvable pour le token de réinitialisation");
                return false;
            }

            // Validation de la robustesse du mot de passe
            var passwordValidation = _passwordHashingService.ValidatePasswordStrength(request.NewPassword);
            if (!passwordValidation.IsValid)
            {
                _logger.LogWarning("Nouveau mot de passe non conforme aux critères de sécurité");
                return false;
            }

            // Mise à jour du mot de passe
            user.PasswordHash = _passwordHashingService.HashPassword(request.NewPassword);
            user.LastPasswordChangeAt = DateTime.UtcNow;
            user.SecurityStamp = _userSecurityService.GenerateSecurityStamp();
            user.FailedLoginAttempts = 0;
            user.LockedUntil = null;
            user.IsLocked = false;
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);

            // Révoquer tous les tokens existants
            await RevokeAllUserTokensAsync(user.Id);

            // Audit de la réinitialisation de mot de passe
            await _auditService.LogPasswordResetAsync(user.Id, user.Email, null, null);

            _logger.LogInformation("Mot de passe réinitialisé avec succès pour l'utilisateur: {UserId}", user.Id);
            return true;
        }
        catch (ArgumentNullException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la réinitialisation du mot de passe");
            return false;
        }
    }

    public async Task<UserProfileResponse> GetUserProfileAsync(Guid userId)
    {
        try
        {
            _logger.LogInformation("Récupération du profil utilisateur: {UserId}", userId);

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                _logger.LogWarning("Tentative d'accès à un profil utilisateur inexistant: {UserId}", userId);
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            return new UserProfileResponse
            {
                Id = user.Id,
                Name = user.Name ?? string.Empty,
                Email = user.Email,
                Role = user.Role,
                IsEmailVerified = user.IsEmailVerified,
                IsTwoFactorEnabled = user.IsTwoFactorEnabled,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du profil utilisateur: {UserId}", userId);
            throw;
        }
    }

    public async Task<List<UserSessionResponse>> GetActiveSessionsAsync(Guid userId)
    {
        try
        {
            _logger.LogInformation("Récupération des sessions actives pour l'utilisateur: {UserId}", userId);

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                throw new KeyNotFoundException($"Utilisateur {userId} non trouvé");
            }

            var sessions = await _userSessionService.GetActiveSessionsAsync(userId);
            
            return sessions.Select(session => new UserSessionResponse
            {
                SessionId = session.SessionId,
                DeviceInfo = session.DeviceInfo,
                IpAddress = session.IpAddress,
                Location = session.Location,
                CreatedAt = session.CreatedAt,
                LastActivityAt = session.LastActivityAt,
                IsCurrentSession = session.IsCurrentSession
            }).ToList();
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des sessions pour l'utilisateur: {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> RevokeSessionAsync(Guid userId, string sessionId)
    {
        try
        {
            _logger.LogInformation("Révocation de la session {SessionId} pour l'utilisateur: {UserId}", sessionId, userId);

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsDeleted)
            {
                return false;
            }

            return await _userSessionService.RevokeSessionAsync(userId, sessionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la révocation de la session {SessionId} pour l'utilisateur: {UserId}", sessionId, userId);
            return false;
        }
    }

    #region Private Helper Methods

    /// <summary>
    /// Récupère un utilisateur par email
    /// </summary>
    private async Task<User?> GetUserByEmailAsync(string email)
    {
        var users = await _userRepository.FindAsync(u => u.Email.ToLower() == email.ToLowerInvariant());
        return users.FirstOrDefault();
    }

    /// <summary>
    /// Gère les tentatives de connexion échouées
    /// </summary>
    private async Task HandleFailedLoginAttemptAsync(User user)
    {
        await _userSecurityService.IncrementFailedLoginAttemptsAsync(user.Id);
    }

    /// <summary>
    /// Remet à zéro les tentatives de connexion échouées
    /// </summary>
    private async Task ResetFailedLoginAttemptsAsync(User user)
    {
        await _userSecurityService.ResetFailedLoginAttemptsAsync(user.Id);
    }

    /// <summary>
    /// Met à jour les informations de connexion de l'utilisateur
    /// </summary>
    private async Task UpdateUserLoginInfoAsync(User user, string? ipAddress)
    {
        user.LastLoginAt = DateTime.UtcNow;
        user.LastLoginIp = ipAddress;
        user.UpdatedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);
    }

    /// <summary>
    /// Crée un nouvel utilisateur
    /// </summary>
    private async Task<User> CreateNewUserAsync(RegisterRequest request)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name?.Trim(),
            Email = request.Email.ToLowerInvariant().Trim(),
            Company = request.Company?.Trim(),
            Role = "User",
            Language = !string.IsNullOrWhiteSpace(request.Language) ? request.Language.ToLowerInvariant() : "en", // Langue par défaut
            PasswordHash = _passwordHashingService.HashPassword(request.Password),
            SecurityStamp = _userSecurityService.GenerateSecurityStamp(),
            IsDeleted = false,
            IsEmailVerified = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            LastLoginIp = request.IpAddress
        };

        return await _userRepository.AddAsync(user);
    }

    /// <summary>
    /// Mappe un User vers un AuthUserDto
    /// </summary>
    private static AuthUserDto MapToAuthUserDto(User user)
    {
        return new AuthUserDto(
            user.Id,
            user.Name ?? string.Empty,
            user.Email,
            user.Role,
            user.CreatedAt,
            user.Company ?? string.Empty,
            user.RefreshTokenExpiryTime,
            user.UpdatedAt,
            user.LastLoginAt
        );
    }

    #endregion
}
