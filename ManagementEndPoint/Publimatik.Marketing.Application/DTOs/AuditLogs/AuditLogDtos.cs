using System.ComponentModel.DataAnnotations;
using Publimatik.Marketing.Application.DTOs.Common;

namespace Publimatik.Marketing.Application.DTOs.AuditLogs;

/// <summary>
/// DTO de base pour un log d'audit
/// </summary>
public record AuditLogDto
{
    public required Guid Id { get; init; }
    public required string Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public Guid? UserId { get; init; }
    public string? UserName { get; init; }
    public Dictionary<string, object>? OldValues { get; init; }
    public Dictionary<string, object>? NewValues { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public DateTime Timestamp { get; init; }
}

/// <summary>
/// DTO détaillé pour un log d'audit
/// </summary>
public record AuditLogDetailsDto
{
    public required Guid Id { get; init; }
    public required string Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public Guid? UserId { get; init; }
    public string? UserName { get; init; }
    public string? UserEmail { get; init; }
    public Dictionary<string, object>? OldValues { get; init; }
    public Dictionary<string, object>? NewValues { get; init; }
    public Dictionary<string, object>? Metadata { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public string? RequestId { get; init; }
    public DateTime Timestamp { get; init; }
    public required List<string> ChangedFields { get; init; }
}

/// <summary>
/// DTO pour filtrer les logs d'audit
/// </summary>
public record AuditLogFilterDto
{
    public string? Action { get; init; }
    public string? EntityType { get; init; }
    public string? EntityId { get; init; }
    public Guid? UserId { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public string? IpAddress { get; init; }
    public List<string>? Actions { get; init; }
    public List<string>? EntityTypes { get; init; }
}

/// <summary>
/// DTO pour l'activité d'un utilisatUS
/// </summary>
public record UserActivityDto
{
    public required Guid UserId { get; init; }
    public required string UserName { get; init; }
    public string? UserEmail { get; init; }
    public int TotalActions { get; init; }
    public DateTime? LastActivity { get; init; }
    public required Dictionary<string, int> ActionSummary { get; init; }
    public required List<string> RecentActions { get; init; }
}

/// <summary>
/// DTO pour les statistiques des logs d'audit
/// </summary>
public record AuditLogStatsDto
{
    public int TotalLogs { get; init; }
    public int LogsToday { get; init; }
    public int LogsThisWeek { get; init; }
    public int LogsThisMonth { get; init; }
    public required Dictionary<string, int> ActionStats { get; init; }
    public required Dictionary<string, int> EntityStats { get; init; }
    public required Dictionary<string, int> UserStats { get; init; }
    public required List<TrendDataDto> ActivityTrends { get; init; }
}

/// <summary>
/// DTO pour les données de tendance
/// </summary>
public record TrendDataDto
{
    public DateTime Date { get; init; }
    public int Count { get; init; }
    public string? Category { get; init; }
}

/// <summary>
/// DTO pour un log d'audit critique
/// </summary>
public record CriticalAuditLogDto
{
    public required Guid Id { get; init; }
    public required string Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public Guid? UserId { get; init; }
    public string? UserName { get; init; }
    public required string Severity { get; init; }
    public string? AlertReason { get; init; }
    public DateTime Timestamp { get; init; }
}

/// <summary>
/// DTO pour les résultats de détection d'anomalies
/// </summary>
public record AnomalyDetectionResultDto
{
    public bool AnomalyDetected { get; init; }
    public double AnomalyScore { get; init; }
    public string? AnomalyType { get; init; }
    public string? Description { get; init; }
    public required List<string> SuspiciousPatterns { get; init; }
    public DateTime AnalyzedAt { get; init; }
}

/// <summary>
/// DTO pour les logs d'audit de sécurité
/// </summary>
public record SecurityAuditLogDto
{
    public required Guid Id { get; init; }
    public required string SecurityEvent { get; init; }
    public required string Severity { get; init; }
    public Guid? UserId { get; init; }
    public string? UserName { get; init; }
    public string? IpAddress { get; init; }
    public string? Details { get; init; }
    public bool IsBlocked { get; init; }
    public DateTime Timestamp { get; init; }
}

/// <summary>
/// DTO pour les tendances d'utilisation
/// </summary>
public record UsageTrendsDto
{
    public required Dictionary<string, int> HourlyActivity { get; init; }
    public required Dictionary<string, int> DailyActivity { get; init; }
    public required Dictionary<string, int> WeeklyActivity { get; init; }
    public required Dictionary<string, int> MonthlyActivity { get; init; }
    public required List<string> PeakUsageTimes { get; init; }
}

/// <summary>
/// DTO pour archiver les logs d'audit
/// </summary>
public record ArchiveAuditLogsDto
{
    public DateTime OlderThan { get; init; }
    public bool CompressArchive { get; init; }
    public string? ArchiveLocation { get; init; }
}

/// <summary>
/// DTO pour le résultat d'archivage
/// </summary>
public record ArchiveOperationResultDto
{
    public bool Success { get; init; }
    public int ArchivedCount { get; init; }
    public long ArchiveSize { get; init; }
    public string? ArchiveLocation { get; init; }
    public string? ErrorMessage { get; init; }
}

/// <summary>
/// DTO pour créer un log d'audit personnalisé
/// </summary>
public record CreateCustomAuditLogDto
{
    public required string Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public Dictionary<string, object>? Metadata { get; init; }
    public string? Description { get; init; }
}

/// <summary>
/// DTO pour tracer une entité
/// </summary>
public record EntityTraceDto
{
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public required List<AuditLogDto> AuditTrail { get; init; }
    public DateTime FirstModified { get; init; }
    public DateTime LastModified { get; init; }
    public int TotalChanges { get; init; }
}

/// <summary>
/// DTO pour les logs de session utilisatUS
/// </summary>
public record UserSessionLogDto
{
    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public string? UserName { get; init; }
    public required string SessionId { get; init; }
    public DateTime LoginTime { get; init; }
    public DateTime? LogoutTime { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public bool IsActive { get; init; }
    public TimeSpan? SessionDuration { get; init; }
}

/// <summary>
/// DTO pour le rapport d'activité utilisatUS
/// </summary>
public record UserActivityReportDto
{
    public required Guid UserId { get; init; }
    public required string UserName { get; init; }
    public string? UserEmail { get; init; }
    public DateTime ReportStartDate { get; init; }
    public DateTime ReportEndDate { get; init; }
    public int TotalSessions { get; init; }
    public TimeSpan TotalActiveTime { get; init; }
    public required Dictionary<string, int> ActivityBreakdown { get; init; }
    public required List<UserSessionLogDto> RecentSessions { get; init; }
}

/// <summary>
/// DTO pour les résultats paginés des logs d'audit
/// </summary>
public record AuditLogPagedResultDto : PagedResult<AuditLogDto>
{
    public int PageNumber { get; internal set; }
}

/// <summary>
/// DTO pour créer un log d'audit
/// </summary>
public record CreateAuditLogDto
{
    public required string Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public Dictionary<string, object>? OldValues { get; init; }
    public Dictionary<string, object>? NewValues { get; init; }
    public Dictionary<string, object>? Metadata { get; init; }
}

/// <summary>
/// DTO pour les statistiques des audits
/// </summary>
public record AuditStatsDto
{
    public int TotalLogs { get; init; }
    public int LogsToday { get; init; }
    public int LogsThisWeek { get; init; }
    public int LogsThisMonth { get; init; }
    public required Dictionary<string, int> ActionStats { get; init; }
    public required Dictionary<string, int> EntityStats { get; init; }
    public required Dictionary<string, int> UserStats { get; init; }
}

/// <summary>
/// DTO pour le tableau de bord des audits
/// </summary>
public record AuditDashboardDto
{
    public required AuditStatsDto Stats { get; init; }
    public required List<AuditLogDto> RecentLogs { get; init; }
    public required List<CriticalAuditLogDto> CriticalAlerts { get; init; }
    public required Dictionary<string, int> ActivityTrends { get; init; }
}

/// <summary>
/// DTO pour la recherche de logs d'audit
/// </summary>
public record AuditSearchDto
{
    public string? Query { get; init; }
    public string? Action { get; init; }
    public string? EntityType { get; init; }
    public Guid? UserId { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
}

/// <summary>
/// DTO pour les résultats de la recherche de logs d'audit
/// </summary>
public record AuditSearchResultDto : PagedResult<AuditLogDto>
{
    public int PageNumber { get; internal set; }
}

/// <summary>
/// DTO pour l'exportation des logs d'audit
/// </summary>
public record AuditLogExportDto
{
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public string? Format { get; init; } = "csv";
    public List<string>? IncludeFields { get; init; }
    public AuditLogFilterDto? Filter { get; init; }
}

/// <summary>
/// DTO pour le résultat de l'exportation des logs d'audit
/// </summary>
public record AuditLogExportResultDto
{
    public bool Success { get; init; }
    public string? FilUSl { get; init; }
    public string? FileName { get; init; }
    public int RecordCount { get; init; }
    public long FileSizeBytes { get; init; }
    public DateTime ExportedAt { get; init; }
    public string? FilUrl { get; internal set; }
}

/// <summary>
/// DTO pour une alerte d'audit
/// </summary>
public record AuditAlertDto
{
    public required Guid Id { get; init; }
    public required string AlertType { get; init; }
    public required string Message { get; init; }
    public required string Severity { get; init; }
    public bool IsResolved { get; init; }
    public DateTime CreatedAt { get; init; }
    public Guid? RelatedAuditLogId { get; init; }
}

/// <summary>
/// DTO pour un déclenchUS d'alerte d'audit
/// </summary>
public record AuditAlertTriggerDto
{
    public required string AlertType { get; init; }
    public required string Condition { get; init; }
    public required Dictionary<string, object> Parameters { get; init; }
    public bool IsActive { get; init; }
}

/// <summary>
/// DTO pour un rapport de conformité
/// </summary>
public record ComplianceReportDto
{
    public DateTime GeneratedAt { get; init; }
    public DateTime ReportPeriodStart { get; init; }
    public DateTime ReportPeriodEnd { get; init; }
    public required Dictionary<string, object> ComplianceMetrics { get; init; }
    public required List<string> Violations { get; init; }
    public required List<string> Recommendations { get; init; }
}

/// <summary>
/// DTO pour les investigations d'audit
/// </summary>
public record AuditForensicsDto
{
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public required List<AuditLogDto> AuditChain { get; init; }
    public required Dictionary<string, object> Timeline { get; init; }
    public required List<string> Inconsistencies { get; init; }
}

/// <summary>
/// DTO pour le résumé des actions d'audit
/// </summary>
public record AuditActionSummaryDto
{
    public required string Action { get; init; }
    public int Count { get; init; }
    public DateTime? LastOccurrence { get; init; }
    public required List<string> TopUsers { get; init; }
}

/// <summary>
/// DTO pour le résumé des utilisatUSs d'audit
/// </summary>
public record AuditUserSummaryDto
{
    public required Guid UserId { get; init; }
    public required string UserName { get; init; }
    public int TotalActions { get; init; }
    public DateTime? LastActivity { get; init; }
    public required Dictionary<string, int> ActionBreakdown { get; init; }
}

/// <summary>
/// DTO pour l'archivage des logs d'audit
/// </summary>
public record AuditLogArchiveDto
{
    public DateTime OlderThan { get; init; }
    public bool Compress { get; init; }
    public string? Location { get; init; }
}

/// <summary>
/// DTO pour le résultat de l'archivage des logs d'audit
/// </summary>
public record AuditLogArchiveResultDto
{
    public bool Success { get; init; }
    public int ArchivedCount { get; init; }
    public long ArchiveSize { get; init; }
    public string? ArchiveLocation { get; init; }
    public string? Message { get; init; }
}

/// <summary>
/// DTO pour le nettoyage des logs d'audit
/// </summary>
public record AuditLogCleanupDto
{
    public DateTime OlderThan { get; init; }
    public bool DeletePermanently { get; init; }
    public List<string>? ExcludeActions { get; init; }
}

/// <summary>
/// DTO pour le résultat du nettoyage des logs d'audit
/// </summary>
public record AuditLogCleanupResultDto
{
    public bool Success { get; init; }
    public int DeletedCount { get; init; }
    public int ArchivedCount { get; init; }
    public string? Message { get; init; }
}

/// <summary>
/// DTO pour une politique de rétention des audits
/// </summary>
public record AuditRetentionPolicyDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required TimeSpan RetentionPeriod { get; init; }
    public bool AutoArchive { get; init; }
    public bool AutoDelete { get; init; }
    public List<string>? ApplicableActions { get; init; }
    public bool IsActive { get; init; }
}

/// <summary>
/// DTO pour la configuration de surveillance des audits
/// </summary>
public record AuditMonitoringConfigDto
{
    public bool RealTimeAlerts { get; init; }
    public int AlertThreshold { get; init; }
    public List<string>? MonitoredActions { get; init; }
    public bool EmailNotifications { get; init; }
    public List<string>? NotificationRecipients { get; init; }
}

/// <summary>
/// DTO pour les métriques de performance des audits
/// </summary>
public record AuditPerformanceMetricsDto
{
    public double AverageLogProcessingTime { get; init; }
    public int LogsPerSecond { get; init; }
    public long TotalLogsSize { get; init; }
    public int ActiveAlerts { get; init; }
    public required Dictionary<string, object> PerformanceCounters { get; init; }
}

/// <summary>
/// DTO pour une tendance d'audit
/// </summary>
public record AuditTrendDto
{
    public DateTime Date { get; init; }
    public int Count { get; init; }
    public string? Category { get; init; }
    public double Percentage { get; init; }
}

/// <summary>
/// DTO pour une violation de conformité
/// </summary>
public record ComplianceViolationDto
{
    public required Guid Id { get; init; }
    public required string ViolationType { get; init; }
    public required string Description { get; init; }
    public required string Severity { get; init; }
    public DateTime DetectedAt { get; init; }
    public bool IsResolved { get; init; }
    public Guid? RelatedAuditLogId { get; init; }
}

/// <summary>
/// DTO pour une métrique de conformité
/// </summary>
public record ComplianceMetricDto
{
    public required string MetricName { get; init; }
    public double Value { get; init; }
    public string? Unit { get; init; }
    public string? Status { get; init; }
    public DateTime MeasuredAt { get; init; }
}

/// <summary>
/// DTO pour une recommandation de conformité
/// </summary>
public record ComplianceRecommendationDto
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Priority { get; init; }
    public required string Category { get; init; }
    public bool IsImplemented { get; init; }
    public DateTime CreatedAt { get; init; }
}