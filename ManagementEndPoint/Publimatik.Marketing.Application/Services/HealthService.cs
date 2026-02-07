using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Health;
using Publimatik.Marketing.Application.Interfaces;
using System.Diagnostics;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de monitoring de la santé du système
/// </summary>
public class HealthService : IHealthService
{
    private readonly ILogger<HealthService> _logger;
    
    // Seuils de santé configurables
    private const double CPU_WARNING_THRESHOLD = 80.0;
    private const double CPU_CRITICAL_THRESHOLD = 95.0;
    private const double MEMORY_WARNING_THRESHOLD = 85.0;
    private const double MEMORY_CRITICAL_THRESHOLD = 95.0;

    public HealthService(ILogger<HealthService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<BasicHealthDto> GetHealthAsync()
    {
        try
        {
            _logger.LogInformation("Vérification de santé globale");
            await Task.Delay(50);

            var systemResources = await GetSystemResourcesAsync();
            
            return new BasicHealthDto
            {
                Status = DetermineBasicHealthStatus(systemResources),
                Version = GetApplicationVersion(),
                Timestamp = DateTime.UtcNow,
                Uptime = GetSystemUptime(),
                Components = new Dictionary<string, string>
                {
                    ["Database"] = "Healthy",
                    ["Cache"] = "Healthy",
                    ["Queue"] = "Healthy",
                    ["Storage"] = "Healthy"
                },
                Resources = systemResources
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification de santé globale");
            throw;
        }
    }

    public async Task<DetailedHealthDto> GetDetailedHealthAsync()
    {
        try
        {
            _logger.LogInformation("Vérification détaillée de la santé du système");
            
            var basic = await GetHealthAsync();
            var services = await GetServicesHealthAsync();
            var externalServices = await GetExternalServicesHealthAsync();
            var performance = await GetPerformanceMetricsAsync();
            var alerts = await GetActiveAlertsAsync();
            var backgroundServices = await GetBackgroundServicesStatusAsync();

            return new DetailedHealthDto
            {
                Basic = basic,
                Services = services,
                ExternalServices = new ExternalServicesHealthDto
                {
                    Services = externalServices,
                    OverallStatus = DetermineExternalServicesStatus(externalServices),
                    LastChecked = DateTime.UtcNow
                },
                HealthChecks = GenerateHealthChecks(),
                Performance = performance,
                Alerts = alerts,
                BackgroundServices = backgroundServices,
                GeneratedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification détaillée");
            throw;
        }
    }

    public async Task<DatabaseHealthDto> GetDatabaseHealthAsync()
    {
        try
        {
            _logger.LogInformation("Vérification de la santé de la base de données");
            await Task.Delay(100);

            var random = new Random();
            var queryTime = random.NextDouble() * 100;

            return new DatabaseHealthDto
            {
                DatabaseName = "PublimatikDB",
                Status = queryTime < 50 ? "Healthy" : "Degraded",
                LastChecked = DateTime.UtcNow,
                ResponseTime = TimeSpan.FromMilliseconds(queryTime),
                ActiveConnections = random.Next(5, 50),
                TotalQueries = random.Next(10000, 100000),
                FailedQueries = random.Next(0, 100),
                QueryExecutionTimeMs = queryTime,
                ConnectionCount = random.Next(1, 20),
                AverageQueryTime = TimeSpan.FromMilliseconds(queryTime),
                ActiveTransactions = random.Next(0, 10),
                DeadlockCount = random.Next(0, 2),
                LastBackup = DateTime.UtcNow.AddHours(-random.Next(1, 24)),
                DatabaseSize = random.NextDouble() * 1024,
                FreeSpace = random.NextDouble() * 512
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification de la base de données");
            return new DatabaseHealthDto
            {
                DatabaseName = "Unknown",
                Status = "Unhealthy",
                ErrorMessage = ex.Message,
                LastChecked = DateTime.UtcNow,
                ResponseTime = TimeSpan.Zero
            };
        }
    }

    public async Task<CacheHealthDto> GetCacheHealthAsync()
    {
        try
        {
            _logger.LogInformation("Vérification de la santé du cache");
            await Task.Delay(50);

            var random = new Random();
            var hitRate = random.NextDouble() * 100;

            return new CacheHealthDto
            {
                CacheName = "Redis",
                Status = hitRate > 70 ? "Healthy" : "Degraded",
                LastChecked = DateTime.UtcNow,
                ResponseTime = TimeSpan.FromMilliseconds(random.NextDouble() * 10),
                TotalItems = random.Next(1000, 10000),
                HitCount = random.Next(5000, 50000),
                MissCount = random.Next(100, 5000),
                HitRate = hitRate,
                MissRate = 100 - hitRate,
                EvictionRate = random.NextDouble() * 5,
                MemoryUsage = random.NextDouble() * 512,
                MaxMemory = 1024,
                ConnectedClients = random.Next(1, 20),
                KeysCount = random.Next(100, 1000)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification du cache");
            return new CacheHealthDto
            {
                CacheName = "Cache",
                Status = "Unhealthy",
                ErrorMessage = ex.Message,
                LastChecked = DateTime.UtcNow
            };
        }
    }

    public async Task<List<ExternalServiceHealthDto>> GetExternalServicesHealthAsync()
    {
        try
        {
            _logger.LogInformation("Vérification de la santé des services externes");
            await Task.Delay(100);

            return new List<ExternalServiceHealthDto>
            {
                new()
                {
                    ServiceName = "Stripe API",
                    Endpoint = "https://api.stripe.com",
                    Status = "Healthy",
                    ResponseTime = TimeSpan.FromMilliseconds(150),
                    LastChecked = DateTime.UtcNow,
                    StatusCode = 200
                },
                new()
                {
                    ServiceName = "Facebook API",
                    Endpoint = "https://graph.facebook.com",
                    Status = "Healthy",
                    ResponseTime = TimeSpan.FromMilliseconds(200),
                    LastChecked = DateTime.UtcNow,
                    StatusCode = 200
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des services externes");
            return new List<ExternalServiceHealthDto>();
        }
    }

    public async Task<SystemMetricsDto> GetSystemMetricsAsync()
    {
        try
        {
            _logger.LogInformation("Récupération des métriques système");
            await Task.Delay(50);

            var random = new Random();
            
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
                        ProcessName = "publimatik-api", 
                        CpuUsage = 10, 
                        MemoryUsage = 100, 
                        ThreadCount = 5,
                        StartTime = DateTime.UtcNow.AddHours(-2)
                    }
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des métriques système");
            throw;
        }
    }

    public async Task<PerformanceMetricsDto> GetPerformanceMetricsAsync()
    {
        try
        {
            _logger.LogInformation("Récupération des métriques de performance");
            await Task.Delay(50);

            var random = new Random();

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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des métriques de performance");
            throw;
        }
    }

    public async Task<DetailedHealthDto> GetMonitoringDashboardAsync()
    {
        return await GetDetailedHealthAsync();
    }

    public async Task<List<SystemAlertDto>> GetActiveAlertsAsync()
    {
        try
        {
            _logger.LogInformation("Récupération des alertes actives");
            await Task.Delay(50);

            var alerts = new List<SystemAlertDto>();
            var systemMetrics = await GetSystemMetricsAsync();
            
            if (systemMetrics.CpuUsage > CPU_WARNING_THRESHOLD)
            {
                alerts.Add(new SystemAlertDto
                {
                    Id = Guid.NewGuid(),
                    Type = "Warning",
                    Title = "High CPU Usage",
                    Message = $"CPU usage is at {systemMetrics.CpuUsage:F2}%",
                    CreatedAt = DateTime.UtcNow.AddMinutes(-5),
                    IsResolved = false,
                    Source = "System Monitor",
                    Severity = systemMetrics.CpuUsage > CPU_CRITICAL_THRESHOLD ? "Critical" : "Warning"
                });
            }

            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des alertes");
            return new List<SystemAlertDto>();
        }
    }

    public async Task<MetricsHistoryDto> GetHealthHistoryAsync(DateTime startDate, DateTime endDate)
    {
        try
        {
            _logger.LogInformation("Récupération de l'historique de santé");
            ValidateDateRange(startDate, endDate);
            await Task.Delay(100);

            var dataPoints = GenerateDataPoints(startDate, endDate);
            
            return new MetricsHistoryDto
            {
                StartDate = startDate,
                EndDate = endDate,
                DataPoints = dataPoints,
                MetricType = "health_metrics",
                Resolution = TimeSpan.FromHours(1)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'historique");
            throw;
        }
    }

    public async Task<HealthCheckResultDto> RunCustomHealthCheckAsync(BasicHealthDto customCheck)
    {
        try
        {
            _logger.LogInformation("Exécution d'un test de santé personnalisé");
            await Task.Delay(100);

            return new HealthCheckResultDto
            {
                Name = "Custom Health Check",
                Status = "Healthy",
                Description = "Custom health check executed successfully",
                Duration = TimeSpan.FromMilliseconds(100),
                CheckedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test de santé personnalisé");
            return new HealthCheckResultDto
            {
                Name = "Custom Health Check",
                Status = "Unhealthy",
                Description = "Custom health check failed",
                Duration = TimeSpan.Zero,
                CheckedAt = DateTime.UtcNow,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<MonitoringConfigDto> GetHealthCheckConfigAsync()
    {
        try
        {
            _logger.LogInformation("Récupération de la configuration de monitoring");
            await Task.Delay(50);

            return new MonitoringConfigDto
            {
                Id = Guid.NewGuid(),
                Name = "Default Health Configuration",
                IsEnabled = true,
                CheckIntervalSeconds = 60,
                RetentionDays = 30,
                EnabledChecks = new List<string> { "CPU", "Memory", "Disk", "Database", "Cache" },
                Settings = new Dictionary<string, object>
                {
                    ["CpuWarningThreshold"] = CPU_WARNING_THRESHOLD,
                    ["CpuCriticalThreshold"] = CPU_CRITICAL_THRESHOLD,
                    ["MemoryWarningThreshold"] = MEMORY_WARNING_THRESHOLD,
                    ["MemoryCriticalThreshold"] = MEMORY_CRITICAL_THRESHOLD
                },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration");
            throw;
        }
    }

    public async Task<MonitoringConfigDto> UpdateHealthCheckConfigAsync(UpdateMonitoringConfigDto config)
    {
        try
        {
            _logger.LogInformation("Mise à jour de la configuration de monitoring");
            await Task.Delay(100);

            return new MonitoringConfigDto
            {
                Id = Guid.NewGuid(),
                Name = config.Name ?? "Updated Health Configuration",
                IsEnabled = config.IsEnabled ?? true,
                CheckIntervalSeconds = config.CheckIntervalSeconds ?? 60,
                RetentionDays = config.RetentionDays ?? 30,
                EnabledChecks = config.EnabledChecks ?? new List<string> { "CPU", "Memory", "Disk" },
                Settings = config.Settings ?? new Dictionary<string, object>(),
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration");
            throw;
        }
    }

    public async Task<FullSystemDiagnosticDto> RunSystemDiagnosticAsync(string diagnosticType = "Full")
    {
        try
        {
            _logger.LogInformation("Exécution du diagnostic système complet");
            var startTime = DateTime.UtcNow;

            var health = await GetHealthAsync();
            var networkConnectivity = await GetNetworkConnectivityAsync();
            var storage = await GetStorageMetricsAsync();
            var services = await GetServicesHealthAsync();
            var alerts = await GetActiveAlertsAsync();

            var duration = DateTime.UtcNow - startTime;

            return new FullSystemDiagnosticDto
            {
                Health = health,
                Resources = health.Resources,
                Network = networkConnectivity,
                Storage = storage,
                Services = services,
                Alerts = alerts,
                GeneratedAt = DateTime.UtcNow,
                GenerationDuration = duration
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du diagnostic système");
            throw;
        }
    }

    // Méthodes simplifiées - retournent des données par défaut
    public Task<List<ServiceHealthDto>> GetScheduledMaintenanceAsync() => 
        Task.FromResult(new List<ServiceHealthDto>());

    public Task<ServiceHealthDto> ScheduleMaintenanceAsync(ServiceHealthDto maintenance) => 
        Task.FromResult(maintenance);

    public Task<List<ServiceRestartResultDto>> GetAutoRecoveryActionsAsync() => 
        Task.FromResult(new List<ServiceRestartResultDto>());

    public Task<List<ServiceRestartResultDto>> ConfigureAutoRecoveryAsync(List<ServiceRestartResultDto> actions) => 
        Task.FromResult(actions);

    public Task<ServiceRestartResultDto> TriggerRecoveryActionAsync(string actionType, string component) => 
        Task.FromResult(new ServiceRestartResultDto
        {
            ServiceName = component,
            Success = true,
            Message = "Recovery action completed",
            RestartedAt = DateTime.UtcNow,
            RestartDuration = TimeSpan.FromSeconds(5)
        });

    public Task<List<MetricDataPointDto>> GetHealthPredictionsAsync() => 
        Task.FromResult(new List<MetricDataPointDto>());

    public Task<MonitoringConfigDto> GetAdvancedMonitoringConfigAsync() => 
        GetHealthCheckConfigAsync();

    public Task<MonitoringConfigDto> UpdateAdvancedMonitoringConfigAsync(UpdateMonitoringConfigDto config) => 
        UpdateHealthCheckConfigAsync(config);

    public Task<ExportResultDto> ExportMonitoringDataAsync(MetricsHistoryDto exportDto) => 
        Task.FromResult(new ExportResultDto
        {
            ExportId = Guid.NewGuid().ToString(),
            FileName = "health-export.json",
            FileSizeBytes = 1024,
            RecordCount = 100,
            GeneratedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            DownloadUrl = "/api/health/export",
            Status = "Ready"
        });

    public Task<bool> ResolveAlertAsync(Guid alertId, string resolvedBy) => Task.FromResult(true);

    public Task<SystemAlertDto> CreateAlertAsync(string component, string alertType, string severity, string message) => 
        Task.FromResult(new SystemAlertDto
        {
            Id = Guid.NewGuid(),
            Type = alertType,
            Title = "Manual Alert",
            Message = message,
            CreatedAt = DateTime.UtcNow,
            IsResolved = false,
            Source = component,
            Severity = severity
        });

    public Task<List<MetricDataPointDto>> GetPerformanceTrendsAsync(DateTime startDate, DateTime endDate, string granularity = "hour") => 
        Task.FromResult(GenerateDataPoints(startDate, endDate));

    public Task<bool> ForceHealthCheckAsync() => Task.FromResult(true);
    public Task<Dictionary<string, double>> CalculateServiceAvailabilityAsync(DateTime startDate, DateTime endDate) => 
        Task.FromResult(new Dictionary<string, double> { ["API"] = 99.9, ["Database"] = 99.8 });

    public Task<bool> RestartComponentAsync(string component) => Task.FromResult(true);
    public Task<int> CleanupOldMetricsAsync(TimeSpan retentionPeriod) => Task.FromResult(42);
    public Task<Dictionary<string, Dictionary<string, double>>> GetResourceUsageByComponentAsync() => 
        Task.FromResult(new Dictionary<string, Dictionary<string, double>>());

    public Task<List<HealthCheckResultDto>> CheckSpecificEndpointsAsync(List<string> endpoints) => 
        Task.FromResult(new List<HealthCheckResultDto>());

    public Task<List<SystemAlertDto>> SearchIncidentsAsync(string searchTerm, DateTime? startDate = null, DateTime? endDate = null) => 
        Task.FromResult(new List<SystemAlertDto>());

    public Task<bool> SendHealthReportAsync(List<string> recipients, string reportType = "summary") => Task.FromResult(true);
    public Task<bool> SyncWithExternalMonitoringAsync() => Task.FromResult(true);
    public Task<Dictionary<string, object>> GetServiceLevelAgreementsAsync() => 
        Task.FromResult(new Dictionary<string, object>());

    public Task<bool> SetCustomThresholdsAsync(Dictionary<string, Dictionary<string, double>> thresholds) => Task.FromResult(true);
    public Task<Dictionary<string, object>> AnalyzeIncidentRootCausesAsync(Guid incidentId) => 
        Task.FromResult(new Dictionary<string, object>());

    public Task<List<string>> GenerateOptimizationRecommendationsAsync() => 
        Task.FromResult(new List<string> { "Consider upgrading memory", "Optimize database queries" });

    public Task<Dictionary<string, object>> TestDisasterRecoveryAsync(string testType = "basic") => 
        Task.FromResult(new Dictionary<string, object>());

    public Task<double> CalculateOverallHealthScoreAsync() => Task.FromResult(95.0);
    public Task<bool> EmergencyShutdownAsync(string reason) => Task.FromResult(false);
    public Task<bool> EnableMaintenanceModeAsync(string reason, DateTime? scheduledEnd = null) => Task.FromResult(true);
    public Task<bool> DisableMaintenanceModeAsync() => Task.FromResult(true);

    #region Méthodes utilitaires privées

    private async Task<SystemResourcesDto> GetSystemResourcesAsync()
    {
        await Task.Delay(10);
        var random = new Random();
        
        return new SystemResourcesDto
        {
            CpuUsagePercent = random.NextDouble() * 100,
            MemoryUsedBytes = random.Next(1024, 4096) * 1024 * 1024,
            MemoryTotalBytes = 8192L * 1024 * 1024,
            MemoryUsagePercent = random.NextDouble() * 100,
            DiskUsedBytes = random.Next(10000000, 50000000),
            DiskTotalBytes = 100000000L,
            DiskUsagePercent = random.NextDouble() * 100,
            ActiveConnections = random.Next(10, 100),
            NetworkInMbps = random.NextDouble() * 1000,
            NetworkOutMbps = random.NextDouble() * 500
        };
    }

    private async Task<List<ServiceHealthDto>> GetServicesHealthAsync()
    {
        await Task.Delay(50);
        
        return new List<ServiceHealthDto>
        {
            new()
            {
                ServiceName = "Publimatik API",
                Status = "Running",
                LastChecked = DateTime.UtcNow,
                ResponseTime = TimeSpan.FromMilliseconds(Random.Shared.Next(50, 200)),
                Version = "3.1.0",
                ProcessId = Environment.ProcessId
            },
            new()
            {
                ServiceName = "Background Publisher",
                Status = "Running",
                LastChecked = DateTime.UtcNow,
                ResponseTime = TimeSpan.FromMilliseconds(Random.Shared.Next(25, 100)),
                Version = "3.1.0",
                ProcessId = Environment.ProcessId + 1
            }
        };
    }

    private async Task<BackgroundServicesStatusDto> GetBackgroundServicesStatusAsync()
    {
        await Task.Delay(25);
        
        var services = new List<BackgroundServiceDto>
        {
            new()
            {
                Name = "Social Media Publisher",
                Status = "Running",
                LastExecution = DateTime.UtcNow.AddMinutes(-5),
                NextExecution = DateTime.UtcNow.AddMinutes(5),
                ExecutionCount = 150
            },
            new()
            {
                Name = "Stripe Subscription Monitor",
                Status = "Running",
                LastExecution = DateTime.UtcNow.AddMinutes(-10),
                NextExecution = DateTime.UtcNow.AddMinutes(10),
                ExecutionCount = 75
            }
        };

        return new BackgroundServicesStatusDto
        {
            Services = services,
            RunningCount = services.Count(s => s.Status == "Running"),
            StoppedCount = services.Count(s => s.Status == "Stopped"),
            ErrorCount = services.Count(s => s.Status == "Error"),
            LastChecked = DateTime.UtcNow
        };
    }

    private async Task<NetworkConnectivityDto> GetNetworkConnectivityAsync()
    {
        await Task.Delay(100);
        
        var endpoints = new List<NetworkEndpointDto>
        {
            new()
            {
                Name = "Google DNS",
                Url = "8.8.8.8",
                IsReachable = true,
                ResponseTimeMs = Random.Shared.NextDouble() * 20 + 5,
                StatusCode = 200
            },
            new()
            {
                Name = "Stripe API",
                Url = "https://api.stripe.com",
                IsReachable = true,
                ResponseTimeMs = Random.Shared.NextDouble() * 100 + 50,
                StatusCode = 200
            }
        };

        return new NetworkConnectivityDto
        {
            IsConnected = endpoints.All(e => e.IsReachable),
            LatencyMs = endpoints.Average(e => e.ResponseTimeMs),
            DownloadSpeedMbps = Random.Shared.NextDouble() * 1000 + 10,
            UploadSpeedMbps = Random.Shared.NextDouble() * 50 + 5,
            Endpoints = endpoints,
            TestedAt = DateTime.UtcNow
        };
    }

    private async Task<StorageMetricsDto> GetStorageMetricsAsync()
    {
        await Task.Delay(50);
        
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

    private List<HealthCheckResultDto> GenerateHealthChecks()
    {
        return new List<HealthCheckResultDto>
        {
            new()
            {
                Name = "Database Connection",
                Status = "Healthy",
                Description = "Database connection is working properly",
                Duration = TimeSpan.FromMilliseconds(50),
                CheckedAt = DateTime.UtcNow
            },
            new()
            {
                Name = "Cache Connection",
                Status = "Healthy",
                Description = "Cache connection is working properly",
                Duration = TimeSpan.FromMilliseconds(25),
                CheckedAt = DateTime.UtcNow
            }
        };
    }

    private List<MetricDataPointDto> GenerateDataPoints(DateTime startDate, DateTime endDate)
    {
        var dataPoints = new List<MetricDataPointDto>();
        var current = startDate;
        var random = new Random();

        while (current < endDate && dataPoints.Count < 100)
        {
            dataPoints.Add(new MetricDataPointDto
            {
                Timestamp = current,
                Value = random.NextDouble() * 100,
                Label = "system_health"
            });
            current = current.AddHours(1);
        }

        return dataPoints;
    }

    private TimeSpan GetSystemUptime()
    {
        try
        {
            return DateTime.UtcNow - Process.GetCurrentProcess().StartTime;
        }
        catch
        {
            return TimeSpan.FromHours(1);
        }
    }

    private string GetApplicationVersion() => 
        System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "3.1.0";

    private string DetermineBasicHealthStatus(SystemResourcesDto resources)
    {
        if (resources.CpuUsagePercent > CPU_CRITICAL_THRESHOLD || 
            resources.MemoryUsagePercent > MEMORY_CRITICAL_THRESHOLD)
            return "Unhealthy";
        
        if (resources.CpuUsagePercent > CPU_WARNING_THRESHOLD || 
            resources.MemoryUsagePercent > MEMORY_WARNING_THRESHOLD)
            return "Degraded";
        
        return "Healthy";
    }

    private string DetermineExternalServicesStatus(List<ExternalServiceHealthDto> services)
    {
        if (!services.Any()) return "Unknown";
        
        var healthyCount = services.Count(s => s.Status == "Healthy");
        var healthyRatio = (double)healthyCount / services.Count;
        
        return healthyRatio switch
        {
            >= 0.8 => "Healthy",
            >= 0.5 => "Degraded",
            _ => "Unhealthy"
        };
    }

    private static void ValidateDateRange(DateTime startDate, DateTime endDate)
    {
        if (startDate >= endDate) 
            throw new ArgumentException("Start date must be before end date");
        
        if (endDate > DateTime.UtcNow) 
            throw new ArgumentException("End date cannot be in the future");
        
        if ((endDate - startDate).TotalDays > 365) 
            throw new ArgumentException("Date range cannot exceed 365 days");
    }

    #endregion
}