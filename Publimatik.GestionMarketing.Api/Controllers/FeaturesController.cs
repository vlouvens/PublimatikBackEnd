using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Features;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FeaturesController : ControllerBase
{
    private readonly IPlanFeatureService _planFeature;
    private readonly ILogger<FeaturesController> _log;

    public FeaturesController(IPlanFeatureService planFeatureService, ILogger<FeaturesController> logger)
    {
        _planFeature = planFeatureService;
        _log = logger;
    }

    private Guid GetCurrentUserId()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id is null)
            throw new UnauthorizedAccessException();
        return Guid.Parse(id);
    }
    private bool IsSuperAdmin() => User.IsInRole("SuperAdmin");

    #region Endpoints pour utilisatUSs

    /// <summary>
    /// Récupére le tableau de bord des fonctionnalités pour l'utilisatUS connecté
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<ActionResult<FeatureDashboardDto>> GetDashboard()
    {
        try
        {
            var userId = GetCurrentUserId();
            var dashboard = await _planFeature.GetUserFeatureDashboardAsync(userId).ConfigureAwait(false);
            return Ok(dashboard);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la récupération du tableau de bord des fonctionnalités");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Compare tous les plans disponibles
    /// </summary>
    [HttpGet("plans/compare")]
    [AllowAnonymous]
    public async Task<ActionResult<List<PlanComparisonDto>>> ComparePlans()
    {
        try
        {
            var userId = User.Identity?.IsAuthenticated == true ? GetCurrentUserId() : (Guid?)null;
            var comparison = await _planFeature.ComparePlansAsync(userId).ConfigureAwait(false);
            return Ok(comparison);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la comparaison des plans");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupére les fonctionnalités disponibles pour le plan de l'utilisatUS connecté
    /// </summary>
    [HttpGet("my-features")]
    public async Task<ActionResult<List<PlanFeatureDto>>> GetMyFeatures()
    {
        try
        {
            var userId = GetCurrentUserId();
            var userPlan = await _planFeature.GetUserPlanTypeAsync(userId).ConfigureAwait(false);
            var features = await _planFeature.GetPlanFeaturesAsync(userPlan).ConfigureAwait(false);
            return Ok(features);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la récupération des fonctionnalités utilisatUS");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Vérifier l'accés é une fonctionnalité spécifique
    /// </summary>
    [HttpGet("access/{featureCode}")]
    public async Task<ActionResult<FeatureAccessDto>> CheckFeatureAccess(string featureCode)
    {
        try
        {
            var userId = GetCurrentUserId();
            var access = await _planFeature.CheckFeatureAccessAsync(userId, featureCode).ConfigureAwait(false);
            return Ok(access);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la vérification d'accès pour {FeatureCode}", featureCode);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Enregistrer l'utilisation d'une fonctionnalité
    /// </summary>
    [HttpPost("usage")]
    public async Task<ActionResult<FeatureUsageDto>> RecordUsage([FromBody] CreateFeatureUsageRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var usage = await _planFeature.RecordFeatureUsageAsync(userId, request).ConfigureAwait(false);
            return Ok(usage);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de l'enregistrement d'utilisation pour {FeatureCode}", request.FeatureCode);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupérer l'historique d'utilisation de l'utilisatUS
    /// </summary>
    [HttpGet("usage")]
    public async Task<ActionResult<List<FeatureUsageDto>>> GetMyUsage([FromQuery] DateTime? fromDate = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var usages = await _planFeature.GetUserFeatureUsagesAsync(userId, fromDate).ConfigureAwait(false);
            return Ok(usages);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la récupération de l'historique d'utilisation");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupérer les alertes de limite pour l'utilisatUS connecté
    /// </summary>
    [HttpGet("alerts")]
    public async Task<ActionResult<List<FeatureLimitAlertDto>>> GetMyAlerts()
    {
        try
        {
            var userId = GetCurrentUserId();
            var alerts = await _planFeature.GetUserLimitAlertsAsync(userId).ConfigureAwait(false);
            return Ok(alerts);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la récupération des alertes");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Obtenir une recommandation de plan basée sur l'utilisation
    /// </summary>
    [HttpGet("recommend-plan")]
    public async Task<ActionResult<object>> RecommendPlan()
    {
        try
        {
            var userId = GetCurrentUserId();
            var recommendedPlan = await _planFeature.RecommendPlanAsync(userId).ConfigureAwait(false);

            if (recommendedPlan.HasValue)
            {
                return Ok(new
                {
                    hasRecommendation = true,
                    recommendedPlan = recommendedPlan.Value.ToString(),
                    message = $"Nous recommandons le plan {recommendedPlan.Value} basé sur votre utilisation"
                });
            }

            return Ok(new
            {
                hasRecommendation = false,
                message = "Votre plan actuel convient parfaitement à votre utilisation"
            });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la génération de recommandation de plan");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Endpoints pour SuperAdmins

    /// <summary>
    /// Récupérer toutes les fonctionnalités d'un plan (SuperAdmin)
    /// </summary>
    [HttpGet("plans/{planType}/features")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<List<PlanFeatureDto>>> GetPlanFeatures(PlanType planType)
    {
        try
        {
            var features = await _planFeature.GetPlanFeaturesAsync(planType).ConfigureAwait(false);
            return Ok(features);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la récupération des fonctionnalités du plan {PlanType}", planType);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Créer une nouvelle fonctionnalité pour un plan (SuperAdmin)
    /// </summary>
    [HttpPost("plans/features")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<PlanFeatureDto>> CreatePlanFeature([FromBody] CreatePlanFeatureRequest request)
    {
        try
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            var feature = await _planFeature.CreatePlanFeatureAsync(request, adminId).ConfigureAwait(false);
            return CreatedAtAction(nameof(GetPlanFeature), new { planType = feature.PlanType, featureCode = feature.FeatureCode }, feature);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la création de la fonctionnalité {FeatureCode} pour le plan {PlanType}",
                request.FeatureCode, request.PlanType);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupérer une fonctionnalité spécifique d'un plan (SuperAdmin)
    /// </summary>
    [HttpGet("plans/{planType}/features/{featureCode}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<PlanFeatureDto>> GetPlanFeature(PlanType planType, string featureCode)
    {
        try
        {
            var feature = await _planFeature.GetPlanFeatureAsync(planType, featureCode).ConfigureAwait(false);
            if (feature == null)
            {
                return NotFound(new { message = "Fonctionnalité introuvable" });
            }
            return Ok(feature);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la récupération de la fonctionnalité {FeatureCode} du plan {PlanType}",
                featureCode, planType);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Mettre é jour une fonctionnalité (SuperAdmin)
    /// </summary>
    [HttpPut("features/{featureId:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<PlanFeatureDto>> UpdatePlanFeature(Guid featureId, [FromBody] UpdatePlanFeatureRequest request)
    {
        try
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            var feature = await _planFeature.UpdatePlanFeatureAsync(featureId, request, adminId).ConfigureAwait(false);
            return Ok(feature);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Fonctionnalité introuvable" });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la mise à jour de la fonctionnalité {FeatureId}", featureId);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Supprimer une fonctionnalité (SuperAdmin)
    /// </summary>
    [HttpDelete("features/{featureId:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult> DeletePlanFeature(Guid featureId)
    {
        try
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            var deleted = await _planFeature.DeletePlanFeatureAsync(featureId, adminId).ConfigureAwait(false);

            if (!deleted)
            {
                return NotFound(new { message = "Fonctionnalité introuvable" });
            }

            return Ok(new { message = "Fonctionnalité supprimée avec succès" });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la suppression de la fonctionnalité {FeatureId}", featureId);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Configuration en masse des fonctionnalités d'un plan (SuperAdmin)
    /// </summary>
    [HttpPost("plans/{planType}/features/bulk-config")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<List<PlanFeatureDto>>> BulkConfigureFeatures(PlanType planType, [FromBody] Dictionary<string, FeatureConfigDto> features)
    {
        try
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            var request = new BulkFeatureConfigRequest(planType, features);
            var updatedFeatures = await _planFeature.BulkConfigureFeaturesAsync(request, adminId).ConfigureAwait(false);
            return Ok(updatedFeatures);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la configuration en masse du plan {PlanType}", planType);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Dupliquer un plan vers un autre (SuperAdmin)
    /// </summary>
    [HttpPost("plans/duplicate")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<List<PlanFeatureDto>>> DuplicatePlan([FromBody] DuplicatePlanRequest request)
    {
        try
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            var duplicatedFeatures = await _planFeature.DuplicatePlanAsync(request, adminId).ConfigureAwait(false);
            return Ok(duplicatedFeatures);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la duplication du plan {SourcePlan} vers {TargetPlan}",
                request.SourcePlan, request.TargetPlan);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Initialiser les fonctionnalités par défaut (SuperAdmin)
    /// </summary>
    [HttpPost("initialize-defaults")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult> InitializeDefaultFeatures()
    {
        try
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            var initialized = await _planFeature.InitializeDefaultFeaturesAsync(adminId).ConfigureAwait(false);

            return Ok(new
            {
                message = initialized
                    ? "Fonctionnalités par défaut initialisées avec succès"
                    : "Les fonctionnalités par défaut existent déjà",
                initialized
            });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de l'initialisation des fonctionnalités par défaut");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupérer les statistiques globales d'utilisation (SuperAdmin)
    /// </summary>
    [HttpGet("stats/global")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<List<GlobalFeatureStatsDto>>> GetGlobalStats(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var from = fromDate ?? DateTime.UtcNow.AddMonths(-1);
            var to = toDate ?? DateTime.UtcNow;

            var stats = await _planFeature.GetGlobalFeatureStatsAsync(from, to).ConfigureAwait(false);
            return Ok(stats);
        }
        catch (Exception ex)        
        {
            _log.LogError(ex, "Erreur lors de la récupération des statistiques globales");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupérer toutes les alertes de limite (SuperAdmin)
    /// </summary>
    [HttpGet("alerts/global")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<List<FeatureLimitAlertDto>>> GetGlobalAlerts(
        [FromQuery] string? featureCode = null,
        [FromQuery] AlertSeverity? severity = null)
    {
        try
        {
            var alerts = await _planFeature.GetLimitAlertsAsync(featureCode, severity).ConfigureAwait(false);
            return Ok(alerts);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la récupération des alertes globales");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Mettre é jour les limites d'une fonctionnalité pour tous les plans (SuperAdmin)
    /// </summary>
    [HttpPut("features/{featureCode}/limits/global")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult> UpdateGlobalFeatureLimits(string featureCode, [FromBody] Dictionary<PlanType, int> newLimits)
    {
        try
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            var updated = await _planFeature.UpdateFeatureLimitsGloballyAsync(featureCode, newLimits, adminId).ConfigureAwait(false);

            if (updated)
            {
                return Ok(new { message = $"Limites mises à jour pour la fonctionnalité {featureCode}" });
            }

            return BadRequest(new { message = "Aucune limite mise à jour" });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la mise à jour globale des limites pour {FeatureCode}", featureCode);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupérer toutes les catégories de fonctionnalités disponibles
    /// </summary>
    [HttpGet("categories")]
    [Authorize(Roles = "SuperAdmin")]
    public ActionResult<List<FeatureCategory>> GetFeatureCategories()
    {
        var categories = _planFeature.GetFeatureCategories();
        return Ok(categories);
    }

    /// <summary>
    /// Réinitialiser l'utilisation d'un utilisatUS pour une fonctionnalité (SuperAdmin)
    /// </summary>
    [HttpPost("usage/{userId:guid}/{featureCode}/reset")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult> ResetUserFeatureUsage(Guid userId, string featureCode)
    {
        try
        {
            var reset = await _planFeature.ResetFeatureUsageAsync(userId, featureCode).ConfigureAwait(false);

            if (reset)
            {
                return Ok(new { message = $"Utilisation réinitialisée pour l'utilisatUS {userId} et la fonctionnalité {featureCode}" });
            }

            return BadRequest(new { message = "Aucune utilisation trouvée à réinitialiser" });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Erreur lors de la réinitialisation d'utilisation pour {UserId}:{FeatureCode}", userId, featureCode);
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    #endregion
}
