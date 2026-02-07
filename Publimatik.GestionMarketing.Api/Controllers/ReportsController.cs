using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Reports;
using Publimatik.Marketing.Application.DTOs.Common;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// ContrôlUS Reports - Rapports et dashboards avancés
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Tags("Reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(IReportService reportService, ILogger<ReportsController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    /// <summary>
    /// Dashboard principal avec métriques clés
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(MainDashboardDto), 200)]
    public async Task<ActionResult<MainDashboardDto>> GetMainDashboard(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? period = "month") // day, week, month, year
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Récupération du dashboard principal pour {UserId}", userId);

        var dashboard = await _reportService.GetMainDashboardAsync(userId, startDate, endDate, period);
        return Ok(dashboard);
    }

    /// <summary>
    /// Rapport de performance des publications
    /// </summary>
    [HttpGet("posts-performance")]
    [ProducesResponseType(typeof(PostsPerformanceReportDto), 200)]
    public async Task<ActionResult<PostsPerformanceReportDto>> GetPostsPerformanceReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? platforms = null,
        [FromQuery] string[]? postTypes = null)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Génération du rapport de performance des posts pour {UserId}", userId);

        var report = await _reportService.GetPostsPerformanceReportAsync(userId, startDate, endDate, platforms, postTypes);
        return Ok(report);
    }

    /// <summary>
    /// Rapport d'engagement et d'audience
    /// </summary>
    [HttpGet("engagement-audience")]
    [ProducesResponseType(typeof(EngagementAudienceReportDto), 200)]
    public async Task<ActionResult<EngagementAudienceReportDto>> GetEngagementAudienceReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? platforms = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetEngagementAudienceReportAsync(userId, startDate, endDate, platforms);
        return Ok(report);
    }

    /// <summary>
    /// Rapport de conversion et ROI
    /// </summary>
    [HttpGet("conversion-roi")]
    [ProducesResponseType(typeof(ConversionROIReportDto), 200)]
    public async Task<ActionResult<ConversionROIReportDto>> GetConversionROIReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? campaigns = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetConversionROIReportAsync(userId, startDate, endDate, campaigns);
        return Ok(report);
    }

    /// <summary>
    /// Rapport de planification et horaires optimaux
    /// </summary>
    [HttpGet("scheduling-optimization")]
    [ProducesResponseType(typeof(SchedulingOptimizationReportDto), 200)]
    public async Task<ActionResult<SchedulingOptimizationReportDto>> GetSchedulingOptimizationReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? platforms = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetSchedulingOptimizationReportAsync(userId, startDate, endDate, platforms);
        return Ok(report);
    }

    /// <summary>
    /// Rapport de contenu top performant
    /// </summary>
    [HttpGet("top-content")]
    [ProducesResponseType(typeof(TopContentReportDto), 200)]
    public async Task<ActionResult<TopContentReportDto>> GetTopContentReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string metric = "engagement", // views, likes, shares, comments, engagement
        [FromQuery] int limit = 50,
        [FromQuery] string[]? platforms = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetTopContentReportAsync(userId, startDate, endDate, metric, limit, platforms);
        return Ok(report);
    }

    /// <summary>
    /// Rapport par plateforme sociale
    /// </summary>
    [HttpGet("platform-analysis")]
    [ProducesResponseType(typeof(PlatformAnalysisReportDto), 200)]
    public async Task<ActionResult<PlatformAnalysisReportDto>> GetPlatformAnalysisReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? platforms = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetPlatformAnalysisReportAsync(userId, startDate, endDate, platforms);
        return Ok(report);
    }

    /// <summary>
    /// Rapport géographique et démographique
    /// </summary>
    [HttpGet("geographic-demographic")]
    [ProducesResponseType(typeof(GeographicDemographicReportDto), 200)]
    public async Task<ActionResult<GeographicDemographicReportDto>> GetGeographicDemographicReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetGeographicDemographicReportAsync(userId, startDate, endDate);
        return Ok(report);
    }

    /// <summary>
    /// Rapport de comparaison concurrentielle
    /// </summary>
    [HttpGet("competitive-analysis")]
    [ProducesResponseType(typeof(CompetitiveAnalysisReportDto), 200)]
    public async Task<ActionResult<CompetitiveAnalysisReportDto>> GetCompetitiveAnalysisReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? competitors = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetCompetitiveAnalysisReportAsync(userId, startDate, endDate, competitors);
        return Ok(report);
    }

    /// <summary>
    /// Rapport de tendances temporelles
    /// </summary>
    [HttpGet("time-trends")]
    [ProducesResponseType(typeof(TimeTrendsReportDto), 200)]
    public async Task<ActionResult<TimeTrendsReportDto>> GetTimeTrendsReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string period = "day", // hour, day, week, month
        [FromQuery] string[]? metrics = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetTimeTrendsReportAsync(userId, startDate, endDate, period, metrics);
        return Ok(report);
    }

    /// <summary>
    /// Rapport financier et coûts marketing
    /// </summary>
    [HttpGet("financial")]
    [ProducesResponseType(typeof(FinancialReportDto), 200)]
    public async Task<ActionResult<FinancialReportDto>> GetFinancialReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? categories = null)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetFinancialReportAsync(userId, startDate, endDate, categories);
        return Ok(report);
    }

    /// <summary>
    /// Rapport d'analyse de contenu (IA)
    /// </summary>
    [HttpGet("content-insights")]
    [ProducesResponseType(typeof(ContentInsightsReportDto), 200)]
    public async Task<ActionResult<ContentInsightsReportDto>> GetContentInsightsReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] bool includeAiAnalysis = true)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GetContentInsightsReportAsync(userId, startDate, endDate, includeAiAnalysis);
        return Ok(report);
    }

    /// <summary>
    /// Rapport personnalisé
    /// </summary>
    [HttpPost("custom")]
    [ProducesResponseType(typeof(CustomReportDto), 200)]
    public async Task<ActionResult<CustomReportDto>> GenerateCustomReport([FromBody] CustomReportRequestDto request)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Génération d'un rapport personnalisé pour {UserId}", userId);

        var report = await _reportService.GenerateCustomReportAsync(userId, request);
        return Ok(report);
    }

    /// <summary>
    /// Templates de rapports disponibles
    /// </summary>
    [HttpGet("templates")]
    [ProducesResponseType(typeof(List<ReportTemplateDto>), 200)]
    public async Task<ActionResult<List<ReportTemplateDto>>> GetReportTemplates()
    {
        var userId = GetCurrentUserId();
        var templates = await _reportService.GetReportTemplatesAsync(userId);
        return Ok(templates);
    }

    /// <summary>
    /// Sauvegarde un rapport personnalisé
    /// </summary>
    [HttpPost("save-custom")]
    [ProducesResponseType(typeof(SavedReportDto), 201)]
    public async Task<ActionResult<SavedReportDto>> SaveCustomReport([FromBody] SaveCustomReportDto request)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Sauvegarde d'un rapport personnalisé pour {UserId}", userId);

        var savedReport = await _reportService.SaveCustomReportAsync(userId, request);
        return CreatedAtAction(nameof(GetSavedReport), new { id = savedReport.Id }, savedReport);
    }

    /// <summary>
    /// Récupère les rapports sauvegardés
    /// </summary>
    [HttpGet("saved")]
    [ProducesResponseType(typeof(PagedResult<SavedReportDto>), 200)]
    public async Task<ActionResult<PagedResult<SavedReportDto>>> GetSavedReports(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var savedReports = await _reportService.GetSavedReportsAsync(userId, page, pageSize);
        return Ok(savedReports);
    }

    /// <summary>
    /// Génère un rapport sauvegardé
    /// </summary>
    [HttpGet("saved/{id:guid}")]
    [ProducesResponseType(typeof(GeneratedReportDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<GeneratedReportDto>> GetSavedReport(Guid id)
    {
        var userId = GetCurrentUserId();
        var report = await _reportService.GenerateSavedReportAsync(id, userId);
        
        if (report == null)
            return NotFound($"Rapport sauvegardé {id} introuvable");

        return Ok(report);
    }

    /// <summary>
    /// Supprime un rapport sauvegardé
    /// </summary>
    [HttpDelete("saved/{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteSavedReport(Guid id)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Suppression du rapport sauvegardé {ReportId} par {UserId}", id, userId);

        var success = await _reportService.DeleteSavedReportAsync(id, userId);
        if (!success)
            return NotFound($"Rapport sauvegardé {id} introuvable");

        return NoContent();
    }

    /// <summary>
    /// Export d'un rapport en différents formats
    /// </summary>
    [HttpGet("{reportType}/export")]
    [ProducesResponseType(typeof(FileResult), 200)]
    public async Task<IActionResult> ExportReport(
        string reportType,
        [FromQuery] string format = "pdf", // pdf, excel, csv, json, html
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string[]? filters = null)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Export du rapport {ReportType} en {Format} pour {UserId}", reportType, format, userId);

        var exportResult = await _reportService.ExportReportAsync(userId, reportType, format, startDate, endDate, filters);
        
        return File(exportResult.data, exportResult.contentType, exportResult.fileName);
    }

    /// <summary>
    /// Planifie l'envoi automatique d'un rapport
    /// </summary>
    [HttpPost("schedule")]
    [ProducesResponseType(typeof(ScheduledReportDto), 201)]
    public async Task<ActionResult<ScheduledReportDto>> ScheduleReport([FromBody] ScheduleReportDto request)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Planification d'un rapport pour {UserId}", userId);

        var scheduledReport = await _reportService.ScheduleReportAsync(userId, request);
        return CreatedAtAction(nameof(GetScheduledReport), new { id = scheduledReport.Id }, scheduledReport);
    }

    /// <summary>
    /// Récupère les rapports planifiés
    /// </summary>
    [HttpGet("scheduled")]
    [ProducesResponseType(typeof(PagedResult<ScheduledReportDto>), 200)]
    public async Task<ActionResult<PagedResult<ScheduledReportDto>>> GetScheduledReports(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var scheduledReports = await _reportService.GetScheduledReportsAsync(userId, page, pageSize);
        return Ok(scheduledReports);
    }

    /// <summary>
    /// Détails d'un rapport planifié
    /// </summary>
    [HttpGet("scheduled/{id:guid}")]
    [ProducesResponseType(typeof(ScheduledReportDetailsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ScheduledReportDetailsDto>> GetScheduledReport(Guid id)
    {
        var userId = GetCurrentUserId();
        var scheduledReport = await _reportService.GetScheduledReportAsync(id, userId);
        
        if (scheduledReport == null)
            return NotFound($"Rapport planifié {id} introuvable");

        return Ok(scheduledReport);
    }

    /// <summary>
    /// Met à jour un rapport planifié
    /// </summary>
    [HttpPut("scheduled/{id:guid}")]
    [ProducesResponseType(typeof(ScheduledReportDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ScheduledReportDto>> UpdateScheduledReport(Guid id, [FromBody] UpdateScheduledReportDto request)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Mise à jour du rapport planifié {ReportId} par {UserId}", id, userId);

        var updatedReport = await _reportService.UpdateScheduledReportAsync(id, userId, request);
        if (updatedReport == null)
            return NotFound($"Rapport planifié {id} introuvable");

        return Ok(updatedReport);
    }

    /// <summary>
    /// Supprime un rapport planifié
    /// </summary>
    [HttpDelete("scheduled/{id:guid}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteScheduledReport(Guid id)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Suppression du rapport planifié {ReportId} par {UserId}", id, userId);

        var success = await _reportService.DeleteScheduledReportAsync(id, userId);
        if (!success)
            return NotFound($"Rapport planifié {id} introuvable");

        return NoContent();
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }
}