using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Backups;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// 🔄 Contrôleur Backup & Export - Sauvegarde et export de données avec sécurité renforcée
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Tags("🔄 Backup & Export")]
public class BackupController : ControllerBase
{
    private readonly IBackupService _backupService;
    private readonly ILogger<BackupController> _logger;

    public BackupController(IBackupService backupService, ILogger<BackupController> logger)
    {
        _backupService = backupService;
        _logger = logger;
    }

    #region Gestion des sauvegardes principales

    /// <summary>
    /// 📋 Récupère la liste des sauvegardes avec pagination et filtres
    /// </summary>
    /// <param name="page">Numéro de page (défaut: 1)</param>
    /// <param name="pageSize">Taille de page (défaut: 20, max: 100)</param>
    /// <param name="status">Statut de filtrage (Pending, Running, Completed, Failed)</param>
    /// <param name="type">Type de sauvegarde (Full, Incremental, Database, Files)</param>
    /// <param name="startDate">Date de début de filtrage</param>
    /// <param name="endDate">Date de fin de filtrage</param>
    /// <param name="createdBy">Filtrer par créateur</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BackupDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PagedResult<BackupDto>>> GetBackups(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? type = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? createdBy = null)
    {
        try
        {
            _logger.LogInformation("Récupération des sauvegardes - Page: {Page}, PageSize: {PageSize}, Status: {Status}", 
                page, pageSize, status);

            // Validation des dates
            if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            {
                return BadRequest(new { message = "La date de début ne peut pas être postérieure à la date de fin" });
            }

            var filter = new BackupFilterDto
            {
                Status = status,
                Type = type,
                FromDate = startDate,
                ToDate = endDate,
                CreatedBy = createdBy
            };

            var backups = await _backupService.GetBackupsAsync(filter);
            
            // Pagination manuelle (en production, utiliser la pagination côté base de données)
            var totalCount = backups.Count;
            var pagedBackups = backups
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var result = new PagedResult<BackupDto>
            {
                Items = pagedBackups,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des sauvegardes");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération des sauvegardes" });
        }
    }

    /// <summary>
    /// 📄 Récupère les détails d'une sauvegarde spécifique
    /// </summary>
    /// <param name="id">Identifiant unique de la sauvegarde</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BackupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BackupDto>> GetBackup([FromRoute] Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de sauvegarde invalide" });
            }

            _logger.LogInformation("Récupération de la sauvegarde {BackupId}", id);

            var backup = await _backupService.GetBackupAsync(id);
            if (backup == null)
            {
                _logger.LogWarning("Sauvegarde {BackupId} non trouvée", id);
                return NotFound(new { message = $"Sauvegarde {id} introuvable" });
            }

            return Ok(backup);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la sauvegarde {BackupId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération de la sauvegarde" });
        }
    }

    /// <summary>
    /// ➕ Crée une nouvelle sauvegarde
    /// </summary>
    /// <param name="request">Paramètres de création de la sauvegarde</param>
    [HttpPost]
    [ProducesResponseType(typeof(BackupDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BackupDto>> CreateBackup([FromBody] CreateBackupDto request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de création invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Création d'une sauvegarde '{Name}' de type {Type} par l'utilisateur {UserId}", 
                request.Name, request.Type, userId);

            var backup = await _backupService.CreateBackupAsync(request);

            return CreatedAtAction(nameof(GetBackup), new { id = backup.Id }, backup);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur de validation lors de la création de sauvegarde");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la sauvegarde");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la création de la sauvegarde" });
        }
    }

    /// <summary>
    /// 🗑️ Supprime une sauvegarde
    /// </summary>
    /// <param name="id">Identifiant unique de la sauvegarde</param>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteBackup([FromRoute] Guid id)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de sauvegarde invalide" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Suppression de la sauvegarde {BackupId} par l'utilisateur {UserId}", id, userId);

            var success = await _backupService.DeleteBackupAsync(id);
            if (!success)
            {
                _logger.LogWarning("Tentative de suppression d'une sauvegarde inexistante ou non supprimable {BackupId}", id);
                return NotFound(new { message = $"Sauvegarde {id} introuvable ou non supprimable" });
            }

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Impossible de supprimer la sauvegarde {BackupId}", id);
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la sauvegarde {BackupId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la suppression de la sauvegarde" });
        }
    }

    #endregion

    #region Restauration et récupération

    /// <summary>
    /// 🔄 Restaure des données depuis une sauvegarde
    /// </summary>
    /// <param name="id">Identifiant de la sauvegarde</param>
    /// <param name="request">Paramètres de restauration</param>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(typeof(RestoreResultDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RestoreResultDto>> RestoreBackup(
        [FromRoute] Guid id, 
        [FromBody] RestoreBackupDto request)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de sauvegarde invalide" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Données de restauration invalides" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Restauration de la sauvegarde {BackupId} demandée par l'utilisateur {UserId}", id, userId);

            var result = await _backupService.RestoreBackupAsync(request);
            
            if (!result.Success)
            {
                if (result.Message?.Contains("not found") == true)
                {
                    return NotFound(new { message = result.Message });
                }
                return Conflict(new { message = result.Message ?? "Échec de la restauration" });
            }

            return Accepted(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la restauration de la sauvegarde {BackupId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la restauration" });
        }
    }

    /// <summary>
    /// ✅ Valide l'intégrité d'une sauvegarde
    /// </summary>
    /// <param name="id">Identifiant de la sauvegarde</param>
    /// <param name="validateIntegrity">Valider l'intégrité du fichier</param>
    /// <param name="validateChecksum">Valider le checksum</param>
    /// <param name="validateContent">Valider le contenu</param>
    [HttpPost("{id:guid}/validate")]
    [ProducesResponseType(typeof(BackupValidationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BackupValidationResultDto>> ValidateBackup(
        [FromRoute] Guid id,
        [FromQuery] bool validateIntegrity = true,
        [FromQuery] bool validateChecksum = true,
        [FromQuery] bool validateContent = false)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de sauvegarde invalide" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Validation de la sauvegarde {BackupId} par l'utilisateur {UserId}", id, userId);

            var validationDto = new BackupValidationDto
            {
                BackupId = id,
                ValidateIntegrity = validateIntegrity,
                ValidateChecksum = validateChecksum,
                ValidateContent = validateContent
            };

            var result = await _backupService.ValidateBackupAsync(validationDto);
            
            if (result.ValidationResults?.Contains("Backup not found") == true)
            {
                return NotFound(new { message = $"Sauvegarde {id} introuvable" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation de la sauvegarde {BackupId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la validation" });
        }
    }

    #endregion

    #region Planifications et automatisation

    /// <summary>
    /// 📅 Récupère les planifications de sauvegarde
    /// </summary>
    [HttpGet("schedules")]
    [ProducesResponseType(typeof(List<BackupScheduleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<BackupScheduleDto>>> GetBackupSchedules()
    {
        try
        {
            _logger.LogInformation("Récupération des planifications de sauvegarde");
            var schedules = await _backupService.GetBackupSchedulesAsync();
            return Ok(schedules);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des planifications");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération des planifications" });
        }
    }

    /// <summary>
    /// ➕ Crée une planification de sauvegarde
    /// </summary>
    /// <param name="scheduleDto">Paramètres de planification</param>
    [HttpPost("schedules")]
    [ProducesResponseType(typeof(BackupScheduleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BackupScheduleDto>> CreateBackupSchedule([FromBody] BackupScheduleDto scheduleDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Données de planification invalides" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Création d'une planification de sauvegarde '{Name}' par l'utilisateur {UserId}", 
                scheduleDto.Name, userId);

            var schedule = await _backupService.CreateBackupScheduleAsync(scheduleDto);
            return CreatedAtAction(nameof(GetBackupSchedules), schedule);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur de validation lors de la création de planification");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la planification");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la création de la planification" });
        }
    }

    /// <summary>
    /// ✏️ Met à jour une planification de sauvegarde
    /// </summary>
    /// <param name="scheduleId">Identifiant de la planification</param>
    /// <param name="scheduleDto">Nouvelles données de planification</param>
    [HttpPut("schedules/{scheduleId:guid}")]
    [ProducesResponseType(typeof(BackupScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BackupScheduleDto>> UpdateBackupSchedule(
        [FromRoute] Guid scheduleId, 
        [FromBody] BackupScheduleDto scheduleDto)
    {
        try
        {
            if (scheduleId == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de planification invalide" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Données de planification invalides" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour de la planification {ScheduleId} par l'utilisateur {UserId}", 
                scheduleId, userId);

            var updatedSchedule = await _backupService.UpdateBackupScheduleAsync(scheduleId, scheduleDto);
            return Ok(updatedSchedule);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Planification {ScheduleId} non trouvée", scheduleId);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la planification {ScheduleId}", scheduleId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la mise à jour de la planification" });
        }
    }

    /// <summary>
    /// 🗑️ Supprime une planification de sauvegarde
    /// </summary>
    /// <param name="scheduleId">Identifiant de la planification</param>
    [HttpDelete("schedules/{scheduleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteBackupSchedule([FromRoute] Guid scheduleId)
    {
        try
        {
            if (scheduleId == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de planification invalide" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Suppression de la planification {ScheduleId} par l'utilisateur {UserId}", 
                scheduleId, userId);

            var success = await _backupService.DeleteBackupScheduleAsync(scheduleId);
            if (!success)
            {
                return NotFound(new { message = $"Planification {scheduleId} introuvable" });
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la planification {ScheduleId}", scheduleId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la suppression de la planification" });
        }
    }

    /// <summary>
    /// 🔄 Active/désactive une planification de sauvegarde
    /// </summary>
    /// <param name="scheduleId">Identifiant de la planification</param>
    /// <param name="enabled">État souhaité (actif/inactif)</param>
    [HttpPatch("schedules/{scheduleId:guid}/toggle")]
    [ProducesResponseType(typeof(BackupScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BackupScheduleDto>> ToggleSchedule(
        [FromRoute] Guid scheduleId, 
        [FromQuery] bool enabled)
    {
        try
        {
            if (scheduleId == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de planification invalide" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Basculement de l'état de la planification {ScheduleId} vers {Enabled} par l'utilisateur {UserId}", 
                scheduleId, enabled, userId);

            var updatedSchedule = await _backupService.ToggleScheduleAsync(scheduleId, enabled);
            return Ok(updatedSchedule);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Planification {ScheduleId} non trouvée", scheduleId);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du basculement de la planification {ScheduleId}", scheduleId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors du basculement de la planification" });
        }
    }

    #endregion

    #region Statistiques et monitoring

    /// <summary>
    /// 📊 Récupère les statistiques des sauvegardes
    /// </summary>
    /// <param name="startDate">Date de début pour les statistiques</param>
    /// <param name="endDate">Date de fin pour les statistiques</param>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(BackupStatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BackupStatsDto>> GetBackupStats(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            // Validation des dates
            if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            {
                return BadRequest(new { message = "La date de début ne peut pas être postérieure à la date de fin" });
            }

            _logger.LogInformation("Récupération des statistiques de sauvegarde du {StartDate} au {EndDate}", 
                startDate, endDate);

            var stats = await _backupService.GetBackupStatsAsync(startDate, endDate);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération des statistiques" });
        }
    }

    /// <summary>
    /// 📋 Récupère le tableau de bord des sauvegardes
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(BackupDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BackupDashboardDto>> GetDashboard()
    {
        try
        {
            _logger.LogInformation("Récupération du tableau de bord des sauvegardes");
            var dashboard = await _backupService.GetDashboardAsync();
            return Ok(dashboard);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du tableau de bord");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération du tableau de bord" });
        }
    }

    /// <summary>
    /// 📈 Récupère les tendances des sauvegardes
    /// </summary>
    /// <param name="startDate">Date de début</param>
    /// <param name="endDate">Date de fin</param>
    /// <param name="metric">Métrique à analyser (size, count, duration)</param>
    [HttpGet("trends")]
    [ProducesResponseType(typeof(List<BackupTrendDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<BackupTrendDto>>> GetBackupTrends(
        [FromQuery, Required] DateTime startDate,
        [FromQuery, Required] DateTime endDate,
        [FromQuery] string metric = "size")
    {
        try
        {
            if (startDate >= endDate)
            {
                return BadRequest(new { message = "La date de début doit être antérieure à la date de fin" });
            }

            if ((endDate - startDate).TotalDays > 365)
            {
                return BadRequest(new { message = "La période ne peut pas dépasser 365 jours" });
            }

            var allowedMetrics = new[] { "size", "count", "duration" };
            if (!allowedMetrics.Contains(metric.ToLowerInvariant()))
            {
                return BadRequest(new { message = $"Métrique invalide. Valeurs autorisées: {string.Join(", ", allowedMetrics)}" });
            }

            _logger.LogInformation("Récupération des tendances de sauvegarde du {StartDate} au {EndDate} pour la métrique {Metric}", 
                startDate, endDate, metric);

            var trends = await _backupService.GetBackupTrendsAsync(startDate, endDate, metric);
            return Ok(trends);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des tendances");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération des tendances" });
        }
    }

    /// <summary>
    /// 📊 Récupère les données de surveillance en temps réel
    /// </summary>
    [HttpGet("monitoring")]
    [ProducesResponseType(typeof(BackupMonitoringDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BackupMonitoringDto>> GetMonitoringData()
    {
        try
        {
            _logger.LogInformation("Récupération des données de surveillance des sauvegardes");
            var monitoring = await _backupService.GetMonitoringDataAsync();
            return Ok(monitoring);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des données de surveillance");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération des données de surveillance" });
        }
    }

    #endregion

    #region Import/Export et configuration

    /// <summary>
    /// 📤 Exporte les données de sauvegardes
    /// </summary>
    /// <param name="exportDto">Paramètres d'export</param>
    [HttpPost("export")]
    [ProducesResponseType(typeof(BackupExportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BackupExportResultDto>> ExportBackups([FromBody] BackupExportDto exportDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Paramètres d'export invalides" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Export de sauvegardes demandé par l'utilisateur {UserId}", userId);

            var result = await _backupService.ExportBackupsAsync(exportDto);
            
            if (!result.Success)
            {
                return BadRequest(new { message = result.Message ?? "Échec de l'export" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export des sauvegardes");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de l'export" });
        }
    }

    /// <summary>
    /// 🔄 Synchronise les sauvegardes avec un stockage externe
    /// </summary>
    /// <param name="syncDto">Paramètres de synchronisation</param>
    [HttpPost("sync")]
    [ProducesResponseType(typeof(BackupSyncResultDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BackupSyncResultDto>> SyncBackups([FromBody] BackupSyncDto syncDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Paramètres de synchronisation invalides" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Synchronisation de sauvegardes demandée par l'utilisateur {UserId}", userId);

            var result = await _backupService.SyncBackupsAsync(syncDto);
            return Accepted(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation des sauvegardes");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la synchronisation" });
        }
    }

    /// <summary>
    /// ⚙️ Récupère la configuration des sauvegardes
    /// </summary>
    [HttpGet("configuration")]
    [ProducesResponseType(typeof(BackupConfigurationDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BackupConfigurationDto>> GetConfiguration()
    {
        try
        {
            _logger.LogInformation("Récupération de la configuration des sauvegardes");
            var config = await _backupService.GetConfigurationAsync();
            return Ok(config);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la récupération de la configuration" });
        }
    }

    /// <summary>
    /// ⚙️ Met à jour la configuration des sauvegardes
    /// </summary>
    /// <param name="configDto">Nouvelle configuration</param>
    [HttpPut("configuration")]
    [ProducesResponseType(typeof(BackupConfigurationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<BackupConfigurationDto>> UpdateConfiguration([FromBody] BackupConfigurationDto configDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Configuration invalide" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour de la configuration des sauvegardes par l'utilisateur {UserId}", userId);

            var updatedConfig = await _backupService.UpdateConfigurationAsync(configDto);
            return Ok(updatedConfig);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la mise à jour de la configuration" });
        }
    }

    #endregion

    #region Opérations avancées

    /// <summary>
    /// 🔍 Recherche dans les sauvegardes
    /// </summary>
    /// <param name="searchTerm">Terme de recherche</param>
    /// <param name="status">Filtre de statut</param>
    /// <param name="type">Filtre de type</param>
    /// <param name="startDate">Date de début</param>
    /// <param name="endDate">Date de fin</param>
    [HttpGet("search")]
    [ProducesResponseType(typeof(List<BackupDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<BackupDto>>> SearchBackups(
        [FromQuery, Required, MinLength(2)] string searchTerm,
        [FromQuery] string? status = null,
        [FromQuery] string? type = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 2)
            {
                return BadRequest(new { message = "Le terme de recherche doit contenir au moins 2 caractères" });
            }

            // Validation des dates
            if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            {
                return BadRequest(new { message = "La date de début ne peut pas être postérieure à la date de fin" });
            }

            _logger.LogInformation("Recherche de sauvegardes avec le terme '{SearchTerm}'", searchTerm);

            var filter = new BackupFilterDto
            {
                Status = status,
                Type = type,
                FromDate = startDate,
                ToDate = endDate
            };

            var results = await _backupService.SearchBackupsAsync(searchTerm, filter);
            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche de sauvegardes");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la recherche" });
        }
    }

    /// <summary>
    /// 🧹 Nettoie les anciennes sauvegardes
    /// </summary>
    /// <param name="cleanupDto">Paramètres de nettoyage</param>
    [HttpPost("cleanup")]
    [ProducesResponseType(typeof(BackupCleanupResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<BackupCleanupResultDto>> CleanupBackups([FromBody] BackupCleanupDto cleanupDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Paramètres de nettoyage invalides" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Nettoyage des sauvegardes demandé par l'utilisateur {UserId}", userId);

            var result = await _backupService.CleanupBackupsAsync(cleanupDto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des sauvegardes");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors du nettoyage" });
        }
    }

    /// <summary>
    /// 🔄 Opérations en lot sur les sauvegardes
    /// </summary>
    /// <param name="operationDto">Paramètres de l'opération en lot</param>
    [HttpPost("bulk-operation")]
    [ProducesResponseType(typeof(BulkBackupOperationResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<BulkBackupOperationResultDto>> BulkOperation([FromBody] BulkBackupOperationDto operationDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { message = "Paramètres d'opération en lot invalides" });
            }

            if (operationDto.BackupIds?.Count > 50)
            {
                return BadRequest(new { message = "Impossible de traiter plus de 50 sauvegardes en une fois" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Opération en lot '{Operation}' sur {Count} sauvegardes par l'utilisateur {UserId}", 
                operationDto.Operation, operationDto.BackupIds?.Count, userId);

            var result = await _backupService.BulkOperationAsync(operationDto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'opération en lot");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de l'opération en lot" });
        }
    }

    /// <summary>
    /// 🧪 Test de récupération d'une sauvegarde
    /// </summary>
    /// <param name="id">Identifiant de la sauvegarde</param>
    /// <param name="testType">Type de test à effectuer</param>
    /// <param name="verifyIntegrity">Vérifier l'intégrité</param>
    /// <param name="testRestore">Tester la restauration</param>
    [HttpPost("{id:guid}/test-recovery")]
    [ProducesResponseType(typeof(BackupRecoveryTestResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BackupRecoveryTestResultDto>> TestRecovery(
        [FromRoute] Guid id,
        [FromQuery] string testType = "basic",
        [FromQuery] bool verifyIntegrity = true,
        [FromQuery] bool testRestore = false)
    {
        try
        {
            if (id == Guid.Empty)
            {
                return BadRequest(new { message = "Identifiant de sauvegarde invalide" });
            }

            var userId = GetCurrentUserId();
            _logger.LogInformation("Test de récupération de la sauvegarde {BackupId} par l'utilisateur {UserId}", id, userId);

            var testDto = new BackupRecoveryTestDto
            {
                BackupId = id,
                TestType = testType,
                VerifyIntegrity = verifyIntegrity,
                TestRestore = testRestore
            };

            var result = await _backupService.TestRecoveryAsync(testDto);
            
            if (!result.Success && result.ErrorMessage?.Contains("not found") == true)
            {
                return NotFound(new { message = result.ErrorMessage });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test de récupération de la sauvegarde {BackupId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors du test de récupération" });
        }
    }

    /// <summary>
    /// 🏥 Vérification de la santé du système de sauvegarde
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(typeof(Dictionary<string, object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Dictionary<string, object>>> GetSystemHealth()
    {
        try
        {
            _logger.LogInformation("Vérification de la santé du système de sauvegarde");
            var health = await _backupService.GetSystemHealthAsync();
            return Ok(health);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification de la santé du système");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne lors de la vérification de santé" });
        }
    }

    #endregion

    #region Méthodes utilitaires privées

    /// <summary>
    /// Récupère l'identifiant de l'utilisateur actuel depuis les claims JWT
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

    /// <summary>
    /// Valide les paramètres de pagination
    /// </summary>
    private static bool IsValidPagination(int page, int pageSize)
    {
        return page >= 1 && pageSize >= 1 && pageSize <= 100;
    }

    /// <summary>
    /// Valide une plage de dates
    /// </summary>
    private static bool IsValidDateRange(DateTime? startDate, DateTime? endDate, int maxDaysRange = 365)
    {
        if (!startDate.HasValue || !endDate.HasValue)
            return true;

        return startDate <= endDate && (endDate - startDate)?.TotalDays <= maxDaysRange;
    }

    #endregion
}