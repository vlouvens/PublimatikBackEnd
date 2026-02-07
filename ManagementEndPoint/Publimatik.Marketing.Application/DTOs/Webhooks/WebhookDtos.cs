using System.ComponentModel.DataAnnotations;
using Publimatik.Marketing.Application.DTOs.Common;

namespace Publimatik.Marketing.Application.DTOs.Webhooks
{
    /// <summary>
    /// DTO de base pour les webhooks
    /// </summary>
    public record WebhookDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Url { get; set; }
        public required string HttpMethod { get; set; }
        public bool IsActive { get; set; }
        public string? SecretKey { get; set; }
        public int TimeoutSeconds { get; set; }
        public int MaxRetries { get; set; }
        public required List<string> Events { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public DateTime? LastTriggered { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public Guid UserId { get; internal set; }
        public string? Secret { get; internal set; }
        public DateTime? LastTriggeredAt { get; internal set; }
    }

    /// <summary>
    /// DTO pour creer un webhook
    /// </summary>
    public record CreateWebhookDto
    {
        [Required]
        [MaxLength(255)]
        public required string Name { get; set; }
    
        [Required]
        [Url]
        [MaxLength(1000)]
        public required string Url { get; set; }
    
        [MaxLength(10)]
        public string HttpMethod { get; set; } = "POST";
    
        public bool IsActive { get; set; } = true;
    
        [MaxLength(500)]
        public string? SecretKey { get; set; }
    
        [Range(5, 300)]
        public int TimeoutSeconds { get; set; } = 30;
    
        [Range(0, 10)]
        public int MaxRetries { get; set; } = 3;
    
        [Required]
        public required string[] Events { get; set; }
    
        public Dictionary<string, string>? Headers { get; set; }
    }

    /// <summary>
    /// DTO pour mettre e jour un webhook
    /// </summary>
    public record UpdateWebhookDto
    {
        [MaxLength(255)]
        public string? Name { get; set; }
    
        [Url]
        [MaxLength(1000)]
        public string? Url { get; set; }
    
        [MaxLength(10)]
        public string? HttpMethod { get; set; }
    
        public bool? IsActive { get; set; }
    
        [MaxLength(500)]
        public string? SecretKey { get; set; }
    
        [Range(5, 300)]
        public int? TimeoutSeconds { get; set; }
    
        [Range(0, 10)]
        public int? MaxRetries { get; set; }
    
        public string[]? Events { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
    }

    /// <summary>
    /// DTO pour les details d'un webhook
    /// </summary>
    public record WebhookDetailsDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Url { get; set; }
        public required string HttpMethod { get; set; }
        public bool IsActive { get; set; }
        public string? SecretKey { get; set; }
        public int TimeoutSeconds { get; set; }
        public int MaxRetries { get; set; }
        public required string[] Events { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public double SuccessRate => SuccessCount + FailureCount > 0 ? (double)SuccessCount / (SuccessCount + FailureCount) * 100 : 0;
        public DateTime? LastTriggered { get; set; }
        public DateTime? LastSuccess { get; set; }
        public DateTime? LastFailure { get; set; }
        public string? LastError { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<WebhookExecutionDto>? RecentExecutions { get; set; }
    }

    /// <summary>
    /// DTO pour filtrer les webhooks
    /// </summary>
    public record WebhookFilterDto
    {
        public string? SearchTerm { get; set; }
        public bool? IsActive { get; set; }
        public string? Event { get; set; }
        public DateTime? CreatedAfter { get; set; }
        public DateTime? CreatedBefore { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public string? SortDirection { get; set; } = "desc";
    }

    /// <summary>
    /// DTO pour les executions de webhook
    /// </summary>
    public record WebhookExecutionDto
    {
        public Guid Id { get; set; }
        public Guid WebhookId { get; set; }
        public required string EventType { get; set; }
        public required string RequestBody { get; set; }
        public string? ResponseBody { get; set; }
        public int StatusCode { get; set; }
        public bool IsSuccess { get; set; }
        public double ResponseTime { get; set; }
        public string? ErrorMessage { get; set; }
        public int RetryCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
    }

    /// <summary>
    /// DTO pour les details d'execution
    /// </summary>
    public record WebhookExecutionDetailsDto
    {
        public Guid Id { get; set; }
        public Guid WebhookId { get; set; }
        public required string WebhookName { get; set; }
        public required string EventType { get; set; }
        public required string RequestBody { get; set; }
        public Dictionary<string, string>? RequestHeaders { get; set; }
        public string? ResponseBody { get; set; }
        public Dictionary<string, string>? ResponseHeaders { get; set; }
        public int StatusCode { get; set; }
        public bool IsSuccess { get; set; }
        public double ResponseTime { get; set; }
        public string? ErrorMessage { get; set; }
        public int RetryCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
    }

    /// <summary>
    /// DTO pour les evenements webhook disponibles
    /// </summary>
    public record WebhookEventDto
    {
        public required string EventType { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required string Category { get; set; }
        public Dictionary<string, string>? PayloadSchema { get; set; }
        public List<string>? ExamplePayloads { get; set; }
    }

    /// <summary>
    /// DTO pour tester un webhook
    /// </summary>
    public record TestWebhookDto
    {
        public required string EventType { get; set; }
        public Dictionary<string, object>? TestPayload { get; set; }
        public bool UseRealPayload { get; set; } = false;
    }

    /// <summary>
    /// DTO pour les logs de webhook avec pagination
    /// </summary>
    public record WebhookLogPagedResultDto
    {
        public required IEnumerable<WebhookExecutionDto> Items { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasNextPage => Page < TotalPages;
        public bool HasPreviousPage => Page > 1;
    }

    /// <summary>
    /// DTO pour filtrer les logs
    /// </summary>
    public record WebhookLogFilterDto
    {
        public Guid? WebhookId { get; set; }
        public string? EventType { get; set; }
        public bool? IsSuccess { get; set; }
        public int? MinStatusCode { get; set; }
        public int? MaxStatusCode { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? SortBy { get; set; } = "CreatedAt";
        public string? SortDirection { get; set; } = "desc";
    }

    /// <summary>
    /// DTO pour un log de webhook individuel
    /// </summary>
    public record WebhookLogDto
    {
        public Guid Id { get; set; }
        public Guid WebhookId { get; set; }
        public required string WebhookName { get; set; }
        public required string EventType { get; set; }
        public int StatusCode { get; set; }
        public bool IsSuccess { get; set; }
        public double ResponseTime { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour relancer un webhook
    /// </summary>
    public record RetryWebhookDto
    {
        public Guid ExecutionId { get; set; }
        public bool ForceRetry { get; set; } = false;
        public Dictionary<string, object>? OverridePayload { get; set; }
    }

    /// <summary>
    /// DTO pour les statistiques de webhook
    /// </summary>
    public record WebhookStatsDto
    {
        public int TotalWebhooks { get; set; }
        public int ActiveWebhooks { get; set; }
        public int TotalExecutions { get; set; }
        public int SuccessfulExecutions { get; set; }
        public int FailedExecutions { get; set; }
        public double OverallSuccessRate { get; set; }
        public double AverageResponseTime { get; set; }
        public Dictionary<string, int> ExecutionsByEvent { get; set; } = new();
        public Dictionary<string, int> ExecutionsByStatus { get; set; } = new();
        public Guid WebhookId { get; internal set; }
        public object LastExecutionAt { get; internal set; }
    }

    /// <summary>
    /// DTO pour le tableau de bord des webhooks
    /// </summary>
    public record WebhookDashboardDto
    {
        public WebhookStatsDto Stats { get; set; } = new();
        public List<WebhookDto> RecentWebhooks { get; set; } = new();
        public List<WebhookExecutionDto> RecentExecutions { get; set; } = new();
        public List<WebhookDto> FailingWebhooks { get; set; } = new();
        public Dictionary<string, int> ActivityByHour { get; set; } = new();
        public int TotalWebhooks { get; internal set; }
        public int ActiveWebhooks { get; internal set; }
        public int TotalExecutions { get; internal set; }
        public int SuccessRate { get; internal set; }
    }

    /// <summary>
    /// DTO pour la configuration des notifications
    /// </summary>
    public record WebhookNotificationConfigDto
    {
        public bool EnableFailureNotifications { get; set; } = true;
        public bool EnableSuccessNotifications { get; set; } = false;
        public int FailureThreshold { get; set; } = 3;
        public List<string> NotificationEmails { get; set; } = new();
        public bool EnableSlackNotifications { get; set; } = false;
        public string? SlackWebhookUrl { get; set; }
    }

    /// <summary>
    /// DTO pour la securite des webhooks
    /// </summary>
    public record WebhookSecurityDto
    {
        public bool RequireHttps { get; set; } = true;
        public bool ValidateSignature { get; set; } = true;
        public List<string> AllowedIpRanges { get; set; } = new();
        public int RateLimitPerMinute { get; set; } = 60;
        public bool EnableLogging { get; set; } = true;
        public int LogRetentionDays { get; set; } = 30;
    }

    /// <summary>
    /// DTO pour la configuration de recuperation
    /// </summary>
    public record WebhookRecoveryConfigDto
    {
        public bool EnableAutoRetry { get; set; } = true;
        public int MaxRetryAttempts { get; set; } = 3;
        public int RetryDelaySeconds { get; set; } = 5;
        public bool UseExponentialBackoff { get; set; } = true;
        public List<int> RetryableStatusCodes { get; set; } = new() { 500, 502, 503, 504 };
        public bool EnableDeadLetterQueue { get; set; } = false;
    }

    /// <summary>
    /// DTO pour exporter les webhooks
    /// </summary>
    public record WebhookExportDto
    {
        public List<Guid>? WebhookIds { get; set; }
        public string Format { get; set; } = "json";
        public bool IncludeExecutionHistory { get; set; } = false;
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    /// <summary>
    /// DTO pour le resultat d'export
    /// </summary>
    public record WebhookExportResultDto
    {
        public bool Success { get; set; }
        public string? FileName { get; set; }
        public byte[]? Data { get; set; }
        public string? ContentType { get; set; }
        public int WebhookCount { get; set; }
        public int ExecutionCount { get; set; }
    }

    /// <summary>
    /// DTO pour les operations en lot
    /// </summary>
    public record BulkWebhookOperationDto
    {
        public required List<Guid> WebhookIds { get; set; }
        public required string Operation { get; set; } // activate, deactivate, delete, test
        public Dictionary<string, object>? Parameters { get; set; }
    }

    /// <summary>
    /// DTO pour le resultat des operations en lot
    /// </summary>
    public record BulkWebhookOperationResultDto
    {
        public bool Success { get; set; }
        public int TotalWebhooks { get; set; }
        public int ProcessedWebhooks { get; set; }
        public int FailedWebhooks { get; set; }
        public List<string> Errors { get; set; } = new();
        public Dictionary<Guid, string> Results { get; set; } = new();
    }

    /// <summary>
    /// DTO pour nettoyer les logs de webhook
    /// </summary>
    public record WebhookLogCleanupDto
    {
        public int RetentionDays { get; set; } = 30;
        public bool DeleteSuccessfulLogs { get; set; } = true;
        public bool DeleteFailedLogs { get; set; } = false;
        public bool CompressOldLogs { get; set; } = true;
        public bool DryRun { get; set; } = true;
    }

    /// <summary>
    /// DTO pour le resultat de nettoyage
    /// </summary>
    public record WebhookLogCleanupResultDto
    {
        public bool Success { get; set; }
        public int DeletedLogs { get; set; }
        public int CompressedLogs { get; set; }
        public long SpaceFreed { get; set; }
        public TimeSpan CleanupDuration { get; set; }
        public List<string> Actions { get; set; } = new();
    }

    /// <summary>
    /// DTO pour activer/desactiver un webhook
    /// </summary>
    public record ToggleWebhookDto
    {
        public bool IsActive { get; set; }
        public string? Reason { get; set; }
    }

    /// <summary>
    /// DTO pour resume de webhook
    /// </summary>
    public record WebhookSummaryDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Url { get; set; }
        public bool IsActive { get; set; }
        public int TotalExecutions { get; set; }
        public double SuccessRate { get; set; }
        public DateTime? LastTriggered { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour les donnees de tendance
    /// </summary>
    public record WebhookTrendDataDto
    {
        public DateTime Date { get; set; }
        public int TotalExecutions { get; set; }
        public int SuccessfulExecutions { get; set; }
        public int FailedExecutions { get; set; }
        public double AverageResponseTime { get; set; }
    }

    /// <summary>
    /// DTO pour les types d'evenements
    /// </summary>
    public record WebhookEventTypeDto
    {
        public required string Type { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required string Category { get; set; }
        public bool IsActive { get; set; }
        public Dictionary<string, object>? Schema { get; set; }
    }

    /// <summary>
    /// DTO pour le secret de webhook
    /// </summary>
    public record WebhookSecretDto
    {
        public required string SecretKey { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// DTO pour les templates de webhook
    /// </summary>
    public record WebhookTemplateDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required string Url { get; set; }
        public required string[] Events { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
        public string? PayloadTemplate { get; set; }
        public bool IsPublic { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? DefaultUrl { get; internal set; }
        public List<string>? DefaultEvents { get; internal set; }
    }

    /// <summary>
    /// DTO pour creer un webhook e partir d'un template
    /// </summary>
    public record CreateWebhookFromTemplateDto
    {
        public Guid TemplateId { get; set; }
        public required string Name { get; set; }
        public required string Url { get; set; }
        public Dictionary<string, object>? Customizations { get; set; }
    }

    /// <summary>
    /// DTO pour le resultat de test de webhook
    /// </summary>
    public record WebhookTestResultDto
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public string? ResponseBody { get; set; }
        public double ResponseTime { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime TestedAt { get; set; }
        public Dictionary<string, string>? ResponseHeaders { get; set; }
    }

    /// <summary>
    /// DTO pour le resultat de reception de webhook
    /// </summary>
    public record WebhookReceiveResultDto
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public DateTime ReceivedAt { get; set; }
        public Dictionary<string, object>? ProcessedData { get; set; }
        public List<string>? Errors { get; set; }
    }

    /// <summary>
    /// DTO pour creer e partir d'un template
    /// </summary>
    public record CreateFromTemplateDto
    {
        public Guid TemplateId { get; set; }
        public required string Name { get; set; }
        public required string Url { get; set; }
        public Dictionary<string, object>? Parameters { get; set; }
        public string[] Events { get; internal set; }
        public bool IsActive { get; internal set; }
    }

    /// <summary>
    /// DTO pour declencher manuellement un evenement
    /// </summary>
    public record TriggerEventDto
    {
        [Required]
        [MaxLength(100)]
        public required string EventName { get; set; }
    
        public Dictionary<string, object>? EventData { get; set; }
    
        public List<string>? Tags { get; set; }
    
        [MaxLength(500)]
        public string? Description { get; set; }
    }
}