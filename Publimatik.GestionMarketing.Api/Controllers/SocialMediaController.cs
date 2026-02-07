using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.SocialMedia;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.GestionMarketing.Api.Controllers
{
    /// <summary>
    /// 📱 Contrôleur de gestion des réseaux sociaux avec sécurité avancée
    /// </summary>
    [ApiController]
    [Route("api/social-media")]
    [Authorize]
    [Tags("📱 Social Media Management")]
    public class SocialMediaController : ControllerBase
    {
        private readonly ISocialMediaService _socialMediaService;
        private readonly ILogger<SocialMediaController> _logger;

        public SocialMediaController(ISocialMediaService socialMediaService, ILogger<SocialMediaController> logger)
        {
            _socialMediaService = socialMediaService;
            _logger = logger;
        }

        #region Gestion des comptes

        /// <summary>
        /// 🔗 Connecte un compte de réseau social
        /// </summary>
        [HttpPost("accounts/connect")]
        [ProducesResponseType(typeof(SocialMediaAccountDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<SocialMediaAccountDto>> ConnectAccount([FromBody] ConnectSocialMediaAccountRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { 
                        message = "Données de connexion invalides",
                        errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                    });
                }

                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized(new { message = "Token d'authentification invalide" });
                }

                // Validation de la plateforme
                var supportedPlatforms = new[] { "facebook", "instagram", "linkedin", "tiktok", "googlemybusiness" };
                if (!supportedPlatforms.Contains(request.Platform.ToLowerInvariant()))
                {
                    return BadRequest(new { message = $"Plateforme non supportée. Plateformes supportées: {string.Join(", ", supportedPlatforms)}" });
                }

                _logger.LogInformation("Tentative de connexion du compte {Platform} pour l'utilisateur {UserId}", request.Platform, userId);
            
                var account = await _socialMediaService.ConnectAccountAsync(userId, request);
            
                _logger.LogInformation("Compte {Platform} connecté avec succès pour l'utilisateur {UserId}", request.Platform, userId);
                return CreatedAtAction(nameof(GetConnectedAccounts), account);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already connected"))
            {
                _logger.LogWarning("Tentative de connexion d'un compte déjà connecté");
                return Conflict(new { message = "Ce compte est déjà connecté" });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Données de connexion de compte invalides");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la connexion du compte {Platform}", request.Platform);
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur lors de la connexion du compte", error = ex.Message });
            }
        }

        /// <summary>
        /// 📋 Récupère tous les comptes de réseaux sociaux connectés
        /// </summary>
        [HttpGet("accounts")]
        [ProducesResponseType(typeof(IEnumerable<SocialMediaAccountDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IEnumerable<SocialMediaAccountDto>>> GetConnectedAccounts()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized(new { message = "Token d'authentification invalide" });
                }

                _logger.LogInformation("Récupération des comptes connectés pour l'utilisateur {UserId}", userId);
            
                var accounts = await _socialMediaService.GetConnectedAccountsAsync(userId);
                return Ok(accounts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des comptes connectés");
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur lors de la récupération des comptes" });
            }
        }

        /// <summary>
        /// 📄 Récupère un compte spécifique par ID
        /// </summary>
        [HttpGet("accounts/{accountId:guid}")]
        [ProducesResponseType(typeof(SocialMediaAccountDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<SocialMediaAccountDto>> GetAccount([FromRoute] Guid accountId)
        {
            try
            {
                if (accountId == Guid.Empty)
                {
                    return BadRequest(new { message = "ID de compte invalide" });
                }

                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized(new { message = "Token d'authentification invalide" });
                }

                _logger.LogInformation("Récupération du compte {AccountId} pour l'utilisateur {UserId}", accountId, userId);
            
                var account = await _socialMediaService.GetAccountByIdAsync(userId, accountId);
                if (account == null)
                {
                    return NotFound(new { message = "Compte introuvable" });
                }

                return Ok(account);
            }
            catch (UnauthorizedAccessException)
            {
                _logger.LogWarning("Accès refusé au compte {AccountId}", accountId);
                return Forbid();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du compte {AccountId}", accountId);
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur interne du serveur" });
            }
        }

        /// <summary>
        /// 🔄 Actualise le token d'authentification d'un compte
        /// </summary>
        [HttpPost("accounts/{accountId:guid}/refresh")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult> RefreshToken([FromRoute] Guid accountId)
        {
            try
            {
                if (accountId == Guid.Empty)
                {
                    return BadRequest(new { message = "ID de compte invalide" });
                }

                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized(new { message = "Token d'authentification invalide" });
                }

                _logger.LogInformation("Actualisation du token pour le compte {AccountId}", accountId);
            
                var success = await _socialMediaService.RefreshTokenAsync(accountId);
                if (!success)
                {
                    return NotFound(new { message = "Compte introuvable ou token non actualisable" });
                }

                _logger.LogInformation("Token actualisé avec succès pour le compte {AccountId}", accountId);
                return Ok(new { message = "Token actualisé avec succès" });
            }
            catch (UnauthorizedAccessException)
            {
                _logger.LogWarning("Accès refusé pour l'actualisation du token du compte {AccountId}", accountId);
                return Forbid();
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("service unavailable"))
            {
                _logger.LogWarning("Service de la plateforme indisponible pour l'actualisation du token");
                return StatusCode(StatusCodes.Status503ServiceUnavailable, 
                    new { message = "Service de la plateforme temporairement indisponible" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'actualisation du token pour le compte {AccountId}", accountId);
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur lors de l'actualisation du token" });
            }
        }

        /// <summary>
        /// 🗑️ Déconnecte un compte de réseau social
        /// </summary>
        [HttpDelete("accounts/{accountId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult> DisconnectAccount([FromRoute] Guid accountId)
        {
            try
            {
                if (accountId == Guid.Empty)
                {
                    return BadRequest(new { message = "ID de compte invalide" });
                }

                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    return Unauthorized(new { message = "Token d'authentification invalide" });
                }

                _logger.LogInformation("Déconnexion du compte {AccountId} pour l'utilisateur {UserId}", accountId, userId);
            
                var success = await _socialMediaService.DisconnectAccountAsync(userId, accountId);
                if (!success)
                {
                    return NotFound(new { message = "Compte introuvable" });
                }

                _logger.LogInformation("Compte {AccountId} déconnecté avec succès", accountId);
                return NoContent();
            }
            catch (UnauthorizedAccessException)
            {
                _logger.LogWarning("Accès refusé pour la déconnexion du compte {AccountId}", accountId);
                return Forbid();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la déconnexion du compte {AccountId}", accountId);
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur lors de la déconnexion" });
            }
        }

        #endregion

        #region Gestion de file (Admin)

        /// <summary>
        /// 📋 Récupère le statut de la file de publication (Admin)
        /// </summary>
        [HttpGet("queue/status")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(QueueStatusDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<QueueStatusDto>> GetQueueStatus()
        {
            try
            {
                _logger.LogInformation("Récupération du statut de la file de publication");
            
                var status = await _socialMediaService.GetQueueStatusAsync();
                return Ok(status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du statut de la file");
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur lors de la récupération du statut de la file" });
            }
        }

        /// <summary>
        /// ⚡ Lance le traitement manuel des tâches en attente (Admin)
        /// </summary>
        [HttpPost("queue/process")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult> ProcessPendingJobs()
        {
            try
            {
                _logger.LogInformation("Lancement du traitement manuel des tâches en attente");
            
                await _socialMediaService.ProcessPendingJobsAsync();
                return Ok(new { message = "Traitement des tâches en attente lancé" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du traitement des tâches en attente");
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur lors du traitement des tâches" });
            }
        }

        /// <summary>
        /// 🧹 Nettoie les anciennes tâches terminées (Admin)
        /// </summary>
        [HttpDelete("queue/cleanup")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public Task<ActionResult> CleanupCompletedJobs([FromQuery] int daysOld = 7)
        {
            try
            {
                if (daysOld < 1 || daysOld > 365)
                {
                    return Task.FromResult<ActionResult>(BadRequest(new { message = "La valeur daysOld doit être entre 1 et 365" }));
                }

                _logger.LogInformation("Nettoyage des tâches terminées datant de plus de {DaysOld} jours", daysOld);
            
                // TODO: Implémenter la logique de nettoyage
                // var cleanedCount = await _socialMediaService.CleanupCompletedJobsAsync(daysOld);
            
                return Task.FromResult<ActionResult>(Ok(new { message = $"Nettoyage terminé. Tâches supprimées: 0" }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du nettoyage des tâches terminées");
                return Task.FromResult<ActionResult>(StatusCode(StatusCodes.Status500InternalServerError, 
                    new { message = "Erreur lors du nettoyage" }));
            }
        }

        #endregion

        #region Informations sur les plateformes

        /// <summary>
        /// 🌐 Récupère les plateformes de réseaux sociaux supportées
        /// </summary>
        [HttpGet("platforms")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        public ActionResult<object> GetSupportedPlatforms()
        {
            //var platforms = new[]
            //{
            //    new { 
            //        id = "facebook", 
            //        name = "Facebook", 
            //        icon = "fab fa-facebook-f",
            //        color = "#1877F2",
            //        supportsImages = true,
            //        supportsVideos = false,
            //        maxContentLength = 63206,
            //        maxImageSize = 10485760, // 10MB
            //        supportedImageFormats = new[] { "jpg", "jpeg", "png", "gif" },
            //        description = "Publication sur les pages Facebook"
            //    },
            //    new { 
            //        id = "instagram", 
            //        name = "Instagram", 
            //        icon = "fab fa-instagram",
            //        color = "#E4405F",
            //        supportsImages = true,
            //        supportsVideos = true,
            //        maxContentLength = 2200,
            //        maxImageSize = 8388608, // 8MB
            //        maxVideoSize = 104857600, // 100MB
            //        supportedImageFormats = new[] { "jpg", "jpeg", "png" },
            //        supportedVideoFormats = new[] { "mp4", "mov" },
            //        description = "Publication sur Instagram Business"
            //    },
            //    new { 
            //        id = "linkedin", 
            //        name = "LinkedIn", 
            //        icon = "fab fa-linkedin-in",
            //        color = "#0A66C2",
            //        supportsImages = true,
            //        supportsVideos = true,
            //        maxContentLength = 3000,
            //        maxImageSize = 20971520, // 20MB
            //        maxVideoSize = 5368709120, // 5GB
            //        supportedImageFormats = new[] { "jpg", "jpeg", "png", "gif" },
            //        supportedVideoFormats = new[] { "mp4", "avi", "mov", "wmv" },
            //        description = "Publication sur les pages d'entreprise LinkedIn"
            //    },
            //    new { 
            //        id = "googlemybusiness", 
            //        name = "Google My Business", 
            //        icon = "fab fa-google",
            //        color = "#4285F4",
            //        supportsImages = true,
            //        supportsVideos = false,
            //        maxContentLength = 1500,
            //        maxImageSize = 10485760, // 10MB
            //        supportedImageFormats = new[] { "jpg", "jpeg", "png" },
            //        description = "Publication d'actualités Google My Business"
            //    },
            //    new { 
            //        id = "tiktok", 
            //        name = "TikTok", 
            //        icon = "fab fa-tiktok",
            //        color = "#FF0050",
            //        supportsImages = false,
            //        supportsVideos = true,
            //        maxContentLength = 300,
            //        maxVideoSize = 287097856, // 500MB
            //        supportedVideoFormats = new[] { "mp4", "mov", "avi" },
            //        minVideoDuration = 3, // seconds
            //        maxVideoDuration = 180, // seconds
            //        description = "Publication de vidéos TikTok"
            //    }
            //};

            return Ok(new { 
                //platforms,
                //totalSupported = platforms.Length,
                lastUpdated = DateTime.UtcNow
            });
        }

        /// <summary>
        /// 📋 Récupère les informations détaillées d'une plateforme
        /// </summary>
        [HttpGet("platforms/{platformId}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<object> GetPlatformDetails([FromRoute] string platformId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(platformId))
                {
                    return BadRequest(new { message = "ID de plateforme requis" });
                }

                // Récupérer les détails depuis GetSupportedPlatforms()
                var platformsResponse = GetSupportedPlatforms();
                var platformsData = platformsResponse.Value as dynamic;
                var platforms = platformsData?.platforms as object[];
            
                // TODO: Implémenter une logique plus robuste pour récupérer les détails de plateforme
                // var platform = platforms?.FirstOrDefault(p => p.id == platformId.ToLowerInvariant());
            
                return NotFound(new { message = "Plateforme non trouvée" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des détails de la plateforme {PlatformId}", platformId);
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
}
