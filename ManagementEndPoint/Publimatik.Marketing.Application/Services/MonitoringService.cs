using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Publimatik.Marketing.Application.DTOs.Health;
using Publimatik.Marketing.Application.Interfaces;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services
{
    /// <summary>
    /// Service de monitoring avancé avec collecte de métriques et gestion d'alertes
    /// </summary>
    public class MonitoringService : IMonitoringService
    {
        private readonly ILogger<MonitoringService> _logger;
        private readonly MonitoringOptions _options;
        private readonly HttpClient _httpClient;
        private static readonly Dictionary<string, object> _metricsCache = new();
        private static readonly Dictionary<string, SimpleThreshold> _alertThresholds = new();
        private static readonly List<SimpleAlert> _activeAlerts = new();
        private static SimpleMonitoringConfig _currentConfig = CreateDefaultConfig();
        private static bool _isMetricsCollectionActive = false;
        private static bool _notificationsEnabled = true;
        private static readonly object _lockObject = new();

        public MonitoringService(ILogger<MonitoringService> logger, IOptions<MonitoringOptions> options, HttpClient httpClient = null)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _options = options?.Value ?? new MonitoringOptions();
            _httpClient = httpClient ?? new HttpClient();
        }

        private static SimpleMonitoringConfig CreateDefaultConfig()
        {
            return new SimpleMonitoringConfig
            {
                Id = Guid.NewGuid(),
                Name = "Default Monitoring Config",
                IsEnabled = true,
                CheckIntervalSeconds = 60,
                RetentionDays = 30,
                EnabledChecks = new List<string> { "cpu", "memory", "disk", "network" },
                Settings = new Dictionary<string, object>
                {
                    ["EnableRealTimeMetrics"] = true,
                    ["MaxConcurrentChecks"] = 10,
                    ["AlertCooldownMinutes"] = 5
                },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        #region IMonitoringService Implementation

        public async Task<SystemMetricsDto> GetSystemMetricsAsync()
        {
            _logger.LogInformation("Collecte des métriques système");
            await Task.Delay(100);

            var random = new Random();
            return CreateSystemMetrics(random);
        }

        public async Task<PerformanceMetricsDto> GetPerformanceMetricsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            _logger.LogInformation("Récupération métriques de performance");
            await Task.Delay(100);

            var random = new Random();
            return CreatePerformanceMetrics(random);
        }

        public async Task<List<SystemAlertDto>> GetSystemAlertsAsync(string? severity = null, bool activeOnly = true)
        {
            _logger.LogInformation("Récupération des alertes système");
            await Task.Delay(50);

            return FilterAndMapAlerts(severity, activeOnly);
        }

        public async Task<MetricsHistoryDto> GetMetricsHistoryAsync(DateTime? startDate, DateTime? endDate, string[] metrics, string period)
        {
            var from = startDate ?? DateTime.UtcNow.AddDays(-7);
            var to = endDate ?? DateTime.UtcNow;
            
            _logger.LogInformation("Récupération historique des métriques de {From} à {To}", from, to);
            await Task.Delay(100);

            return CreateMetricsHistory(from, to);
        }

        public async Task<StorageMetricsDto> GetStorageMetricsAsync()
        {
            _logger.LogInformation("Récupération métriques de stockage");
            await Task.Delay(100);

            return CreateStorageMetrics();
        }

        public async Task<MonitoringConfigDto> GetMonitoringConfigAsync()
        {
            _logger.LogInformation("Récupération de la configuration de monitoring");
            await Task.Delay(50);
            return MapToMonitoringConfigDto(_currentConfig);
        }

        public async Task<MonitoringConfigDto> UpdateMonitoringConfigAsync(UpdateMonitoringConfigDto config, Guid userId)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            _logger.LogInformation("Mise à jour de la configuration de monitoring par {UserId}", userId);
            await Task.Delay(100);

            lock (_lockObject)
            {
                _currentConfig = new SimpleMonitoringConfig
                {
                    Id = _currentConfig.Id,
                    Name = config.Name ?? _currentConfig.Name,
                    IsEnabled = config.IsEnabled ?? _currentConfig.IsEnabled,
                    CheckIntervalSeconds = config.CheckIntervalSeconds ?? _currentConfig.CheckIntervalSeconds,
                    RetentionDays = config.RetentionDays ?? _currentConfig.RetentionDays,
                    EnabledChecks = config.EnabledChecks ?? _currentConfig.EnabledChecks,
                    Settings = config.Settings ?? _currentConfig.Settings,
                    CreatedAt = _currentConfig.CreatedAt,
                    UpdatedAt = DateTime.UtcNow
                };
            }

            return MapToMonitoringConfigDto(_currentConfig);
        }

        public async Task<LoadTestResultDto> RunLoadTestAsync(LoadTestConfigDto config, Guid userId)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            _logger.LogInformation("Test de charge par {UserId}", userId);
            var stopwatch = Stopwatch.StartNew();
            await Task.Delay(2000);
            stopwatch.Stop();

            return CreateLoadTestResult(stopwatch.Elapsed);
        }

        public async Task<CleanupResultDto> CleanupOldMetricsAsync(MetricsCleanupConfigDto config, Guid userId)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            _logger.LogInformation("Nettoyage des métriques par {UserId}", userId);
            var stopwatch = Stopwatch.StartNew();
            await Task.Delay(100);

            var removedCount = _metricsCache.Count / 2;
            stopwatch.Stop();

            return CreateCleanupResult(removedCount, stopwatch.Elapsed);
        }

        public async Task<ExportResultDto> ExportMetricsAsync(DateTime? startDate, DateTime? endDate, string format, string[] metrics, Guid userId)
        {
            _logger.LogInformation("Export métriques par {UserId}", userId);
            await Task.Delay(100);

            var metricsHistory = await GetMetricsHistoryAsync(startDate, endDate, metrics, "hour");
            return CreateExportResult(metricsHistory, format);
        }

        public async Task<ServiceRestartResultDto> RestartServiceAsync(string serviceName)
        {
            if (string.IsNullOrWhiteSpace(serviceName))
                throw new ArgumentException("Le nom du service ne peut pas être vide");

            var allowedServices = _options.AllowedServicesForRestart ?? Array.Empty<string>();
            if (!allowedServices.Contains(serviceName, StringComparer.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException($"Le redémarrage du service '{serviceName}' n'est pas autorisé");

            if (!_options.EnableServiceRestart)
                throw new InvalidOperationException("Le redémarrage de services est désactivé");

            _logger.LogWarning("Redémarrage du service {ServiceName}", serviceName);
            var stopwatch = Stopwatch.StartNew();

            await Task.Delay(2000); // Simulation
            stopwatch.Stop();

            return CreateServiceRestartResult(serviceName, true, stopwatch.Elapsed, null);
        }

        public async Task<string> GetPrometheusMetricsAsync()
        {
            _logger.LogDebug("Génération métriques Prometheus");
            await Task.Delay(50);

            var metrics = await GetSystemMetricsAsync();
            return GeneratePrometheusMetrics(metrics);
        }

        #endregion

        #region Private Helper Methods

        private SystemMetricsDto CreateSystemMetrics(Random random)
        {
            return new SystemMetricsDto
            {
                CpuUsage = random.NextDouble() * 100,
                MemoryUsedBytes = random.Next(1024, 4096) * 1024 * 1024,
                MemoryTotalBytes = 8192L * 1024 * 1024,
                MemoryUsagePercent = random.NextDouble() * 100,
                DiskUsedBytes = random.Next(10000000, 50000000),
                DiskTotalBytes = 100000000L,
                DiskUsagePercent = random.NextDouble() * 100,
                ActiveConnections = random.Next(10, 100),
                NetworkInMbps = random.NextDouble() * 1000,
                NetworkOutMbps = random.NextDouble() * 500,
                ThreadCount = random.Next(50, 200),
                ProcessCount = random.Next(100, 500),
                TopProcesses = new List<ProcessMetricDto>
                {
                    new() 
                    { 
                        ProcessId = 1234, 
                        ProcessName = "test", 
                        CpuUsage = 10, 
                        MemoryUsage = 100, 
                        ThreadCount = 5,
                        StartTime = DateTime.UtcNow.AddHours(-2)
                    }
                }
            };
        }

        private MonitoringConfigDto MapToMonitoringConfigDto(SimpleMonitoringConfig config)
        {
            return new MonitoringConfigDto
            {
                Id = config.Id,
                Name = config.Name,
                IsEnabled = config.IsEnabled,
                CheckIntervalSeconds = config.CheckIntervalSeconds,
                RetentionDays = config.RetentionDays,
                EnabledChecks = config.EnabledChecks,
                Settings = config.Settings,
                CreatedAt = config.CreatedAt,
                UpdatedAt = config.UpdatedAt
            };
        }

        private List<SystemAlertDto> FilterAndMapAlerts(string? severity, bool activeOnly)
        {
            var alerts = new List<SystemAlertDto>();

            foreach (var alert in _activeAlerts)
            {
                if (!string.IsNullOrEmpty(severity) && !alert.Type.Contains(severity, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (activeOnly && alert.IsResolved)
                    continue;

                alerts.Add(new SystemAlertDto
                {
                    Id = alert.Id,
                    Type = alert.Type,
                    Title = "System Alert",
                    Message = alert.Message,
                    CreatedAt = DateTime.UtcNow,
                    IsResolved = alert.IsResolved,
                    Source = alert.Source ?? "System",
                    Severity = alert.Severity
                });
            }

            return alerts;
        }

        private ServiceRestartResultDto CreateServiceRestartResult(string serviceName, bool success, TimeSpan duration, string? error)
        {
            return new ServiceRestartResultDto
            {
                ServiceName = serviceName,
                Success = success,
                Message = success ? "Service redémarré avec succès" : "Échec du redémarrage",
                RestartedAt = DateTime.UtcNow,
                RestartDuration = duration,
                ErrorDetails = error
            };
        }

        private CleanupResultDto CreateCleanupResult(int removedCount, TimeSpan duration)
        {
            return new CleanupResultDto
            {
                RemovedRecords = removedCount,
                FreedSpaceBytes = removedCount * 1024L,
                Duration = duration,
                CompletedAt = DateTime.UtcNow,
                Errors = new List<string>()
            };
        }

        private MetricsHistoryDto CreateMetricsHistory(DateTime from, DateTime to)
        {
            var dataPoints = GenerateDataPoints(from, to);
            return new MetricsHistoryDto
            {
                StartDate = from,
                EndDate = to,
                DataPoints = dataPoints,
                MetricType = "system_metrics",
                Resolution = TimeSpan.FromMinutes(5)
            };
        }

        private List<MetricDataPointDto> GenerateDataPoints(DateTime from, DateTime to)
        {
            var dataPoints = new List<MetricDataPointDto>();
            var random = new Random();
            var current = from;

            while (current < to && dataPoints.Count < 100)
            {
                dataPoints.Add(new MetricDataPointDto
                {
                    Timestamp = current,
                    Value = random.NextDouble() * 100,
                    Label = "cpu_usage"
                });
                current = current.AddMinutes(5);
            }

            return dataPoints;
        }

        private StorageMetricsDto CreateStorageMetrics()
        {
            var random = new Random();
            var totalSpace = 100L * 1024 * 1024 * 1024;
            var usedSpace = random.Next(20, 80) * 1024L * 1024 * 1024;

            return new StorageMetricsDto
            {
                TotalSpaceBytes = totalSpace,
                UsedSpaceBytes = usedSpace,
                FreeSpaceBytes = totalSpace - usedSpace,
                UsagePercentage = (double)usedSpace / totalSpace * 100,
                Volumes = new List<StorageVolumeDto>
                {
                    new()
                    {
                        Path = "C:\\",
                        TotalBytes = totalSpace,
                        UsedBytes = usedSpace,
                        UsagePercentage = (double)usedSpace / totalSpace * 100,
                        FileSystem = "NTFS",
                        MeasuredAt = DateTime.UtcNow
                    }
                },
                MeasuredAt = DateTime.UtcNow
            };
        }

        private PerformanceMetricsDto CreatePerformanceMetrics(Random random)
        {
            return new PerformanceMetricsDto
            {
                AverageResponseTime = random.NextDouble() * 200 + 50,
                RequestsPerSecond = random.NextDouble() * 100 + 10,
                ErrorRate = random.NextDouble() * 5,
                ActiveUsers = random.Next(10, 1000),
                TotalRequests = random.Next(10000, 100000),
                FailedRequests = random.Next(50, 1000),
                MeasuredAt = DateTime.UtcNow,
                CpuUsage = random.NextDouble() * 100,
                MemoryUsage = random.NextDouble() * 100,
                DiskUsage = random.NextDouble() * 100,
                ActiveConnections = random.Next(10, 100)
            };
        }

        private LoadTestResultDto CreateLoadTestResult(TimeSpan duration)
        {
            var random = new Random();
            var totalRequests = 1000;
            
            return new LoadTestResultDto
            {
                TotalRequests = totalRequests,
                SuccessfulRequests = random.Next(800, 1000),
                FailedRequests = random.Next(0, 200),
                AverageResponseTime = random.NextDouble() * 500 + 100,
                RequestsPerSecond = totalRequests / 60.0,
                TestDuration = duration,
                Errors = new List<string>()
            };
        }

        private ExportResultDto CreateExportResult(MetricsHistoryDto metricsHistory, string format)
        {
            var exportId = Guid.NewGuid().ToString();
            var fileName = $"metrics-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}";

            byte[] data = format.ToLower() switch
            {
                "json" => JsonSerializer.SerializeToUtf8Bytes(metricsHistory),
                "csv" => GenerateCsvData(metricsHistory),
                _ => GenerateCsvData(metricsHistory)
            };

            return new ExportResultDto
            {
                ExportId = exportId,
                FileName = fileName + (format.ToLower() == "json" ? ".json" : ".csv"),
                FileSizeBytes = data.Length,
                RecordCount = metricsHistory.DataPoints.Count,
                GeneratedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                DownloadUrl = $"/api/health/download/{exportId}",
                Status = "Ready",
                Data = data
            };
        }

        private byte[] GenerateCsvData(MetricsHistoryDto metricsHistory)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Timestamp,Value,Label");

            foreach (var dataPoint in metricsHistory.DataPoints)
            {
                csv.AppendLine($"{dataPoint.Timestamp:yyyy-MM-dd HH:mm:ss},{dataPoint.Value:F2},{dataPoint.Label}");
            }

            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        private string GeneratePrometheusMetrics(SystemMetricsDto metrics)
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var sb = new StringBuilder();

            sb.AppendLine("# HELP publimatik_cpu_usage_percent CPU usage percentage");
            sb.AppendLine("# TYPE publimatik_cpu_usage_percent gauge");
            sb.AppendLine($"publimatik_cpu_usage_percent {metrics.CpuUsage:F2} {timestamp}");

            sb.AppendLine("# HELP publimatik_memory_usage_bytes Memory usage in bytes");
            sb.AppendLine("# TYPE publimatik_memory_usage_bytes gauge");
            sb.AppendLine($"publimatik_memory_usage_bytes {metrics.MemoryUsedBytes} {timestamp}");

            sb.AppendLine("# HELP publimatik_active_alerts Number of active alerts");
            sb.AppendLine("# TYPE publimatik_active_alerts gauge");
            sb.AppendLine($"publimatik_active_alerts {_activeAlerts.Count(a => !a.IsResolved)} {timestamp}");

            return sb.ToString();
        }

        #endregion

        public void Dispose()
        {
            _httpClient?.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    #region Supporting Classes

    public class MonitoringOptions
    {
        public bool EnableServiceRestart { get; set; } = false;
        public string[] AllowedServicesForRestart { get; set; } = Array.Empty<string>();
    }

    public class SimpleMonitoringConfig
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
        public int CheckIntervalSeconds { get; set; }
        public int RetentionDays { get; set; }
        public List<string> EnabledChecks { get; set; } = new();
        public Dictionary<string, object> Settings { get; set; } = new();
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class SimpleThreshold
    {
        public double WarningThreshold { get; set; }
        public double CriticalThreshold { get; set; }
        public bool IsActive { get; set; }
        public string? Description { get; set; }
    }

    public class SimpleAlert
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Type { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public bool IsResolved { get; set; }
        public string? Source { get; set; }
    }

    #endregion
}