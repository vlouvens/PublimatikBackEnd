using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.SuperAdmin
{
    // Dashboard DTOs
    public record DashboardStatsDto(
        int TotalUsers,
        int ActiveUsers,
        int NewUsersThisMonth,
        decimal TotalRevenue,
        int ActiveSubscriptions,
        int TotalPosts,
        int PublishedPosts,
        DateTime GeneratedAt,
        Dictionary<string, object>? AdditionalMetrics = null);

    // User Management DTOs
    public record SuperAdminUserDto(
        Guid Id,
        string Name,
        string Email,
        string Role,
        bool IsDeleted,
        DateTime CreatedAt,
        DateTime? LastLoginAt,
        SubscriptionDto? Subscription,
        int PostsCount = 0,
        DateTime? LastActivityAt = null);

    public record UserListRequest(
        int Page = 1,
        int PageSize = 50,
        string? EmailFilter = null,
        string? Role = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null,
        bool IncludeDeleted = false);

    public record UserListResponse(
        List<SuperAdminUserDto> Users,
        int TotalCount,
        int Page,
        int PageSize,
        int TotalPages = 0)
    {
        public int TotalPages { get; init; } = (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    public record ImpersonateRequest(
        Guid UserId,
        int DurationMinutes = 120,
        string? Reason = null);

    public record ImpersonateResponse(
        bool Success,
        string? Token = null,
        DateTime? ExpiresAt = null,
        string? Message = null);

    // Support DTOs
    public record ForceSyncRequest(
        bool SyncPosts = true,
        bool SyncSocialAccounts = true,
        bool SyncSubscription = true,
        string? Reason = null)
    {
        public Guid UserId { get; set; }
        public List<string>? Channels { get; set; }
    }

    public record UserContextDto(
        SuperAdminUserDto User,
        List<AuditLogDto> RecentActivity,
        Dictionary<string, object> Statistics,
        List<string> ConnectedPlatforms,
        SubscriptionDto? Subscription = null);

    // Subscription Management DTOs
    public record ExtendSubscriptionRequest(
        int ExtensionDays,
        DateTime? NewEndDate = null,
        string? Reason = null,
        bool NotifyUser = true);

    public record SubscriptionStatsDto(
        Dictionary<string, int> SubscriptionsByPlan,
        Dictionary<string, int> SubscriptionsByStatus,
        decimal TotalMonthlyRevenue,
        decimal TotalYearlyRevenue,
        int ChurnRate,
        DateTime CalculatedAt);

    // System Settings DTOs
    public record GlobalSettingDto(
        string Key,
        string Value,
        string? Description,
        DateTime? UpdatedAt);

    public record UpdateGlobalSettingsRequest(
        Dictionary<string, string> Settings);

    // Audit Log DTOs
    public record AuditLogRequest(
        int Page = 1,
        int PageSize = 50,
        Guid? UserId = null,
        string? Action = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null);

    public record AuditLogListRequest(
        int Page = 1,
        int PageSize = 50,
        Guid? UserId = null,
        string? Action = null,
        DateTime? FromDate = null,
        DateTime? ToDate = null,
        string? OrderBy = "CreatedAt",
        bool Descending = true);

    //public record MaintenanceCleanupRequest(
    //    DateTime? FromDate = null,
    //    DateTime? ToDate = null,
    //    bool DeleteOldReports = true,
    //    bool DeleteOldLogs = true,
    //    bool DeleteOldMetrics = true,
    //    string? Reason = null);

    public record AuditLogListResponse(
        List<AuditLogDto> AuditLogs,
        int TotalCount,
        int Page,
        int PageSize,
        int TotalPages = 0)
    {
        public int TotalPages { get; init; } = (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    public record AuditLogDto(
        Guid Id,
        Guid UserId,
        string UserName,
        string Action,
        string? Details,
        string? IpAddress,
        DateTime CreatedAt,
        string? EntityId = null);


    public record DeleteUserRequest([Required, MinLength(10)] string Reason);
    public record UnlockUserRequest([Required] string Reason);
    public record ChangeUserPlanRequest([Required] string NewPlan, [Required] string Reason);

    public record GenerateAuditReportRequest(
        [Required] DateTime FromDate,
        [Required] DateTime ToDate,
        string Format = "csv", // csv, xlsx
        string[]? Actions = null,
        Guid? UserId = null
    );

    public record MaintenanceCleanupRequest(
        [Required] string[] CleanupTypes,
        [Range(1, 365)] int OlderThanDays = 30
    );

    public record MaintenanceCleanupResponse
    {
        public Dictionary<string, int> CleanedItems { get; init; } = new();
        public TimeSpan Duration { get; init; }
        public DateTime CompletedAt { get; init; } = DateTime.UtcNow;
    }

    public record UserDetailsResponse
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Role { get; init; } = string.Empty;
        public bool IsEmailVerified { get; init; }
        public bool IsLocked { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? LastLoginAt { get; init; }
        public string? LastLoginIp { get; init; }
        public Dictionary<string, object> Statistics { get; init; } = new();
    }

    public record SuperAdminDashboardDto
    {
        public int TotalUsers { get; init; }
        public int ActiveUsers { get; init; }
        public int TotalSubscriptions { get; init; }
        public decimal MonthlyRecurringRevenue { get; init; }
        public double ChurnRate { get; init; }
        public Dictionary<string, int> UsersByPlan { get; init; } = new();
        public List<SuperAdminRecentActivityDto> RecentActivities { get; init; } = [];
        public SystemHealthDto SystemHealth { get; init; } = new();
    }

    public record SystemMetricsDto
    {
        public double CpuUsage { get; init; }
        public long MemoryUsage { get; init; }
        public long DiskUsage { get; init; }
        public int ActiveConnections { get; init; }
        public Dictionary<string, double> ResponseTimes { get; init; } = new();
    }

    /// <summary>
    /// ? RÉSOLUTION DU CONFLIT: Renommé de RecentActivityDto en SuperAdminRecentActivityDto
    /// pour éviter le conflit avec Analytics.RecentActivityDto
    /// </summary>
    public record SuperAdminRecentActivityDto
    {
        public string Action { get; init; } = string.Empty;
        public string User { get; init; } = string.Empty;
        public DateTime Timestamp { get; init; }
        public string Details { get; init; } = string.Empty;
    }

    public record SystemHealthDto
    {
        public string DatabaseStatus { get; init; } = string.Empty;
        public string CacheStatus { get; init; } = string.Empty;
        public string EmailServiceStatus { get; init; } = string.Empty;
        public string StorageStatus { get; init; } = string.Empty;
    }

    public record ProcessMetricDto
    {
        public string ProcessName { get; init; } = string.Empty;
        public int ProcessId { get; init; }
        public double CpuUsage { get; init; }
        public long MemoryUsage { get; init; }
        public string Status { get; init; } = string.Empty;
    }

    // Additional DTOs for extended SuperAdmin functionality

    public record AdvancedUserSearchRequest(
        string? EmailPattern = null,
        string? NamePattern = null,
        string? Role = null,
        DateTime? CreatedAfter = null,
        DateTime? CreatedBefore = null,
        DateTime? LastLoginAfter = null,
        DateTime? LastLoginBefore = null,
        string? SubscriptionPlan = null,
        string? SubscriptionStatus = null,
        bool? IsDeleted = null,
        bool? IsLocked = null,
        int Page = 1,
        int PageSize = 50,
        string OrderBy = "CreatedAt",
        bool Descending = true);

    public record ExportUsersRequest(
        string Format = "csv", // csv, xlsx, json
        bool IncludeDeleted = false,
        bool IncludePasswords = false,
        string[]? Fields = null,
        AdvancedUserSearchRequest? SearchCriteria = null);

    public record SystemDiagnosticDto(
        DateTime Timestamp,
        string OverallStatus,
        DatabaseDiagnosticDto Database,
        CacheDiagnosticDto Cache,
        StorageDiagnosticDto Storage,
        NetworkDiagnosticDto Network,
        ServicesDiagnosticDto Services,
        PerformanceDiagnosticDto Performance);

    public record DatabaseDiagnosticDto(
        string Status,
        double ResponseTimeMs,
        int ActiveConnections,
        int TotalConnections,
        long DatabaseSizeBytes,
        DateTime LastBackup);

    public record CacheDiagnosticDto(
        string Status,
        double ResponseTimeMs,
        long MemoryUsedBytes,
        long MemoryTotalBytes,
        int KeysCount,
        double HitRatio);

    public record StorageDiagnosticDto(
        string Status,
        long UsedSpaceBytes,
        long TotalSpaceBytes,
        double UsagePercentage,
        int FilesCount);

    public record NetworkDiagnosticDto(
        string Status,
        Dictionary<string, bool> ExternalServiceConnectivity,
        double AverageLatencyMs,
        long NetworkInBytes,
        long NetworkOutBytes);

    public record ServicesDiagnosticDto(
        string Status,
        Dictionary<string, ServiceStatusDto> BackgroundServices,
        Dictionary<string, ServiceStatusDto> ExternalServices);

    public record ServiceStatusDto(
        string Name,
        string Status,
        DateTime LastCheck,
        string? ErrorMessage = null);

    public record PerformanceDiagnosticDto(
        double CpuUsagePercentage,
        long MemoryUsedBytes,
        long MemoryTotalBytes,
        int ThreadCount,
        double AverageResponseTimeMs);

    public record RestartServicesRequest(
        [Required] string[] ServiceNames,
        [Required] string Reason,
        bool ForceRestart = false);

    public record RestartServicesResponse(
        Dictionary<string, bool> ServiceResults,
        TimeSpan TotalDuration,
        DateTime CompletedAt);
}