using Publimatik.Marketing.Application.DTOs.Health;
using Publimatik.Marketing.Application.DTOs.Reports;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface pour les services de monitoring
/// </summary>
public interface IMonitoringService
{
    /// <summary>
    /// Obtient les métriques système
    /// </summary>
    Task<SystemMetricsDto> GetSystemMetricsAsync();

    /// <summary>
    /// Obtient les métriques de performance
    /// </summary>
    Task<PerformanceMetricsDto> GetPerformanceMetricsAsync(DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Obtient les alertes système
    /// </summary>
    Task<List<SystemAlertDto>> GetSystemAlertsAsync(string? severity = null, bool activeOnly = true);

    /// <summary>
    /// Récupère l'historique des métriques
    /// </summary>
    Task<MetricsHistoryDto> GetMetricsHistoryAsync(DateTime? startDate, DateTime? endDate, string[] metrics, string period);

    /// <summary>
    /// Récupère les métriques de stockage
    /// </summary>
    Task<StorageMetricsDto> GetStorageMetricsAsync();

    /// <summary>
    /// Obtient la configuration de monitoring
    /// </summary>
    Task<MonitoringConfigDto> GetMonitoringConfigAsync();

    /// <summary>
    /// Met à jour la configuration de monitoring
    /// </summary>
    Task<MonitoringConfigDto> UpdateMonitoringConfigAsync(UpdateMonitoringConfigDto config, Guid userId);

    /// <summary>
    /// Exécute un test de charge
    /// </summary>
    Task<LoadTestResultDto> RunLoadTestAsync(LoadTestConfigDto config, Guid userId);

    /// <summary>
    /// Nettoie les métriques anciennes
    /// </summary>
    Task<CleanupResultDto> CleanupOldMetricsAsync(MetricsCleanupConfigDto config, Guid userId);

    /// <summary>
    /// Exporte les métriques
    /// </summary>
    Task<ExportResultDto> ExportMetricsAsync(DateTime? startDate, DateTime? endDate, string format, string[] metrics, Guid userId);

    /// <summary>
    /// Redémarre un service système
    /// </summary>
    Task<ServiceRestartResultDto> RestartServiceAsync(string serviceName);

    /// <summary>
    /// Obtient les métriques Prometheus
    /// </summary>
    Task<string> GetPrometheusMetricsAsync();
}