using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Auth;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Security.Cryptography;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// Contrôleur d'authentification refactorisé selon les bonnes pratiques
/// </summary>
[ApiController]
[Route("api/auth")]
[Tags("🔐 Authentication")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<AuthController> _logger;
    private readonly IConfiguration _configuration;

    public AuthController(
        IAuthService authService,
        IUserRepository userRepository, 
        ILogger<AuthController> logger,
        IConfiguration configuration)
    {
        _authService = authService;
        _userRepository = userRepository;
        _logger = logger;
        _configuration = configuration;
    }

    #region Authentication Endpoints

    /// <summary>
    /// Inscription d'un nouvel utilisateur
    /// </summary>
    /// <param name="request">Données d'inscription</param>
    /// <returns>Réponse d'authentification avec tokens</returns>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> RegisterAsync([FromBody] RegisterRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var clientInfo = GetClientInfo();
            var registerWithClientInfo = request with 
            { 
                UserAgent = clientInfo.UserAgent, 
                IpAddress = clientInfo.IpAddress 
            };

            _logger.LogInformation("Tentative d'inscription pour {Email} depuis {IpAddress}", 
                request.Email, clientInfo.IpAddress);

            var response = await _authService.RegisterAsync(registerWithClientInfo);

            if (!response.Success)
            {
                return HandleAuthFailure(response);
            }

            // Dépôt des cookies sécurisés (si tokens fournis)
            if (!string.IsNullOrEmpty(response.Token) && !string.IsNullOrEmpty(response.RefreshToken))
            {
                SetAuthenticationCookies(response.Token, response.RefreshToken);
            }

            _logger.LogInformation("Inscription réussie pour {Email}", request.Email);
            // 201 Created sans exposer les tokens dans le corps
            return StatusCode(StatusCodes.Status201Created, SanitizeAuthResponse(response));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de l'inscription", request.Email);
        }
    }

    /// <summary>
    /// Connexion d'un utilisateur
    /// </summary>
    /// <param name="request">Identifiants de connexion</param>
    /// <returns>Réponse d'authentification avec tokens</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status423Locked)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> LoginAsync([FromBody] LoginRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var clientInfo = GetClientInfo();
            var loginWithClientInfo = request with 
            { 
                UserAgent = clientInfo.UserAgent, 
                IpAddress = clientInfo.IpAddress 
            };

            _logger.LogInformation("Tentative de connexion pour {Email} depuis {IpAddress}", 
                request.Email, clientInfo.IpAddress);

            var response = await _authService.LoginAsync(loginWithClientInfo);

            if (!response.Success)
            {
                return HandleAuthFailure(response);
            }

            if (!string.IsNullOrEmpty(response.Token) && !string.IsNullOrEmpty(response.RefreshToken))
            {
                SetAuthenticationCookies(response.Token, response.RefreshToken);
            }

            _logger.LogInformation("Connexion réussie pour {Email}", request.Email);
            return Ok(SanitizeAuthResponse(response));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la connexion", request.Email);
        }
    }

    /// <summary>
    /// Rafraîchissement du token d'accès
    /// </summary>
    /// <param name="request">Token de rafraîchissement</param>
    /// <returns>Nouveaux tokens</returns>
    [HttpPost("refresh-token")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshTokenAsync()
    {
        try
        {
            // Lecture du refresh token depuis le cookie HttpOnly
            var refreshToken = Request.Cookies["refresh_token"];
            var token = Request.Cookies["access_token"];
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return Unauthorized(CreateErrorResponse("Refresh token manquant"));
            }

            // Décoder l'URL du refresh token (les cookies sont automatiquement encodés)
            refreshToken = Uri.UnescapeDataString(refreshToken);

            var client = GetClientInfo();
            // Construction d'un DTO minimal pour compat avec service existant
            var dto = new RefreshTokenRequest(refreshToken, token ?? string.Empty, client.UserAgent, client.IpAddress);

            _logger.LogDebug("Rafraîchissement de token (cookie) depuis {IpAddress}", client.IpAddress);
            var response = await _authService.RefreshTokenAsync(dto);
            if (!response.Success)
            {
                return HandleAuthFailure(response);
            }
            if (!string.IsNullOrEmpty(response.Token) && !string.IsNullOrEmpty(response.RefreshToken))
            {
                SetAuthenticationCookies(response.Token, response.RefreshToken);
            }
            return Ok(SanitizeAuthResponse(response));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors du rafraîchissement du token");
        }
    }

    /// <summary>
    /// Déconnexion de la session courante via refresh token dans les cookies
    /// </summary>
    /// <returns>Confirmation de déconnexion</returns>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAsync()
    {
        try
        {
            var refreshToken = Request.Cookies["refresh_token"];
            var token = Request.Cookies["access_token"];
            if (string.IsNullOrEmpty(refreshToken) || string.IsNullOrEmpty(token))
            {
                return BadRequest(CreateErrorResponse("Refresh token manquant"));
            }

            // Décoder l'URL du refresh token (les cookies sont automatiquement encodés)
            refreshToken = Uri.UnescapeDataString(refreshToken);

            
            // Récupérer l'utilisateur via le refresh token
            var user = await _userRepository.GetByRefreshTokenAsync(refreshToken);
            //ar userId = GetCurrentUserId();
            if (user == null)
            {
                return Unauthorized(CreateErrorResponse("Refresh token invalide"));
            }

            var clientInfo = GetClientInfo();
            _logger.LogInformation("Déconnexion pour l'utilisateur {UserId} depuis {IpAddress}", user.Id, clientInfo.IpAddress);
            if (!string.IsNullOrEmpty(token))
            {
                // Révoquer le token
                await _authService.RevokeTokenAsync(token ?? string.Empty);
            }
             // Révocation de tous les tokens actifs pour cet utilisateur si ID disponible
            if (user.Id != Guid.Empty)
            {
                try
                {
                    await _authService.RevokeAllUserTokensAsync(user.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Erreur lors de la révocation de tous les tokens");
                }
            }

            ClearAuthenticationCookies();

            _logger.LogInformation("Utilisateur déconnecté avec succès: {UserEmail} ({UserId}) depuis {ClientIp}",
                user.Email, user.Id, clientInfo.IpAddress);

            return Ok(CreateSuccessResponse("Déconnexion réussie"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la déconnexion");
        }
    }

    /// <summary>
    /// Déconnexion de toutes les sessions via refresh token dans les cookies
    /// </summary>
    /// <returns>Confirmation de déconnexion globale</returns>
    [HttpPost("logout-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAllAsync()
    {
        try
        {
            var refreshToken = Request.Cookies["refresh_token"];
            if (string.IsNullOrEmpty(refreshToken))
            {
                return BadRequest(CreateErrorResponse("Refresh token manquant"));
            }

            // Décoder l'URL du refresh token (les cookies sont automatiquement encodés)
            refreshToken = Uri.UnescapeDataString(refreshToken);

            // Récupérer l'utilisateur via le refresh token
            var user = await _userRepository.GetByRefreshTokenAsync(refreshToken);
            if (user == null)
            {
                return Unauthorized(CreateErrorResponse("Refresh token invalide"));
            }

            _logger.LogInformation("Déconnexion globale pour l'utilisateur {UserId}", user.Id);

            await _authService.RevokeAllUserTokensAsync(user.Id);
            ClearAuthenticationCookies();
            return Ok(CreateSuccessResponse("Déconnexion de toutes les sessions réussie"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la déconnexion globale");
        }
    }

    #endregion

    #region Email Verification

    /// <summary>
    /// Envoi d'un email de vérification
    /// </summary>
    /// <param name="request">Adresse email</param>
    /// <returns>Confirmation d'envoi</returns>
    [HttpPost("send-verification-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SendVerificationEmailAsync([FromBody] SendVerificationEmailRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var clientInfo = GetClientInfo();
            var verificationRequest = request with { clientIp = clientInfo.IpAddress };

            _logger.LogInformation("Demande de vérification d'email pour {Email} depuis {IpAddress}", 
                request.Email, clientInfo.IpAddress);

            await _authService.SendVerificationEmailAsync(verificationRequest);

            // Réponse générique pour ne pas révéler si l'email existe
            return Ok(CreateSuccessResponse("Si cet email existe, un email de vérification a été envoyé"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de l'envoi d'email de vérification", request.Email);
        }
    }

    /// <summary>
    /// Vérification d'email avec token
    /// </summary>
    /// <param name="request">Token de vérification</param>
    /// <returns>Confirmation de vérification</returns>
    [HttpPost("verify-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public async Task<IActionResult> VerifyEmailAsync([FromBody] VerifyEmailRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var clientInfo = GetClientInfo();
            _logger.LogInformation("Vérification d'email avec token depuis {IpAddress}", clientInfo.IpAddress);

            var success = await _authService.VerifyEmailAsync(request);

            if (!success)
            {
                return BadRequest(CreateErrorResponse("Token de vérification invalide ou expiré"));
            }

            return Ok(CreateSuccessResponse("Email vérifié avec succès"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la vérification d'email");
        }
    }

    #endregion

    #region Password Reset

    /// <summary>
    /// Demande de réinitialisation de mot de passe
    /// </summary>
    /// <param name="request">Adresse email</param>
    /// <returns>Confirmation d'envoi</returns>
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPasswordAsync([FromBody] ForgotPasswordRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var clientInfo = GetClientInfo();
            var forgotPasswordRequest = request with { clientIp = clientInfo.IpAddress };

            _logger.LogInformation("Demande de réinitialisation pour {Email} depuis {IpAddress}", 
                request.Email, clientInfo.IpAddress);

            await _authService.ForgotPasswordAsync(forgotPasswordRequest);

            // Réponse générique pour ne pas révéler si l'email existe
            return Ok(CreateSuccessResponse("Si cet email existe, un lien de réinitialisation a été envoyé"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la demande de réinitialisation", request.Email);
        }
    }

    /// <summary>
    /// Réinitialisation de mot de passe avec token
    /// </summary>
    /// <param name="request">Token et nouveau mot de passe</param>
    /// <returns>Confirmation de réinitialisation</returns>
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var clientInfo = GetClientInfo();
            var resetPasswordRequest = request with { clientIp = clientInfo.IpAddress };

            _logger.LogInformation("Réinitialisation de mot de passe depuis {IpAddress}", clientInfo.IpAddress);

            var success = await _authService.ResetPasswordAsync(resetPasswordRequest);

            if (!success)
            {
                return BadRequest(CreateErrorResponse("Token de réinitialisation invalide ou expiré"));
            }

            return Ok(CreateSuccessResponse("Mot de passe réinitialisé avec succès"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la réinitialisation");
        }
    }

    #endregion

    #region User Profile and Sessions

    /// <summary>
    /// Récupération du profil utilisateur
    /// </summary>
    /// <returns>Informations du profil</returns>
    [HttpGet("profile")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfileAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(CreateErrorResponse("Token invalide"));
            }

            var profile = await _authService.GetUserProfileAsync(userId);
            return Ok(profile);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(CreateErrorResponse("Profil utilisateur introuvable"));
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la récupération du profil");
        }
    }

    /// <summary>
    /// Récupération des sessions actives
    /// </summary>
    /// <returns>Liste des sessions actives</returns>
    [HttpGet("sessions")]
    [Authorize]
    [ProducesResponseType(typeof(List<UserSessionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetActiveSessionsAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(CreateErrorResponse("Token invalide"));
            }

            var sessions = await _authService.GetActiveSessionsAsync(userId);
            return Ok(sessions);
        }
        catch (Exception ex)
        {
            return HandleException(ex, "Erreur lors de la récupération des sessions");
        }
    }

    /// <summary>
    /// Révocation d'une session spécifique
    /// </summary>
    /// <param name="sessionId">ID de la session à révoquer</param>
    /// <returns>Confirmation de révocation</returns>
    [HttpDelete("sessions/{sessionId}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSessionAsync([FromRoute] string sessionId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return BadRequest(CreateErrorResponse("ID de session requis"));
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(CreateErrorResponse("Token invalide"));
            }

            var success = await _authService.RevokeSessionAsync(userId, sessionId);
            if (!success)
            {
                return NotFound(CreateErrorResponse("Session introuvable"));
            }

            _logger.LogInformation("Session {SessionId} révoquée pour l'utilisateur {UserId}", sessionId, userId);
            return NoContent();
        }
        catch (Exception ex)
        {
            return HandleException(ex, $"Erreur lors de la révocation de session {sessionId}");
        }
    }

    #endregion

    #region Private Helper Methods

    #region Méthodes utilitaires avec gestion des cookies

    /// <summary>
    /// Configure les cookies d'authentification (access + refresh) de manière sécurisée.
    /// </summary>
    private void SetAuthenticationCookies(string accessToken, string refreshToken)
    {
        var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var isDev = env.IsDevelopment();
        var crossSite = _configuration.GetValue("Frontend:CrossSite", false);
        var sameSite = crossSite ? SameSiteMode.None : SameSiteMode.Lax;
        var expirationMinutes = 60d;
        if (double.TryParse(_configuration["Jwt:ExpirationMinutes"], out var m) && m > 1) expirationMinutes = m;
        else if (double.TryParse(_configuration["Jwt:ExpireHours"], out var h) && h > 0) expirationMinutes = h * 60d;
        var accessLifespan = TimeSpan.FromMinutes(Math.Max(1, expirationMinutes - 1));

        // Base options communes
        var baseOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = !isDev,
            SameSite = sameSite,
            Path = "/",                  // Disponible sur toute l'app
            IsEssential = true
        };

        // Access token très courte durée (recommandé < 15 min, ici aligné sur 1h si déjà généré ainsi côté service)
        var accessOptions = new CookieOptions(baseOptions)
        {
            Expires = DateTimeOffset.UtcNow.Add(accessLifespan),
            MaxAge = accessLifespan
        };

        // Refresh token plus longue durée (ex: 7 jours)
        var refreshOptions = new CookieOptions(baseOptions)
        {
            Path = "/api/auth",          // Limiter l'envoi automatique du refresh aux endpoints auth
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            MaxAge = TimeSpan.FromDays(7)
        };

    var accessCookieName = (!isDev && accessOptions.Secure && accessOptions.Path == "/") ? "__Host-access_token" : "access_token";
    Response.Cookies.Append(accessCookieName, accessToken, accessOptions);
        Response.Cookies.Append("refresh_token", refreshToken, refreshOptions);

        _logger.LogDebug("Cookies d'authentification définis (Secure={Secure}, SameSite={SameSite}, ScopeRefresh={Path})", !isDev, refreshOptions.SameSite, refreshOptions.Path);
    }

    /// <summary>
    /// Supprime les cookies d'authentification (logout / logout-all)
    /// </summary>
    private void ClearAuthenticationCookies()
    {
        var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var isDev = env.IsDevelopment();

        var deletion = new CookieOptions
        {
            HttpOnly = true,
            Secure = !isDev,
            SameSite = _configuration.GetValue("Frontend:CrossSite", false) ? SameSiteMode.None : SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UnixEpoch,
            MaxAge = TimeSpan.Zero
        };
        var accessCookieName = (!isDev && deletion.Secure) ? "__Host-access_token" : "access_token";
        Response.Cookies.Delete(accessCookieName, deletion);
        Response.Cookies.Delete("refresh_token", new CookieOptions(deletion) { Path = "/api/auth" });

        // Force overwrite vide au cas où le navigateur ne purge pas (rare mais défensif)
    Response.Cookies.Append(accessCookieName, string.Empty, deletion);
        Response.Cookies.Append("refresh_token", string.Empty, new CookieOptions(deletion) { Path = "/api/auth" });

        _logger.LogDebug("Cookies d'authentification supprimés");
    }

    /// <summary>
    /// Retire les tokens du payload JSON renvoyé pour limiter l'exposition inutile côté front.
    /// </summary>
    private static AuthResponse SanitizeAuthResponse(AuthResponse response) =>
        new AuthResponse(response.Success, null, null, response.Message, response.User);

    [HttpGet("csrf-token")]
    [AllowAnonymous]
    public IActionResult GetCsrfToken()
    {
        var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var existing = Request.Cookies["XSRF-TOKEN"];
        if (string.IsNullOrEmpty(existing))
        {
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            Security.CsrfProtectionMiddleware.AppendCsrfCookie(HttpContext, token, env, _configuration);
            return Ok(new { csrfToken = token });
        }
        return Ok(new { csrfToken = existing });
    }

    #endregion

    /// <summary>
    /// Récupère les informations client (IP, User-Agent)
    /// </summary>
    private ClientInfo GetClientInfo()
    {
        var ipAddress = GetClientIpAddress();
        var userAgent = Request.Headers.UserAgent.ToString();
        
        return new ClientInfo(ipAddress, userAgent);
    }

    /// <summary>
    /// Récupère l'adresse IP du client
    /// </summary>
    private string GetClientIpAddress()
    {
        // Headers de proxy dans l'ordre de priorité
        var headers = new[] { "X-Forwarded-For", "X-Real-IP", "CF-Connecting-IP" };
        
        foreach (var header in headers)
        {
            var value = Request.Headers[header].FirstOrDefault();
            if (!string.IsNullOrEmpty(value))
            {
                // Prendre la première IP de la liste (cas X-Forwarded-For)
                return value.Split(',')[0].Trim();
            }
        }

        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    /// <summary>
    /// Récupère l'ID de l'utilisateur connecté
    /// </summary>
    private Guid GetCurrentUserId()
    {
        var claims = new[] { ClaimTypes.NameIdentifier, "sub", "user_id" };
        
        foreach (var claimType in claims)
        {
            var claimValue = User.FindFirst(claimType)?.Value;
            if (!string.IsNullOrEmpty(claimValue) && Guid.TryParse(claimValue, out var userId))
            {
                return userId;
            }
        }

        _logger.LogWarning("Impossible de récupérer l'ID utilisateur depuis les claims JWT");
        return Guid.Empty;
    }

    /// <summary>
    /// Gère les échecs d'authentification avec codes de statut appropriés
    /// </summary>
    private IActionResult HandleAuthFailure(AuthResponse response)
    {
        var message = response.Message ?? "Erreur d'authentification";

        return message.ToLowerInvariant() switch
        {
            var msg when msg.Contains("rate limit") || msg.Contains("trop de tentatives") => 
                StatusCode(StatusCodes.Status429TooManyRequests, CreateErrorResponse(message)),
            
            var msg when msg.Contains("verrouillé") || msg.Contains("locked") => 
                StatusCode(StatusCodes.Status423Locked, CreateErrorResponse(message)),
            
            var msg when msg.Contains("existe déjà") || msg.Contains("already exists") => 
                Conflict(CreateErrorResponse(message)),
            
            var msg when msg.Contains("invalide") || msg.Contains("incorrect") => 
                Unauthorized(CreateErrorResponse(message)),
            
            _ => BadRequest(CreateErrorResponse(message))
        };
    }

    /// <summary>
    /// Gère les exceptions de manière uniforme
    /// </summary>
    private IActionResult HandleException(Exception ex, string operation, string? context = null)
    {
        var logMessage = string.IsNullOrEmpty(context) 
            ? "{Operation}: {Error}" 
            : "{Operation} pour {Context}: {Error}";

        _logger.LogError(ex, logMessage, operation, context ?? "", ex.Message);

        return ex switch
        {
            UnauthorizedAccessException => Unauthorized(CreateErrorResponse("Non autorisé")),
            SecurityException => Unauthorized(CreateErrorResponse("Violation de sécurité détectée")),
            ArgumentException => BadRequest(CreateErrorResponse("Données invalides")),
            InvalidOperationException ioe when ioe.Message.Contains("rate limit") => 
                StatusCode(StatusCodes.Status429TooManyRequests, CreateErrorResponse("Trop de tentatives")),
            _ => StatusCode(StatusCodes.Status500InternalServerError, CreateErrorResponse("Erreur interne du serveur"))
        };
    }

    /// <summary>
    /// Crée une réponse d'erreur standardisée
    /// </summary>
    private static object CreateErrorResponse(string message) => new { error = true, message };

    /// <summary>
    /// Crée une réponse de succès standardisée
    /// </summary>
    private static object CreateSuccessResponse(string message) => new { success = true, message };

    #endregion
}

/// <summary>
/// Informations client pour les logs et la sécurité
/// </summary>
public record ClientInfo(string IpAddress, string UserAgent);
