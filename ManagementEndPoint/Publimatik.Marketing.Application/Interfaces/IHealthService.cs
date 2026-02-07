using Publimatik.Marketing.Application.DTOs.Health;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface du service de monitoring et vérification de santé
/// </summary>
public interface IHealthService
{
    /// <summary>
    /// Vérification de santé globale
    /// </summary>
    Task<BasicHealthDto> GetHealthAsync();

    /// <summary>
    /// Vérification de santé détaillée
    /// </summary>
    Task<DetailedHealthDto> GetDetailedHealthAsync();

    /// <summary>
    /// Vérification de santé de la base de données
    /// </summary>
    Task<DatabaseHealthDto> GetDatabaseHealthAsync();

    /// <summary>
    /// Vérification de santé du cache
    /// </summary>
    Task<CacheHealthDto> GetCacheHealthAsync();

    /// <summary>
    /// Vérification de santé des services externes
    /// </summary>
    Task<List<ExternalServiceHealthDto>> GetExternalServicesHealthAsync();

    /// <summary>
    /// Métriques système en temps réel
    /// </summary>
    Task<SystemMetricsDto> GetSystemMetricsAsync();

    /// <summary>
    /// Métriques de performance
    /// </summary>
    Task<PerformanceMetricsDto> GetPerformanceMetricsAsync();

    /// <summary>
    /// Dashboard de monitoring
    /// </summary>
    Task<DetailedHealthDto> GetMonitoringDashboardAsync();

    /// <summary>
    /// Récupérer les alertes actives
    /// </summary>
    Task<List<SystemAlertDto>> GetActiveAlertsAsync();

    /// <summary>
    /// Historique de santé
    /// </summary>
    Task<MetricsHistoryDto> GetHealthHistoryAsync(DateTime startDate, DateTime endDate);

    /// <summary>
    /// Exécuter un test de santé personnalisé
    /// </summary>
    Task<HealthCheckResultDto> RunCustomHealthCheckAsync(BasicHealthDto customCheck);

    /// <summary>
    /// Récupérer la configuration des vérifications
    /// </summary>
    Task<MonitoringConfigDto> GetHealthCheckConfigAsync();

    /// <summary>
    /// Mettre à jour la configuration des vérifications
    /// </summary>
    Task<MonitoringConfigDto> UpdateHealthCheckConfigAsync(UpdateMonitoringConfigDto config);

    /// <summary>
    /// Diagnostic système complet
    /// </summary>
    Task<FullSystemDiagnosticDto> RunSystemDiagnosticAsync(string diagnosticType = "Full");

    /// <summary>
    /// Information sur la maintenance planifiée
    /// </summary>
    Task<List<ServiceHealthDto>> GetScheduledMaintenanceAsync();

    /// <summary>
    /// Planifier une maintenance
    /// </summary>
    Task<ServiceHealthDto> ScheduleMaintenanceAsync(ServiceHealthDto maintenance);

    /// <summary>
    /// Actions de récupération automatique
    /// </summary>
    Task<List<ServiceRestartResultDto>> GetAutoRecoveryActionsAsync();

    /// <summary>
    /// Configurer les actions de récupération
    /// </summary>
    Task<List<ServiceRestartResultDto>> ConfigureAutoRecoveryAsync(List<ServiceRestartResultDto> actions);

    /// <summary>
    /// Déclencher manuellement une action de récupération
    /// </summary>
    Task<ServiceRestartResultDto> TriggerRecoveryActionAsync(string actionType, string component);

    /// <summary>
    /// Prédictions de santé basées sur l'IA
    /// </summary>
    Task<List<MetricDataPointDto>> GetHealthPredictionsAsync();

    /// <summary>
    /// Configuration de monitoring avancé
    /// </summary>
    Task<MonitoringConfigDto> GetAdvancedMonitoringConfigAsync();

