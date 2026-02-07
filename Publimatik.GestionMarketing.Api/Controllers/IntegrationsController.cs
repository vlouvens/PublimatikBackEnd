using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Integrations;
using Publimatik.Marketing.Application.DTOs.Common;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// Contrôleur Integrations - Intégrations tierces et connecteurs
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Tags("🔗 Integrations")]
public class IntegrationsController : ControllerBase
{
    private readonly IIntegrationService _integrationService;
    private readonly ILogger<IntegrationsController> _logger;

    public IntegrationsController(IIntegrationService integrationService, ILogger<IntegrationsController> logger)
    {
        _integrationService = integrationService;
        _logger = logger;
    }

    /// <summary>
    /// 📋 Liste toutes les intégrations de l'utilisateur
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<IntegrationDto>), 200)]
    public async Task<ActionResult<List<IntegrationDto>>> GetIntegrations(
        [FromQuery] string? status = null,
        [FromQuery] string? type = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var filter = new IntegrationFilterDto { Status = status, Type = type };
            var integrations = await _integrationService.GetIntegrationsAsync(userId, filter);
            return Ok(integrations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔍 Détails d'une intégration spécifique
    /// </summary>
    [HttpGet("{integrationId:guid}")]
    [ProducesResponseType(typeof(IntegrationDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationDto>> GetIntegration(Guid integrationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var integration = await _integrationService.GetIntegrationAsync(integrationId, userId);
            
            if (integration == null)
                return NotFound($"Intégration {integrationId} introuvable");

            return Ok(integration);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ➕ Crée une nouvelle intégration
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(IntegrationDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<IntegrationDto>> CreateIntegration([FromBody] CreateIntegrationDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var integration = await _integrationService.CreateIntegrationAsync(userId, createDto);
            
            return CreatedAtAction(nameof(GetIntegration), new { integrationId = integration.Id }, integration);
        }
        catch (ValidationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de l'intégration");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✏️ Met à jour une intégration
    /// </summary>
    [HttpPut("{integrationId:guid}")]
    [ProducesResponseType(typeof(IntegrationDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<IntegrationDto>> UpdateIntegration(Guid integrationId, [FromBody] UpdateIntegrationDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var integration = await _integrationService.UpdateIntegrationAsync(integrationId, userId, updateDto);
            
            return Ok(integration);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🗑️ Supprime une intégration
    /// </summary>
    [HttpDelete("{integrationId:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteIntegration(Guid integrationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _integrationService.DeleteIntegrationAsync(integrationId, userId);
            
            if (!success)
                return NotFound($"Intégration {integrationId} introuvable");

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔄 Active/Désactive une intégration
    /// </summary>
    [HttpPatch("{integrationId:guid}/toggle")]
    [ProducesResponseType(typeof(IntegrationDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationDto>> ToggleIntegration(Guid integrationId, [FromBody] bool isActive)
    {
        try
        {
            var userId = GetCurrentUserId();
            var integration = await _integrationService.ToggleIntegrationAsync(integrationId, userId, isActive);
            
            return Ok(integration);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du basculement de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🧪 Teste une intégration
    /// </summary>
    [HttpPost("{integrationId:guid}/test")]
    [ProducesResponseType(typeof(IntegrationTestResultDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationTestResultDto>> TestIntegration(Guid integrationId, [FromBody] TestIntegrationDto? testDto = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var testResult = await _integrationService.TestIntegrationAsync(integrationId, userId, testDto ?? new TestIntegrationDto());
            
            return Ok(testResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔄 Synchronise une intégration
    /// </summary>
    [HttpPost("{integrationId:guid}/sync")]
    [ProducesResponseType(typeof(IntegrationSyncDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationSyncDto>> SyncIntegration(Guid integrationId, [FromQuery] string direction = "Bidirectional")
    {
        try
        {
            var userId = GetCurrentUserId();
            var syncResult = await _integrationService.SyncIntegrationAsync(integrationId, userId, direction);
            
            return Ok(syncResult);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📜 Historique des synchronisations
    /// </summary>
    [HttpGet("{integrationId:guid}/sync-history")]
    [ProducesResponseType(typeof(List<IntegrationSyncDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<List<IntegrationSyncDto>>> GetSyncHistory(
        Guid integrationId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? status = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var filter = new IntegrationSyncFilterDto { StartDate = startDate, EndDate = endDate, Status = status };
            var history = await _integrationService.GetSyncHistoryAsync(integrationId, userId, filter);
            
            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'historique de synchronisation pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔍 Détails d'une synchronisation
    /// </summary>
    [HttpGet("sync/{syncId:guid}")]
    [ProducesResponseType(typeof(IntegrationSyncDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationSyncDto>> GetSync(Guid syncId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var sync = await _integrationService.GetSyncAsync(syncId, userId);
            
            if (sync == null)
                return NotFound($"Synchronisation {syncId} introuvable");

            return Ok(sync);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la synchronisation {SyncId}", syncId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ❌ Annule une synchronisation en cours
    /// </summary>
    [HttpPost("sync/{syncId:guid}/cancel")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> CancelSync(Guid syncId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _integrationService.CancelSyncAsync(syncId, userId);
            
            if (!success)
                return NotFound($"Synchronisation {syncId} introuvable ou impossible à annuler");

            return Ok(new { message = "Synchronisation annulée avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de la synchronisation {SyncId}", syncId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📊 Statistiques d'une intégration
    /// </summary>
    [HttpGet("{integrationId:guid}/stats")]
    [ProducesResponseType(typeof(IntegrationStatsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationStatsDto>> GetIntegrationStats(
        Guid integrationId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var stats = await _integrationService.GetIntegrationStatsAsync(integrationId, userId, startDate, endDate);
            
            return Ok(stats);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📋 Types d'intégrations disponibles
    /// </summary>
    [HttpGet("types")]
    [ProducesResponseType(typeof(List<IntegrationTypeDto>), 200)]
    public async Task<ActionResult<List<IntegrationTypeDto>>> GetAvailableTypes()
    {
        try
        {
            var types = await _integrationService.GetAvailableTypesAsync();
            return Ok(types);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des types d'intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔍 Détails d'un type d'intégration
    /// </summary>
    [HttpGet("types/{type}")]
    [ProducesResponseType(typeof(IntegrationTypeDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationTypeDto>> GetIntegrationType(string type)
    {
        try
        {
            var integrationType = await _integrationService.GetIntegrationTypeAsync(type);
            
            if (integrationType == null)
                return NotFound($"Type d'intégration {type} introuvable");

            return Ok(integrationType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du type d'intégration {Type}", type);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🏢 Fournisseurs pour un type d'intégration
    /// </summary>
    [HttpGet("types/{integrationType}/providers")]
    [ProducesResponseType(typeof(List<IntegrationProviderDto>), 200)]
    public async Task<ActionResult<List<IntegrationProviderDto>>> GetProviders(string integrationType)
    {
        try
        {
            var providers = await _integrationService.GetProvidersAsync(integrationType);
            return Ok(providers);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des fournisseurs pour le type {IntegrationType}", integrationType);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔐 Initie l'authentification OAuth
    /// </summary>
    [HttpPost("{integrationId:guid}/oauth/initiate")]
    [ProducesResponseType(typeof(OAuthAuthenticationDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<OAuthAuthenticationDto>> InitiateOAuth(Guid integrationId, [FromBody] List<string>? additionalScopes = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var oauthAuth = await _integrationService.InitiateOAuthAsync(integrationId, userId, additionalScopes);
            
            return Ok(oauthAuth);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'initiation OAuth pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✅ Finalise l'authentification OAuth
    /// </summary>
    [HttpPost("{integrationId:guid}/oauth/complete")]
    [ProducesResponseType(typeof(IntegrationDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationDto>> CompleteOAuth(Guid integrationId, [FromBody] OAuthCallbackDto callbackDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var integration = await _integrationService.CompleteOAuthAsync(integrationId, userId, callbackDto);
            
            return Ok(integration);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (System.Security.SecurityException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la finalisation OAuth pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔄 Renouvelle les tokens OAuth
    /// </summary>
    [HttpPost("{integrationId:guid}/oauth/refresh")]
    [ProducesResponseType(typeof(IntegrationDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationDto>> RefreshOAuthTokens(Guid integrationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var integration = await _integrationService.RefreshOAuthTokensAsync(integrationId, userId);
            
            return Ok(integration);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du renouvellement des tokens OAuth pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🗺️ Configuration de mapping de champs
    /// </summary>
    [HttpGet("{integrationId:guid}/mapping/{entityType}")]
    [ProducesResponseType(typeof(MappingConfigDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<MappingConfigDto>> GetMappingConfig(Guid integrationId, string entityType)
    {
        try
        {
            var userId = GetCurrentUserId();
            var mappingConfig = await _integrationService.GetMappingConfigAsync(integrationId, userId, entityType);
            
            return Ok(mappingConfig);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration de mapping pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✏️ Met à jour la configuration de mapping
    /// </summary>
    [HttpPut("{integrationId:guid}/mapping")]
    [ProducesResponseType(typeof(MappingConfigDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<MappingConfigDto>> UpdateMappingConfig(Guid integrationId, [FromBody] MappingConfigDto mappingConfig)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var updatedConfig = await _integrationService.UpdateMappingConfigAsync(integrationId, userId, mappingConfig);
            
            return Ok(updatedConfig);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration de mapping pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📊 Dashboard des intégrations
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(IntegrationDashboardDto), 200)]
    public async Task<ActionResult<IntegrationDashboardDto>> GetDashboard()
    {
        try
        {
            var userId = GetCurrentUserId();
            var dashboard = await _integrationService.GetDashboardAsync(userId);
            
            return Ok(dashboard);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du dashboard des intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🚨 Alertes d'intégrations
    /// </summary>
    [HttpGet("alerts")]
    [ProducesResponseType(typeof(List<IntegrationAlertDto>), 200)]
    public async Task<ActionResult<List<IntegrationAlertDto>>> GetAlerts([FromQuery] bool includeResolved = false)
    {
        try
        {
            var userId = GetCurrentUserId();
            var alerts = await _integrationService.GetAlertsAsync(userId, includeResolved);
            
            return Ok(alerts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des alertes d'intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✅ Marque une alerte comme résolue
    /// </summary>
    [HttpPost("alerts/{alertId:guid}/resolve")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ResolveAlert(Guid alertId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _integrationService.ResolveAlertAsync(alertId, userId);
            
            if (!success)
                return NotFound($"Alerte {alertId} introuvable");

            return Ok(new { message = "Alerte résolue avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la résolution de l'alerte {AlertId}", alertId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📤 Exporte les données d'intégrations
    /// </summary>
    [HttpPost("export")]
    [ProducesResponseType(typeof(IntegrationExportResultDto), 200)]
    public async Task<ActionResult<IntegrationExportResultDto>> ExportIntegrations([FromBody] IntegrationExportDto exportDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var exportResult = await _integrationService.ExportIntegrationsAsync(userId, exportDto);
            
            return Ok(exportResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export des intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Opération en lot sur les intégrations
    /// </summary>
    [HttpPost("bulk-operation")]
    [ProducesResponseType(typeof(BulkIntegrationOperationResultDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<BulkIntegrationOperationResultDto>> BulkOperation([FromBody] BulkIntegrationOperationDto operationDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var result = await _integrationService.BulkOperationAsync(userId, operationDto);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'opération en lot sur les intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ⚙️ Configuration de synchronisation automatique
    /// </summary>
    [HttpGet("{integrationId:guid}/auto-sync")]
    [ProducesResponseType(typeof(AutoSyncConfigDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AutoSyncConfigDto>> GetAutoSyncConfig(Guid integrationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var config = await _integrationService.GetAutoSyncConfigAsync(integrationId, userId);
            
            return Ok(config);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration de sync auto pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✏️ Met à jour la configuration de synchronisation automatique
    /// </summary>
    [HttpPut("{integrationId:guid}/auto-sync")]
    [ProducesResponseType(typeof(AutoSyncConfigDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<AutoSyncConfigDto>> UpdateAutoSyncConfig(Guid integrationId, [FromBody] AutoSyncConfigDto configDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var updatedConfig = await _integrationService.UpdateAutoSyncConfigAsync(integrationId, userId, configDto);
            
            return Ok(updatedConfig);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration de sync auto pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📋 Modèles d'intégrations
    /// </summary>
    [HttpGet("templates")]
    [ProducesResponseType(typeof(List<IntegrationTemplateDto>), 200)]
    public async Task<ActionResult<List<IntegrationTemplateDto>>> GetTemplates([FromQuery] string? type = null)
    {
        try
        {
            var templates = await _integrationService.GetTemplatesAsync(type);
            return Ok(templates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des modèles d'intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🏗️ Crée une intégration depuis un modèle
    /// </summary>
    [HttpPost("templates/{templateId:guid}/create")]
    [ProducesResponseType(typeof(IntegrationDto), 201)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<IntegrationDto>> CreateFromTemplate(
        Guid templateId, 
        [FromBody] CreateFromTemplateRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var integration = await _integrationService.CreateFromTemplateAsync(
                userId, 
                templateId, 
                request.Name, 
                request.Configuration, 
                request.Credentials);
            
            return CreatedAtAction(nameof(GetIntegration), new { integrationId = integration.Id }, integration);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création d'intégration depuis le modèle {TemplateId}", templateId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔗 Webhooks d'une intégration
    /// </summary>
    [HttpGet("{integrationId:guid}/webhooks")]
    [ProducesResponseType(typeof(List<IntegrationWebhookDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<List<IntegrationWebhookDto>>> GetWebhooks(Guid integrationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var webhooks = await _integrationService.GetWebhooksAsync(integrationId, userId);
            
            return Ok(webhooks);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des webhooks pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ➕ Crée un webhook pour une intégration
    /// </summary>
    [HttpPost("{integrationId:guid}/webhooks")]
    [ProducesResponseType(typeof(IntegrationWebhookDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<IntegrationWebhookDto>> CreateWebhook(
        Guid integrationId, 
        [FromBody] CreateWebhookRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var webhook = await _integrationService.CreateWebhookAsync(
                integrationId, 
                userId, 
                request.Name, 
                request.Url, 
                request.Events);
            
            return CreatedAtAction(nameof(GetWebhooks), new { integrationId }, webhook);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du webhook pour l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✅ Valide la configuration d'une intégration
    /// </summary>
    [HttpPost("validate")]
    [ProducesResponseType(typeof(List<string>), 200)]
    public async Task<ActionResult<List<string>>> ValidateConfiguration([FromBody] ValidateConfigurationRequest request)
    {
        try
        {
            var errors = await _integrationService.ValidateConfigurationAsync(
                request.Type, 
                request.Provider, 
                request.Configuration, 
                request.Credentials);
            
            return Ok(errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation de la configuration");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔍 Recherche dans les intégrations
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(List<IntegrationDto>), 200)]
    public async Task<ActionResult<List<IntegrationDto>>> SearchIntegrations(
        [FromQuery, Required] string searchTerm,
        [FromQuery] string? status = null,
        [FromQuery] string? type = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var filter = new IntegrationFilterDto { Status = status, Type = type };
            var integrations = await _integrationService.SearchIntegrationsAsync(userId, searchTerm, filter);
            
            return Ok(integrations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche d'intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📋 Duplique une intégration
    /// </summary>
    [HttpPost("{integrationId:guid}/duplicate")]
    [ProducesResponseType(typeof(IntegrationDto), 201)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<IntegrationDto>> DuplicateIntegration(Guid integrationId, [FromBody] DuplicateIntegrationRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            var integration = await _integrationService.DuplicateIntegrationAsync(integrationId, userId, request.NewName);
            
            return CreatedAtAction(nameof(GetIntegration), new { integrationId = integration.Id }, integration);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la duplication de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔄 Force une synchronisation complète
    /// </summary>
    [HttpPost("{integrationId:guid}/force-sync")]
    [ProducesResponseType(typeof(IntegrationSyncDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<IntegrationSyncDto>> ForceSync(Guid integrationId, [FromQuery] bool fullSync = true)
    {
        try
        {
            var userId = GetCurrentUserId();
            var syncResult = await _integrationService.ForceSyncAsync(integrationId, userId, fullSync);
            
            return Ok(syncResult);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation forcée de l'intégration {IntegrationId}", integrationId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🏥 État de santé des intégrations
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    public async Task<ActionResult<Dictionary<string, object>>> GetIntegrationsHealth()
    {
        try
        {
            var userId = GetCurrentUserId();
            var health = await _integrationService.GetIntegrationsHealthAsync(userId);
            
            return Ok(health);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la santé des intégrations");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🧹 Nettoie les anciens logs de synchronisation
    /// </summary>
    [HttpPost("cleanup-logs")]
    [ProducesResponseType(typeof(IntegrationLogCleanupResultDto), 200)]
    public async Task<ActionResult<IntegrationLogCleanupResultDto>> CleanupSyncLogs([FromBody] IntegrationLogCleanupDto cleanupDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _integrationService.CleanupSyncLogsAsync(userId, cleanupDto);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des logs de synchronisation");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ⚠️ Intégrations nécessitant une attention
    /// </summary>
    [HttpGet("needs-attention")]
    [ProducesResponseType(typeof(List<IntegrationSummaryDto>), 200)]
    public async Task<ActionResult<List<IntegrationSummaryDto>>> GetIntegrationsNeedingAttention()
    {
        try
        {
            var userId = GetCurrentUserId();
            var integrations = await _integrationService.GetIntegrationsNeedingAttentionAsync(userId);
            
            return Ok(integrations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des intégrations nécessitant attention");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📊 Tendances des synchronisations
    /// </summary>
    [HttpGet("sync-trends")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    public async Task<ActionResult<Dictionary<string, object>>> GetSyncTrends(
        [FromQuery, Required] DateTime startDate,
        [FromQuery, Required] DateTime endDate)
    {
        try
        {
            var userId = GetCurrentUserId();
            var trends = await _integrationService.GetSyncTrendsAsync(userId, startDate, endDate);
            
            return Ok(trends);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des tendances de synchronisation");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ⚡ Test rapide de connectivité
    /// </summary>
    [HttpPost("quick-test")]
    [ProducesResponseType(typeof(Dictionary<string, bool>), 200)]
    public async Task<ActionResult<Dictionary<string, bool>>> QuickConnectivityTest([FromBody] List<Guid>? integrationIds = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var results = await _integrationService.QuickConnectivityTestAsync(userId, integrationIds);
            
            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test rapide de connectivité");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔄 Reconnecte automatiquement les intégrations expirées
    /// </summary>
    [HttpPost("auto-reconnect")]
    [ProducesResponseType(typeof(BulkIntegrationOperationResultDto), 200)]
    public async Task<ActionResult<BulkIntegrationOperationResultDto>> AutoReconnectExpired()
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _integrationService.AutoReconnectExpiredAsync(userId);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la reconnexion automatique des intégrations expirées");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📈 Statistiques d'utilisation
    /// </summary>
    [HttpGet("usage-stats")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    public async Task<ActionResult<Dictionary<string, object>>> GetUsageStats(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var stats = await _integrationService.GetUsageStatsAsync(userId, startDate, endDate);
            
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques d'utilisation");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📊 Métriques globales (admin uniquement)
    /// </summary>
    [HttpGet("global-metrics")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    [ProducesResponseType(403)]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<Dictionary<string, object>>> GetGlobalMetrics()
    {
        try
        {
            var metrics = await _integrationService.GetGlobalMetricsAsync();
            return Ok(metrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des métriques globales");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🧹 Nettoie tous les logs de synchronisation (admin uniquement)
    /// </summary>
    [HttpPost("admin/cleanup-all-logs")]
    [ProducesResponseType(typeof(IntegrationLogCleanupResultDto), 200)]
    [ProducesResponseType(403)]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<IntegrationLogCleanupResultDto>> CleanupAllSyncLogs([FromBody] IntegrationLogCleanupDto cleanupDto)
    {
        try
        {
            var result = await _integrationService.CleanupAllSyncLogsAsync(cleanupDto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage global des logs de synchronisation");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;
        
        throw new UnauthorizedAccessException("Utilisateur non authentifié");
    }

    // DTOs pour les requêtes
    public class CreateFromTemplateRequest
    {
        [Required]
        public required string Name { get; set; }
        public Dictionary<string, object> Configuration { get; set; } = new();
        public Dictionary<string, string> Credentials { get; set; } = new();
    }

    public class CreateWebhookRequest
    {
        [Required]
        public required string Name { get; set; }
        [Required]
        public required string Url { get; set; }
        public List<string> Events { get; set; } = new();
    }

    public class ValidateConfigurationRequest
    {
        [Required]
        public required string Type { get; set; }
        [Required]
        public required string Provider { get; set; }
        public Dictionary<string, object> Configuration { get; set; } = new();
        public Dictionary<string, string> Credentials { get; set; } = new();
    }

    public class DuplicateIntegrationRequest
    {
        [Required]
        public required string NewName { get; set; }
    }
}
