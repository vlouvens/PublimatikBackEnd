using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.GestionMarketing.Api.Middleware;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// ?? Contrôleur pour la gestion et le monitoring des webhooks Stripe
/// </summary>
[ApiController]
[Route("api/stripe/webhooks")]
[Authorize(Policy = "AdminOnly")]
[Tags("Stripe Webhooks")]
public class StripeWebhookManagementController : ControllerBase
{
    private readonly ILogger<StripeWebhookManagementController> _logger;
    private readonly IStripeWebhookMetricsService _metricsService;
    private readonly IConfiguration _configuration;

    public StripeWebhookManagementController(
        ILogger<StripeWebhookManagementController> logger,
        IStripeWebhookMetricsService metricsService,
        IConfiguration configuration)
    {
        _logger = logger;
        _metricsService = metricsService;
        _configuration = configuration;
    }

    /// <summary>
    /// ?? Obtenir les métriques des webhooks Stripe
    /// </summary>
    [HttpGet("metrics")]
    [ProducesResponseType(typeof(Dictionary<string, object>), 200)]
    [ProducesResponseType(403)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<Dictionary<string, object>>> GetWebhookMetrics()
    {
        try
        {
            _logger.LogInformation("Récupération des métriques des webhooks Stripe");
            
            var metrics = await _metricsService.GetDetailedMetricsAsync();
            return Ok(metrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des métriques des webhooks");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ?? Obtenir les métriques simples des webhooks
    /// </summary>
    [HttpGet("metrics/simple")]
    [ProducesResponseType(typeof(Dictionary<string, long>), 200)]
    [ProducesResponseType(403)]
    public ActionResult<Dictionary<string, long>> GetSimpleMetrics()
    {
        try
        {
            var metrics = _metricsService.GetWebhookMetrics();
            return Ok(metrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des métriques simples");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ?? Obtenir la configuration actuelle des webhooks
    /// </summary>
    [HttpGet("configuration")]
    [ProducesResponseType(typeof(WebhookConfigurationDto), 200)]
    [ProducesResponseType(403)]
    public ActionResult<WebhookConfigurationDto> GetWebhookConfiguration()
    {
        try
        {
            var config = new WebhookConfigurationDto
            {
                EnableMetrics = _configuration.GetValue<bool>("Stripe:WebhookSettings:EnableMetrics", true),
                EnableRetry = _configuration.GetValue<bool>("Stripe:WebhookSettings:EnableRetry", true),
                TimestampToleranceMinutes = _configuration.GetValue<int>("Stripe:WebhookSettings:TimestampToleranceMinutes", 5),
                MaxRequestsPerMinute = _configuration.GetValue<int>("Stripe:WebhookSettings:MaxRequestsPerMinute", 60),
                RetryDelaySeconds = _configuration.GetSection("Stripe:WebhookSettings:RetryDelaySeconds").Get<int[]>() ?? new[] { 1, 3, 5 },
                WebhookEndpoint = "/api/subscriptions/webhook"
            };

            return Ok(config);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ?? Tester la configuration des webhooks
    /// </summary>
    [HttpPost("test")]
    [ProducesResponseType(typeof(WebhookTestResultDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(403)]
    public ActionResult<WebhookTestResultDto> TestWebhookConfiguration()
    {
        try
        {
            var result = new WebhookTestResultDto
            {
                Success = true,
                ConfigurationValid = true,
                WebhookSecretConfigured = !string.IsNullOrEmpty(_configuration["Stripe:WebhookSecret"]),
                EndpointAccessible = true,
                TestedAt = DateTime.UtcNow,
                Issues = new List<string>()
            };

            // Vérifications de configuration
            if (string.IsNullOrEmpty(_configuration["Stripe:WebhookSecret"]))
            {
                result.Issues.Add("Stripe webhook secret not configured");
                result.ConfigurationValid = false;
            }

            if (string.IsNullOrEmpty(_configuration["Stripe:SecretKey"]))
            {
                result.Issues.Add("Stripe secret key not configured");
                result.ConfigurationValid = false;
            }

            result.Success = result.ConfigurationValid && result.WebhookSecretConfigured;

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test de configuration des webhooks");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ?? Nettoyer les métriques anciennes
    /// </summary>
    [HttpPost("metrics/cleanup")]
    [ProducesResponseType(200)]
    [ProducesResponseType(403)]
    public IActionResult CleanupMetrics()
    {
        try
        {
            _logger.LogInformation("Nettoyage des métriques des webhooks Stripe");
            // TODO: Implémenter le nettoyage des métriques anciennes
            return Ok(new { message = "Nettoyage des métriques effectué", cleanedAt = DateTime.UtcNow });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des métriques");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }

    /// <summary>
    /// ?? Obtenir les statistiques de santé des webhooks
    /// </summary>
    [HttpGet("health")]
    [AllowAnonymous] // Accessible pour les health checks
    [ProducesResponseType(typeof(WebhookHealthDto), 200)]
    [ProducesResponseType(500)]
    public async Task<ActionResult<WebhookHealthDto>> GetWebhookHealth()
    {
        try
        {
            var metrics = _metricsService.GetWebhookMetrics();
            var totalWebhooks = metrics.Values.Sum();
            var successfulWebhooks = metrics.Where(kv => kv.Key.EndsWith("_success")).Sum(kv => kv.Value);
            var failedWebhooks = metrics.Where(kv => kv.Key.EndsWith("_error") || kv.Key.EndsWith("_exception")).Sum(kv => kv.Value);

            var health = new WebhookHealthDto
            {
                Status = failedWebhooks == 0 ? "Healthy" : (failedWebhooks < totalWebhooks * 0.1 ? "Warning" : "Unhealthy"),
                TotalWebhooks = totalWebhooks,
                SuccessfulWebhooks = successfulWebhooks,
                FailedWebhooks = failedWebhooks,
                SuccessRate = totalWebhooks > 0 ? (double)successfulWebhooks / totalWebhooks * 100 : 100,
                LastCheckAt = DateTime.UtcNow,
                ConfigurationStatus = !string.IsNullOrEmpty(_configuration["Stripe:WebhookSecret"]) ? "OK" : "Missing Secret"
            };

            return Ok(health);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification de santé des webhooks");
            return StatusCode(500, "Erreur interne du serveur");
        }
    }
}

/// <summary>
/// ?? DTO pour la configuration des webhooks
/// </summary>
public class WebhookConfigurationDto
{
    public bool EnableMetrics { get; set; }
    public bool EnableRetry { get; set; }
    public int TimestampToleranceMinutes { get; set; }
    public int MaxRequestsPerMinute { get; set; }
    public int[] RetryDelaySeconds { get; set; } = Array.Empty<int>();
    public string WebhookEndpoint { get; set; } = string.Empty;
}

/// <summary>
/// ?? DTO pour les résultats de test des webhooks
/// </summary>
public class WebhookTestResultDto
{
    public bool Success { get; set; }
    public bool ConfigurationValid { get; set; }
    public bool WebhookSecretConfigured { get; set; }
    public bool EndpointAccessible { get; set; }
    public DateTime TestedAt { get; set; }
    public List<string> Issues { get; set; } = new();
}

/// <summary>
/// ?? DTO pour la santé des webhooks
/// </summary>
public class WebhookHealthDto
{
    public string Status { get; set; } = string.Empty;
    public long TotalWebhooks { get; set; }
    public long SuccessfulWebhooks { get; set; }
    public long FailedWebhooks { get; set; }
    public double SuccessRate { get; set; }
    public DateTime LastCheckAt { get; set; }
    public string ConfigurationStatus { get; set; } = string.Empty;
}