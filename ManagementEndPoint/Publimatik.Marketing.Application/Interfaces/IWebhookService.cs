using Publimatik.Marketing.Application.DTOs.Webhooks;
using Publimatik.Marketing.Application.DTOs.Common;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface du service de gestion des webhooks avec s�curit� renforc�e
/// </summary>
public interface IWebhookService
{
    /// <summary>
    /// R�cup�rer tous les webhooks d'un utilisateur avec pagination
    /// </summary>
    Task<PagedResult<WebhookDto>> GetWebhooksAsync(Guid userId, WebhookFilterDto webhookFilterDto);
    
    /// <summary>
    /// R�cup�rer un webhook par ID avec d�tails complets
    /// </summary>
    Task<WebhookDetailsDto?> GetWebhookAsync(Guid webhookId, Guid userId);
    
    /// <summary>
    /// Cr�er un nouveau webhook avec validation de s�curit�
    /// </summary>
    Task<WebhookDto> CreateWebhookAsync(Guid userId, CreateWebhookDto createDto);
    
    /// <summary>
    /// Mettre � jour un webhook avec validation
    /// </summary>
    Task<WebhookDto?> UpdateWebhookAsync(Guid webhookId, Guid userId, UpdateWebhookDto updateDto);
    
    /// <summary>
    /// Supprimer un webhook
    /// </summary>
    Task<bool> DeleteWebhookAsync(Guid webhookId, Guid userId);
    
    /// <summary>
    /// Activer/D�sactiver un webhook
    /// </summary>
    Task<WebhookDto?> ToggleWebhookAsync(Guid webhookId, Guid userId, bool isActive);
    
    /// <summary>
    /// Tester un webhook
    /// </summary>
    Task<WebhookTestResultDto?> TestWebhookAsync(Guid webhookId, Guid userId, TestWebhookDto? testDto = null);
    
    /// <summary>
    /// R�cup�rer les logs d'un webhook avec pagination
    /// </summary>
    Task<WebhookLogPagedResultDto> GetWebhookLogsAsync(Guid webhookId, Guid userId, int page = 1, int pageSize = 50, WebhookLogFilterDto? filter = null);
    
    /// <summary>
    /// R�cup�rer tous les logs (admin)
    /// </summary>
    Task<WebhookLogPagedResultDto> GetAllWebhookLogsAsync(int page = 1, int pageSize = 50, WebhookLogFilterDto? filter = null);
    
    /// <summary>
    /// R�cup�rer un log sp�cifique
    /// </summary>
    Task<WebhookLogDto?> GetWebhookLogAsync(Guid logId);
    
    /// <summary>
    /// Relancer un webhook �chou�
    /// </summary>
    Task<WebhookTestResultDto> RetryWebhookAsync(Guid userId, RetryWebhookDto retryDto);
    
