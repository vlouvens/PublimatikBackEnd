using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des webhooks avec m�thodes �tendues
/// </summary>
public interface IWebhookRepository : IGenericRepository<Webhook>
{
    /// <summary>
    /// R�cup�re les webhooks par utilisateur
    /// </summary>
    Task<IEnumerable<Webhook>> GetByUserIdAsync(Guid userId, bool activeOnly = false);
    
    /// <summary>
    /// R�cup�re les webhooks pour un �v�nement sp�cifique
    /// </summary>
    Task<IEnumerable<Webhook>> GetByEventAsync(string eventType);
    
    /// <summary>
    /// R�cup�re les webhooks actifs pour un �v�nement et un utilisateur
    /// </summary>
    Task<IEnumerable<Webhook>> GetActiveWebhooksForEventAsync(string eventType, Guid? userId = null);
    
    /// <summary>
    /// Met � jour les statistiques d'un webhook
    /// </summary>
    Task UpdateWebhookStatsAsync(Guid webhookId, bool success);
    
    /// <summary>
    /// Ajoute un log de webhook
    /// </summary>
    Task AddWebhookLogAsync(WebhookCallLog log);
    
    /// <summary>
    /// R�cup�re les logs d'un webhook
    /// </summary>
    Task<IEnumerable<WebhookCallLog>> GetWebhookLogsAsync(Guid webhookId, int take = 50);
    
    /// <summary>
    /// Supprime les anciens logs
    /// </summary>
    Task<int> DeleteOldLogsAsync(DateTime cutoffDate);
    
    /// <summary>
    /// R�cup�re les statistiques de performance d'un webhook
    /// </summary>
    Task<Dictionary<string, object>> GetWebhookStatsAsync(Guid webhookId);
    
    /// <summary>
    /// R�cup�re les webhooks par utilisateur (version legacy)
    /// </summary>
    Task<IEnumerable<object>> GetByUserAsync(Guid userId);
    
    /// <summary>
    /// R�cup�re un log de webhook par ID
    /// </summary>
    Task<WebhookCallLog?> GetWebhookLogByIdAsync(Guid logId);
    
    /// <summary>
    /// R�cup�re les logs de webhook avec filtrage et pagination
    /// </summary>
    Task<(IEnumerable<WebhookCallLog> logs, int totalCount)> GetWebhookLogsPagedAsync(
        Guid? webhookId = null, 
        int page = 1, 
        int pageSize = 50, 
        bool? isSuccess = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);
    
    /// <summary>
    /// Compte le nombre de webhooks par utilisateur
    /// </summary>
    Task<int> CountWebhooksByUserAsync(Guid userId);
    
    /// <summary>
    /// R�cup�re les webhooks en �chec
    /// </summary>
    Task<IEnumerable<Webhook>> GetFailingWebhooksAsync(Guid userId, int minFailures = 5);
    
    /// <summary>
    /// R�cup�re les webhooks les plus actifs
    /// </summary>
    Task<IEnumerable<Webhook>> GetMostActiveWebhooksAsync(Guid userId, int take = 10);
    
    /// <summary>
    /// Recherche dans les logs de webhook
    /// </summary>
    Task<(IEnumerable<WebhookCallLog> logs, int totalCount)> SearchWebhookLogsAsync(
        string searchTerm, 
        Guid? userId = null, 
        int page = 1, 
        int pageSize = 50);
    
    /// <summary>
    /// R�cup�re les m�triques globales des webhooks
    /// </summary>
    Task<Dictionary<string, object>> GetGlobalMetricsAsync();
    
    /// <summary>
    /// V�rifie si un webhook appartient � un utilisateur
    /// </summary>
    Task<bool> WebhookBelongsToUserAsync(Guid webhookId, Guid userId);
    
    /// <summary>
    /// R�cup�re les donn�es de tendance des webhooks
    /// </summary>
    Task<IEnumerable<(DateTime date, int executions, int successes, int failures)>> GetWebhookTrendsAsync(
        Guid userId, 
        DateTime startDate, 
        DateTime endDate, 
        string granularity = "daily");
} 