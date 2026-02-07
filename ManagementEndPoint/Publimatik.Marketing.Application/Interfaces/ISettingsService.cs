using Publimatik.Marketing.Application.DTOs.Settings;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// ?? Interface du service de configuration système
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// ?? Récupérer tous les paramètres système
    /// </summary>
    Task<List<SystemSettingDto>> GetAllSettingsAsync();

    /// <summary>
    /// ?? Récupérer un paramètre par clé
    /// </summary>
    Task<SystemSettingDto?> GetSettingAsync(string key);

    /// <summary>
    /// ??? Récupérer les paramètres par catégorie
    /// </summary>
    Task<List<SystemSettingDto>> GetSettingsByCategoryAsync(string category);

    /// <summary>
    /// ?? Récupérer la configuration complète de l'application
    /// </summary>
    Task<AppSettingsDto> GetAppSettingsAsync();

    /// <summary>
    /// ?? Mettre à jour un paramètre
    /// </summary>
    Task<SettingsUpdateResultDto> UpdateSettingAsync(UpdateSystemSettingDto updateDto);

    /// <summary>
    /// ?? Mettre à jour plusiUSs paramètres en une fois
    /// </summary>
    Task<SettingsUpdateResultDto> BulkUpdateSettingsAsync(BulkUpdateSettingsDto bulkUpdateDto);

    /// <summary>
    /// ? Créer un nouveau paramètre
    /// </summary>
    Task<SystemSettingDto> CreateSettingAsync(string key, string value, string type, string category, string? description = null);

    /// <summary>
    /// ??? Supprimer un paramètre
    /// </summary>
    Task<bool> DeleteSettingAsync(string key);

    /// <summary>
    /// ?? Restaurer les paramètres par défaut
    /// </summary>
    Task<SettingsUpdateResultDto> RestoreDefaultSettingsAsync(List<string>? specificKeys = null);

    /// <summary>
    /// ?? Créer une sauvegarde des paramètres
    /// </summary>
    Task<SettingsBackupDto> CreateBackupAsync(string? backupName = null, List<string>? specificKeys = null);

    /// <summary>
    /// ?? Lister les sauvegardes disponibles
    /// </summary>
    Task<List<SettingsBackupDto>> GetBackupsAsync();

    /// <summary>
    /// ?? Restaurer depuis une sauvegarde
    /// </summary>
    Task<SettingsUpdateResultDto> RestoreFromBackupAsync(RestoreSettingsDto restoreDto);

    /// <summary>
    /// ??? Supprimer une sauvegarde
    /// </summary>
    Task<bool> DeleteBackupAsync(Guid backupId);

    /// <summary>
    /// ? Valider la configuration
    /// </summary>
    Task<List<SettingsErrorDto>> ValidateSettingsAsync(List<UpdateSystemSettingDto>? settings = null);

    /// <summary>
    /// ??? Récupérer la configuration avancée
    /// </summary>
    Task<AdvancedSettingsConfigDto> GetAdvancedConfigAsync();

    /// <summary>
    /// ??? Mettre à jour la configuration avancée
    /// </summary>
    Task<AdvancedSettingsConfigDto> UpdateAdvancedConfigAsync(AdvancedSettingsConfigDto configDto);

    /// <summary>
    /// ?? Obtenir les statistiques des paramètres
    /// </summary>
    Task<Dictionary<string, object>> GetSettingsStatsAsync();

    /// <summary>
    /// ?? Rechercher dans les paramètres
    /// </summary>
    Task<List<SystemSettingDto>> SearchSettingsAsync(string searchTerm, string? category = null);

    /// <summary>
    /// ?? Exporter les paramètres
    /// </summary>
    Task<byte[]> ExportSettingsAsync(string format = "json", List<string>? categories = null);

    /// <summary>
    /// ?? Importer les paramètres
    /// </summary>
    Task<SettingsUpdateResultDto> ImportSettingsAsync(Guid userId, byte[] data, string format = "json", bool mergeMode = true);

    /// <summary>
    /// ?? Recharger la configuration depuis les sources
    /// </summary>
    Task<bool> ReloadConfigurationAsync();

    /// <summary>
    /// ?? Chiffrer/déchiffrer des paramètres sensibles
    /// </summary>
    Task<string> EncryptSettingValueAsync(string value);
    Task<string> DecryptSettingValueAsync(string encryptedValue);

    /// <summary>
    /// ?? Obtenir l'historique des changements d'un paramètre
    /// </summary>
    Task<List<Dictionary<string, object>>> GetSettingHistoryAsync(string key, int limit = 50);

    /// <summary>
    /// ?? Annuler un changement de paramètre
    /// </summary>
    Task<SettingsUpdateResultDto> RevertSettingChangeAsync(string key, DateTime changeDate);
    Task<bool> DeleteSettingByKeyAsync(Guid userId, string key, string? category);
    Task<UserSettingsDto> ResetToDefaultsAsync(Guid userId, string? category);
    Task<byte[]> ExportSettingsAsync(Guid userId, string format);
    Task<GlobalSettingsDto> GetGlobalSettingsAsync();
    Task<GlobalSettingsDto> UpdateGlobalSettingsAsync(UpdateGlobalSettingsDto settings, Guid userId);
    Task<UserSettingsDto> GetUserSettingsAsync(Guid userId);
    Task<UserSettingsDto> UpdateUserSettingsAsync(Guid userId, UpdateUserSettingsDto settings);
    Task<LocalizationSettingsDto> GetLocalizationSettingsAsync(Guid userId);
    Task<LocalizationSettingsDto> UpdateLocalizationSettingsAsync(Guid userId, UpdateLocalizationSettingsDto settings);
    Task<SecuritySettingsDto> GetSecuritySettingsAsync(Guid userId);
    Task<SecuritySettingsDto> UpdateSecuritySettingsAsync(Guid userId, UpdateSecuritySettingsDto settings);
    Task<SocialMediaSettingsDto> GetSocialMediaSettingsAsync(Guid userId);
    Task<SocialMediaSettingsDto> UpdateSocialMediaSettingsAsync(Guid userId, UpdateSocialMediaSettingsDto settings);
    Task<AnalyticsSettingsDto> GetAnalyticsSettingsAsync(Guid userId);
    Task<AnalyticsSettingsDto> UpdateAnalyticsSettingsAsync(Guid userId, UpdateAnalyticsSettingsDto settings);
    Task<ThemeSettingsDto> GetThemeSettingsAsync(Guid userId);
    Task<ThemeSettingsDto> UpdateThemeSettingsAsync(Guid userId, UpdateThemeSettingsDto settings);
    Task<EmailSettingsDto> GetEmailSettingsAsync(Guid userId);
    Task<EmailSettingsDto> UpdateEmailSettingsAsync(Guid userId, UpdateEmailSettingsDto settings);
    Task<SettingValueDto> GetSettingByKeyAsync(Guid userId, string key, string? category);
    Task<SettingValueDto> UpdateSettingByKeyAsync(Guid userId, string key, UpdateSettingValueDto setting);
}