using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Health;

/// <summary>
/// DTO de santé basique du système
/// </summary>
public class BasicHealthDto
{
    public required string Status { get; set; } // Healthy, Degraded, Unhealthy
    public required string Version { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public TimeSpan Uptime { get; set; }
    public required Dictionary<string, string> Components { get; set; }
    public required SystemResourcesDto Resources { get; set; }
}

/// <summary>
/// DTO de santé détaillé du système
/// </summary>
public class DetailedHealthDto
{
    public required BasicHealthDto Basic { get; set; }
    public required List<ServiceHealthDto> Services { get; set; }
    public required ExternalServicesHealthDto ExternalServices { get; set; }
    public required List<HealthCheckResultDto> HealthChecks { get; set; }
    public required PerformanceMetricsDto Performance { get; set; }
    public required List<SystemAlertDto> Alerts { get; set; }
    public required BackgroundServicesStatusDto BackgroundServices { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Ressources système
/// </summary>
public class SystemResourcesDto
{
    public double CpuUsagePercent { get; set; }
    public long MemoryUsedBytes { get; set; }
    public long MemoryTotalBytes { get; set; }
    public double MemoryUsagePercent { get; set; }
    public long DiskUsedBytes { get; set; }
    public long DiskTotalBytes { get; set; }
    public double DiskUsagePercent { get; set; }
    public int ActiveConnections { get; set; }
    public double NetworkInMbps { get; set; }
    public double NetworkOutMbps { get; set; }
}

/// <summary>
/// Santé d'un service spécifique
/// </summary>
public class ServiceHealthDto
{
    public required string ServiceName { get; set; }
    public required string Status { get; set; } // Running, Stopped, Error
    public DateTime LastChecked { get; set; }
    public TimeSpan ResponseTime { get; set; }
    public string? Version { get; set; }
    public int? ProcessId { get; set; }
    public string? ErrorMessage { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

/// <summary>
/// Santé des services externes
/// </summary>
public class ExternalServicesHealthDto
{
    public required List<ExternalServiceHealthDto> Services { get; set; }
    public string OverallStatus { get; set; } = "Unknown";
    public DateTime LastChecked { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Santé d'un service externe
/// </summary>
public class ExternalServiceHealthDto
{
    public required string ServiceName { get; set; }
    public required string Endpoint { get; set; }
    public required string Status { get; set; }
    public TimeSpan ResponseTime { get; set; }
    public DateTime LastChecked { get; set; }
    public string? ErrorMessage { get; set; }
    public int? StatusCode { get; set; }
}

/// <summary>
/// Alerte système
/// </summary>
public class SystemAlertDto
{
    public required Guid Id { get; set; }
    public required string Type { get; set; } // Info, Warning, Error, Critical
    public required string Title { get; set; }
    public required string Message { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? Source { get; set; }
    public Dictionary<string, object>? Data { get; set; }
    public string? Severity { get; set; }
    public string? Details { get; set; }
    public string? Tags { get; set; }
}

/// <summary>
/// Métriques de performance
/// </summary>
public class PerformanceMetricsDto
{
    public double AverageResponseTime { get; set; }
    public double RequestsPerSecond { get; set; }
    public double ErrorRate { get; set; }
    public int ActiveUsers { get; set; }
    public long TotalRequests { get; set; }
    public long FailedRequests { get; set; }
    public DateTime MeasuredAt { get; set; } = DateTime.UtcNow;
    public double CpuUsage { get; set; }
    public double MemoryUsage { get; set; }
    public double DiskUsage { get; set; }
    public int ActiveConnections { get; set; }
}

/// <summary>
/// Métriques système détaillées
/// </summary>
public class SystemMetricsDto
{
    public double CpuUsage { get; set; }
    public long MemoryUsedBytes { get; set; }
    public long MemoryTotalBytes { get; set; }
    public double MemoryUsagePercent { get; set; }
    public long DiskUsedBytes { get; set; }
    public long DiskTotalBytes { get; set; }
    public double DiskUsagePercent { get; set; }
    public int ActiveConnections { get; set; }
    public double NetworkInMbps { get; set; }
    public double NetworkOutMbps { get; set; }
    public int ThreadCount { get; set; }
    public int ProcessCount { get; set; }
    public List<ProcessMetricDto> TopProcesses { get; set; } = new();
}

/// <summary>
/// Santé de la base de données
/// </summary>
public class DatabaseHealthDto
{
    public string DatabaseName { get; set; } = string.Empty;
    public string Status { get; set; } = "Healthy"; // Healthy, Degraded, Unhealthy
    public DateTime LastChecked { get; set; } = DateTime.UtcNow;
    public TimeSpan ResponseTime { get; set; } = TimeSpan.Zero;
    public int ActiveConnections { get; set; }
    public long TotalQueries { get; set; }
    public long FailedQueries { get; set; }
    public double QueryExecutionTimeMs { get; set; }
    public string? ErrorMessage { get; set; }
    public int ConnectionCount { get; set; }
    public TimeSpan AverageQueryTime { get; set; }
    public int ActiveTransactions { get; set; }
    public int DeadlockCount { get; set; }
    public DateTime LastBackup { get; set; }
    public double DatabaseSize { get; set; }
    public double FreeSpace { get; set; }
}

/// <summary>
/// Santé du cache
/// </summary>
public class CacheHealthDto
{
    public string CacheName { get; set; } = string.Empty;
    public string Status { get; set; } = "Healthy"; // Healthy, Degraded, Unhealthy
    public DateTime LastChecked { get; set; } = DateTime.UtcNow;
    public TimeSpan ResponseTime { get; set; } = TimeSpan.Zero;
    public long TotalItems { get; set; }
    public long HitCount { get; set; }
    public long MissCount { get; set; }
    public double HitRate { get; set; }
    public double MissRate { get; set; }
    public string? ErrorMessage { get; set; }
    public double EvictionRate { get; set; }
    public double MemoryUsage { get; set; }
    public double MaxMemory { get; set; }
    public int ConnectedClients { get; set; }
    public int KeysCount { get; set; }
}

/// <summary>
/// Historique des métriques
/// </summary>
public class MetricsHistoryDto
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public required List<MetricDataPointDto> DataPoints { get; set; }
    public string? MetricType { get; set; }
    public TimeSpan Resolution { get; set; }
}

/// <summary>
/// Point de données métrique
/// </summary>
public class MetricDataPointDto
{
    public DateTime Timestamp { get; set; }
    public double Value { get; set; }
    public string? Label { get; set; }
    public Dictionary<string, object>? Tags { get; set; }
}

/// <summary>
/// Métriques de stockage
/// </summary>
public class StorageMetricsDto
{
    public long TotalSpaceBytes { get; set; }
    public long UsedSpaceBytes { get; set; }
    public long FreeSpaceBytes { get; set; }
    public double UsagePercentage { get; set; }
    public required List<StorageVolumeDto> Volumes { get; set; }
    public DateTime MeasuredAt { get; set; }
}

/// <summary>
/// Volume de stockage
/// </summary>
public class StorageVolumeDto
{
    public required string Path { get; set; }
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public double UsagePercentage { get; set; }
    public string? FileSystem { get; set; }
    public DateTime MeasuredAt { get; set; }
}

/// <summary>
/// Statut des services en arrière-plan
/// </summary>
public class BackgroundServicesStatusDto
{
    public required List<BackgroundServiceDto> Services { get; set; }
    public int RunningCount { get; set; }
    public int StoppedCount { get; set; }
    public int ErrorCount { get; set; }
    public DateTime LastChecked { get; set; }
}

/// <summary>
/// Service en arrière-plan
/// </summary>
public class BackgroundServiceDto
{
    public required string Name { get; set; }
    public required string Status { get; set; }
    public DateTime? LastExecution { get; set; }
    public DateTime? NextExecution { get; set; }
    public string? ErrorMessage { get; set; }
    public int ExecutionCount { get; set; }
}

/// <summary>
/// Connectivité réseau
/// </summary>
public class NetworkConnectivityDto
{
    public bool IsConnected { get; set; }
    public double LatencyMs { get; set; }
    public double DownloadSpeedMbps { get; set; }
    public double UploadSpeedMbps { get; set; }
    public required List<NetworkEndpointDto> Endpoints { get; set; }
    public DateTime TestedAt { get; set; }
}

/// <summary>
/// Point de terminaison réseau
/// </summary>
public class NetworkEndpointDto
{
    public required string Name { get; set; }
    public required string Url { get; set; }
    public bool IsReachable { get; set; }
    public double ResponseTimeMs { get; set; }
    public int? StatusCode { get; set; }
}

/// <summary>
/// Configuration de monitoring
/// </summary>
public class MonitoringConfigDto
{
    public required Guid Id { get; set; }
    public required string Name { get; set; }
    public bool IsEnabled { get; set; }
    public int CheckIntervalSeconds { get; set; }
    public int RetentionDays { get; set; }
    public required List<string> EnabledChecks { get; set; }
    public required Dictionary<string, object> Settings { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Mise à jour de configuration de monitoring
/// </summary>
public class UpdateMonitoringConfigDto
{
    public string? Name { get; set; }
    public bool? IsEnabled { get; set; }
    public int? CheckIntervalSeconds { get; set; }
    public int? RetentionDays { get; set; }
    public List<string>? EnabledChecks { get; set; }
    public Dictionary<string, object>? Settings { get; set; }
}

/// <summary>
/// Résultat de redémarrage de service
/// </summary>
public class ServiceRestartResultDto
{
    public required string ServiceName { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
    public DateTime RestartedAt { get; set; }
    public TimeSpan RestartDuration { get; set; }
    public string? ErrorDetails { get; set; }
}

/// <summary>
/// Configuration de nettoyage des métriques
/// </summary>
public class MetricsCleanupConfigDto
{
    public int RetentionDays { get; set; }
    public bool DeleteRawData { get; set; }
    public bool KeepAggregatedData { get; set; }
    public List<string>? ExcludeMetrics { get; set; }
}

/// <summary>
/// Résultat de nettoyage
/// </summary>
public class CleanupResultDto
{
    public int RemovedRecords { get; set; }
    public long FreedSpaceBytes { get; set; }
    public TimeSpan Duration { get; set; }
    public DateTime CompletedAt { get; set; }
    public List<string>? Errors { get; set; }
}

/// <summary>
/// Configuration de test de charge
/// </summary>
public class LoadTestConfigDto
{
    public int ConcurrentUsers { get; set; }
    public TimeSpan Duration { get; set; }
    public required string TargetUrl { get; set; }
    public Dictionary<string, string>? Headers { get; set; }
    public string? RequestBody { get; set; }
}

/// <summary>
/// Résultat de test de charge
/// </summary>
public class LoadTestResultDto
{
    public int TotalRequests { get; set; }
    public int SuccessfulRequests { get; set; }
    public int FailedRequests { get; set; }
    public double AverageResponseTime { get; set; }
    public double RequestsPerSecond { get; set; }
    public TimeSpan TestDuration { get; set; }
    public List<string>? Errors { get; set; }
}

/// <summary>
/// Diagnostic système complet
/// </summary>
public class FullSystemDiagnosticDto
{
    public required BasicHealthDto Health { get; set; }
    public required SystemResourcesDto Resources { get; set; }
    public required NetworkConnectivityDto Network { get; set; }
    public required StorageMetricsDto Storage { get; set; }
    public required List<ServiceHealthDto> Services { get; set; }
    public required List<SystemAlertDto> Alerts { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public TimeSpan GenerationDuration { get; set; }
}

/// <summary>
/// Résultat de vérification de santé
/// </summary>
public class HealthCheckResultDto
{
    public required string Name { get; set; }
    public required string Status { get; set; } // Healthy, Degraded, Unhealthy
    public string? Description { get; set; }
    public TimeSpan Duration { get; set; }
    public DateTime CheckedAt { get; set; }
    public Dictionary<string, object>? Data { get; set; }
    public string? ErrorMessage { get; set; }
    public Exception? Exception { get; set; }
}

/// <summary>
/// Métriques d'un processus
/// </summary>
public class ProcessMetricDto
{
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public double CpuUsagePercent { get; set; }
    public long MemoryUsedBytes { get; set; }
    public long MemoryTotalBytes { get; set; }
    public double MemoryUsagePercent { get; set; }
    public TimeSpan Uptime { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    public string? ErrorMessage { get; set; }
    public double CpuUsage { get; set; }
    public int MemoryUsage { get; set; }
    public int ThreadCount { get; set; }
    public DateTime StartTime { get; set; }
}

/// <summary>
/// DTO pour les résultats d'export
/// </summary>
public class ExportResultDto
{
    public required string ExportId { get; set; }
    public required string FileName { get; set; }
    public long FileSizeBytes { get; set; }
    public int RecordCount { get; set; }
    public DateTime GeneratedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public required string DownloadUrl { get; set; }
    public required string Status { get; set; }
    public byte[] Data { get; set; } = Array.Empty<byte>();
}

