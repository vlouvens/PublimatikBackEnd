using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Analytics;
using Publimatik.Marketing.Application.DTOs.Common;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// ?? ContrôlUS Analytics - Statistiques et métriques détaillées
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Tags("?? Analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(IAnalyticsService analyticsService, ILogger<AnalyticsController> logger)
    {
        _analyticsService = analyticsService;
        _logger = logger;
    }

    /// <summary>
    /// ?? Récupère le tableau de bord analytics complet
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(AnalyticsDashboardDto), 200)]
    public async Task<ActionResult<AnalyticsDashboardDto>> GetDashboard(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Récupération du dashboard analytics pour l'utilisatUS {UserId}", userId);

        var dashboard = await _analyticsService.GetDashboardAsync(userId, startDate, endDate);
        return Ok(dashboard);
    }

    /// <summary>
    /// ?? Statistiques des publications par période
    /// </summary>
    [HttpGet("posts/stats")]
    [ProducesResponseType(typeof(PostAnalyticsDto), 200)]
    public async Task<ActionResult<PostAnalyticsDto>> GetPostsStats(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? platform = null)
    {
        var userId = GetCurrentUserId();
        var stats = await _analyticsService.GetPostStatsAsync(userId, startDate, endDate, platform);
        return Ok(stats);
    }

    /// <summary>
    /// ?? Analytics d'engagement par plateforme
    /// </summary>
    [HttpGet("engagement")]
    [ProducesResponseType(typeof(EngagementAnalyticsDto), 200)]
    public async Task<ActionResult<EngagementAnalyticsDto>> GetEngagement(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? platform = null)
    {
        var userId = GetCurrentUserId();
        var engagement = await _analyticsService.GetEngagementAsync(userId, startDate, endDate, platform);
        return Ok(engagement);
    }

    /// <summary>
    /// ?? Métriques de conversion et ROI
    /// </summary>
    [HttpGet("conversions")]
    [ProducesResponseType(typeof(ConversionAnalyticsDto), 200)]
    public async Task<ActionResult<ConversionAnalyticsDto>> GetConversions(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var conversions = await _analyticsService.GetConversionsAsync(userId, startDate, endDate);
        return Ok(conversions);
    }

    /// <summary>
    /// ?? Analytics par période (hUSe, jour, semaine, mois)
    /// </summary>
    [HttpGet("trends")]
    [ProducesResponseType(typeof(TrendAnalyticsDto), 200)]
    public async Task<ActionResult<TrendAnalyticsDto>> GetTrends(
        [FromQuery] string period = "day", // hour, day, week, month
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? metric = null) // views, likes, shares, comments
    {
        var userId = GetCurrentUserId();
        var trends = await _analyticsService.GetTrendsAsync(userId, period, startDate, endDate, metric);
        return Ok(trends);
    }

    /// <summary>
    /// ?? Analytics géographiques
    /// </summary>
    [HttpGet("geographic")]
    [ProducesResponseType(typeof(GeographicAnalyticsDto), 200)]
    public async Task<ActionResult<GeographicAnalyticsDto>> GetGeographicStats(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var geographic = await _analyticsService.GetGeographicStatsAsync(userId, startDate, endDate);
        return Ok(geographic);
    }

    /// <summary>
    /// ?? Analytics par tranche horaire
    /// </summary>
    [HttpGet("time-analysis")]
    [ProducesResponseType(typeof(TimeAnalyticsDto), 200)]
    public async Task<ActionResult<TimeAnalyticsDto>> GetTimeAnalysis(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var timeAnalysis = await _analyticsService.GetTimeAnalysisAsync(userId, startDate, endDate);
        return Ok(timeAnalysis);
    }

    /// <summary>
    /// ?? Top contenu performant
    /// </summary>
    [HttpGet("top-content")]
    [ProducesResponseType(typeof(TopContentDto), 200)]
    public async Task<ActionResult<TopContentDto>> GetTopContent(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string metric = "engagement", // views, likes, shares, comments, engagement
        [FromQuery] int limit = 10)
    {
        var userId = GetCurrentUserId();
        var topContent = await _analyticsService.GetTopContentAsync(userId, startDate, endDate, metric, limit);
        return Ok(topContent);
    }

    /// <summary>
    /// ?? Comparaison de performance entre périodes
    /// </summary>
    [HttpGet("compare")]
    [ProducesResponseType(typeof(ComparisonAnalyticsDto), 200)]
    public async Task<ActionResult<ComparisonAnalyticsDto>> ComparePerformance(
        [FromQuery] DateTime startDate1,
        [FromQuery] DateTime endDate1,
        [FromQuery] DateTime startDate2,
        [FromQuery] DateTime endDate2)
    {
        var userId = GetCurrentUserId();
        var comparison = await _analyticsService.ComparePerformanceAsync(userId, startDate1, endDate1, startDate2, endDate2);
        return Ok(comparison);
    }

    /// <summary>
    /// ?? Export analytics en CSV/Excel
    /// </summary>
    [HttpGet("export")]
    [ProducesResponseType(typeof(FileResult), 200)]
    public async Task<IActionResult> ExportAnalytics(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string format = "csv", // csv, excel
        [FromQuery] string[]? metrics = null)
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Export analytics demandé par l'utilisatUS {UserId} au format {Format}", userId, format);

        var exportResult = await _analyticsService.ExportAnalyticsAsync(userId, startDate, endDate, format, metrics);
        
        var contentType = format.ToLower() switch
        {
            "excel" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            _ => "text/csv"
        };

        var fileName = $"publimatik-analytics-{DateTime.UtcNow:yyyy-MM-dd}.{(format.ToLower() == "excel" ? "xlsx" : "csv")}";

        return File(exportResult.Data, contentType, fileName);
    }

    /// <summary>
    /// ?? Analytics personnalisées par objectifs
    /// </summary>
    [HttpGet("goals")]
    [ProducesResponseType(typeof(GoalAnalyticsDto), 200)]
    public async Task<ActionResult<GoalAnalyticsDto>> GetGoalAnalytics(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetCurrentUserId();
        var goalAnalytics = await _analyticsService.GetGoalAnalyticsAsync(userId, startDate, endDate);
        return Ok(goalAnalytics);
    }

    /// <summary>
    /// ?? Analytics temps réel
    /// </summary>
    [HttpGet("realtime")]
    [ProducesResponseType(typeof(RealtimeAnalyticsDto), 200)]
    public async Task<ActionResult<RealtimeAnalyticsDto>> GetRealtimeAnalytics()
    {
        var userId = GetCurrentUserId();
        var realtime = await _analyticsService.GetRealtimeAnalyticsAsync(userId);
        return Ok(realtime);
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }
}
