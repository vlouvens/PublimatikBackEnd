using Publimatik.Marketing.Application.DTOs.Integrations;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// ?? Interface du service de gestion des intégrations
/// </summary>
public interface IIntegrationService
{
    /// <summary>
    /// ?? Récupérer toutes les intégrations d'un utilisatUS
    /// </summary>
    Task<List<IntegrationDto>> GetIntegrationsAsync(Guid userId, IntegrationFilterDto? filter = null);

    /// <summary>
    /// ?? Récupérer une intégration par ID
    /// </summary>
    Task<IntegrationDto?> GetIntegrationAsync(Guid integrationId, Guid userId);

    /// <summary>
    /// ? Créer une nouvelle intégration
    /// </summary>
    Task<IntegrationDto> CreateIntegrationAsync(Guid userId, CreateIntegrationDto createDto);

    /// <summary>
    /// ?? Mettre à jour une intégration
    /// </summary>
    Task<IntegrationDto> UpdateIntegrationAsync(Guid integrationId, Guid userId, UpdateIntegrationDto updateDto);

    /// <summary>
    /// ??? Supprimer une intégration
    /// </summary>
    Task<bool> DeleteIntegrationAsync(Guid integrationId, Guid userId);

    /// <summary>
    /// ?? Activer/Désactiver une intégration
    /// </summary>
    Task<IntegrationDto> ToggleIntegrationAsync(Guid integrationId, Guid userId, bool isActive);

    /// <summary>
    /// ?? Récupérer les types d'intégrations disponibles
    /// </summary>
    Task<List<IntegrationTypeDto>> GetAvailableTypesAsync();

    /// <summary>
    /// ?? Récupérer un type d'intégration spécifique
    /// </summary>
    Task<IntegrationTypeDto?> GetIntegrationTypeAsync(string type);

    /// <summary>
    /// ?? Récupérer les fournissUSs pour un type d'intégration
    /// </summary>
    Task<List<IntegrationProviderDto>> GetProvidersAsync(string integrationType);

    /// <summary>
    /// ?? Tester une intégration
    /// </summary>
    Task<IntegrationTestResultDto> TestIntegrationAsync(Guid integrationId, Guid userId, TestIntegrationDto testDto);

    /// <summary>
    /// ?? Synchroniser une intégration
    /// </summary>
    Task<IntegrationSyncDto> SyncIntegrationAsync(Guid integrationId, Guid userId, string direction = "Bidirectional");

    /// <summary>
    /// ?? Récupérer les synchronisations d'une intégration
    /// </summary>
    Task<List<IntegrationSyncDto>> GetSyncHistoryAsync(Guid integrationId, Guid userId, IntegrationSyncFilterDto? filter = null);

    /// <summary>
    /// ?? Récupérer une synchronisation spécifique
    /// </summary>
    Task<IntegrationSyncDto?> GetSyncAsync(Guid syncId, Guid userId);

    /// <summary>
    /// ? Annuler une synchronisation en cours
    /// </summary>
    Task<bool> CancelSyncAsync(Guid syncId, Guid userId);

    /// <summary>
    /// ?? Initier l'authentification OAuth
    /// </summary>
    Task<OAuthAuthenticationDto> InitiateOAuthAsync(Guid integrationId, Guid userId, List<string>? additionalScopes = null);

    /// <summary>
    /// ?? Finaliser l'authentification OAuth
    /// </summary>
    Task<IntegrationDto> CompleteOAuthAsync(Guid integrationId, Guid userId, OAuthCallbackDto callbackDto);

    /// <summary>
    /// ?? Renouveler les tokens OAuth
    /// </summary>
    Task<IntegrationDto> RefreshOAuthTokensAsync(Guid integrationId, Guid userId);

    /// <summary>
    /// ?? Configuration du mappage de champs
    /// </summary>
    Task<MappingConfigDto> GetMappingConfigAsync(Guid integrationId, Guid userId, string entityType);
    Task<MappingConfigDto> UpdateMappingConfigAsync(Guid integrationId, Guid userId, MappingConfigDto mappingConfig);

    /// <summary>
    /// ?? Dashboard des intégrations
    /// </summary>
    Task<IntegrationDashboardDto> GetDashboardAsync(Guid userId);

