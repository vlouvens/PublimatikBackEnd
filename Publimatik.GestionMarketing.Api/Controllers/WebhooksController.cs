using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Webhooks;
using Publimatik.Marketing.Application.DTOs.Common;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// Contrôleur Webhooks - Gestion sécurisée des webhooks et intégrations
/// </summary>
[ApiController]
[Route("api/webhooks")]
[Authorize]
[Tags("Webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly IWebhookService _webhookService;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(IWebhookService webhookService, ILogger<WebhooksController> logger)
    {
        _webhookService = webhookService;
        _logger = logger;
    }

    /// <summary>
    /// Récupère tous les webhooks de l'utilisateur avec pagination
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<WebhookDto>), 200)]
    public async Task<ActionResult<PagedResult<WebhookDto>>> GetWebhooks([FromQuery] WebhookFilterDto webhookFilterDto)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Récupération des webhooks pour l'utilisateur {UserId}", userId);

        var webhooks = await _webhookService.GetWebhooksAsync(userId, webhookFilterDto);
        return Ok(webhooks);
    }

    /// <summary>
    /// Récupère un webhook spécifique avec ses détails complets
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(WebhookDetailsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookDetailsDto>> GetWebhook(Guid id)
    {
        var userId = GetCurrentUserId();
        var webhook = await _webhookService.GetWebhookAsync(id, userId);
        
        if (webhook == null)
        {
            _logger.LogWarning("Webhook {WebhookId} non trouvé pour l'utilisateur {UserId}", id, userId);
            return NotFound($"Webhook {id} introuvable");
        }

        return Ok(webhook);
    }

    /// <summary>
    /// Crée un nouveau webhook avec validation de sécurité
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(WebhookDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<WebhookDto>> CreateWebhook([FromBody] CreateWebhookDto webhook)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Création d'un webhook par l'utilisateur {UserId}", userId);

        try
        {
            var createdWebhook = await _webhookService.CreateWebhookAsync(userId, webhook);
            return CreatedAtAction(nameof(GetWebhook), new { id = createdWebhook.Id }, createdWebhook);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur de validation lors de la création du webhook par {UserId}", userId);
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Limite de webhooks atteinte pour l'utilisateur {UserId}", userId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Met à jour un webhook avec validation
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(WebhookDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<WebhookDto>> UpdateWebhook(Guid id, [FromBody] UpdateWebhookDto webhook)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Mise à jour du webhook {WebhookId} par {UserId}", id, userId);

        try
        {
            var updatedWebhook = await _webhookService.UpdateWebhookAsync(id, userId, webhook);
            if (updatedWebhook == null)
            {
                _logger.LogWarning("Tentative de mise à jour d'un webhook inexistant {WebhookId} par {UserId}", id, userId);
                return NotFound($"Webhook {id} introuvable");
            }

            return Ok(updatedWebhook);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur de validation lors de la mise à jour du webhook {WebhookId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Supprime un webhook
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteWebhook(Guid id)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Suppression du webhook {WebhookId} par {UserId}", id, userId);

        var success = await _webhookService.DeleteWebhookAsync(id, userId);
        if (!success)
        {
            _logger.LogWarning("Tentative de suppression d'un webhook inexistant {WebhookId} par {UserId}", id, userId);
            return NotFound($"Webhook {id} introuvable");
        }

        return NoContent();
    }

    /// <summary>
    /// Active/Désactive un webhook
    /// </summary>
    [HttpPatch("{id:guid}/toggle")]
    [ProducesResponseType(typeof(WebhookDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookDto>> ToggleWebhook(Guid id, [FromBody] ToggleWebhookDto toggle)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Basculement du statut du webhook {WebhookId} vers {IsActive} par {UserId}", id, toggle.IsActive, userId);

        var webhook = await _webhookService.ToggleWebhookAsync(id, userId, toggle.IsActive);
        if (webhook == null)
        {
            _logger.LogWarning("Tentative de basculement d'un webhook inexistant {WebhookId} par {UserId}", id, userId);
            return NotFound($"Webhook {id} introuvable");
        }

        return Ok(webhook);
    }

    /// <summary>
    /// Teste un webhook avec validation sécurisée
    /// </summary>
    [HttpPost("{id:guid}/test")]
    [ProducesResponseType(typeof(WebhookTestResultDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookTestResultDto>> TestWebhook(Guid id, [FromBody] TestWebhookDto? testData = null)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Test du webhook {WebhookId} demandé par {UserId}", id, userId);

        var testResult = await _webhookService.TestWebhookAsync(id, userId, testData);
        if (testResult == null)
        {
            _logger.LogWarning("Tentative de test d'un webhook inexistant {WebhookId} par {UserId}", id, userId);
            return NotFound($"Webhook {id} introuvable");
        }

        return Ok(testResult);
    }

    /// <summary>
    /// Statistiques d'un webhook
    /// </summary>
    [HttpGet("{id:guid}/stats")]
    [ProducesResponseType(typeof(WebhookStatsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookStatsDto>> GetWebhookStats(
        Guid id, 
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var stats = await _webhookService.GetWebhookStatsAsync(id, userId, startDate, endDate);
        
        if (stats == null)
        {
            _logger.LogWarning("Tentative d'accès aux stats d'un webhook inexistant {WebhookId} par {UserId}", id, userId);
            return NotFound($"Webhook {id} introuvable");
        }

        return Ok(stats);
    }

    /// <summary>
    /// Historique des exécutions d'un webhook avec pagination
    /// </summary>
    [HttpGet("{id:guid}/executions")]
    [ProducesResponseType(typeof(PagedResult<WebhookExecutionDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<PagedResult<WebhookExecutionDto>>> GetWebhookExecutions(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? status = null)
    {
        var userId = GetCurrentUserId();
        var executions = await _webhookService.GetWebhookExecutionsAsync(id, userId, page, pageSize, startDate, endDate, status);
        
        if (executions == null)
        {
            _logger.LogWarning("Tentative d'accès à l'historique d'un webhook inexistant {WebhookId} par {UserId}", id, userId);
            return NotFound($"Webhook {id} introuvable");
        }

        return Ok(executions);
    }

    /// <summary>
    /// Détails d'une exécution de webhook
    /// </summary>
    [HttpGet("executions/{executionId:guid}")]
    [ProducesResponseType(typeof(WebhookExecutionDetailsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookExecutionDetailsDto>> GetWebhookExecution(Guid executionId)
    {
        var userId = GetCurrentUserId();
        var execution = await _webhookService.GetWebhookExecutionAsync(executionId, userId);
        
        if (execution == null)
        {
            _logger.LogWarning("Exécution {ExecutionId} non trouvée pour l'utilisateur {UserId}", executionId, userId);
            return NotFound($"Exécution {executionId} introuvable");
        }

        return Ok(execution);
    }

    /// <summary>
    /// Relance une exécution échouée
    /// </summary>
    [HttpPost("executions/{executionId:guid}/retry")]
    [ProducesResponseType(typeof(WebhookExecutionDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookExecutionDto>> RetryWebhookExecution(Guid executionId)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Relance de l'exécution webhook {ExecutionId} par {UserId}", executionId, userId);

        var retryExecution = await _webhookService.RetryWebhookExecutionAsync(executionId, userId);
        if (retryExecution == null)
        {
            _logger.LogWarning("Exécution {ExecutionId} non trouvée pour relance par {UserId}", executionId, userId);
            return NotFound($"Exécution {executionId} introuvable");
        }

        return Ok(retryExecution);
    }

    /// <summary>
    /// Tableau de bord des webhooks
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(WebhookDashboardDto), 200)]
    public async Task<ActionResult<WebhookDashboardDto>> GetWebhookDashboard(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var dashboard = await _webhookService.GetWebhookDashboardAsync(userId, startDate, endDate);
        return Ok(dashboard);
    }

    /// <summary>
    /// Types d'événements disponibles
    /// </summary>
    [HttpGet("event-types")]
    [ProducesResponseType(typeof(List<WebhookEventTypeDto>), 200)]
    public async Task<ActionResult<List<WebhookEventTypeDto>>> GetAvailableEventTypes()
    {
        var eventTypes = await _webhookService.GetAvailableEventTypesAsync();
        return Ok(eventTypes);
    }

    /// <summary>
    /// Régénère le secret d'un webhook
    /// </summary>
    [HttpPost("{id:guid}/regenerate-secret")]
    [ProducesResponseType(typeof(WebhookSecretDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookSecretDto>> RegenerateWebhookSecret(Guid id)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Régénération du secret du webhook {WebhookId} par {UserId}", id, userId);

        var newSecret = await _webhookService.RegenerateWebhookSecretAsync(id, userId);
        if (newSecret == null)
        {
            _logger.LogWarning("Tentative de régénération du secret d'un webhook inexistant {WebhookId} par {UserId}", id, userId);
            return NotFound($"Webhook {id} introuvable");
        }

        return Ok(newSecret);
    }

    /// <summary>
    /// Templates de webhooks prédéfinis
    /// </summary>
    [HttpGet("templates")]
    [ProducesResponseType(typeof(List<WebhookTemplateDto>), 200)]
    public async Task<ActionResult<List<WebhookTemplateDto>>> GetWebhookTemplates()
    {
        var templates = await _webhookService.GetWebhookTemplatesAsync();
        return Ok(templates);
    }

    /// <summary>
    /// Crée un webhook à partir d'un template
    /// </summary>
    [HttpPost("from-template/{templateId}")]
    [ProducesResponseType(typeof(WebhookDto), 201)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<WebhookDto>> CreateWebhookFromTemplate(
        string templateId, 
        [FromBody] CreateWebhookFromTemplateDto webhookData)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Création d'un webhook à partir du template {TemplateId} par {UserId}", templateId, userId);

        try
        {
            var webhook = await _webhookService.CreateWebhookFromTemplateAsync(userId, templateId, webhookData);
            if (webhook == null)
            {
                _logger.LogWarning("Template {TemplateId} non trouvé", templateId);
                return NotFound($"Template {templateId} introuvable");
            }

            return CreatedAtAction(nameof(GetWebhook), new { id = webhook.Id }, webhook);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur de validation lors de la création depuis template {TemplateId}", templateId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Export des webhooks et exécutions
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileResult), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ExportWebhooks(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string format = "json",
        [FromQuery] bool includeExecutions = false)
    {
        var validFormats = new[] { "json", "csv" };
        if (!validFormats.Contains(format.ToLower()))
        {
            return BadRequest($"Format {format} non supporté. Formats valides: {string.Join(", ", validFormats)}");
        }

        var userId = GetCurrentUserId();
        _logger.LogInformation("Export des webhooks demandé par {UserId} en format {Format}", userId, format);

        try
        {
            var exportResult = await _webhookService.ExportWebhooksAsync(userId, startDate, endDate, format, includeExecutions);
            
            if (!exportResult.Success || exportResult.Data == null)
            {
                return BadRequest("Erreur lors de l'export des données");
            }

            return File(exportResult.Data, exportResult.ContentType!, exportResult.FileName);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur lors de l'export pour {UserId}", userId);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Opérations en lot sur les webhooks
    /// </summary>
    [HttpPost("bulk-operation")]
    [ProducesResponseType(typeof(BulkWebhookOperationResultDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<BulkWebhookOperationResultDto>> BulkOperation([FromBody] BulkWebhookOperationDto operation)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var validOperations = new[] { "activate", "deactivate", "delete", "test" };
        if (!validOperations.Contains(operation.Operation.ToLower()))
        {
            return BadRequest($"Opération {operation.Operation} non supportée. Opérations valides: {string.Join(", ", validOperations)}");
        }

        var userId = GetCurrentUserId();
        _logger.LogInformation("Opération en lot {Operation} sur {Count} webhooks par {UserId}", 
            operation.Operation, operation.WebhookIds.Count, userId);

        var result = await _webhookService.BulkOperationAsync(userId, operation);
        return Ok(result);
    }

    /// <summary>
    /// Nettoyage des logs de webhook
    /// </summary>
    [HttpPost("cleanup-logs")]
    [ProducesResponseType(typeof(WebhookLogCleanupResultDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<WebhookLogCleanupResultDto>> CleanupLogs([FromBody] WebhookLogCleanupDto cleanup)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Nettoyage des logs webhooks demandé par {UserId}", userId);

        var result = await _webhookService.CleanupLogsAsync(userId, cleanup);
        return Ok(result);
    }

    /// <summary>
    /// Configuration de notification d'un webhook
    /// </summary>
    [HttpGet("{id:guid}/notification-config")]
    [ProducesResponseType(typeof(WebhookNotificationConfigDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookNotificationConfigDto>> GetNotificationConfig(Guid id)
    {
        var userId = GetCurrentUserId();
        
        try
        {
            var config = await _webhookService.GetNotificationConfigAsync(id, userId);
            return Ok(config);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Webhook {id} introuvable");
        }
    }

    /// <summary>
    /// Met à jour la configuration de notification d'un webhook
    /// </summary>
    [HttpPut("{id:guid}/notification-config")]
    [ProducesResponseType(typeof(WebhookNotificationConfigDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookNotificationConfigDto>> UpdateNotificationConfig(
        Guid id, 
        [FromBody] WebhookNotificationConfigDto config)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        
        try
        {
            var updatedConfig = await _webhookService.UpdateNotificationConfigAsync(id, userId, config);
            return Ok(updatedConfig);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Webhook {id} introuvable");
        }
    }

    /// <summary>
    /// Configuration de sécurité d'un webhook
    /// </summary>
    [HttpGet("{id:guid}/security-config")]
    [ProducesResponseType(typeof(WebhookSecurityDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookSecurityDto>> GetSecurityConfig(Guid id)
    {
        var userId = GetCurrentUserId();
        
        try
        {
            var config = await _webhookService.GetSecurityConfigAsync(id, userId);
            return Ok(config);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Webhook {id} introuvable");
        }
    }

    /// <summary>
    /// Met à jour la configuration de sécurité d'un webhook
    /// </summary>
    [HttpPut("{id:guid}/security-config")]
    [ProducesResponseType(typeof(WebhookSecurityDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookSecurityDto>> UpdateSecurityConfig(
        Guid id, 
        [FromBody] WebhookSecurityDto config)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        
        try
        {
            var updatedConfig = await _webhookService.UpdateSecurityConfigAsync(id, userId, config);
            return Ok(updatedConfig);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Webhook {id} introuvable");
        }
    }

    /// <summary>
    /// Configuration de récupération d'un webhook
    /// </summary>
    [HttpGet("{id:guid}/recovery-config")]
    [ProducesResponseType(typeof(WebhookRecoveryConfigDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookRecoveryConfigDto>> GetRecoveryConfig(Guid id)
    {
        var userId = GetCurrentUserId();
        
        try
        {
            var config = await _webhookService.GetRecoveryConfigAsync(id, userId);
            return Ok(config);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Webhook {id} introuvable");
        }
    }

    /// <summary>
    /// Met à jour la configuration de récupération d'un webhook
    /// </summary>
    [HttpPut("{id:guid}/recovery-config")]
    [ProducesResponseType(typeof(WebhookRecoveryConfigDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<WebhookRecoveryConfigDto>> UpdateRecoveryConfig(
        Guid id, 
        [FromBody] WebhookRecoveryConfigDto config)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        
        try
        {
            var updatedConfig = await _webhookService.UpdateRecoveryConfigAsync(id, userId, config);
            return Ok(updatedConfig);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Webhook {id} introuvable");
        }
    }

    /// <summary>
    /// Validation d'URL de webhook
    /// </summary>
    [HttpPost("validate-url")]
    [ProducesResponseType(typeof(bool), 200)]
    public async Task<ActionResult<bool>> ValidateUrl([FromBody] string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return BadRequest("URL ne peut pas être vide");

        var isValid = await _webhookService.ValidateWebhookUrlAsync(url);
        return Ok(isValid);
    }

    /// <summary>
    /// État de santé des webhooks de l'utilisateur
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    public async Task<ActionResult<Dictionary<string, object>>> GetWebhooksHealth()
    {
        var userId = GetCurrentUserId();
        var health = await _webhookService.GetWebhooksHealthAsync(userId);
        return Ok(health);
    }

    /// <summary>
    /// Webhooks en échec
    /// </summary>
    [HttpGet("failing")]
    [ProducesResponseType(typeof(List<WebhookDto>), 200)]
    public async Task<ActionResult<List<WebhookDto>>> GetFailingWebhooks([FromQuery] int minFailures = 5)
    {
        var userId = GetCurrentUserId();
        var failingWebhooks = await _webhookService.GetFailingWebhooksAsync(userId, minFailures);
        return Ok(failingWebhooks);
    }

    /// <summary>
    /// Relance tous les webhooks en échec
    /// </summary>
    [HttpPost("retry-failing")]
    [ProducesResponseType(typeof(BulkWebhookOperationResultDto), 200)]
    public async Task<ActionResult<BulkWebhookOperationResultDto>> RetryFailingWebhooks([FromQuery] int minFailures = 5)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Relance des webhooks en échec pour {UserId}", userId);
        
        var result = await _webhookService.RetryFailingWebhooksAsync(userId, minFailures);
        return Ok(result);
    }

    /// <summary>
    /// Webhooks les plus actifs
    /// </summary>
    [HttpGet("most-active")]
    [ProducesResponseType(typeof(List<WebhookSummaryDto>), 200)]
    public async Task<ActionResult<List<WebhookSummaryDto>>> GetMostActiveWebhooks([FromQuery] int count = 10)
    {
        var userId = GetCurrentUserId();
        var activeWebhooks = await _webhookService.GetMostActiveWebhooksAsync(userId, count);
        return Ok(activeWebhooks);
    }

    /// <summary>
    /// Recherche dans les logs
    /// </summary>
    [HttpGet("search-logs")]
    [ProducesResponseType(typeof(WebhookLogPagedResultDto), 200)]
    public async Task<ActionResult<WebhookLogPagedResultDto>> SearchLogs(
        [FromQuery] string searchTerm,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return BadRequest("Terme de recherche requis");

        var userId = GetCurrentUserId();
        var results = await _webhookService.SearchWebhookLogsAsync(userId, searchTerm, page, pageSize);
        return Ok(results);
    }

    /// <summary>
    /// Données de tendance des webhooks
    /// </summary>
    [HttpGet("trends")]
    [ProducesResponseType(typeof(List<WebhookTrendDataDto>), 200)]
    public async Task<ActionResult<List<WebhookTrendDataDto>>> GetWebhookTrends(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string granularity = "daily")
    {
        var userId = GetCurrentUserId();
        
        var start = startDate ?? DateTime.UtcNow.AddDays(-30);
        var end = endDate ?? DateTime.UtcNow;
        
        if (start >= end)
            return BadRequest("La date de début doit être antérieure à la date de fin");

        var validGranularities = new[] { "hourly", "daily", "weekly", "monthly" };
        if (!validGranularities.Contains(granularity.ToLower()))
            return BadRequest($"Granularité invalide. Valeurs acceptées: {string.Join(", ", validGranularities)}");

        var trends = await _webhookService.GetWebhookTrendsAsync(userId, start, end, granularity);
        return Ok(trends);
    }

    /// <summary>
    /// Duplique un webhook
    /// </summary>
    [HttpPost("{id:guid}/duplicate")]
    [ProducesResponseType(typeof(WebhookDto), 201)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<WebhookDto>> DuplicateWebhook(Guid id, [FromBody] string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            return BadRequest("Nom requis pour le webhook dupliqué");

        var userId = GetCurrentUserId();
        _logger.LogInformation("Duplication du webhook {WebhookId} par {UserId}", id, userId);

        try
        {
            var duplicatedWebhook = await _webhookService.DuplicateWebhookAsync(id, userId, newName);
            return CreatedAtAction(nameof(GetWebhook), new { id = duplicatedWebhook.Id }, duplicatedWebhook);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Webhook {id} introuvable");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Rapport de sécurité des webhooks
    /// </summary>
    [HttpGet("security-report")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    public async Task<ActionResult<Dictionary<string, object>>> GetSecurityReport()
    {
        var userId = GetCurrentUserId();
        var report = await _webhookService.GenerateSecurityReportAsync(userId);
        return Ok(report);
    }

    /// <summary>
    /// Déclenche manuellement un événement webhook
    /// </summary>
    [HttpPost("trigger-event")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> TriggerEvent([FromBody] TriggerEventDto eventDto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Déclenchement manuel de l'événement {EventName} par {UserId}", eventDto.EventName, userId);

        await _webhookService.SendWebhookEventAsync(eventDto, userId);
        return Ok(new { Message = "Événement déclenché avec succès" });
    }

    /// <summary>
    /// Métriques globales (admin uniquement)
    /// </summary>
    [HttpGet("global-metrics")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<Dictionary<string, object>>> GetGlobalMetrics()
    {
        _logger.LogInformation("Récupération des métriques globales par admin");
        
        var metrics = await _webhookService.GetGlobalMetricsAsync();
        return Ok(metrics);
    }

    // Méthodes privées

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            _logger.LogWarning("ID utilisateur invalide ou manquant dans le token: {UserIdClaim}", userIdClaim);
            return Guid.Empty;
        }
        
        return userId;
    }
}
