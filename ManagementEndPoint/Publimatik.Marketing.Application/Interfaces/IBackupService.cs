using Publimatik.Marketing.Application.DTOs.Backups;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// ?? Interface du service de gestion des sauvegardes
/// </summary>
public interface IBackupService
{
    /// <summary>
    /// ?? Recuperer toutes les sauvegardes
    /// </summary>
    Task<List<BackupDto>> GetBackupsAsync(BackupFilterDto? filter = null);

    /// <summary>
    /// ?? Recuperer une sauvegarde par ID
    /// </summary>
    Task<BackupDto?> GetBackupAsync(Guid backupId);

    /// <summary>
    /// ? Creer une nouvelle sauvegarde
    /// </summary>
    Task<BackupDto> CreateBackupAsync(CreateBackupDto createDto);

    /// <summary>
    /// ??? Supprimer une sauvegarde
    /// </summary>
    Task<bool> DeleteBackupAsync(Guid backupId);

    /// <summary>
    /// ?? Restaurer depuis une sauvegarde
    /// </summary>
    Task<RestoreResultDto> RestoreBackupAsync(RestoreBackupDto restoreDto);

    /// <summary>
    /// ? Annuler une sauvegarde en cours
    /// </summary>
    Task<bool> CancelBackupAsync(Guid backupId);

    /// <summary>
    /// ? Annuler une restauration en cours
    /// </summary>
    Task<bool> CancelRestoreAsync(Guid restoreId);

    /// <summary>
    /// ?? Recuperer les planifications de sauvegarde
    /// </summary>
    Task<List<BackupScheduleDto>> GetBackupSchedulesAsync();

    /// <summary>
    /// ? Creer une planification de sauvegarde
    /// </summary>
    Task<BackupScheduleDto> CreateBackupScheduleAsync(BackupScheduleDto scheduleDto);

    /// <summary>
    /// ?? Mettre e jour une planification
    /// </summary>
    Task<BackupScheduleDto> UpdateBackupScheduleAsync(Guid scheduleId, BackupScheduleDto scheduleDto);

    /// <summary>
    /// ??? Supprimer une planification
    /// </summary>
    Task<bool> DeleteBackupScheduleAsync(Guid scheduleId);

    /// <summary>
    /// ?? Activer/Desactiver une planification
    /// </summary>
    Task<BackupScheduleDto> ToggleScheduleAsync(Guid scheduleId, bool isEnabled);

    /// <summary>
    /// ? Valider une sauvegarde
    /// </summary>
    Task<BackupValidationResultDto> ValidateBackupAsync(BackupValidationDto validationDto);

