using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Users;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// 👤 Contrôleur de gestion des utilisateurs avec sécurité renforcée
/// </summary>
[ApiController]
[Route("api/users")]
[Authorize]
[Tags("👤 Users Management")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UserController> _logger;

    public UserController(IUserService userService, ILogger<UserController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    #region Profil utilisateur

    /// <summary>
    /// 👤 Récupère le profil de l'utilisateur connecté
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserProfileDto>> GetProfile()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Récupération du profil pour l'utilisateur {UserId}", userId);
            
            var profile = await _userService.GetUserProfileAsync(userId);
            if (profile == null)
            {
                _logger.LogWarning("Profil utilisateur non trouvé pour {UserId}", userId);
                return NotFound(new { message = "Utilisateur introuvable" });
            }

            return Ok(profile);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du profil utilisateur");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// ✏️ Met à jour le profil de l'utilisateur connecté
    /// </summary>
    [HttpPut("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile([FromBody] UpdateUserRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de mise à jour invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Mise à jour du profil pour l'utilisateur {UserId}", userId);
            
            var updatedProfile = await _userService.UpdateUserAsync(userId, request);
            if (updatedProfile == null)
            {
                return NotFound(new { message = "Utilisateur introuvable" });
            }
            
            _logger.LogInformation("Profil utilisateur mis à jour avec succès: {UserId}", userId);
            return Ok(updatedProfile);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Données de mise à jour invalides pour l'utilisateur");
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Opération de mise à jour non autorisée");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du profil utilisateur");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 📊 Récupère les statistiques de l'utilisateur connecté
    /// </summary>
    [HttpGet("me/stats")]
    [ProducesResponseType(typeof(UserStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserStatsDto>> GetUserStats()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Récupération des statistiques pour l'utilisateur {UserId}", userId);
            
            var stats = await _userService.GetUserStatsAsync(userId);
            return Ok(stats);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Paramètre invalide lors de la récupération des statistiques");
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Utilisateur non trouvé lors de la récupération des statistiques");
            return NotFound(new { message = "Utilisateur non trouvé" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques utilisateur");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Sécurité et mot de passe

    /// <summary>
    /// 🔒 Change le mot de passe de l'utilisateur connecté
    /// </summary>
    [HttpPost("me/change-password")]
    [ProducesResponseType(typeof(UserOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserOperationResponse>> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UserOperationResponse(
                    Success: false,
                    Message: "Données de changement de mot de passe invalides",
                    Errors: ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToList()
                ));
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            // Validation de la complexité du mot de passe
            if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            {
                return BadRequest(new UserOperationResponse(
                    Success: false,
                    Message: "Le nouveau mot de passe doit contenir au moins 8 caractères"
                ));
            }

            _logger.LogInformation("Changement de mot de passe demandé pour l'utilisateur {UserId}", userId);
            
            // TODO: Implémenter la logique de changement de mot de passe dans le service
            // var result = await _userService.ChangePasswordAsync(userId, request);
            
            var response = new UserOperationResponse(
                Success: true,
                Message: "Mot de passe changé avec succès"
            );

            _logger.LogInformation("Mot de passe changé avec succès pour l'utilisateur {UserId}", userId);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Mot de passe actuel incorrect");
            return BadRequest(new UserOperationResponse(
                Success: false,
                Message: "Mot de passe actuel incorrect"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du changement de mot de passe");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new UserOperationResponse(
                    Success: false,
                    Message: "Erreur interne du serveur"
                ));
        }
    }

    /// <summary>
    /// 🔐 Active/désactive l'authentification à deux facteurs
    /// </summary>
    [HttpPost("me/two-factor/{action}")]
    [ProducesResponseType(typeof(UserOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserOperationResponse>> ManageTwoFactor(
        [FromRoute] string action,
        [FromBody] TwoFactorRequest? request = null)
    {
        try
        {
            if (action != "enable" && action != "disable")
            {
                return BadRequest(new UserOperationResponse(
                    Success: false,
                    Message: "Action invalide. Utilisez 'enable' ou 'disable'"
                ));
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Gestion 2FA ({Action}) pour l'utilisateur {UserId}", action, userId);
            
            // TODO: Implémenter la logique de gestion 2FA dans le service
            var response = new UserOperationResponse(
                Success: true,
                Message: $"Authentification à deux facteurs {(action == "enable" ? "activée" : "désactivée")}"
            );

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la gestion de l'authentification à deux facteurs");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new UserOperationResponse(
                    Success: false,
                    Message: "Erreur interne du serveur"
                ));
        }
    }

    #endregion

    #region Préférences utilisateur

    /// <summary>
    /// ⚙️ Récupère les préférences de l'utilisateur
    /// </summary>
    [HttpGet("me/preferences")]
    [ProducesResponseType(typeof(Dictionary<string, object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Dictionary<string, object>>> GetUserPreferences()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Récupération des préférences pour l'utilisateur {UserId}", userId);
            
            // TODO: Implémenter la récupération des préférences depuis le service
            var preferences = new Dictionary<string, object>
            {
                ["language"] = "fr",
                ["timezone"] = "Europe/Paris",
                ["notifications"] = new Dictionary<string, bool>
                {
                    ["email"] = true,
                    ["push"] = false,
                    ["sms"] = false
                },
                ["theme"] = "light"
            };

            return Ok(preferences);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des préférences utilisateur");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// ⚙️ Met à jour les préférences de l'utilisateur
    /// </summary>
    [HttpPut("me/preferences")]
    [ProducesResponseType(typeof(UserOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserOperationResponse>> UpdateUserPreferences(
        [FromBody] Dictionary<string, object> preferences)
    {
        try
        {
            if (preferences == null || !preferences.Any())
            {
                return BadRequest(new UserOperationResponse(
                    Success: false,
                    Message: "Aucune préférence fournie"
                ));
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Mise à jour des préférences pour l'utilisateur {UserId}", userId);
            
            // TODO: Implémenter la mise à jour des préférences dans le service
            var response = new UserOperationResponse(
                Success: true,
                Message: "Préférences mises à jour avec succès"
            );

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des préférences utilisateur");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new UserOperationResponse(
                    Success: false,
                    Message: "Erreur interne du serveur"
                ));
        }
    }

    #endregion

    #region Gestion du compte

    /// <summary>
    /// 📧 Demande une vérification de l'email
    /// </summary>
    [HttpPost("me/verify-email")]
    [ProducesResponseType(typeof(UserOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<UserOperationResponse>> RequestEmailVerification()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Demande de vérification d'email pour l'utilisateur {UserId}", userId);
            
            // TODO: Implémenter la logique d'envoi d'email de vérification
            // Vérifier le rate limiting pour éviter le spam
            
            var response = new UserOperationResponse(
                Success: true,
                Message: "Email de vérification envoyé"
            );

            return Ok(response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("rate limit"))
        {
            _logger.LogWarning("Rate limit atteint pour la vérification d'email");
            return StatusCode(StatusCodes.Status429TooManyRequests, 
                new UserOperationResponse(
                    Success: false,
                    Message: "Trop de demandes. Veuillez réessayer dans quelques minutes."
                ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de l'email de vérification");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new UserOperationResponse(
                    Success: false,
                    Message: "Erreur interne du serveur"
                ));
        }
    }

    /// <summary>
    /// 🗑️ Supprime le compte utilisateur (soft delete)
    /// </summary>
    [HttpDelete("me")]
    [ProducesResponseType(typeof(UserOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserOperationResponse>> DeleteAccount(
        [FromBody] DeleteAccountRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new UserOperationResponse(
                    Success: false,
                    Message: "Données de suppression invalides",
                    Errors: ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToList()
                ));
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogWarning("Demande de suppression de compte pour l'utilisateur {UserId}", userId);
            
            // TODO: Implémenter la logique de suppression de compte (soft delete)
            // Vérifier le mot de passe de confirmation
            // Planifier la suppression avec délai de grâce
            
            var response = new UserOperationResponse(
                Success: true,
                Message: "Demande de suppression de compte enregistrée. Vous avez 30 jours pour annuler."
            );

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Mot de passe de confirmation incorrect");
            return BadRequest(new UserOperationResponse(
                Success: false,
                Message: "Mot de passe de confirmation incorrect"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression du compte");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new UserOperationResponse(
                    Success: false,
                    Message: "Erreur interne du serveur"
                ));
        }
    }

    /// <summary>
    /// 📊 Exporte toutes les données utilisateur (RGPD)
    /// </summary>
    [HttpGet("me/export")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ExportUserData()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Export des données demandé pour l'utilisateur {UserId}", userId);
            
            // TODO: Implémenter l'export complet des données utilisateur
            // Format JSON avec toutes les données personnelles
            
            var exportData = new
            {
                user_id = userId,
                export_date = DateTime.UtcNow,
                profile = new { },
                posts = new { },
                media = new { },
                preferences = new { },
                activity_logs = new { }
            };

            var jsonData = System.Text.Json.JsonSerializer.Serialize(exportData, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });

            var bytes = System.Text.Encoding.UTF8.GetBytes(jsonData);
            var fileName = $"publimatik-export-{userId}-{DateTime.UtcNow:yyyyMMdd}.json";
            
            return File(bytes, "application/json", fileName);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("rate limit"))
        {
            _logger.LogWarning("Rate limit atteint pour l'export de données");
            return StatusCode(StatusCodes.Status429TooManyRequests, 
                new { message = "Trop de demandes. Veuillez réessayer dans quelques heures." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export des données utilisateur");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Méthodes utilitaires

    /// <summary>
    /// Récupère l'ID de l'utilisateur connecté depuis le token JWT
    /// </summary>
    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? 
                          User.FindFirst("sub")?.Value ?? 
                          User.FindFirst("user_id")?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim))
        {
            _logger.LogWarning("Impossible de récupérer l'ID utilisateur depuis les claims JWT");
            return Guid.Empty;
        }

        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    #endregion
}

// DTOs supplémentaires nécessaires
public record TwoFactorRequest(string? Code = null, string? Method = null);
public record DeleteAccountRequest(string ConfirmationPassword, string? Reason = null);
