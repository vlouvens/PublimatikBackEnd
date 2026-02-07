using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Health;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers
{
    /// <summary>
    /// ?? ContrôlUS Health & Monitoring - Surveillance et diagnostic
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Tags("?? Health & Monitoring")]
    public class HealthController : ControllerBase
    {
        private readonly IHealthCheckService _healthCheckService;
        private readonly IMonitoringService _monitoringService;
        private readonly ILogger<HealthController> _logger;

        public HealthController(
            IHealthCheckService healthCheckService,
            IMonitoringService monitoringService,
            ILogger<HealthController> logger)
        {
            _healthCheckService = healthCheckService;
            _monitoringService = monitoringService;
            _logger = logger;
        }

        /// <summary>
        /// ?? Vérification de santé de base
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(BasicHealthDto), 200)]
        public async Task<ActionResult<BasicHealthDto>> GetBasicHealth()
        {
            var health = await _healthCheckService.GetBasicHealthAsync();
            return Ok(health);
        }

        /// <summary>
        /// ?? Vérification de santé détaillée
        /// </summary>
        [HttpGet("detailed")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(DetailedHealthDto), 200)]
        public async Task<ActionResult<DetailedHealthDto>> GetDetailedHealth()
        {
            _logger.LogInformation("Vérification de santé détaillée demandée");

            var health = await _healthCheckService.GetDetailedHealthAsync();
            return Ok(health);
        }

        /// <summary>
        /// ??? Métriques système
        /// </summary>
        [HttpGet("system-metrics")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(SystemMetricsDto), 200)]
        public async Task<ActionResult<SystemMetricsDto>> GetSystemMetrics()
        {
            var metrics = await _monitoringService.GetSystemMetricsAsync();
            return Ok(metrics);
        }

        /// <summary>
        /// ??? État de la base de données
        /// </summary>
        [HttpGet("database")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(DatabaseHealthDto), 200)]
        public async Task<ActionResult<DatabaseHealthDto>> GetDatabaseHealth()
        {
            var dbHealth = await _healthCheckService.GetDatabaseHealthAsync();
            return Ok(dbHealth);
        }

        /// <summary>
        /// ?? État du cache Redis
        /// </summary>
        [HttpGet("cache")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(CacheHealthDto), 200)]
        public async Task<ActionResult<CacheHealthDto>> GetCacheHealth()
        {
            var cacheHealth = await _healthCheckService.GetCacheHealthAsync();
            return Ok(cacheHealth);
        }

        /// <summary>
        /// ?? État des services externes
        /// </summary>
        [HttpGet("external-services")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(ExternalServicesHealthDto), 200)]
        public async Task<ActionResult<ExternalServicesHealthDto>> GetExternalServicesHealth()
        {
            var servicesHealth = await _healthCheckService.GetExternalServicesHealthAsync();
            return Ok(servicesHealth);
        }

        /// <summary>
        /// ?? Métriques de performance
        /// </summary>
        [HttpGet("performance")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(PerformanceMetricsDto), 200)]
        public async Task<ActionResult<PerformanceMetricsDto>> GetPerformanceMetrics(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var metrics = await _monitoringService.GetPerformanceMetricsAsync(startDate, endDate);
            return Ok(metrics);
        }

        /// <summary>
        /// ?? Alertes système actives
        /// </summary>
        [HttpGet("alerts")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(List<SystemAlertDto>), 200)]
        public async Task<ActionResult<List<SystemAlertDto>>> GetSystemAlerts(
            [FromQuery] string? severity = null,
            [FromQuery] bool activeOnly = true)
        {
            var alerts = await _monitoringService.GetSystemAlertsAsync(severity, activeOnly);
            return Ok(alerts);
        }

        /// <summary>
        /// ?? Historique des métriques
        /// </summary>
        [HttpGet("metrics-history")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(MetricsHistoryDto), 200)]
        public async Task<ActionResult<MetricsHistoryDto>> GetMetricsHistory(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] string[] metrics = null,
            [FromQuery] string period = "hour") // minute, hour, day
        {
            var history = await _monitoringService.GetMetricsHistoryAsync(startDate, endDate, metrics, period);
            return Ok(history);
        }

        /// <summary>
        /// ?? Utilisation du stockage
        /// </summary>
        [HttpGet("storage")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(StorageMetricsDto), 200)]
        public async Task<ActionResult<StorageMetricsDto>> GetStorageMetrics()
        {
            var storage = await _monitoringService.GetStorageMetricsAsync();
            return Ok(storage);
        }

        /// <summary>
        /// ?? État des services background
        /// </summary>
        [HttpGet("background-services")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(BackgroundServicesStatusDto), 200)]
        public async Task<ActionResult<BackgroundServicesStatusDto>> GetBackgroundServicesStatus()
        {
            var status = await _healthCheckService.GetBackgroundServicesStatusAsync();
            return Ok(status);
        }

        /// <summary>
        /// ?? Tests de connectivité réseau
        /// </summary>
        [HttpGet("network-connectivity")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(NetworkConnectivityDto), 200)]
        public async Task<ActionResult<NetworkConnectivityDto>> GetNetworkConnectivity()
        {
            var connectivity = await _healthCheckService.GetNetworkConnectivityAsync();
            return Ok(connectivity);
        }

        /// <summary>
        /// ?? Diagnostic complet du système
        /// </summary>
        [HttpGet("full-diagnostic")]
        [Authorize(Policy = "SuperAdminOnly")]
        [ProducesResponseType(typeof(FullSystemDiagnosticDto), 200)]
        public async Task<ActionResult<FullSystemDiagnosticDto>> GetFullSystemDiagnostic()
        {
            _logger.LogInformation("Diagnostic système complet demandé");

            var diagnostic = await _healthCheckService.GetFullSystemDiagnosticAsync();
            return Ok(diagnostic);
        }

        /// <summary>
        /// ? Test de charge système
        /// </summary>
        [HttpPost("load-test")]
        [Authorize(Policy = "SuperAdminOnly")]
        [ProducesResponseType(typeof(LoadTestResultDto), 200)]
        public async Task<ActionResult<LoadTestResultDto>> RunLoadTest([FromBody] LoadTestConfigDto config)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Test de charge demandé par {UserId}", userId);

            var result = await _monitoringService.RunLoadTestAsync(config, userId);
            return Ok(result);
        }

        /// <summary>
        /// ?? Nettoyage des métriques anciennes
        /// </summary>
        [HttpPost("cleanup-metrics")]
        [Authorize(Policy = "SuperAdminOnly")]
        [ProducesResponseType(typeof(CleanupResultDto), 200)]
        public async Task<ActionResult<CleanupResultDto>> CleanupOldMetrics([FromBody] MetricsCleanupConfigDto config)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Nettoyage des métriques demandé par {UserId}", userId);

            var result = await _monitoringService.CleanupOldMetricsAsync(config, userId);
            return Ok(result);
        }

        /// <summary>
        /// ?? Export des métriques de monitoring
        /// </summary>
        [HttpGet("export-metrics")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(typeof(FileResult), 200)]
        public async Task<IActionResult> ExportMetrics(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] string format = "csv", // csv, json, excel
            [FromQuery] string[] metrics = null!)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Export des métriques demandé par {UserId}", userId);

            var exportResult = await _monitoringService.ExportMetricsAsync(startDate, endDate, format, metrics, userId);

            var contentType = format.ToLower() switch
            {
                "excel" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "json" => "application/json",
                _ => "text/csv"
            };

            var fileName = $"publimatik-metrics-{DateTime.UtcNow:yyyy-MM-dd}.{(format.ToLower() == "excel" ? "xlsx" : format.ToLower())}";

            return File(exportResult.Data, contentType, fileName);
        }

        /// <summary>
        /// ?? Configuration du monitoring
        /// </summary>
        [HttpGet("monitoring-config")]
        [Authorize(Policy = "SuperAdminOnly")]
        [ProducesResponseType(typeof(MonitoringConfigDto), 200)]
        public async Task<ActionResult<MonitoringConfigDto>> GetMonitoringConfig()
        {
            var config = await _monitoringService.GetMonitoringConfigAsync();
            return Ok(config);
        }

        /// <summary>
        /// ?? Met à jour la configuration du monitoring
        /// </summary>
        [HttpPut("monitoring-config")]
        [Authorize(Policy = "SuperAdminOnly")]
        [ProducesResponseType(typeof(MonitoringConfigDto), 200)]
        public async Task<ActionResult<MonitoringConfigDto>> UpdateMonitoringConfig([FromBody] UpdateMonitoringConfigDto config)
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Mise à jour de la configuration monitoring par {UserId}", userId);

            var updatedConfig = await _monitoringService.UpdateMonitoringConfigAsync(config, userId);
            return Ok(updatedConfig);
        }

        /// <summary>
        /// ?? Redémarre un service spécifique
        /// </summary>
        [HttpPost("restart-service/{serviceName}")]
        [Authorize(Policy = "SuperAdminOnly")]
        [ProducesResponseType(typeof(ServiceRestartResultDto), 200)]
        public async Task<ActionResult<ServiceRestartResultDto>> RestartService(string serviceName)
        {
            var userId = GetCurrentUserId();
            _logger.LogWarning("Redémarrage du service {ServiceName} demandé par {UserId}", serviceName, userId);

            var result = await _monitoringService.RestartServiceAsync(serviceName);
            return Ok(result);
        }

        /// <summary>
        /// ?? Endpoint pour Prometheus (métriques)
        /// </summary>
        [HttpGet("prometheus")]
        [AllowAnonymous]
        [Produces("text/plain")]
        public async Task<IActionResult> GetPrometheusMetrics()
        {
            var metrics = await _monitoringService.GetPrometheusMetricsAsync();
            return Content(metrics, "text/plain; version=0.0.4");
        }

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }
    }
}