    /// <summary>
    /// ?? Statistiques détaillées d'une intégration
    /// </summary>
    Task<IntegrationStatsDto> GetIntegrationStatsAsync(Guid integrationId, Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Récupérer les alertes d'intégrations
    /// </summary>
    Task<List<IntegrationAlertDto>> GetAlertsAsync(Guid userId, bool includeResolved = false);

    /// <summary>
    /// ?? Marquer une alerte comme résolue
    /// </summary>
    Task<bool> ResolveAlertAsync(Guid alertId, Guid userId);

    /// <summary>
    /// ?? Exporter les données d'intégrations
    /// </summary>
    Task<IntegrationExportResultDto> ExportIntegrationsAsync(Guid userId, IntegrationExportDto exportDto);

    /// <summary>
    /// ?? Traitement en lot des intégrations
    /// </summary>
    Task<BulkIntegrationOperationResultDto> BulkOperationAsync(Guid userId, BulkIntegrationOperationDto operationDto);

    /// <summary>
    /// ?? Configuration de synchronisation automatique
    /// </summary>
    Task<AutoSyncConfigDto> GetAutoSyncConfigAsync(Guid integrationId, Guid userId);
    Task<AutoSyncConfigDto> UpdateAutoSyncConfigAsync(Guid integrationId, Guid userId, AutoSyncConfigDto configDto);

    /// <summary>
    /// ?? Récupérer les modèles d'intégrations
    /// </summary>
    Task<List<IntegrationTemplateDto>> GetTemplatesAsync(string? type = null);

    /// <summary>
    /// ?? Créer une intégration depuis un modèle
    /// </summary>
    Task<IntegrationDto> CreateFromTemplateAsync(Guid userId, Guid templateId, string name, Dictionary<string, object> configuration, Dictionary<string, string> credentials);

    /// <summary>
    /// ?? Récupérer les webhooks d'une intégration
    /// </summary>
    Task<List<IntegrationWebhookDto>> GetWebhooksAsync(Guid integrationId, Guid userId);

    /// <summary>
    /// ?? Créer un webhook d'intégration
    /// </summary>
    Task<IntegrationWebhookDto> CreateWebhookAsync(Guid integrationId, Guid userId, string name, string url, List<string> events);

    /// <summary>
    /// ? Valider la configuration d'une intégration
    /// </summary>
    Task<List<string>> ValidateConfigurationAsync(string type, string provider, Dictionary<string, object> configuration, Dictionary<string, string> credentials);

    /// <summary>
    /// ?? Rechercher dans les intégrations
    /// </summary>
    Task<List<IntegrationDto>> SearchIntegrationsAsync(Guid userId, string searchTerm, IntegrationFilterDto? filter = null);

    /// <summary>
    /// ?? Dupliquer une intégration
    /// </summary>
    Task<IntegrationDto> DuplicateIntegrationAsync(Guid integrationId, Guid userId, string newName);

    /// <summary>
    /// ?? Forcer une resynchronisation complète
    /// </summary>
    Task<IntegrationSyncDto> ForceSyncAsync(Guid integrationId, Guid userId, bool fullSync = true);

    /// <summary>
    /// ?? Obtenir l'état de santé des intégrations
    /// </summary>
    Task<Dictionary<string, object>> GetIntegrationsHealthAsync(Guid userId);

    /// <summary>
    /// ?? Métriques globales des intégrations (admin)
    /// </summary>
    Task<Dictionary<string, object>> GetGlobalMetricsAsync();

    /// <summary>
    /// ?? Nettoyer les anciens logs de synchronisation
    /// </summary>
    Task<IntegrationLogCleanupResultDto> CleanupSyncLogsAsync(Guid userId, IntegrationLogCleanupDto cleanupDto);

    /// <summary>
    /// ?? Nettoyer tous les logs de synchronisation (admin)
    /// </summary>
    Task<IntegrationLogCleanupResultDto> CleanupAllSyncLogsAsync(IntegrationLogCleanupDto cleanupDto);

    /// <summary>
    /// ?? Récupérer les intégrations nécessitant une attention
    /// </summary>
    Task<List<IntegrationSummaryDto>> GetIntegrationsNeedingAttentionAsync(Guid userId);

    /// <summary>
    /// ?? Obtenir les tendances des synchronisations
    /// </summary>
    Task<Dictionary<string, object>> GetSyncTrendsAsync(Guid userId, DateTime startDate, DateTime endDate);

    /// <summary>
    /// ? Test rapide de connectivité
    /// </summary>
    Task<Dictionary<string, bool>> QuickConnectivityTestAsync(Guid userId, List<Guid>? integrationIds = null);

    /// <summary>
    /// ?? Reconnecter automatiquement les intégrations expirées
    /// </summary>
    Task<BulkIntegrationOperationResultDto> AutoReconnectExpiredAsync(Guid userId);

    /// <summary>
    /// ?? Obtenir les statistiques d'utilisation
    /// </summary>
    Task<Dictionary<string, object>> GetUsageStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
}