    /// <summary>
    /// Mettre à jour la configuration de monitoring avancé
    /// </summary>
    Task<MonitoringConfigDto> UpdateAdvancedMonitoringConfigAsync(UpdateMonitoringConfigDto config);

    /// <summary>
    /// Exporter les données de monitoring
    /// </summary>
    Task<ExportResultDto> ExportMonitoringDataAsync(MetricsHistoryDto exportDto);

    /// <summary>
    /// Marquer une alerte comme résolue
    /// </summary>
    Task<bool> ResolveAlertAsync(Guid alertId, string resolvedBy);

    /// <summary>
    /// Créer une alerte manuelle
    /// </summary>
    Task<SystemAlertDto> CreateAlertAsync(string component, string alertType, string severity, string message);

    /// <summary>
    /// Obtenir les tendances de performance
    /// </summary>
    Task<List<MetricDataPointDto>> GetPerformanceTrendsAsync(DateTime startDate, DateTime endDate, string granularity = "hour");

    /// <summary>
    /// Forcer la vérification de santé de tous les composants
    /// </summary>
    Task<bool> ForceHealthCheckAsync();

    /// <summary>
    /// Calculer la disponibilité des services
    /// </summary>
    Task<Dictionary<string, double>> CalculateServiceAvailabilityAsync(DateTime startDate, DateTime endDate);

    /// <summary>
    /// Redémarrer un composant spécifique
    /// </summary>
    Task<bool> RestartComponentAsync(string component);

    /// <summary>
    /// Nettoyer les métriques anciennes
    /// </summary>
    Task<int> CleanupOldMetricsAsync(TimeSpan retentionPeriod);

    /// <summary>
    /// Obtenir l'utilisation des ressources par composant
    /// </summary>
    Task<Dictionary<string, Dictionary<string, double>>> GetResourceUsageByComponentAsync();

    /// <summary>
    /// Vérifier des endpoints spécifiques
    /// </summary>
    Task<List<HealthCheckResultDto>> CheckSpecificEndpointsAsync(List<string> endpoints);

    /// <summary>
    /// Rechercher dans l'historique des incidents
    /// </summary>
    Task<List<SystemAlertDto>> SearchIncidentsAsync(string searchTerm, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// Envoyer un rapport de santé par email
    /// </summary>
    Task<bool> SendHealthReportAsync(List<string> recipients, string reportType = "summary");

    /// <summary>
    /// Synchroniser avec les systèmes de monitoring externes
    /// </summary>
    Task<bool> SyncWithExternalMonitoringAsync();

    /// <summary>
    /// Obtenir les SLA actuels
    /// </summary>
    Task<Dictionary<string, object>> GetServiceLevelAgreementsAsync();

    /// <summary>
    /// Définir des seuils personnalisés pour les alertes
    /// </summary>
    Task<bool> SetCustomThresholdsAsync(Dictionary<string, Dictionary<string, double>> thresholds);

    /// <summary>
    /// Analyser les causes profondes des incidents
    /// </summary>
    Task<Dictionary<string, object>> AnalyzeIncidentRootCausesAsync(Guid incidentId);

    /// <summary>
    /// Générer des recommandations d'optimisation
    /// </summary>
    Task<List<string>> GenerateOptimizationRecommendationsAsync();

    /// <summary>
    /// Tester la récupération après sinistre
    /// </summary>
    Task<Dictionary<string, object>> TestDisasterRecoveryAsync(string testType = "basic");

    /// <summary>
    /// Obtenir le score de santé global
    /// </summary>
    Task<double> CalculateOverallHealthScoreAsync();

    /// <summary>
    /// Interface de contrôle d'urgence
    /// </summary>
    Task<bool> EmergencyShutdownAsync(string reason);

    /// <summary>
    /// Basculer en mode de maintenance
    /// </summary>
    Task<bool> EnableMaintenanceModeAsync(string reason, DateTime? scheduledEnd = null);

    /// <summary>
    /// Sortir du mode de maintenance
    /// </summary>
    Task<bool> DisableMaintenanceModeAsync();
}