    /// <summary>
    /// Statistiques d'un webhook
    /// </summary>
    Task<WebhookStatsDto?> GetWebhookStatsAsync(Guid webhookId, Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Dashboard global des webhooks
    /// </summary>
    Task<WebhookDashboardDto> GetWebhookDashboardAsync(Guid userId, DateTime? startDate, DateTime? endDate);
    
    /// <summary>
    /// Configuration des notifications webhook
    /// </summary>
    Task<WebhookNotificationConfigDto> GetNotificationConfigAsync(Guid webhookId, Guid userId);
    Task<WebhookNotificationConfigDto> UpdateNotificationConfigAsync(Guid webhookId, Guid userId, WebhookNotificationConfigDto configDto);
    
    /// <summary>
    /// Configuration de s�curit� webhook
    /// </summary>
    Task<WebhookSecurityDto> GetSecurityConfigAsync(Guid webhookId, Guid userId);
    Task<WebhookSecurityDto> UpdateSecurityConfigAsync(Guid webhookId, Guid userId, WebhookSecurityDto securityDto);
    
    /// <summary>
    /// Configuration de reprise automatique
    /// </summary>
    Task<WebhookRecoveryConfigDto> GetRecoveryConfigAsync(Guid webhookId, Guid userId);
    Task<WebhookRecoveryConfigDto> UpdateRecoveryConfigAsync(Guid webhookId, Guid userId, WebhookRecoveryConfigDto recoveryDto);
    
    /// <summary>
    /// Exporter les donn�es webhook
    /// </summary>
    Task<WebhookExportResultDto> ExportWebhooksAsync(Guid userId, DateTime? startDate, DateTime? endDate, string format, bool includeExecutions);
    
    /// <summary>
    /// Traitement en lot des webhooks
    /// </summary>
    Task<BulkWebhookOperationResultDto> BulkOperationAsync(Guid userId, BulkWebhookOperationDto operationDto);
    
    /// <summary>
    /// Nettoyer les anciens logs
    /// </summary>
    Task<WebhookLogCleanupResultDto> CleanupLogsAsync(Guid userId, WebhookLogCleanupDto cleanupDto);
    
    /// <summary>
    /// Nettoyer les anciens logs (admin global)
    /// </summary>
    Task<WebhookLogCleanupResultDto> CleanupAllLogsAsync(WebhookLogCleanupDto cleanupDto);
    
    /// <summary>
    /// R�g�n�rer le secret d'un webhook
    /// </summary>
    Task<WebhookSecretDto?> RegenerateWebhookSecretAsync(Guid webhookId, Guid userId);
    
    /// <summary>
    /// Valider une URL de webhook
    /// </summary>
    Task<bool> ValidateWebhookUrlAsync(string url, int timeoutSeconds = 10);
    
    /// <summary>
    /// R�cup�rer les types d'�v�nements disponibles
    /// </summary>
    Task<List<WebhookEventTypeDto>> GetAvailableEventTypesAsync();
    
    /// <summary>
    /// R�cup�rer les templates de webhook
    /// </summary>
    Task<List<WebhookTemplateDto>> GetWebhookTemplatesAsync();
    
    /// <summary>
    /// Cr�er un webhook � partir d'un template
    /// </summary>
    Task<WebhookDto?> CreateWebhookFromTemplateAsync(Guid userId, string templateId, CreateWebhookFromTemplateDto webhookData);
    
    /// <summary>
    /// Traiter un webhook entrant
    /// </summary>
    Task<bool> ProcessIncomingWebhookAsync(Guid webhookId, object payload, string? signature, string? timestamp);
    
    /// <summary>
    /// R�cup�rer les d�tails d'une ex�cution
    /// </summary>
    Task<WebhookExecutionDetailsDto?> GetWebhookExecutionAsync(Guid executionId, Guid userId);
    
    /// <summary>
    /// R�cup�rer l'historique des ex�cutions d'un webhook
    /// </summary>
    Task<PagedResult<WebhookExecutionDto>?> GetWebhookExecutionsAsync(Guid id, Guid userId, int page, int pageSize, DateTime? startDate, DateTime? endDate, string? status);
    
    /// <summary>
    /// Relancer une ex�cution �chou�e
    /// </summary>
    Task<WebhookExecutionDto?> RetryWebhookExecutionAsync(Guid executionId, Guid userId);
    Task<Dictionary<string, object>> GetWebhooksHealthAsync(Guid userId);
    Task<WebhookDto> GetFailingWebhooksAsync(Guid userId, int minFailures);
    Task<BulkWebhookOperationResultDto> RetryFailingWebhooksAsync(Guid userId, int minFailures);
    Task<WebhookSummaryDto> GetMostActiveWebhooksAsync(Guid userId, int count);
    Task<WebhookLogPagedResultDto> SearchWebhookLogsAsync(Guid userId, string searchTerm, int page, int pageSize);
    Task<List<WebhookTrendDataDto>> GetWebhookTrendsAsync(Guid userId, DateTime start, DateTime end, string granularity);
    Task<WebhookDto> DuplicateWebhookAsync(Guid id, Guid userId, string newName);
    Task<Dictionary<string, object>> GenerateSecurityReportAsync(Guid userId);
    Task SendWebhookEventAsync(TriggerEventDto eventDto, Guid userId);
    Task<Dictionary<string, object>> GetGlobalMetricsAsync();
}