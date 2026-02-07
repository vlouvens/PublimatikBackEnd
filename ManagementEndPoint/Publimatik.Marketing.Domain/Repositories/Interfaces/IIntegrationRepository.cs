using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des intégrations
/// </summary>
public interface IIntegrationRepository : IGenericRepository<Integration>
{
    /// <summary>
    /// Récupère les intégrations par utilisateur
    /// </summary>
    Task<IEnumerable<Integration>> GetByUserIdAsync(Guid userId, bool activeOnly = false);
    
    /// <summary>
    /// Récupère les intégrations par type
    /// </summary>
    Task<IEnumerable<Integration>> GetByTypeAsync(string type, Guid? userId = null);
    
    /// <summary>
    /// Récupère les intégrations qui expirent bientôt
    /// </summary>
    Task<IEnumerable<Integration>> GetExpiringSoonAsync(TimeSpan timeSpan);
    
    /// <summary>
    /// Met à jour le statut d'une intégration
    /// </summary>
    Task<bool> UpdateStatusAsync(Guid integrationId, string status, string? errorMessage = null);
    
    /// <summary>
    /// Met à jour la dernière synchronisation
    /// </summary>
    Task<bool> UpdateLastSyncAsync(Guid integrationId, bool success);
    
    /// <summary>
    /// Ajoute un log d'intégration
    /// </summary>
    Task AddIntegrationLogAsync(IntegrationLog log);
    
    /// <summary>
    /// Récupère les logs d'une intégration
    /// </summary>
    Task<IEnumerable<IntegrationLog>> GetIntegrationLogsAsync(Guid integrationId, int take = 50);
    
    /// <summary>
    /// Récupère un log d'intégration par ID
    /// </summary>
    Task<IntegrationLog?> GetIntegrationLogByIdAsync(Guid logId);
    
    /// <summary>
    /// Récupère les logs d'intégration par plage de dates
    /// </summary>
    Task<IEnumerable<IntegrationLog>> GetIntegrationLogsByDateRangeAsync(Guid integrationId, DateTime startDate, DateTime endDate);
    
    /// <summary>
    /// Met à jour un log d'intégration
    /// </summary>
    Task UpdateIntegrationLogAsync(IntegrationLog log);
    
    /// <summary>
    /// Supprime les anciens logs
    /// </summary>
    Task<int> DeleteOldLogsAsync(DateTime cutoffDate);
    
    /// <summary>
    /// Supprime les anciens logs pour un utilisateur spécifique
    /// </summary>
    Task<int> DeleteOldLogsForUserAsync(Guid userId, DateTime cutoffDate);
    
    /// <summary>
    /// Récupère les statistiques d'une intégration
    /// </summary>
    Task<Dictionary<string, object>> GetIntegrationStatsAsync(Guid integrationId);
    
    /// <summary>
    /// Récupère le nombre d'intégrations par statut pour un utilisateur
    /// </summary>
    Task<Dictionary<string, int>> GetIntegrationCountsByStatusAsync(Guid userId);
    
    /// <summary>
    /// Récupère le nombre d'intégrations par type pour un utilisateur
    /// </summary>
    Task<Dictionary<string, int>> GetIntegrationCountsByTypeAsync(Guid userId);
    
    /// <summary>
    /// Récupère le nombre total de synchronisations pour un utilisateur
    /// </summary>
    Task<int> GetTotalSyncCountAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Récupère les intégrations nécessitant une attention
    /// </summary>
    Task<List<Integration>> GetIntegrationsNeedingAttentionAsync(Guid userId);
    
    /// <summary>
    /// Récupère les statistiques globales (admin)
    /// </summary>
    Task<Dictionary<string, object>> GetGlobalStatsAsync();
}