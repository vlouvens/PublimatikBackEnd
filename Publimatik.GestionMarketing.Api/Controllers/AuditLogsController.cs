using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.AuditLogs;
using Publimatik.Marketing.Application.DTOs.Common;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// ?? Contrôleur Audit Logs - Journalisation et traçabilité complète sécurisée
/// </summary>
[ApiController]
[Route("api/audit-logs")]
[Authorize]
[Tags("?? Audit Logs")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<AuditLogsController> _logger;

    public AuditLogsController(IAuditLogService auditLogService, ILogger<AuditLogsController> logger)
    {
        _auditLogService = auditLogService ?? throw new ArgumentNullException(nameof(auditLogService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// ?? Récupère les logs d'audit avec pagination et sécurité renforcée
    /// </summary>
    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AuditLogPagedResultDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<AuditLogPagedResultDto>> GetAuditLogs(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 50,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? action = null,
        [FromQuery] string? entityType = null,
        [FromQuery] Guid? userId = null,
        [FromQuery] string? ipAddress = null)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var clientIp = GetClientIpAddress();
            
            _logger.LogInformation("?? Récupération des logs d'audit par {UserId} depuis {IP} - Page: {Page}, Size: {PageSize}", 
                currentUserId, clientIp, page, pageSize);

            // Validation des dates pour éviter les requêtes abusives
            if (startDate.HasValue && endDate.HasValue)
            {
                if (startDate > endDate)
                {
                    _logger.LogWarning("?? Tentative de requête avec dates invalides par {UserId}", currentUserId);
                    return BadRequest("La date de début ne peut pas être postérieure à la date de fin");
                }

                var dateRange = endDate.Value - startDate.Value;
                if (dateRange.TotalDays > 365)
                {
                    _logger.LogWarning("?? Tentative de requête sur période trop longue par {UserId}: {Days} jours", currentUserId, dateRange.TotalDays);
                    return BadRequest("La période ne peut pas excéder 365 jours");
                }
            }

            // Limitation supplémentaire pour les utilisateurs non-SuperAdmin
            if (!User.IsInRole("SuperAdmin") && pageSize > 50)
            {
                pageSize = 50;
                _logger.LogInformation("?? Limitation du pageSize à 50 pour utilisateur non-SuperAdmin {UserId}", currentUserId);
            }

            // Création du filtre sécurisé
            var filter = new AuditLogFilterDto
            {
                Action = SanitizeInput(action),
                EntityType = SanitizeInput(entityType),
                UserId = userId,
                FromDate = startDate,
                ToDate = endDate,
                IpAddress = SanitizeInput(ipAddress)
            };

            var logs = await _auditLogService.GetAuditLogsAsync(page, pageSize, filter);
            
            _logger.LogInformation("? Logs d'audit récupérés avec succès: {Count} éléments", logs.Items?.Count() ?? 0);
            return Ok(logs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des logs d'audit");
            return StatusCode(500, "Erreur interne du serveur lors de la récupération des logs");
        }
    }

    /// <summary>
    /// ?? Récupère un log d'audit spécifique avec vérification de sécurité
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AuditLogDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AuditLogDto>> GetAuditLog(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                _logger.LogWarning("?? Tentative d'accès avec ID invalide");
                return BadRequest("ID de log invalide");
            }

            var currentUserId = GetCurrentUserId();
            _logger.LogInformation("?? Récupération du log {LogId} par {UserId}", id, currentUserId);

            var log = await _auditLogService.GetAuditLogAsync(id);
            if (log == null)
            {
                _logger.LogWarning("?? Log d'audit {LogId} non trouvé", id);
                return NotFound($"Log d'audit {id} introuvable");
            }

            _logger.LogInformation("? Log d'audit {LogId} récupéré avec succès", id);
            return Ok(log);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération du log {LogId}", id);
            return StatusCode(500, "Erreur interne du serveur lors de la récupération du log");
        }
    }

    /// <summary>
    /// ?? Activités de l'utilisateur courant (accès limité et sécurisé)
    /// </summary>
    [HttpGet("my-activities")]
    [ProducesResponseType(typeof(List<AuditLogDto>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<List<AuditLogDto>>> GetMyActivities(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 20)] int pageSize = 10, // Limite réduite pour les utilisateurs normaux
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? action = null)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == Guid.Empty)
            {
                _logger.LogWarning("?? Tentative d'accès aux activités sans utilisateur authentifié");
                return Unauthorized("Utilisateur non authentifié");
            }

            _logger.LogInformation("?? Récupération des activités pour {UserId}", currentUserId);

            // Validation des dates avec limite de 30 jours pour les utilisateurs normaux
            if (startDate.HasValue && endDate.HasValue)
            {
                if (startDate > endDate)
                {
                    return BadRequest("La date de début ne peut pas être postérieure à la date de fin");
                }

                var timeSpan = endDate.Value - startDate.Value;
                if (timeSpan.TotalDays > 30)
                {
                    _logger.LogWarning("?? Tentative d'accès sur période trop longue par {UserId}: {Days} jours", currentUserId, timeSpan.TotalDays);
                    return BadRequest("La période ne peut pas dépasser 30 jours pour vos propres activités");
                }
            }

            // Si pas de dates spécifiées, limiter aux 7 derniers jours
            if (!startDate.HasValue || !endDate.HasValue)
            {
                endDate = DateTime.UtcNow;
                startDate = endDate.Value.AddDays(-7);
            }

            var activities = await _auditLogService.GetUserActivityAsync(currentUserId, startDate, endDate);
            
            // Application de la pagination côté contrôleur pour plus de sécurité
            var pagedActivities = activities
                .Where(a => string.IsNullOrEmpty(action) || a.Action.Contains(action, StringComparison.OrdinalIgnoreCase))
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            _logger.LogInformation("? Activités récupérées pour {UserId}: {Count} éléments", currentUserId, pagedActivities.Count);
            return Ok(pagedActivities);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des activités utilisateur");
            return StatusCode(500, "Erreur interne du serveur lors de la récupération des activités");
        }
    }

    /// <summary>
    /// ?? Recherche sécurisée dans les logs d'audit
    /// </summary>
    [HttpGet("search")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AuditSearchResultDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<AuditSearchResultDto>> SearchAuditLogs(
        [FromQuery, Required, MinLength(3)] string query,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 50,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? action = null,
        [FromQuery] Guid? userId = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 3)
            {
                return BadRequest("La requête de recherche doit contenir au moins 3 caractères");
            }

            // Protection contre les injections et requêtes malveillantes
            var sanitizedQuery = SanitizeSearchQuery(query);
            if (string.IsNullOrEmpty(sanitizedQuery))
            {
                return BadRequest("Requête de recherche non valide");
            }

            var currentUserId = GetCurrentUserId();
            _logger.LogInformation("?? Recherche d'audit par {UserId}: {Query}", currentUserId, sanitizedQuery);

            var searchDto = new AuditSearchDto
            {
                Query = sanitizedQuery,
                Action = SanitizeInput(action),
                UserId = userId,
                FromDate = startDate,
                ToDate = endDate,
                Page = page,
                PageSize = pageSize
            };

            var results = await _auditLogService.SearchAuditLogsAsync(searchDto);
            
            _logger.LogInformation("? Recherche d'audit terminée: {Count} résultats", results.Items?.Count() ?? 0);
            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la recherche dans les logs d'audit");
            return StatusCode(500, "Erreur interne du serveur lors de la recherche");
        }
    }

    /// <summary>
    /// ?? Statistiques des logs d'audit (accès restreint)
    /// </summary>
    [HttpGet("stats")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AuditStatsDto), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<AuditStatsDto>> GetAuditLogStats(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            _logger.LogInformation("?? Récupération des statistiques d'audit par {UserId}", currentUserId);

            // Limitation de la période pour les statistiques
            if (startDate.HasValue && endDate.HasValue)
            {
                var period = endDate.Value - startDate.Value;
                if (period.TotalDays > 90 && !User.IsInRole("SuperAdmin"))
                {
                    return BadRequest("La période de statistiques ne peut pas excéder 90 jours");
                }
            }

            var filter = new AuditLogFilterDto
            {
                FromDate = startDate,
                ToDate = endDate
            };

            var stats = await _auditLogService.GetAuditStatsAsync(startDate, endDate, filter);
            
            _logger.LogInformation("? Statistiques d'audit récupérées avec succès");
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des statistiques d'audit");
            return StatusCode(500, "Erreur interne du serveur lors de la récupération des statistiques");
        }
    }

    /// <summary>
    /// ?? Tableau de bord sécurisé des audits
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AuditDashboardDto), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<AuditDashboardDto>> GetDashboard()
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            _logger.LogInformation("?? Accès au dashboard d'audit par {UserId}", currentUserId);

            var dashboard = await _auditLogService.GetDashboardAsync();
            
            _logger.LogInformation("? Dashboard d'audit récupéré avec succès");
            return Ok(dashboard);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération du dashboard d'audit");
            return StatusCode(500, "Erreur interne du serveur lors de la récupération du dashboard");
        }
    }

    /// <summary>
    /// ?? Événements de sécurité récents (accès hautement restreint)
    /// </summary>
    [HttpGet("security-events")]
    [Authorize(Policy = "SuperAdminOnly")]
    [ProducesResponseType(typeof(List<AuditLogDto>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<List<AuditLogDto>>> GetSecurityEvents(
        [FromQuery, Range(1, 100)] int count = 20,
        [FromQuery] DateTime? since = null)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            _logger.LogInformation("?? Accès aux événements de sécurité par SuperAdmin {UserId}", currentUserId);

            var events = await _auditLogService.GetSecurityEventsAsync(count, since);
            
            _logger.LogInformation("? Événements de sécurité récupérés: {Count}", events.Count);
            return Ok(events);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération des événements de sécurité");
            return StatusCode(500, "Erreur interne du serveur lors de la récupération des événements de sécurité");
        }
    }

    /// <summary>
    /// ? Ajoute un log d'audit personnalisé sécurisé
    /// </summary>
    [HttpPost("custom")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AuditLogDto), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<AuditLogDto>> CreateCustomAuditLog(
        [FromBody] CreateCustomAuditLogDto customLog)
    {
        try
        {
            if (customLog == null)
            {
                return BadRequest("Les données du log sont obligatoires");
            }

            // Validation et assainissement des données
            if (string.IsNullOrWhiteSpace(customLog.Action) || customLog.Action.Length > 100)
            {
                return BadRequest("L'action doit être spécifiée et ne pas dépasser 100 caractères");
            }

            if (string.IsNullOrWhiteSpace(customLog.EntityType) || customLog.EntityType.Length > 50)
            {
                return BadRequest("Le type d'entité doit être spécifié et ne pas dépasser 50 caractères");
            }

            var currentUserId = GetCurrentUserId();
            var clientIp = GetClientIpAddress();
            
            _logger.LogInformation("? Création d'un log d'audit personnalisé par {UserId}", currentUserId);

            // Conversion sécurisée vers CreateAuditLogDto
            var auditLog = new CreateAuditLogDto
            {
                Action = SanitizeInput(customLog.Action) ?? "CUSTOM_ACTION",
                EntityType = SanitizeInput(customLog.EntityType) ?? "UNKNOWN",
                EntityId = SanitizeInput(customLog.EntityId) ?? "N/A",
                Metadata = CreateSecureMetadata(customLog.Metadata, currentUserId, clientIp, customLog.Description)
            };

            var createdLog = await _auditLogService.CreateAuditLogAsync(auditLog);
            
            _logger.LogInformation("? Log d'audit personnalisé créé avec succès: {LogId}", createdLog.Id);
            return CreatedAtAction(nameof(GetAuditLog), new { id = createdLog.Id }, createdLog);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la création du log d'audit personnalisé");
            return StatusCode(500, "Erreur interne du serveur lors de la création du log");
        }
    }

    /// <summary>
    /// ?? Trace complète et sécurisée d'une entité
    /// </summary>
    [HttpGet("entity-trace/{entityType}/{entityId}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(List<AuditLogDto>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<ActionResult<List<AuditLogDto>>> GetEntityTrace(
        string entityType, 
        string entityId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(entityType) || string.IsNullOrWhiteSpace(entityId))
            {
                return BadRequest("Le type d'entité et l'ID sont obligatoires");
            }

            // Validation et assainissement des paramètres
            entityType = SanitizeInput(entityType);
            entityId = SanitizeInput(entityId);

            if (string.IsNullOrEmpty(entityType) || string.IsNullOrEmpty(entityId))
            {
                return BadRequest("Paramètres d'entité non valides");
            }

            var currentUserId = GetCurrentUserId();
            _logger.LogInformation("?? Récupération de la trace pour {EntityType}:{EntityId} par {UserId}", 
                entityType, entityId, currentUserId);

            var trace = await _auditLogService.GetEntityAuditTrailAsync(entityType, entityId);
            
            _logger.LogInformation("? Trace d'entité récupérée: {Count} entrées", trace.Count);
            return Ok(trace);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "? Erreur lors de la récupération de la trace d'entité");
            return StatusCode(500, "Erreur interne du serveur lors de la récupération de la trace");
        }
    }

    #region Méthodes utilitaires privées sécurisées

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            return userId;
        }

        _logger.LogWarning("?? Impossible de récupérer l'ID utilisateur depuis les claims");
        return Guid.Empty;
    }

    private string GetClientIpAddress()
    {
        // Vérification sécurisée des headers de proxy
        var ipAddress = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(ipAddress))
        {
            // Prendre la première IP et valider le format
            ipAddress = ipAddress.Split(',')[0].Trim();
            if (System.Net.IPAddress.TryParse(ipAddress, out _))
            {
                return ipAddress;
            }
        }

        // Fallback vers X-Real-IP avec validation
        ipAddress = Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(ipAddress) && System.Net.IPAddress.TryParse(ipAddress, out _))
        {
            return ipAddress;
        }

        // Fallback final vers RemoteIpAddress
        var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        return remoteIp ?? "Unknown";
    }

    private static string? SanitizeInput(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        // Suppression des caractères dangereux et limitation de longueur
        var sanitized = input.Trim()
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#x27;")
            .Replace("&", "&amp;");

        return sanitized.Length > 255 ? sanitized[..255] : sanitized;
    }

    private static string SanitizeSearchQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return string.Empty;

        // Nettoyage spécifique pour les requêtes de recherche
        var sanitized = query.Trim()
            .Replace("<script", "", StringComparison.OrdinalIgnoreCase)
            .Replace("javascript:", "", StringComparison.OrdinalIgnoreCase)
            .Replace("eval(", "", StringComparison.OrdinalIgnoreCase)
            .Replace("expression(", "", StringComparison.OrdinalIgnoreCase);

        // Limitation à 100 caractères pour les recherches
        return sanitized.Length > 100 ? sanitized[..100] : sanitized;
    }

    private static Dictionary<string, object> CreateSecureMetadata(
        Dictionary<string, object>? originalMetadata, 
        Guid userId, 
        string clientIp, 
        string? description)
    {
        var metadata = new Dictionary<string, object>
        {
            ["CreatedByUserId"] = userId,
            ["CreatedAt"] = DateTime.UtcNow,
            ["IpAddress"] = clientIp,
            ["UserAgent"] = "Custom-Entry",
            ["SecurityLevel"] = "Manual"
        };

        if (!string.IsNullOrWhiteSpace(description))
        {
            metadata["Description"] = SanitizeInput(description) ?? "";
        }

        // Ajout sécurisé des métadonnées originales
        if (originalMetadata != null)
        {
            foreach (var kvp in originalMetadata.Take(10)) // Limite à 10 entrées
            {
                var key = SanitizeInput(kvp.Key);
                if (!string.IsNullOrEmpty(key) && !metadata.ContainsKey(key))
                {
                    var value = kvp.Value?.ToString();
                    if (!string.IsNullOrEmpty(value))
                    {
                        metadata[key] = SanitizeInput(value) ?? "";
                    }
                }
            }
        }

        return metadata;
    }

    #endregion
}
