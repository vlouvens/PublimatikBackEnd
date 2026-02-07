using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Integrations
{
    /// <summary>
    /// DTO pour les intégrations disponibles
    /// </summary>
    public class AvailableIntegrationDto
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required string Category { get; set; }
        public required string Provider { get; set; }
        public string? Logo { get; set; }
        public bool IsPopular { get; set; }
        public bool RequiresAuthentication { get; set; }
        public required List<string> Features { get; set; }
        public Dictionary<string, object>? Pricing { get; set; }
        public required List<ConfigurationFieldDto> ConfigurationFields { get; set; }
    }

    /// <summary>
    /// DTO pour les champs de configuration
    /// </summary>
    public class ConfigurationFieldDto
    {
        public required string Name { get; set; }
        public required string Label { get; set; }
        public required string Type { get; set; } // text, password, select, checkbox, etc.
        public bool IsRequired { get; set; }
        public string? DefaultValue { get; set; }
        public string? Description { get; set; }
        public List<string>? Options { get; set; }
        public Dictionary<string, object>? Validation { get; set; }
    }

    /// <summary>
    /// DTO pour une intégration utilisateur
    /// </summary>
    public class IntegrationDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public required string Status { get; set; } // Active, Inactive, Error, Pending
        public DateTime CreatedAt { get; set; }
        public DateTime? LastSyncAt { get; set; }
        public Dictionary<string, object>? Configuration { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
        public string? ErrorMessage { get; set; }
        public bool IsEnabled { get; set; }
        public required string UserId { get; set; }
    }

    /// <summary>
    /// DTO pour les intégrations utilisateur
    /// </summary>
    public class UserIntegrationDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public required string Status { get; set; }
        public bool IsEnabled { get; set; }
        public DateTime? LastSyncAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour les détails d'intégration
    /// </summary>
    public class IntegrationDetailsDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public required string Status { get; set; }
        public bool IsEnabled { get; set; }
        public Dictionary<string, object>? Configuration { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastSyncAt { get; set; }
        public List<string> Capabilities { get; set; } = new();
    }

    /// <summary>
    /// DTO pour configurer une intégration
    /// </summary>
    public class ConfigureIntegrationDto
    {
        public required Dictionary<string, object> Configuration { get; set; }
        public Dictionary<string, string>? Credentials { get; set; }
        public List<string>? EnabledFeatures { get; set; }
    }

    /// <summary>
    /// DTO pour basculer une intégration
    /// </summary>
    public class ToggleIntegrationDto
    {
        public bool IsEnabled { get; set; }
        public string? Reason { get; set; }
    }

    /// <summary>
    /// DTO pour synchroniser une intégration
    /// </summary>
    public class SyncIntegrationDto
    {
        public string Direction { get; set; } = "Bidirectional";
        public List<string>? DataTypes { get; set; }
        public bool ForceFullSync { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat de synchronisation
    /// </summary>
    public class SyncResultDto
    {
        public bool Success { get; set; }
        public string? SyncId { get; set; }
        public int ItemsProcessed { get; set; }
        public List<string> Errors { get; set; } = new();
        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    /// <summary>
    /// DTO pour l'historique de synchronisation
    /// </summary>
    public class SyncHistoryDto
    {
        public required Guid Id { get; set; }
        public required Guid IntegrationId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public required string Status { get; set; }
        public int ItemsProcessed { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les tokens OAuth
    /// </summary>
    public class OAuthTokenDto
    {
        public required string AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime ExpiresAt { get; set; }
        public List<string> Scopes { get; set; } = new();
    }

    /// <summary>
    /// DTO pour l'autorisation OAuth
    /// </summary>
    public class OAuthAuthorizationDto
    {
        public required string AuthorizationUrl { get; set; }
        public required string State { get; set; }
        public List<string> Scopes { get; set; } = new();
    }

    /// <summary>
    /// DTO pour le résultat de callback OAuth
    /// </summary>
    public class OAuthCallbackResultDto
    {
        public bool Success { get; set; }
        public string? AccessToken { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    /// <summary>
    /// DTO pour le dashboard des intégrations
    /// </summary>
    public class IntegrationsDashboardDto
    {
        public int TotalIntegrations { get; set; }
        public int ActiveIntegrations { get; set; }
        public int RecentSyncs { get; set; }
        public List<TrendingIntegration> TrendingIntegrations { get; set; } = new();
        public Dictionary<string, int> IntegrationsByType { get; set; } = new();
    }

    /// <summary>
    /// DTO pour mettre à jour la config de sync auto
    /// </summary>
    public class UpdateAutoSyncConfigDto
    {
        public bool? EnableAutoSync { get; set; }
        public int? IntervalMinutes { get; set; }
        public List<string>? SyncTypes { get; set; }
    }

    /// <summary>
    /// DTO pour les résultats de sync en lot
    /// </summary>
    public class BulkSyncResultDto
    {
        public bool Success { get; set; }
        public int TotalIntegrations { get; set; }
        public int SuccessfulSyncs { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les modèles de mapping
    /// </summary>
    public class MappingTemplateDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string SourceType { get; set; }
        public required string TargetType { get; set; }
        public Dictionary<string, string> FieldMappings { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les logs d'intégration
    /// </summary>
    public class IntegrationLogDto
    {
        public required Guid Id { get; set; }
        public required Guid IntegrationId { get; set; }
        public required string Level { get; set; }
        public required string Message { get; set; }
        public DateTime Timestamp { get; set; }
        public Dictionary<string, object>? Data { get; set; }
    }

    /// <summary>
    /// Classe pour les intégrations tendance
    /// </summary>
    public class TrendingIntegration
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public int UsageCount { get; set; }
    }

    public class CreateIntegrationDto
    {
        [Required]
        public required string Name { get; set; }
        public string? Type { get; set; }
        public bool IsEnabled { get; set; } = true;
        public Dictionary<string, object>? Configuration { get; set; }
    }

    public class UpdateIntegrationDto
    {
        public string? Name { get; set; }
        public bool? IsEnabled { get; set; }
        public Dictionary<string, object>? Configuration { get; set; }
    }

    public class IntegrationFilterDto
    {
        public string? Status { get; set; }
        public string? Type { get; set; }
    }

    public class IntegrationTypeDto
    {
        public required string Type { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
    }

    public class IntegrationProviderDto
    {
        public required string Provider { get; set; }
        public required string Name { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class IntegrationTestResultDto
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public DateTime TestedAt { get; set; }
        public TimeSpan? ResponseTime { get; set; }
    }

    public class TestIntegrationDto
    {
        // Could have specific test parameters in the future
    }

    public class IntegrationSyncFilterDto
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? Status { get; set; }
    }

    public class OAuthAuthenticationDto
    {
        public required string AuthorizationUrl { get; set; }
        public required string State { get; set; }
        public List<string> Scopes { get; set; } = new();
    }

    public class OAuthCallbackDto
    {
        public required string Code { get; set; }
        public required string State { get; set; }
        public string? Error { get; set; }
    }

    public class MappingConfigDto
    {
        public required Guid IntegrationId { get; set; }
        public required string EntityType { get; set; }
        public Dictionary<string, string> FieldMappings { get; set; } = new();
    }

    public class IntegrationDashboardDto
    {
        public int TotalIntegrations { get; set; }
        public int ActiveIntegrations { get; set; }
        public DateTime? LastSyncDate { get; set; }
        public List<IntegrationSyncDto> RecentSyncs { get; set; } = new();
    }

    public class IntegrationStatsDto
    {
        public required string IntegrationId { get; set; }
        public required string Name { get; set; }
        public int TotalSyncs { get; set; }
        public int SuccessfulSyncs { get; set; }
        public int FailedSyncs { get; set; }
        public DateTime? LastSuccessfulSync { get; set; }
        public DateTime? LastFailedSync { get; set; }
        public double UptimePercentage { get; set; }
        public Dictionary<string, int> DataTypesCount { get; set; } = new();
    }

    public class IntegrationAlertDto
    {
        public required Guid Id { get; set; }
        public required string Message { get; set; }
        public required string Severity { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class IntegrationExportDto
    {
        public string Format { get; set; } = "json";
        public List<Guid>? IntegrationIds { get; set; }
    }

    public class IntegrationExportResultDto
    {
        public bool Success { get; set; }
        public int ExportedCount { get; set; }
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public string Format { get; set; } = "json";
    }

    public class BulkIntegrationOperationDto
    {
        [Required]
        public required List<Guid> IntegrationIds { get; set; }
        [Required]
        public required string OperationType { get; set; } // e.g., "activate", "deactivate", "delete"
    }

    public class BulkIntegrationOperationResultDto
    {
        public bool Success { get; set; }
        public int ProcessedCount { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
    }

    public class AutoSyncConfigDto
    {
        public bool EnableAutoSync { get; set; }
        public int SyncIntervalMinutes { get; set; }
        public List<string> SyncTypes { get; set; } = new();
        public bool SyncOnUserActivity { get; set; }
    }

    public class IntegrationTemplateDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public required string Description { get; set; }
    }

    public class IntegrationWebhookDto
    {
        public required Guid Id { get; set; }
        public required Guid IntegrationId { get; set; }
        public required string Name { get; set; }
        public required string Url { get; set; }
        public List<string> Events { get; set; } = new();
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class IntegrationLogCleanupDto
    {
        public int RetentionDays { get; set; } = 30;
    }

    public class IntegrationLogCleanupResultDto
    {
        public bool Success { get; set; }
        public int DeletedLogsCount { get; set; }
    }

    public class IntegrationSummaryDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Status { get; set; }
        public required string Reason { get; set; }
    }

    /// <summary>
    /// DTO de synchronisation d'intégration manquant
    /// </summary>
    public class IntegrationSyncDto
    {
        public required Guid IntegrationId { get; set; }
        public required string SyncType { get; set; } // Full, Incremental, Delta
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public required string Status { get; set; } // Pending, InProgress, Completed, Failed
        public int ItemsProcessed { get; set; }
        public int ItemsSkipped { get; set; }
        public int ItemsFailed { get; set; }
        public string? ErrorMessage { get; set; }
        public required Dictionary<string, object> Metadata { get; set; }
        public double ProgressPercentage { get; set; }
        public TimeSpan? EstimatedTimeRemaining { get; set; }
        public string? StartedAt { get; internal set; }
    }

}
