using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Settings;
using Publimatik.Marketing.Application.DTOs.Common;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// 🔧 Contrôleur Settings - Gestion complète des paramètres et configurations
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Tags("Settings")]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settingsService;
    private readonly ILogger<SettingsController> _logger;

    public SettingsController(ISettingsService settingsService, ILogger<SettingsController> logger)
    {
        _settingsService = settingsService;
        _logger = logger;
    }

    #region Endpoints Paramètres Utilisateur

    /// <summary>
    /// 📱 Récupère tous les paramètres utilisateur
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(UserSettingsDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<UserSettingsDto>> GetUserSettings()
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Récupération des paramètres pour l'utilisateur {UserId}", userId);

            var settings = await _settingsService.GetUserSettingsAsync(userId);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres utilisateur");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✏️ Met à jour les paramètres utilisateur
    /// </summary>
    [HttpPut]
    [ProducesResponseType(typeof(UserSettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<UserSettingsDto>> UpdateUserSettings([FromBody] UpdateUserSettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres pour l'utilisateur {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateUserSettingsAsync(userId, settings);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres utilisateur");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Localisation

    /// <summary>
    /// 🌍 Paramètres de localisation
    /// </summary>
    [HttpGet("localization")]
    [ProducesResponseType(typeof(LocalizationSettingsDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<LocalizationSettingsDto>> GetLocalizationSettings()
    {
        try
        {
            var userId = GetCurrentUserId();
            var settings = await _settingsService.GetLocalizationSettingsAsync(userId);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres de localisation");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🌍 Met à jour les paramètres de localisation
    /// </summary>
    [HttpPut("localization")]
    [ProducesResponseType(typeof(LocalizationSettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<LocalizationSettingsDto>> UpdateLocalizationSettings([FromBody] UpdateLocalizationSettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres de localisation pour {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateLocalizationSettingsAsync(userId, settings);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres de localisation");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Sécurité

    /// <summary>
    /// 🔒 Paramètres de sécurité
    /// </summary>
    [HttpGet("security")]
    [ProducesResponseType(typeof(SecuritySettingsDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SecuritySettingsDto>> GetSecuritySettings()
    {
        try
        {
            var userId = GetCurrentUserId();
            var settings = await _settingsService.GetSecuritySettingsAsync(userId);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres de sécurité");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔒 Met à jour les paramètres de sécurité
    /// </summary>
    [HttpPut("security")]
    [ProducesResponseType(typeof(SecuritySettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SecuritySettingsDto>> UpdateSecuritySettings([FromBody] UpdateSecuritySettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres de sécurité pour {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateSecuritySettingsAsync(userId, settings);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres de sécurité");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Réseaux Sociaux

    /// <summary>
    /// 📱 Paramètres des réseaux sociaux
    /// </summary>
    [HttpGet("social-media")]
    [ProducesResponseType(typeof(SocialMediaSettingsDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SocialMediaSettingsDto>> GetSocialMediaSettings()
    {
        try
        {
            var userId = GetCurrentUserId();
            var settings = await _settingsService.GetSocialMediaSettingsAsync(userId);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres des réseaux sociaux");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📱 Met à jour les paramètres des réseaux sociaux
    /// </summary>
    [HttpPut("social-media")]
    [ProducesResponseType(typeof(SocialMediaSettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SocialMediaSettingsDto>> UpdateSocialMediaSettings([FromBody] UpdateSocialMediaSettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres des réseaux sociaux pour {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateSocialMediaSettingsAsync(userId, settings);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres des réseaux sociaux");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Analytics

    /// <summary>
    /// 📊 Paramètres d'analytics
    /// </summary>
    [HttpGet("analytics")]
    [ProducesResponseType(typeof(AnalyticsSettingsDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<AnalyticsSettingsDto>> GetAnalyticsSettings()
    {
        try
        {
            var userId = GetCurrentUserId();
            var settings = await _settingsService.GetAnalyticsSettingsAsync(userId);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres d'analytics");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📊 Met à jour les paramètres d'analytics
    /// </summary>
    [HttpPut("analytics")]
    [ProducesResponseType(typeof(AnalyticsSettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<AnalyticsSettingsDto>> UpdateAnalyticsSettings([FromBody] UpdateAnalyticsSettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres d'analytics pour {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateAnalyticsSettingsAsync(userId, settings);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres d'analytics");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Thème

    /// <summary>
    /// 🎨 Paramètres de thème et UI
    /// </summary>
    [HttpGet("theme")]
    [ProducesResponseType(typeof(ThemeSettingsDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<ThemeSettingsDto>> GetThemeSettings()
    {
        try
        {
            var userId = GetCurrentUserId();
            var settings = await _settingsService.GetThemeSettingsAsync(userId);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres de thème");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🎨 Met à jour les paramètres de thème et UI
    /// </summary>
    [HttpPut("theme")]
    [ProducesResponseType(typeof(ThemeSettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<ThemeSettingsDto>> UpdateThemeSettings([FromBody] UpdateThemeSettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres de thème pour {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateThemeSettingsAsync(userId, settings);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres de thème");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Email

    /// <summary>
    /// 📧 Paramètres d'email
    /// </summary>
    [HttpGet("email")]
    [ProducesResponseType(typeof(EmailSettingsDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<EmailSettingsDto>> GetEmailSettings()
    {
        try
        {
            var userId = GetCurrentUserId();
            var settings = await _settingsService.GetEmailSettingsAsync(userId);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres d'email");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📧 Met à jour les paramètres d'email
    /// </summary>
    [HttpPut("email")]
    [ProducesResponseType(typeof(EmailSettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<EmailSettingsDto>> UpdateEmailSettings([FromBody] UpdateEmailSettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres d'email pour {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateEmailSettingsAsync(userId, settings);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres d'email");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Paramètres Spécifiques

    /// <summary>
    /// 🔑 Paramètre spécifique par clé
    /// </summary>
    [HttpGet("key/{key}")]
    [ProducesResponseType(typeof(SettingValueDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SettingValueDto>> GetSettingByKey(
        [Required] string key, 
        [FromQuery] string? category = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(key))
                return BadRequest("La clé ne peut pas être vide");

            var userId = GetCurrentUserId();
            var setting = await _settingsService.GetSettingByKeyAsync(userId, key, category);
            
            if (setting == null)
                return NotFound($"Paramètre {key} introuvable");

            return Ok(setting);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du paramètre {Key}", key);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✏️ Met à jour un paramètre spécifique
    /// </summary>
    [HttpPut("key/{key}")]
    [ProducesResponseType(typeof(SettingValueDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SettingValueDto>> UpdateSettingByKey(
        [Required] string key, 
        [FromBody] UpdateSettingValueDto setting)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(key))
                return BadRequest("La clé ne peut pas être vide");

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour du paramètre {Key} pour {UserId}", key, userId);

            var updatedSetting = await _settingsService.UpdateSettingByKeyAsync(userId, key, setting);
            return Ok(updatedSetting);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du paramètre {Key}", key);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🗑️ Supprime un paramètre personnalisé
    /// </summary>
    [HttpDelete("key/{key}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> DeleteSettingByKey(
        [Required] string key, 
        [FromQuery] string? category = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(key))
                return BadRequest("La clé ne peut pas être vide");

            var userId = GetCurrentUserId();
            _logger.LogInformation("Suppression du paramètre {Key} pour {UserId}", key, userId);

            var success = await _settingsService.DeleteSettingByKeyAsync(userId, key, category);
            if (!success)
                return NotFound($"Paramètre {key} introuvable");

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression du paramètre {Key}", key);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Opérations

    /// <summary>
    /// 🔄 Remet les paramètres par défaut
    /// </summary>
    [HttpPost("reset")]
    [ProducesResponseType(typeof(UserSettingsDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<UserSettingsDto>> ResetToDefaults([FromQuery] string? category = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Remise à zéro des paramètres pour {UserId}", userId);

            var defaultSettings = await _settingsService.ResetToDefaultsAsync(userId, category);
            return Ok(defaultSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la remise à zéro des paramètres");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📤 Exporte les paramètres
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileResult), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> ExportSettings([FromQuery] string format = "json")
    {
        try
        {
            if (!new[] { "json", "xml", "csv" }.Contains(format.ToLower()))
                return BadRequest("Format non supporté. Formats supportés: json, xml, csv");

            var userId = GetCurrentUserId();
            _logger.LogInformation("Export des paramètres demandé par {UserId}", userId);

            var exportData = await _settingsService.ExportSettingsAsync(userId, format);
            var filename = $"settings_{userId}_{DateTime.UtcNow:yyyyMMdd}.{format}";
            var contentType = format.ToLower() switch
            {
                "json" => "application/json",
                "xml" => "application/xml",
                "csv" => "text/csv",
                _ => "application/octet-stream"
            };
            
            return File(exportData, contentType, filename);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export des paramètres");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📥 Importe les paramètres
    /// </summary>
    [HttpPost("import")]
    [ProducesResponseType(typeof(ImportSettingsResultDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<ImportSettingsResultDto>> ImportSettings(
        IFormFile file, 
        [FromQuery] bool overwriteExisting = false)
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest("Aucun fichier fourni");

            if (file.Length > 10 * 1024 * 1024) // 10MB max
                return BadRequest("Fichier trop volumineux (max 10MB)");

            var allowedExtensions = new[] { ".json", ".xml", ".csv" };
            var fileExtension = Path.GetExtension(file.FileName).ToLower();
            if (!allowedExtensions.Contains(fileExtension))
                return BadRequest("Type de fichier non supporté");

            var userId = GetCurrentUserId();
            _logger.LogInformation("Import des paramètres demandé par {UserId}", userId);

            // Conversion du stream en byte[]
            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            var fileData = memoryStream.ToArray();

            var format = fileExtension.TrimStart('.');
            var result = await _settingsService.ImportSettingsAsync(userId, fileData, format, !overwriteExisting);
            
            // Conversion du résultat vers le DTO attendu
            var importResult = new ImportSettingsResultDto
            {
                Success = result.Success,
                ImportedCount = result.UpdatedKeys.Count,
                SkippedCount = 0,
                ErrorCount = result.Errors.Count,
                Errors = result.Errors.Select(e => e.Details).ToList()
            };
            
            return Ok(importResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'import des paramètres");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Administration Système

    /// <summary>
    /// 🔧 Tous les paramètres système (admin)
    /// </summary>
    [HttpGet("system")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(List<SystemSettingDto>), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<List<SystemSettingDto>>> GetAllSystemSettings()
    {
        try
        {
            _logger.LogInformation("Récupération de tous les paramètres système");
            var settings = await _settingsService.GetAllSettingsAsync();
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres système");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Paramètres par catégorie (admin)
    /// </summary>
    [HttpGet("system/category/{category}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(List<SystemSettingDto>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<List<SystemSettingDto>>> GetSystemSettingsByCategory([Required] string category)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(category))
                return BadRequest("La catégorie ne peut pas être vide");

            _logger.LogInformation("Récupération des paramètres système de la catégorie {Category}", category);
            var settings = await _settingsService.GetSettingsByCategoryAsync(category);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres de la catégorie {Category}", category);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Configuration complète de l'application (admin)
    /// </summary>
    [HttpGet("app-config")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AppSettingsDto), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<AppSettingsDto>> GetAppConfiguration()
    {
        try
        {
            _logger.LogInformation("Récupération de la configuration complète de l'application");
            var config = await _settingsService.GetAppSettingsAsync();
            return Ok(config);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration d'application");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Mise à jour d'un paramètre système (admin)
    /// </summary>
    [HttpPut("system")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(SettingsUpdateResultDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SettingsUpdateResultDto>> UpdateSystemSetting([FromBody] UpdateSystemSettingDto setting)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _logger.LogInformation("Mise à jour du paramètre système {Key}", setting.Key);
            var result = await _settingsService.UpdateSettingAsync(setting);
            
            return result.Success ? Ok(result) : BadRequest(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du paramètre système {Key}", setting.Key);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Mise à jour en lot de paramètres système (admin)
    /// </summary>
    [HttpPut("system/bulk")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(SettingsUpdateResultDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SettingsUpdateResultDto>> BulkUpdateSystemSettings([FromBody] BulkUpdateSettingsDto bulkUpdate)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _logger.LogInformation("Mise à jour en lot de {Count} paramètres système", bulkUpdate.Settings.Count);
            var result = await _settingsService.BulkUpdateSettingsAsync(bulkUpdate);
            
            return result.Success ? Ok(result) : BadRequest(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour en lot des paramètres système");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Création d'un nouveau paramètre système (admin)
    /// </summary>
    [HttpPost("system")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(SystemSettingDto), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(409)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SystemSettingDto>> CreateSystemSetting([FromBody] CreateSystemSettingDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _logger.LogInformation("Création du paramètre système {Key}", createDto.Key);
            
            var result = await _settingsService.CreateSettingAsync(
                createDto.Key, 
                createDto.Value, 
                createDto.Type ?? "String", 
                createDto.Category ?? "General", 
                createDto.Description);
            
            return CreatedAtAction(nameof(GetSettingByKey), new { key = createDto.Key }, result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Tentative de création d'un paramètre existant {Key}", createDto.Key);
            return Conflict(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du paramètre système {Key}", createDto.Key);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🗑️ Suppression d'un paramètre système (admin)
    /// </summary>
    [HttpDelete("system/{key}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> DeleteSystemSetting([Required] string key)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(key))
                return BadRequest("La clé ne peut pas être vide");

            _logger.LogInformation("Suppression du paramètre système {Key}", key);
            
            var success = await _settingsService.DeleteSettingAsync(key);
            if (!success)
                return NotFound($"Paramètre système {key} introuvable");

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression du paramètre système {Key}", key);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Recherche et Validation

    /// <summary>
    /// 🔍 Recherche dans les paramètres
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(List<SystemSettingDto>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<List<SystemSettingDto>>> SearchSettings(
        [FromQuery, Required] string searchTerm,
        [FromQuery] string? category = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return BadRequest("Le terme de recherche ne peut pas être vide");

            if (searchTerm.Length < 2)
                return BadRequest("Le terme de recherche doit contenir au moins 2 caractères");

            _logger.LogInformation("Recherche de paramètres avec le terme '{SearchTerm}'", searchTerm);
            
            var results = await _settingsService.SearchSettingsAsync(searchTerm, category);
            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche avec le terme '{SearchTerm}'", searchTerm);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ✅ Validation des paramètres
    /// </summary>
    [HttpPost("validate")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(List<SettingsErrorDto>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<List<SettingsErrorDto>>> ValidateSettings([FromBody] List<UpdateSystemSettingDto>? settings = null)
    {
        try
        {
            _logger.LogInformation("Validation des paramètres système");
            
            var errors = await _settingsService.ValidateSettingsAsync(settings);
            return Ok(errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation des paramètres");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Sauvegarde et Restauration

    /// <summary>
    /// 💾 Création d'une sauvegarde des paramètres
    /// </summary>
    [HttpPost("backup")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(SettingsBackupDto), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SettingsBackupDto>> CreateBackup(
        [FromQuery] string? backupName = null,
        [FromQuery] List<string>? specificKeys = null)
    {
        try
        {
            _logger.LogInformation("Création d'une sauvegarde des paramètres");
            
            var backup = await _settingsService.CreateBackupAsync(backupName, specificKeys);
            return CreatedAtAction(nameof(GetBackups), backup);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la sauvegarde");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 📂 Liste des sauvegardes disponibles
    /// </summary>
    [HttpGet("backups")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(List<SettingsBackupDto>), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<List<SettingsBackupDto>>> GetBackups()
    {
        try
        {
            _logger.LogInformation("Récupération de la liste des sauvegardes");
            
            var backups = await _settingsService.GetBackupsAsync();
            return Ok(backups);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des sauvegardes");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔄 Restauration depuis une sauvegarde
    /// </summary>
    [HttpPost("restore")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(SettingsUpdateResultDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<SettingsUpdateResultDto>> RestoreFromBackup([FromBody] RestoreSettingsDto restoreDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _logger.LogInformation("Restauration depuis la sauvegarde {BackupId}", restoreDto.BackupId);
            
            var result = await _settingsService.RestoreFromBackupAsync(restoreDto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la restauration depuis sauvegarde {BackupId}", restoreDto.BackupId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🗑️ Suppression d'une sauvegarde
    /// </summary>
    [HttpDelete("backups/{backupId}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> DeleteBackup([Required] Guid backupId)
    {
        try
        {
            if (backupId == Guid.Empty)
                return BadRequest("ID de sauvegarde invalide");

            _logger.LogInformation("Suppression de la sauvegarde {BackupId}", backupId);
            
            var success = await _settingsService.DeleteBackupAsync(backupId);
            if (!success)
                return NotFound($"Sauvegarde {backupId} introuvable");

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la sauvegarde {BackupId}", backupId);
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Statistiques et Monitoring

    /// <summary>
    /// 📊 Statistiques des paramètres
    /// </summary>
    [HttpGet("stats")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<Dictionary<string, object>>> GetSettingsStats()
    {
        try
        {
            _logger.LogInformation("Récupération des statistiques des paramètres");
            
            var stats = await _settingsService.GetSettingsStatsAsync();
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Configuration avancée (admin)
    /// </summary>
    [HttpGet("advanced-config")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AdvancedSettingsConfigDto), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<AdvancedSettingsConfigDto>> GetAdvancedConfig()
    {
        try
        {
            _logger.LogInformation("Récupération de la configuration avancée");
            
            var config = await _settingsService.GetAdvancedConfigAsync();
            return Ok(config);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration avancée");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔧 Mise à jour de la configuration avancée (admin)
    /// </summary>
    [HttpPut("advanced-config")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(AdvancedSettingsConfigDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<AdvancedSettingsConfigDto>> UpdateAdvancedConfig([FromBody] AdvancedSettingsConfigDto configDto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            _logger.LogInformation("Mise à jour de la configuration avancée");
            
            var updatedConfig = await _settingsService.UpdateAdvancedConfigAsync(configDto);
            return Ok(updatedConfig);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration avancée");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🔄 Rechargement de la configuration
    /// </summary>
    [HttpPost("reload")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> ReloadConfiguration()
    {
        try
        {
            _logger.LogInformation("Rechargement de la configuration");
            
            var success = await _settingsService.ReloadConfigurationAsync();
            return success ? Ok("Configuration rechargée avec succès") : StatusCode(500, "Échec du rechargement");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du rechargement de la configuration");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Endpoints Paramètres Globaux

    /// <summary>
    /// 🌐 Paramètres globaux de l'application (admin)
    /// </summary>
    [HttpGet("global")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(GlobalSettingsDto), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<GlobalSettingsDto>> GetGlobalSettings()
    {
        try
        {
            var settings = await _settingsService.GetGlobalSettingsAsync();
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres globaux");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// 🌐 Met à jour les paramètres globaux (admin)
    /// </summary>
    [HttpPut("global")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(GlobalSettingsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<GlobalSettingsDto>> UpdateGlobalSettings([FromBody] UpdateGlobalSettingsDto settings)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour des paramètres globaux par {UserId}", userId);

            var updatedSettings = await _settingsService.UpdateGlobalSettingsAsync(settings, userId);
            return Ok(updatedSettings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres globaux");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    #endregion

    #region Méthodes utilitaires privées

    /// <summary>
    /// Récupère l'ID de l'utilisateur actuel depuis les claims JWT
    /// </summary>
    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;
        
        _logger.LogWarning("Impossible de récupérer l'ID utilisateur depuis les claims");
        return Guid.Empty;
    }

    #endregion
}

/// <summary>
/// DTO pour la création d'un nouveau paramètre système
/// </summary>
public class CreateSystemSettingDto
{
    [Required]
    public required string Key { get; init; }

    [Required]
    public required string Value { get; init; }

    public string? Type { get; init; } = "String";
    public string? Category { get; init; } = "General";
    public string? Description { get; init; }
}
