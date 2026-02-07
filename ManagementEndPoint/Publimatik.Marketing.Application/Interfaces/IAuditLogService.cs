using Publimatik.Marketing.Application.DTOs.AuditLogs;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// ?? Interface du service de gestion des logs d'audit
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// ?? R�cup�rer les logs d'audit avec pagination
    /// </summary>
    Task<AuditLogPagedResultDto> GetAuditLogsAsync(int page = 1, int pageSize = 50, AuditLogFilterDto? filter = null);

    /// <summary>
    /// ?? R�cup�rer un log d'audit par ID
    /// </summary>
    Task<AuditLogDto?> GetAuditLogAsync(Guid logId);

    /// <summary>
    /// ? Cr�er un nouveau log d'audit
    /// </summary>
    Task<AuditLogDto> CreateAuditLogAsync(CreateAuditLogDto createDto);

    /// <summary>
    /// ?? Obtenir les statistiques d'audit
    /// </summary>
    Task<AuditStatsDto> GetAuditStatsAsync(DateTime? startDate = null, DateTime? endDate = null, AuditLogFilterDto? filter = null);

    /// <summary>
    /// ?? Dashboard d'audit
    /// </summary>
    Task<AuditDashboardDto> GetDashboardAsync();

    /// <summary>
    /// ?? Recherche avanc�e dans les logs d'audit
    /// </summary>
    Task<AuditSearchResultDto> SearchAuditLogsAsync(AuditSearchDto searchDto);

    /// <summary>
    /// ?? Exporter les logs d'audit
    /// </summary>
    Task<AuditLogExportResultDto> ExportAuditLogsAsync(AuditLogExportDto exportDto);

    /// <summary>
    /// ?? R�cup�rer les alertes d'audit
    /// </summary>
    Task<List<AuditAlertDto>> GetAuditAlertsAsync();

    /// <summary>
    /// ?? Cr�er une nouvelle alerte d'audit
    /// </summary>
    Task<AuditAlertDto> CreateAuditAlertAsync(AuditAlertDto alertDto);

    /// <summary>
    /// ?? Mettre � jour une alerte d'audit
    /// </summary>
    Task<AuditAlertDto> UpdateAuditAlertAsync(Guid alertId, AuditAlertDto alertDto);

    /// <summary>
    /// ?? Supprimer une alerte d'audit
    /// </summary>
    Task<bool> DeleteAuditAlertAsync(Guid alertId);

    /// <summary>
    /// ?? R�cup�rer les d�clenchements d'alertes
    /// </summary>
    Task<List<AuditAlertTriggerDto>> GetAlertTriggersAsync(Guid? alertId = null, bool includeResolved = false);

    /// <summary>
    /// ?? Marquer un d�clenchement d'alerte comme r�solu
    /// </summary>
    Task<bool> ResolveAlertTriggerAsync(Guid triggerId, string resolvedBy, string? resolutionNotes = null);

    /// <summary>
    /// ?? G�n�rer un rapport de conformit�
    /// </summary>
    Task<ComplianceReportDto> GenerateComplianceReportAsync(string reportType, DateTime periodStart, DateTime periodEnd);

    /// <summary>
    /// ?? Analyse forensique
    /// </summary>
    Task<AuditForensicsDto> PerformForensicsAnalysisAsync(string analysisType, DateTime startDate, DateTime endDate, AuditLogFilterDto? filter = null);

    /// <summary>
    /// ?? Obtenir les r�sum�s par action
    /// </summary>
    Task<List<AuditActionSummaryDto>> GetActionSummariesAsync(DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Obtenir les r�sum�s par utilisatUS
    /// </summary>
    Task<List<AuditUserSummaryDto>> GetUserSummariesAsync(DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Archiver les anciens logs
    /// </summary>
    Task<AuditLogArchiveResultDto> ArchiveAuditLogsAsync(AuditLogArchiveDto archiveDto);

    /// <summary>
    /// ?? Nettoyer les anciens logs
    /// </summary>
    Task<AuditLogCleanupResultDto> CleanupAuditLogsAsync(AuditLogCleanupDto cleanupDto);

    /// <summary>
    /// ?? R�cup�rer la politique de r�tention
    /// </summary>
    Task<AuditRetentionPolicyDto> GetRetentionPolicyAsync();

    /// <summary>
    /// ?? Mettre � jour la politique de r�tention
    /// </summary>
    Task<AuditRetentionPolicyDto> UpdateRetentionPolicyAsync(AuditRetentionPolicyDto policyDto);

    /// <summary>
    /// ?? R�cup�rer la configuration de monitoring
    /// </summary>
    Task<AuditMonitoringConfigDto> GetMonitoringConfigAsync();

    /// <summary>
    /// ?? Mettre � jour la configuration de monitoring
    /// </summary>
    Task<AuditMonitoringConfigDto> UpdateMonitoringConfigAsync(AuditMonitoringConfigDto configDto);

    /// <summary>
    /// ?? M�triques de performance
    /// </summary>
    Task<AuditPerformanceMetricsDto> GetPerformanceMetricsAsync();

    /// <summary>
    /// ?? Obtenir les tendances d'audit
    /// </summary>
    Task<List<AuditTrendDto>> GetAuditTrendsAsync(DateTime startDate, DateTime endDate, string granularity = "daily");

    /// <summary>
    /// ?? Rechercher des logs li�s � une entit�
    /// </summary>
    Task<List<AuditLogDto>> GetEntityAuditTrailAsync(string entityType, string entityId);

    /// <summary>
    /// ?? Rechercher les activit�s d'un utilisatUS
    /// </summary>
    Task<List<AuditLogDto>> GetUserActivityAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Obtenir les �v�nements de s�curit� r�cents
    /// </summary>
    Task<List<AuditLogDto>> GetSecurityEventsAsync(int count = 50, DateTime? since = null);

    /// <summary>
    /// ?? Sauvegarder la configuration d'audit
    /// </summary>
    Task<bool> BackupAuditConfigurationAsync(string backupLocation);

    /// <summary>
    /// ?? Restaurer la configuration d'audit
    /// </summary>
    Task<bool> RestoreAuditConfigurationAsync(string backupLocation);

    /// <summary>
    /// ? Valider l'int�grit� des logs
    /// </summary>
    Task<Dictionary<string, object>> ValidateLogIntegrityAsync(DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? R�indexer les logs pour les performances
    /// </summary>
    Task<bool> ReindexAuditLogsAsync();

    /// <summary>
    /// ?? Obtenir l'�tat de sant� du syst�me d'audit
    /// </summary>
    Task<Dictionary<string, object>> GetAuditSystemHealthAsync();

    /// <summary>
    /// ?? D�tecter les activit�s suspectes
    /// </summary>
    Task<List<AuditLogDto>> DetectSuspiciousActivitiesAsync(TimeSpan? lookbackPeriod = null);

    /// <summary>
    /// ?? G�n�rer un rapport d'activit� utilisatUS
    /// </summary>
    Task<Dictionary<string, object>> GenerateUserActivityReportAsync(Guid userId, DateTime startDate, DateTime endDate);

    /// <summary>
    /// ?? Analyser les mod�les d'acc�s
    /// </summary>
    Task<Dictionary<string, object>> AnalyzeAccessPatternsAsync(DateTime startDate, DateTime endDate);

    /// <summary>
    /// ?? V�rifier la conformit� aux r�glementations
    /// </summary>
    Task<List<ComplianceViolationDto>> CheckComplianceViolationsAsync(List<string> standards, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Obtenir les m�triques de conformit�
    /// </summary>
    Task<List<ComplianceMetricDto>> GetComplianceMetricsAsync(List<string> standards);

    /// <summary>
    /// ?? Obtenir des recommandations d'am�lioration
    /// </summary>
    Task<List<ComplianceRecommendationDto>> GetComplianceRecommendationsAsync();

    /// <summary>
    /// ?? Synchroniser avec les syst�mes externes d'audit
    /// </summary>
    Task<bool> SynchronizeWithExternalSystemsAsync();

    /// <summary>
    /// ?? Envoyer les logs vers un syst�me externe (SIEM)
    /// </summary>
    Task<bool> SendLogsToSIEM(List<Guid> logIds, string siemEndpoint);
}