    /// <summary>
    /// ?? Statistiques des sauvegardes
    /// </summary>
    Task<BackupStatsDto> GetBackupStatsAsync(DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Dashboard des sauvegardes
    /// </summary>
    Task<BackupDashboardDto> GetDashboardAsync();

    /// <summary>
    /// ?? Exporter les donnees de sauvegardes
    /// </summary>
    Task<BackupExportResultDto> ExportBackupsAsync(BackupExportDto exportDto);

    /// <summary>
    /// ?? Synchroniser les sauvegardes
    /// </summary>
    Task<BackupSyncResultDto> SyncBackupsAsync(BackupSyncDto syncDto);

    /// <summary>
    /// ?? Tester la recuperation d'une sauvegarde
    /// </summary>
    Task<BackupRecoveryTestResultDto> TestRecoveryAsync(BackupRecoveryTestDto testDto);

    /// <summary>
    /// ?? Recuperer la configuration de sauvegarde
    /// </summary>
    Task<BackupConfigurationDto> GetConfigurationAsync();

    /// <summary>
    /// ?? Mettre e jour la configuration de sauvegarde
    /// </summary>
    Task<BackupConfigurationDto> UpdateConfigurationAsync(BackupConfigurationDto configDto);

    /// <summary>
    /// ?? Traitement en lot des sauvegardes
    /// </summary>
    Task<BulkBackupOperationResultDto> BulkOperationAsync(BulkBackupOperationDto operationDto);

    /// <summary>
    /// ?? Monitoring des sauvegardes en temps reel
    /// </summary>
    Task<BackupMonitoringDto> GetMonitoringDataAsync();

    /// <summary>
    /// ?? Nettoyer les anciennes sauvegardes
    /// </summary>
    Task<BackupCleanupResultDto> CleanupBackupsAsync(BackupCleanupDto cleanupDto);

    /// <summary>
    /// ?? Obtenir l'etat de sante du systeme de sauvegarde
    /// </summary>
    Task<Dictionary<string, object>> GetSystemHealthAsync();

    /// <summary>
    /// ?? Obtenir les tendances des sauvegardes
    /// </summary>
    Task<List<BackupTrendDto>> GetBackupTrendsAsync(DateTime startDate, DateTime endDate, string metric = "size");

    /// <summary>
    /// ?? Rechercher dans les sauvegardes
    /// </summary>
    Task<List<BackupDto>> SearchBackupsAsync(string searchTerm, BackupFilterDto? filter = null);

    /// <summary>
    /// ?? Dupliquer une sauvegarde
    /// </summary>
    Task<BackupDto> DuplicateBackupAsync(Guid backupId, string newName);

    /// <summary>
    /// ?? Forcer l'execution d'une planification
    /// </summary>
    Task<BackupDto> RunScheduleNowAsync(Guid scheduleId);

    /// <summary>
    /// ?? Obtenir les alertes de sauvegarde
    /// </summary>
    Task<List<BackupAlertDto>> GetAlertsAsync(bool includeResolved = false);

    /// <summary>
    /// ?? Marquer une alerte comme resolue
    /// </summary>
    Task<bool> ResolveAlertAsync(Guid alertId);

    /// <summary>
    /// ?? Verifier l'espace de stockage disponible
    /// </summary>
    Task<List<BackupStorageStatusDto>> CheckStorageStatusAsync();

    /// <summary>
    /// ?? Recalculer les statistiques de stockage
    /// </summary>
    Task<bool> RecalculateStorageStatsAsync();

    /// <summary>
    /// ?? Obtenir l'historique des restaurations
    /// </summary>
    Task<List<RestoreResultDto>> GetRestoreHistoryAsync(DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Rechercher dans l'historique des restaurations
    /// </summary>
    Task<List<RestoreResultDto>> SearchRestoreHistoryAsync(string searchTerm);

    /// <summary>
    /// ? Verifier l'integrite de toutes les sauvegardes
    /// </summary>
    Task<Dictionary<Guid, BackupValidationResultDto>> ValidateAllBackupsAsync(bool quickCheck = true);

    /// <summary>
    /// ?? Envoyer une sauvegarde vers un stockage externe
    /// </summary>
    Task<bool> SendToExternalStorageAsync(Guid backupId, string storageLocation, Dictionary<string, object>? options = null);

    /// <summary>
    /// ?? Importer une sauvegarde depuis un stockage externe
    /// </summary>
    Task<BackupDto> ImportFromExternalStorageAsync(string externalPath, string? newName = null);

    /// <summary>
    /// ?? Chiffrer une sauvegarde existante
    /// </summary>
    Task<BackupDto> EncryptBackupAsync(Guid backupId, string encryptionAlgorithm = "AES256");

    /// <summary>
    /// ?? Dechiffrer une sauvegarde
    /// </summary>
    Task<BackupDto> DecryptBackupAsync(Guid backupId);

    /// <summary>
    /// ??? Compresser une sauvegarde existante
    /// </summary>
    Task<BackupDto> CompressBackupAsync(Guid backupId, string compressionAlgorithm = "gzip");

    /// <summary>
    /// ?? Comparer deux sauvegardes
    /// </summary>
    Task<Dictionary<string, object>> CompareBackupsAsync(Guid backup1Id, Guid backup2Id);

    /// <summary>
    /// ?? Creer une sauvegarde incrementale
    /// </summary>
    Task<BackupDto> CreateIncrementalBackupAsync(Guid baseBackupId, CreateBackupDto incrementalDto);

    /// <summary>
    /// ?? Fusionner des sauvegardes incrementales
    /// </summary>
    Task<BackupDto> MergeIncrementalBackupsAsync(List<Guid> backupIds, string mergedName);

    /// <summary>
    /// ?? Analyser l'utilisation des sauvegardes
    /// </summary>
    Task<Dictionary<string, object>> AnalyzeBackupUsageAsync(DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Optimiser le stockage des sauvegardes
    /// </summary>
    Task<Dictionary<string, object>> OptimizeStorageAsync();

    /// <summary>
    /// ?? Prevoir les besoins de stockage futurs
    /// </summary>
    Task<Dictionary<string, object>> PredictStorageNeedsAsync(int daysAhead = 30);

    /// <summary>
    /// ?? Configurer les alertes de sauvegarde
    /// </summary>
    Task<List<BackupAlertDto>> ConfigureAlertsAsync(Dictionary<string, object> alertConfig);

    /// <summary>
    /// ?? Envoyer un rapport de sauvegarde par email
    /// </summary>
    Task<bool> SendBackupReportAsync(List<string> recipients, DateTime? startDate = null, DateTime? endDate = null);
}

