using Publimatik.Marketing.Application.DTOs.SuperAdmin;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface pour l'administration SuperAdmin
/// </summary>
public interface ISuperAdminService
{
    // User Management
    Task<UserListResponse> GetUsersAsync(UserListRequest request);
    Task<bool> DeleteUserAsync(Guid userId, Guid superAdminId, string reason);
    Task<ImpersonateResponse> ImpersonateUserAsync(Guid superAdminId, ImpersonateRequest request);
    Task<UserContextDto> GetUserContextAsync(Guid userId);
    
    // Subscription Management
    Task<bool> ExtendSubscriptionAsync(Guid userId, ExtendSubscriptionRequest request, Guid superAdminId);
    Task<SubscriptionStatsDto> GetSubscriptionStatsAsync(DateTime? fromDate, DateTime? toDate);
    
    // System Settings
    Task<IEnumerable<GlobalSettingDto>> GetGlobalSettingsAsync();
    Task<bool> UpdateGlobalSettingsAsync(UpdateGlobalSettingsRequest request, Guid superAdminId);
    
    // Support Functions
    Task<bool> ForceSyncUserAsync(ForceSyncRequest request, Guid superAdminId);
    
    // Audit Logs
    Task<AuditLogListResponse> GetAuditLogsAsync(AuditLogListRequest request);
    Task LogAuditAsync(Guid userId, string action, string? targetEntityType = null, 
                      string? targetEntityId = null, string? details = null, 
                      string? ipAddress = null, string? userAgent = null);
    
    // Dashboard
    Task<DashboardStatsDto> GetDashboardStatsAsync();
    Task<MaintenanceCleanupResponse> RunMaintenanceCleanupAsync(MaintenanceCleanupRequest request, Guid superAdminId);
    Task<DashboardStatsDto> GetDashboardAsync();
    Task<UserDetailsResponse> GetUserDetailsAsync(Guid userId);
    Task<bool> ChangeUserPlanAsync(Guid userId, ChangeUserPlanRequest request, Guid superAdminId);
    Task<byte[]> GenerateAuditReportAsync(GenerateAuditReportRequest request);
    Task<SystemMetricsDto> GetSystemMetricsAsync();
    Task<bool> UnlockUserAsync(Guid userId, Guid superAdminId, string reason);

    // Additional methods for extended functionality
    Task<UserListResponse> AdvancedUserSearchAsync(AdvancedUserSearchRequest request);
    Task<byte[]> ExportUsersAsync(ExportUsersRequest request);
    Task<SystemDiagnosticDto> GetSystemDiagnosticAsync();
    Task<RestartServicesResponse> RestartServicesAsync(RestartServicesRequest request, Guid superAdminId);
}