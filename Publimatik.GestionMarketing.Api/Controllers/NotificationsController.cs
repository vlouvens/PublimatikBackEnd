using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Notifications;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers
{
    /// <summary>
    /// ?? ContrôlUS Notifications - Gestion complète des notifications
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("?? Notifications")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly ILogger<NotificationsController> _logger;

        public NotificationsController(INotificationService notificationService, ILogger<NotificationsController> logger)
        {
            _notificationService = notificationService;
            _logger = logger;
        }

        /// <summary>
        /// ?? Récupère toutes les notifications de l'utilisatUS
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(Publimatik.Marketing.Application.DTOs.Common.PagedResult<NotificationDto>), 200)]
        public async Task<ActionResult<Publimatik.Marketing.Application.DTOs.Common.PagedResult<NotificationDto>>> GetNotifications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] bool unreadOnly = false,
            [FromQuery] string? type = null,
            [FromQuery] string? category = null)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Récupération des notifications pour l'utilisateur {UserId}", userId);

            var notifications = await _notificationService.GetNotificationsAsync(userId, page, pageSize, unreadOnly, type, category);
            return Ok(notifications);
        }

        /// <summary>
        /// ?? Récupère une notification spécifique
        /// </summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(NotificationDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<NotificationDto>> GetNotification(Guid id)
        {
            var userId = GetCurrentUserId();
            var notification = await _notificationService.GetNotificationAsync(id, userId);
        
            if (notification == null)
                return NotFound($"Notification {id} introuvable");

            return Ok(notification);
        }

        /// <summary>
        /// ? Marque une notification comme lue
        /// </summary>
        [HttpPatch("{id:guid}/read")]
        [ProducesResponseType(typeof(NotificationDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<NotificationDto>> MarkAsRead(Guid id)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Marquage de la notification {NotificationId} comme lue par {UserId}", id, userId);

            var notification = await _notificationService.MarkAsReadAsync(id, userId);
            if (notification == null)
                return NotFound($"Notification {id} introuvable");

            return Ok(notification);
        }

        /// <summary>
        /// ? Marque toutes les notifications comme lues
        /// </summary>
        [HttpPatch("mark-all-read")]
        [ProducesResponseType(typeof(BulkOperationResultDto), 200)]
        public async Task<ActionResult<BulkOperationResultDto>> MarkAllAsRead(
            [FromQuery] string? type = null,
            [FromQuery] string? category = null)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Marquage de toutes les notifications comme lues pour {UserId}", userId);

            var result = await _notificationService.MarkAllAsReadAsync(userId, type, category);
            return Ok(result);
        }

        /// <summary>
        /// ??? Supprime une notification
        /// </summary>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> DeleteNotification(Guid id)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Suppression de la notification {NotificationId} par {UserId}", id, userId);

            var success = await _notificationService.DeleteNotificationAsync(id, userId);
            if (!success)
                return NotFound($"Notification {id} introuvable");

            return NoContent();
        }

        /// <summary>
        /// ??? Supprime toutes les notifications lues
        /// </summary>
        [HttpDelete("clear-read")]
        [ProducesResponseType(typeof(BulkOperationResultDto), 200)]
        public async Task<ActionResult<BulkOperationResultDto>> ClearReadNotifications()
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Nettoyage des notifications lues pour {UserId}", userId);

            var result = await _notificationService.ClearReadNotificationsAsync(userId);
            return Ok(result);
        }

        /// <summary>
        /// ?? Statistiques des notifications
        /// </summary>
        [HttpGet("stats")]
        [ProducesResponseType(typeof(NotificationStatsDto), 200)]
        public async Task<ActionResult<NotificationStatsDto>> GetNotificationStats()
        {
            var userId = GetCurrentUserId();
            var stats = await _notificationService.GetNotificationStatsAsync(userId);
            return Ok(stats);
        }

        /// <summary>
        /// ?? Récupère les préférences de notification
        /// </summary>
        [HttpGet("preferences")]
        [ProducesResponseType(typeof(NotificationPreferencesDto), 200)]
        public async Task<ActionResult<NotificationPreferencesDto>> GetPreferences()
        {
            var userId = GetCurrentUserId();
            var preferences = await _notificationService.GetPreferencesAsync(userId);
            return Ok(preferences);
        }

        /// <summary>
        /// ?? Met à jour les préférences de notification
        /// </summary>
        [HttpPut("preferences")]
        [ProducesResponseType(typeof(NotificationPreferencesDto), 200)]
        public async Task<ActionResult<NotificationPreferencesDto>> UpdatePreferences([FromBody] UpdateNotificationPreferencesDto preferences)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des préférences de notification pour {UserId}", userId);

            var updatedPreferences = await _notificationService.UpdatePreferencesAsync(userId, preferences);
            return Ok(updatedPreferences);
        }

        /// <summary>
        /// ?? Envoi une notification personnalisée (admin)
        /// </summary>
        [HttpPost("send")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(NotificationDto), 201)]
        public async Task<ActionResult<NotificationDto>> SendNotification([FromBody] CreateNotificationDto notification)
        {
            var senderId = GetCurrentUserId();
            _logger.LogInformation("Envoi d'une notification personnalisée par {SenderId}", senderId);

            var sentNotification = await _notificationService.SendNotificationAsync(notification, senderId);
            return CreatedAtAction(nameof(GetNotification), new { id = sentNotification.Id }, sentNotification);
        }

        /// <summary>
        /// ?? Envoi une notification de diffusion (admin)
        /// </summary>
        [HttpPost("broadcast")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(BroadcastResultDto), 201)]
        public async Task<ActionResult<BroadcastResultDto>> BroadcastNotification([FromBody] CreateBroadcastNotificationDto broadcast)
        {
            var senderId = GetCurrentUserId();
            _logger.LogInformation("Envoi d'une notification de diffusion par {SenderId}", senderId);

            var result = await _notificationService.BroadcastNotificationAsync(broadcast, senderId);
            return CreatedAtAction(nameof(GetBroadcastStatus), new { id = result.BroadcastId }, result);
        }

        /// <summary>
        /// ?? Statut d'une diffusion
        /// </summary>
        [HttpGet("broadcast/{id:guid}/status")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(BroadcastStatusDto), 200)]
        public async Task<ActionResult<BroadcastStatusDto>> GetBroadcastStatus(Guid id)
        {
            var status = await _notificationService.GetBroadcastStatusAsync(id);
            return Ok(status);
        }

        /// <summary>
        /// ?? Test d'envoi de notification
        /// </summary>
        [HttpPost("test")]
        [ProducesResponseType(typeof(TestNotificationResultDto), 200)]
        public async Task<ActionResult<TestNotificationResultDto>> TestNotification([FromBody] TestNotificationDto testData)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Test de notification demandé par {UserId}", userId);

            var result = await _notificationService.TestNotificationAsync(userId, testData);
            return Ok(result);
        }

        /// <summary>
        /// ?? Notifications temps réel via WebSocket
        /// </summary>
        [HttpGet("realtime/subscribe")]
        public async Task<IActionResult> SubscribeToRealtime()
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Abonnement aux notifications temps réel pour {UserId}", userId);

            // Simulation d'abonnement WebSocket
            var subscriptionToken = await _notificationService.SubscribeToRealtimeAsync(userId);
        
            return Ok(new { 
                subscribed = true, 
                token = subscriptionToken,
                websocketUrl = $"/hub/notifications?token={subscriptionToken}"
            });
        }

        /// <summary>
        /// ?? Enregistre un token de notification push
        /// </summary>
        [HttpPost("push-tokens")]
        [ProducesResponseType(204)]
        public async Task<IActionResult> RegisterPushToken([FromBody] RegisterPushTokenDto tokenData)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Enregistrement d'un token push pour {UserId}", userId);

            await _notificationService.RegisterPushTokenAsync(userId, tokenData);
            return NoContent();
        }

        /// <summary>
        /// ?? Supprime un token de notification push
        /// </summary>
        [HttpDelete("push-tokens/{token}")]
        [ProducesResponseType(204)]
        public async Task<IActionResult> UnregisterPushToken(string token)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Suppression d'un token push pour {UserId}", userId);

            await _notificationService.UnregisterPushTokenAsync(userId, token);
            return NoContent();
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }
    }
}
