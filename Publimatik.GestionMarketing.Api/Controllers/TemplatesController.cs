using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Templates;
using Publimatik.Marketing.Application.DTOs.Common;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// Contrôleur Templates - Gestion complète des modèles et templates de contenu
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Tags("Templates")]
public class TemplatesController : ControllerBase
{
    private readonly ITemplateService _templateService;
    private readonly ILogger<TemplatesController> _logger;

    public TemplatesController(ITemplateService templateService, ILogger<TemplatesController> logger)
    {
        _templateService = templateService;
        _logger = logger;
    }

    /// <summary>
    /// Récupère tous les templates de l'utilisateur avec pagination
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TemplateDto>), 200)]
    public async Task<ActionResult<PagedResult<TemplateDto>>> GetTemplates(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? category = null,
        [FromQuery] string? type = null,
        [FromQuery] bool publicOnly = false,
        [FromQuery] string? search = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Récupération des templates pour l'utilisateur {UserId}", userId);

            var templates = await _templateService.GetTemplatesAsync(userId, page, pageSize, category, type, publicOnly, search);
            return Ok(templates);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Paramètres invalides pour GetTemplates");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Récupère un template spécifique avec ses détails complets
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TemplateDetailsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<TemplateDetailsDto>> GetTemplate(Guid id)
    {
        var userId = GetCurrentUserId();
        var template = await _templateService.GetTemplateAsync(id, userId);
        
        if (template == null)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé pour l'utilisateur {UserId}", id, userId);
            return NotFound($"Template {id} introuvable");
        }

        return Ok(template);
    }

    /// <summary>
    /// Crée un nouveau template avec validation sécurisée
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TemplateDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TemplateDto>> CreateTemplate([FromBody] CreateTemplateDto template)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Création d'un template par l'utilisateur {UserId}", userId);

            var createdTemplate = await _templateService.CreateTemplateAsync(userId, template);
            return CreatedAtAction(nameof(GetTemplate), new { id = createdTemplate.Id }, createdTemplate);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur de validation lors de la création du template");
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Limite de templates atteinte");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Met à jour un template avec validation
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TemplateDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TemplateDto>> UpdateTemplate(Guid id, [FromBody] UpdateTemplateDto template)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour du template {TemplateId} par {UserId}", id, userId);

            var updatedTemplate = await _templateService.UpdateTemplateAsync(id, userId, template);
            if (updatedTemplate == null)
            {
                _logger.LogWarning("Tentative de mise à jour d'un template inexistant {TemplateId} par {UserId}", id, userId);
                return NotFound($"Template {id} introuvable");
            }

            return Ok(updatedTemplate);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Erreur de validation lors de la mise à jour du template {TemplateId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Supprime un template
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteTemplate(Guid id)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Suppression du template {TemplateId} par {UserId}", id, userId);

        var success = await _templateService.DeleteTemplateAsync(id, userId);
        if (!success)
        {
            _logger.LogWarning("Tentative de suppression d'un template inexistant {TemplateId} par {UserId}", id, userId);
            return NotFound($"Template {id} introuvable");
        }

        return NoContent();
    }

    /// <summary>
    /// Templates publics avec pagination et filtres
    /// </summary>
    [HttpGet("public")]
    [ProducesResponseType(typeof(PagedResult<PublicTemplateDto>), 200)]
    public async Task<ActionResult<PagedResult<PublicTemplateDto>>> GetPublicTemplates(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? category = null,
        [FromQuery] string? type = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = "popular")
    {
        var validSortBy = new[] { "popular", "recent", "rating", "name" };
        if (!validSortBy.Contains(sortBy?.ToLower()))
            sortBy = "popular";

        var templates = await _templateService.GetPublicTemplatesAsync(page, pageSize, category, type, search, sortBy);
        return Ok(templates);
    }

    /// <summary>
    /// Évalue un template public
    /// </summary>
    [HttpPost("public/{id:guid}/rate")]
    [ProducesResponseType(typeof(TemplateRatingDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TemplateRatingDto>> RatePublicTemplate(Guid id, [FromBody] RateTemplateDto rating)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (rating.Rating < 1 || rating.Rating > 5)
            return BadRequest("La note doit être comprise entre 1 et 5");

        var userId = GetCurrentUserId();
        _logger.LogInformation("Évaluation du template public {TemplateId} par {UserId}", id, userId);

        var result = await _templateService.RatePublicTemplateAsync(id, userId, rating);
        if (result == null)
        {
            _logger.LogWarning("Template public {TemplateId} non trouvé", id);
            return NotFound($"Template public {id} introuvable");
        }

        return Ok(result);
    }

    /// <summary>
    /// Importe un template public dans sa bibliothèque
    /// </summary>
    [HttpPost("public/{id:guid}/import")]
    [ProducesResponseType(typeof(TemplateDto), 201)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TemplateDto>> ImportPublicTemplate(Guid id, [FromBody] ImportTemplateDto? customization = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Import du template public {TemplateId} par {UserId}", id, userId);

            var importedTemplate = await _templateService.ImportPublicTemplateAsync(id, userId, customization);
            if (importedTemplate == null)
            {
                _logger.LogWarning("Template public {TemplateId} non trouvé", id);
                return NotFound($"Template public {id} introuvable");
            }

            return CreatedAtAction(nameof(GetTemplate), new { id = importedTemplate.Id }, importedTemplate);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Erreur lors de l'import du template {TemplateId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Publie un template dans la bibliothèque publique
    /// </summary>
    [HttpPost("{id:guid}/publish")]
    [ProducesResponseType(typeof(PublishTemplateResultDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<PublishTemplateResultDto>> PublishTemplate(Guid id, [FromBody] PublishTemplateDto publishData)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Publication du template {TemplateId} par {UserId}", id, userId);

        var result = await _templateService.PublishTemplateAsync(id, userId, publishData);
        if (result == null)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé", id);
            return NotFound($"Template {id} introuvable");
        }

        return Ok(result);
    }

    /// <summary>
    /// Statistiques d'utilisation d'un template
    /// </summary>
    [HttpGet("{id:guid}/stats")]
    [ProducesResponseType(typeof(TemplateStatsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<TemplateStatsDto>> GetTemplateStats(
        Guid id,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var stats = await _templateService.GetTemplateStatsAsync(id, userId, startDate, endDate);
        
        if (stats == null)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé pour les stats", id);
            return NotFound($"Template {id} introuvable");
        }

        return Ok(stats);
    }

    /// <summary>
    /// Duplique un template
    /// </summary>
    [HttpPost("{id:guid}/duplicate")]
    [ProducesResponseType(typeof(TemplateDto), 201)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TemplateDto>> DuplicateTemplate(Guid id, [FromBody] DuplicateTemplateDto duplicationData)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Duplication du template {TemplateId} par {UserId}", id, userId);

            var duplicatedTemplate = await _templateService.DuplicateTemplateAsync(id, userId, duplicationData.NewName);
            if (duplicatedTemplate == null)
            {
                _logger.LogWarning("Template {TemplateId} non trouvé pour duplication", id);
                return NotFound($"Template {id} introuvable");
            }

            return CreatedAtAction(nameof(GetTemplate), new { id = duplicatedTemplate.Id }, duplicatedTemplate);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Erreur lors de la duplication du template {TemplateId}", id);
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Catégories de templates disponibles
    /// </summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(List<TemplateCategoryDto>), 200)]
    public async Task<ActionResult<List<TemplateCategoryDto>>> GetTemplateCategories()
    {
        var categories = await _templateService.GetTemplateCategoriesAsync();
        return Ok(categories);
    }

    /// <summary>
    /// Templates recommandés basés sur l'usage
    /// </summary>
    [HttpGet("recommendations")]
    [ProducesResponseType(typeof(List<RecommendedTemplateDto>), 200)]
    public async Task<ActionResult<List<RecommendedTemplateDto>>> GetRecommendedTemplates(
        [FromQuery] string? context = null,
        [FromQuery] int limit = 10)
    {
        limit = Math.Clamp(limit, 1, 50);
        
        var userId = GetCurrentUserId();
        var recommendations = await _templateService.GetRecommendedTemplatesAsync(userId, context, limit);
        return Ok(recommendations);
    }

    /// <summary>
    /// Templates les plus populaires
    /// </summary>
    [HttpGet("trending")]
    [ProducesResponseType(typeof(List<TrendingTemplateDto>), 200)]
    public async Task<ActionResult<List<TrendingTemplateDto>>> GetTrendingTemplates(
        [FromQuery] string? period = "week",
        [FromQuery] string? category = null,
        [FromQuery] int limit = 20)
    {
        var validPeriods = new[] { "day", "week", "month", "year" };
        if (!validPeriods.Contains(period?.ToLower()))
            period = "week";

        limit = Math.Clamp(limit, 1, 50);

        var trending = await _templateService.GetTrendingTemplatesAsync(period, category, limit);
        return Ok(trending);
    }

    /// <summary>
    /// Recherche avancée de templates
    /// </summary>
    [HttpPost("search")]
    [ProducesResponseType(typeof(PagedResult<TemplateSearchResultDto>), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<TemplateSearchResultDto>>> SearchTemplates([FromBody] AdvancedTemplateSearchDto searchRequest)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Recherche avancée de templates par {UserId}", userId);

        var results = await _templateService.SearchTemplatesAsync(userId, searchRequest);
        return Ok(results);
    }

    /// <summary>
    /// Exporte un template
    /// </summary>
    [HttpGet("{id:guid}/export")]
    [ProducesResponseType(typeof(FileResult), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ExportTemplate(
        Guid id,
        [FromQuery] string format = "json")
    {
        var validFormats = new[] { "json", "html", "markdown" };
        if (!validFormats.Contains(format.ToLower()))
            return BadRequest($"Format {format} non supporté. Formats valides: {string.Join(", ", validFormats)}");

        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Export du template {TemplateId} par {UserId} en format {Format}", id, userId, format);

            var exportResult = await _templateService.ExportTemplateAsync(id, userId, format);

            var contentType = format.ToLower() switch
            {
                "html" => "text/html",
                "markdown" => "text/markdown",
                _ => "application/json"
            };

            var fileName = $"template-{id}.{format.ToLower()}";
            return File(exportResult, contentType, fileName);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound($"Template {id} introuvable");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Importe un template depuis un fichier
    /// </summary>
    [HttpPost("import")]
    [ProducesResponseType(typeof(TemplateDto), 201)]
    [ProducesResponseType(400)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB max
    public async Task<ActionResult<TemplateDto>> ImportTemplate(
        [FromForm] TemplateImportFormModel model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (model.File == null || model.File.Length == 0)
            return BadRequest("Aucun fichier fourni");

        if (model.File.Length > 10 * 1024 * 1024) // 10MB max
            return BadRequest("Fichier trop volumineux (max 10MB)");

        var allowedExtensions = new[] { ".json", ".html", ".txt" };
        var fileExtension = Path.GetExtension(model.File.FileName).ToLower();
        if (!allowedExtensions.Contains(fileExtension))
            return BadRequest($"Type de fichier non supporté. Extensions autorisées: {string.Join(", ", allowedExtensions)}");

        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Import d'un template par {UserId} depuis {FileName}", userId, model.File.FileName);

            // Créer les settings à partir du modèle
            var settings = new ImportTemplateSettingsDto
            {
                ValidateVariables = model.ValidateVariables,
                CheckForDuplicates = model.CheckForDuplicates,
                PreprocessContent = model.PreprocessContent,
                DefaultCategory = model.DefaultCategory,
                VariableMappings = null
            };

            using var stream = model.File.OpenReadStream();
            var result = await _templateService.ImportTemplateAsync(userId, stream, model.File.FileName, settings);
            
            if (result == null)
                return BadRequest("Impossible d'importer le template");

            return CreatedAtAction(nameof(GetTemplate), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Erreur lors de l'import du template");
            return BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Format de fichier invalide");
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Versions d'un template
    /// </summary>
    [HttpGet("{id:guid}/versions")]
    [ProducesResponseType(typeof(PagedResult<TemplateVersionDto>), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<PagedResult<TemplateVersionDto>>> GetTemplateVersions(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var userId = GetCurrentUserId();
        var versions = await _templateService.GetTemplateVersionsAsync(id, userId, page, pageSize);
        
        if (versions.TotalCount == 0)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé pour les versions", id);
            return NotFound($"Template {id} introuvable");
        }

        return Ok(versions);
    }

    /// <summary>
    /// Restaure une version précédente d'un template
    /// </summary>
    [HttpPost("{id:guid}/versions/{versionId:guid}/restore")]
    [ProducesResponseType(typeof(TemplateDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<TemplateDto>> RestoreTemplateVersion(Guid id, Guid versionId)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Restauration de la version {VersionId} du template {TemplateId} par {UserId}", versionId, id, userId);

        var restoredTemplate = await _templateService.RestoreTemplateVersionAsync(id, versionId, userId);
        if (restoredTemplate == null)
        {
            _logger.LogWarning("Template {TemplateId} ou version {VersionId} non trouvé", id, versionId);
            return NotFound($"Template {id} ou version {versionId} introuvable");
        }

        return Ok(restoredTemplate);
    }

    /// <summary>
    /// Gestion des tags de templates
    /// </summary>
    [HttpPost("{id:guid}/tags")]
    [ProducesResponseType(typeof(TemplateDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TemplateDto>> UpdateTemplateTags(Guid id, [FromBody] UpdateTemplateTagsDto tags)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Mise à jour des tags du template {TemplateId} par {UserId}", id, userId);

        var updatedTemplate = await _templateService.UpdateTemplateTagsAsync(id, userId, tags);
        if (updatedTemplate == null)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé pour mise à jour des tags", id);
            return NotFound($"Template {id} introuvable");
        }

        return Ok(updatedTemplate);
    }

    /// <summary>
    /// Templates favoris de l'utilisateur
    /// </summary>
    [HttpGet("favorites")]
    [ProducesResponseType(typeof(PagedResult<TemplateDto>), 200)]
    public async Task<ActionResult<PagedResult<TemplateDto>>> GetFavoriteTemplates(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var userId = GetCurrentUserId();
        var favorites = await _templateService.GetFavoriteTemplatesAsync(userId, page, pageSize);
        return Ok(favorites);
    }

    /// <summary>
    /// Ajoute/Supprime un template des favoris
    /// </summary>
    [HttpPost("{id:guid}/favorite")]
    [ProducesResponseType(typeof(FavoriteTemplateResultDto), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<FavoriteTemplateResultDto>> ToggleFavoriteTemplate(Guid id, [FromBody] ToggleFavoriteDto toggle)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        _logger.LogInformation("Basculement favori du template {TemplateId} par {UserId}", id, userId);

        var result = await _templateService.ToggleFavoriteTemplateAsync(id, userId, toggle.IsFavorite);
        if (result == null)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé pour basculement favori", id);
            return NotFound($"Template {id} introuvable");
        }

        return Ok(result);
    }

    /// <summary>
    /// Dashboard des templates de l'utilisateur
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(TemplatesDashboardDto), 200)]
    public async Task<ActionResult<TemplatesDashboardDto>> GetTemplatesDashboard(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        
        // Validation des dates
        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            return BadRequest("La date de début doit être antérieure à la date de fin");

        var dashboard = await _templateService.GetTemplatesDashboardAsync(userId, startDate, endDate);
        return Ok(dashboard);
    }

    // Méthodes utilitaires privées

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