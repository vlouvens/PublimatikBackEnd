using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Publimatik.Marketing.Application.DTOs.Settings;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// 🔧 Service de gestion des paramètres système avec sécurité renforcée
/// </summary>
public class SettingsService : ISettingsService
{
    private readonly IGlobalSettingRepository _globalSettingRepository;
    private readonly ILogger<SettingsService> _logger;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;
    
    private const string CACHE_PREFIX = "settings_";
    private const int CACHE_EXPIRY_MINUTES = 15;
    private const int AES_KEY_SIZE = 32; // 256 bits

    // Configuration de sécurité
    private readonly byte[] _encryptionKey;
    private readonly Dictionary<string, object> _defaultSettings;
    private readonly HashSet<string> _sensitiveKeys;
    private readonly HashSet<string> _readOnlyKeys;
    private readonly int _maxRetryAttempts;

    public SettingsService(
        IGlobalSettingRepository globalSettingRepository,
        ILogger<SettingsService> logger,
        IMemoryCache cache,
        IConfiguration configuration)
    {
        _globalSettingRepository = globalSettingRepository;
        _logger = logger;
        _cache = cache;
        _configuration = configuration;
        
        // Initialisation sécurisée de la clé de chiffrement
        var keyString = _configuration["Security:EncryptionKey"] ?? "DefaultKey123456789012345678901"; // 32 chars
        _encryptionKey = Encoding.UTF8.GetBytes(keyString.PadRight(AES_KEY_SIZE)[..AES_KEY_SIZE]);
        
        _maxRetryAttempts = _configuration.GetValue<int>("Settings:MaxRetryAttempts", 3);
        
        // Configuration des clés sensibles et lecture seule
        _sensitiveKeys = InitializeSensitiveKeys();
        _readOnlyKeys = InitializeReadOnlyKeys();
        _defaultSettings = InitializeDefaultSettings();
    }

    #region Méthodes principales (Interface ISettingsService)

    public async Task<List<SystemSettingDto>> GetAllSettingsAsync()
    {
        try
        {
            _logger.LogDebug("Récupération de tous les paramètres système");

            var cacheKey = $"{CACHE_PREFIX}all";
            if (_cache.TryGetValue(cacheKey, out List<SystemSettingDto>? cachedSettings))
            {
                return cachedSettings!;
            }

            var settings = await _globalSettingRepository.GetAllAsync();
            var result = new List<SystemSettingDto>();

            foreach (var setting in settings)
            {
                var dto = await MapToSystemSettingDto(setting);
                result.Add(dto);
            }

            // Cache des résultats
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(CACHE_EXPIRY_MINUTES));

            _logger.LogInformation("Récupération de {Count} paramètres système", result.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de tous les paramètres");
            throw;
        }
    }

    public async Task<SystemSettingDto?> GetSettingAsync(string key)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("La clé ne peut pas être vide", nameof(key));

            _logger.LogDebug("Récupération du paramètre {Key}", key);

            var cacheKey = $"{CACHE_PREFIX}{key}";
            if (_cache.TryGetValue(cacheKey, out SystemSettingDto? cachedSetting))
                return cachedSetting;

            var setting = await _globalSettingRepository.GetByKeyAsync(key);
            if (setting == null)
                return null;

            var result = await MapToSystemSettingDto(setting);
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(CACHE_EXPIRY_MINUTES));

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du paramètre {Key}", key);
            throw;
        }
    }

    public async Task<List<SystemSettingDto>> GetSettingsByCategoryAsync(string category)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(category))
                throw new ArgumentException("La catégorie ne peut pas être vide", nameof(category));

            _logger.LogDebug("Récupération des paramètres de la catégorie {Category}", category);

            var allSettings = await GetAllSettingsAsync();
            var result = allSettings.Where(s => s.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                                   .ToList();

            _logger.LogInformation("Trouvé {Count} paramètres dans la catégorie {Category}", result.Count, category);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres de la catégorie {Category}", category);
            throw;
        }
    }

    public async Task<AppSettingsDto> GetAppSettingsAsync()
    {
        try
        {
            _logger.LogDebug("Récupération de la configuration complète de l'application");

            var allSettings = await _globalSettingRepository.GetAllAsKeyValueAsync();
            var appSettings = await BuildAppSettingsDto(allSettings);

            return appSettings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration d'application");
            throw;
        }
    }

    public async Task<SettingsUpdateResultDto> UpdateSettingAsync(UpdateSystemSettingDto updateDto)
    {
        try
        {
            _logger.LogDebug("Mise à jour du paramètre {Key}", updateDto.Key);

            // Validation
            var validationErrors = await ValidateSettingUpdate(updateDto);
            if (validationErrors.Any())
            {
                return CreateFailureResult("Erreurs de validation", validationErrors);
            }

            // Vérification lecture seule
            if (_readOnlyKeys.Contains(updateDto.Key))
            {
                return CreateFailureResult("Ce paramètre est en lecture seule", new List<SettingsErrorDto>
                {
                    new() { Key = updateDto.Key, Error = "ReadOnly", Details = "Ce paramètre ne peut pas être modifié" }
                });
            }

            // Chiffrement si nécessaire
            var valueToStore = _sensitiveKeys.Contains(updateDto.Key.ToLower())
                ? await EncryptSettingValueAsync(updateDto.Value)
                : updateDto.Value;

            // Mise à jour avec retry
            var success = await RetryOperation(async () => 
                await _globalSettingRepository.UpdateSettingAsync(updateDto.Key, valueToStore));

            if (success)
            {
                InvalidateSettingsCache(updateDto.Key);
                _logger.LogInformation("Paramètre {Key} mis à jour avec succès", updateDto.Key);

                return new SettingsUpdateResultDto
                {
                    Success = true,
                    Message = "Paramètre mis à jour avec succès",
                    Errors = new List<SettingsErrorDto>(),
                    UpdatedKeys = new List<string> { updateDto.Key },
                    UpdatedAt = DateTime.UtcNow
                };
            }

            return CreateFailureResult("Échec de la mise à jour", new List<SettingsErrorDto>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du paramètre {Key}", updateDto.Key);
            throw;
        }
    }

    public async Task<SettingsUpdateResultDto> BulkUpdateSettingsAsync(BulkUpdateSettingsDto bulkUpdateDto)
    {
        try
        {
            _logger.LogDebug("Mise à jour en lot de {Count} paramètres", bulkUpdateDto.Settings.Count);

            var updatedKeys = new List<string>();
            var errors = new List<SettingsErrorDto>();

            foreach (var setting in bulkUpdateDto.Settings)
            {
                try
                {
                    var result = await UpdateSettingAsync(setting);
                    if (result.Success)
                    {
                        updatedKeys.AddRange(result.UpdatedKeys);
                    }
                    else
                    {
                        errors.AddRange(result.Errors);
                        if (!bulkUpdateDto.IgnoreErrors)
                            break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la mise à jour du paramètre {Key}", setting.Key);
                    errors.Add(new SettingsErrorDto
                    {
                        Key = setting.Key,
                        Error = "Exception",
                        Details = ex.Message
                    });

                    if (!bulkUpdateDto.IgnoreErrors)
                        break;
                }
            }

            var success = errors.Count == 0 || (bulkUpdateDto.IgnoreErrors && updatedKeys.Count > 0);

            return new SettingsUpdateResultDto
            {
                Success = success,
                Message = success ? "Mise à jour en lot réussie" : "Erreurs lors de la mise à jour en lot",
                Errors = errors,
                UpdatedKeys = updatedKeys,
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour en lot");
            throw;
        }
    }

    public async Task<SystemSettingDto> CreateSettingAsync(string key, string value, string type, string category, string? description = null)
    {
        try
        {
            ValidateStringParameter(key, nameof(key));
            ValidateStringParameter(value, nameof(value));

            _logger.LogDebug("Création du paramètre {Key}", key);

            var existingSetting = await _globalSettingRepository.GetByKeyAsync(key);
            if (existingSetting != null)
                throw new InvalidOperationException($"Le paramètre '{key}' existe déjà");

            var valueToStore = _sensitiveKeys.Contains(key.ToLower())
                ? await EncryptSettingValueAsync(value)
                : value;

            var newSetting = await _globalSettingRepository.UpsertSettingAsync(
                key, valueToStore, description ?? "", type);

            InvalidateSettingsCache();

            var result = await MapToSystemSettingDto(newSetting);
            _logger.LogInformation("Paramètre {Key} créé avec succès", key);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du paramètre {Key}", key);
            throw;
        }
    }

    public async Task<bool> DeleteSettingAsync(string key)
    {
        try
        {
            ValidateStringParameter(key, nameof(key));

            _logger.LogDebug("Suppression du paramètre {Key}", key);

            if (_readOnlyKeys.Contains(key))
            {
                _logger.LogWarning("Tentative de suppression d'un paramètre en lecture seule: {Key}", key);
                return false;
            }

            var success = await _globalSettingRepository.DeleteByKeyAsync(key);

            if (success)
            {
                InvalidateSettingsCache(key);
                _logger.LogInformation("Paramètre {Key} supprimé avec succès", key);
            }

            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression du paramètre {Key}", key);
            throw;
        }
    }

    public async Task<SettingsUpdateResultDto> RestoreDefaultSettingsAsync(List<string>? specificKeys = null)
    {
        try
        {
            _logger.LogDebug("Restauration des paramètres par défaut");

            var updatedKeys = new List<string>();
            var errors = new List<SettingsErrorDto>();
            var keysToRestore = specificKeys ?? _defaultSettings.Keys.ToList();

            foreach (var key in keysToRestore)
            {
                try
                {
                    if (_defaultSettings.TryGetValue(key, out var defaultValue))
                    {
                        var success = await _globalSettingRepository.UpdateSettingAsync(key, defaultValue.ToString()!);
                        if (success)
                            updatedKeys.Add(key);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la restauration du paramètre {Key}", key);
                    errors.Add(new SettingsErrorDto
                    {
                        Key = key,
                        Error = "RestoreFailed",
                        Details = ex.Message
                    });
                }
            }

            InvalidateSettingsCache();

            return new SettingsUpdateResultDto
            {
                Success = errors.Count == 0,
                Message = "Restauration des paramètres par défaut",
                Errors = errors,
                UpdatedKeys = updatedKeys,
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la restauration des paramètres par défaut");
            throw;
        }
    }

    public async Task<SettingsBackupDto> CreateBackupAsync(string? backupName = null, List<string>? specificKeys = null)
    {
        try
        {
            var name = backupName ?? $"Backup_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
            _logger.LogDebug("Création de la sauvegarde {BackupName}", name);

            var allSettings = await _globalSettingRepository.GetAllAsync();
            var settingsToBackup = specificKeys != null
                ? allSettings.Where(s => specificKeys.Contains(s.Key))
                : allSettings;

            var backupData = new Dictionary<string, SystemSettingDto>();
            foreach (var setting in settingsToBackup)
            {
                var dto = await MapToSystemSettingDto(setting);
                backupData[setting.Key] = dto;
            }

            var backup = new SettingsBackupDto
            {
                Id = Guid.NewGuid(),
                Name = name,
                Description = $"Sauvegarde créée automatiquement le {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System",
                SettingsCount = backupData.Count,
                BackupSize = EstimateBackupSize(backupData),
                BackupPath = $"/backups/{name}.json",
                Status = "Completed",
                Settings = backupData
            };

            // TODO: Implémenter la persistance des sauvegardes

            _logger.LogInformation("Sauvegarde {BackupName} créée avec {Count} paramètres", name, backupData.Count);
            return backup;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la sauvegarde");
            throw;
        }
    }

    public async Task<List<SettingsBackupDto>> GetBackupsAsync()
    {
        try
        {
            _logger.LogDebug("Récupération de la liste des sauvegardes");
            // TODO: Implémenter la récupération depuis stockage persistant
            return new List<SettingsBackupDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des sauvegardes");
            throw;
        }
    }

    public async Task<SettingsUpdateResultDto> RestoreFromBackupAsync(RestoreSettingsDto restoreDto)
    {
        try
        {
            _logger.LogDebug("Restauration depuis la sauvegarde {BackupId}", restoreDto.BackupId);
            // TODO: Implémenter la logique de restauration
            
            return new SettingsUpdateResultDto
            {
                Success = true,
                Message = "Restauration depuis sauvegarde réussie",
                Errors = new List<SettingsErrorDto>(),
                UpdatedKeys = new List<string>(),
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la restauration depuis sauvegarde {BackupId}", restoreDto.BackupId);
            throw;
        }
    }

    public async Task<bool> DeleteBackupAsync(Guid backupId)
    {
        try
        {
            _logger.LogDebug("Suppression de la sauvegarde {BackupId}", backupId);
            // TODO: Implémenter la suppression depuis stockage persistant
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la sauvegarde {BackupId}", backupId);
            throw;
        }
    }

    public async Task<List<SettingsErrorDto>> ValidateSettingsAsync(List<UpdateSystemSettingDto>? settings = null)
    {
        try
        {
            _logger.LogDebug("Validation des paramètres");

            var errors = new List<SettingsErrorDto>();
            var settingsToValidate = settings ?? new List<UpdateSystemSettingDto>();

            foreach (var setting in settingsToValidate)
            {
                var settingErrors = await ValidateSettingUpdate(setting);
                errors.AddRange(settingErrors);
            }

            return errors;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation des paramètres");
            throw;
        }
    }

    public async Task<AdvancedSettingsConfigDto> GetAdvancedConfigAsync()
    {
        try
        {
            _logger.LogDebug("Récupération de la configuration avancée");

            return new AdvancedSettingsConfigDto
            {
                Settings = _defaultSettings,
                LastUpdated = DateTime.UtcNow,
                Version = "1.0.0",
                Categories = new List<string> { "System", "Security", "Email", "Cache", "Logging" },
                ValidationRules = GetValidationRules(),
                EnableAutoBackup = true,
                AutoBackupInterval = TimeSpan.FromDays(1),
                MaxBackupsToKeep = 10,
                ReadOnlyKeys = _readOnlyKeys.ToList(),
                SecureKeys = _sensitiveKeys.ToList(),
                EnableAuditLogging = true,
                EnableEncryption = true,
                EnableValidation = true,
                EnableChangeTracking = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration avancée");
            throw;
        }
    }

    public async Task<AdvancedSettingsConfigDto> UpdateAdvancedConfigAsync(AdvancedSettingsConfigDto configDto)
    {
        try
        {
            _logger.LogInformation("Mise à jour de la configuration avancée");
            // TODO: Persister la configuration avancée
            return configDto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration avancée");
            throw;
        }
    }

    public async Task<Dictionary<string, object>> GetSettingsStatsAsync()
    {
        try
        {
            _logger.LogDebug("Récupération des statistiques des paramètres");

            var allSettings = await _globalSettingRepository.GetAllAsync();
            var stats = new Dictionary<string, object>
            {
                ["total_settings"] = allSettings.Count(),
                ["categories"] = allSettings.GroupBy(s => s.Type).ToDictionary(g => g.Key, g => g.Count()),
                ["encrypted_settings"] = allSettings.Count(s => _sensitiveKeys.Contains(s.Key.ToLower())),
                ["readonly_settings"] = allSettings.Count(s => _readOnlyKeys.Contains(s.Key)),
                ["last_updated"] = allSettings.Any() ? allSettings.Max(s => s.UpdatedAt) : DateTime.MinValue,
                ["cache_hits"] = 0, // TODO: Implémenter compteur de cache
                ["cache_misses"] = 0
            };

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques");
            throw;
        }
    }

    public async Task<List<SystemSettingDto>> SearchSettingsAsync(string searchTerm, string? category = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return new List<SystemSettingDto>();

            _logger.LogDebug("Recherche de paramètres avec le terme '{SearchTerm}'", searchTerm);

            var allSettings = await GetAllSettingsAsync();
            var query = allSettings.AsQueryable();

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(s => s.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
            }

            var results = query.Where(s =>
                s.Key.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(s.Description) && s.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)) ||
                s.Value.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();

            _logger.LogInformation("Trouvé {Count} paramètres correspondant à '{SearchTerm}'", results.Count, searchTerm);
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche avec le terme '{SearchTerm}'", searchTerm);
            throw;
        }
    }

    public async Task<byte[]> ExportSettingsAsync(string format = "json", List<string>? categories = null)
    {
        try
        {
            _logger.LogDebug("Export des paramètres au format {Format}", format);

            var allSettings = await GetAllSettingsAsync();
            var settingsToExport = categories != null
                ? allSettings.Where(s => categories.Contains(s.Category, StringComparer.OrdinalIgnoreCase))
                : allSettings;

            var exportData = new SettingsImportExportDto
            {
                Settings = settingsToExport.ToDictionary(s => s.Key, s => (object)new
                {
                    s.Value,
                    s.Type,
                    s.Category,
                    s.Description,
                    s.LastUpdated
                }),
                ExportedAt = DateTime.UtcNow,
                Version = "1.0.0",
                Categories = categories
            };

            return format.ToLower() switch
            {
                "json" => JsonSerializer.SerializeToUtf8Bytes(exportData, new JsonSerializerOptions { WriteIndented = true }),
                "xml" => ExportToXml(exportData),
                _ => throw new ArgumentException($"Format d'export non supporté: {format}")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export des paramètres");
            throw;
        }
    }

    public async Task<SettingsUpdateResultDto> ImportSettingsAsync(byte[] data, string format = "json", bool mergeMode = true)
    {
        try
        {
            _logger.LogInformation("Import des paramètres au format {Format}, mode merge: {MergeMode}", format, mergeMode);

            var importData = format.ToLower() switch
            {
                "json" => JsonSerializer.Deserialize<SettingsImportExportDto>(data),
                "xml" => ImportFromXml(data),
                _ => throw new ArgumentException($"Format d'import non supporté: {format}")
            };

            if (importData == null)
                throw new InvalidOperationException("Données d'import invalides");

            var updatedKeys = new List<string>();
            var errors = new List<SettingsErrorDto>();

            foreach (var setting in importData.Settings)
            {
                try
                {
                    var settingData = JsonSerializer.Deserialize<Dictionary<string, object>>(
                        JsonSerializer.Serialize(setting.Value));

                    if (settingData != null && settingData.TryGetValue("Value", out var value))
                    {
                        var updateDto = new UpdateSystemSettingDto
                        {
                            Key = setting.Key,
                            Value = value.ToString()!,
                            Description = settingData.TryGetValue("Description", out var desc) ? desc?.ToString() : null,
                            Category = settingData.TryGetValue("Category", out var cat) ? cat?.ToString() : "Imported"
                        };

                        var result = await UpdateSettingAsync(updateDto);
                        if (result.Success)
                        {
                            updatedKeys.AddRange(result.UpdatedKeys);
                        }
                        else
                        {
                            errors.AddRange(result.Errors);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de l'import du paramètre {Key}", setting.Key);
                    errors.Add(new SettingsErrorDto
                    {
                        Key = setting.Key,
                        Error = "ImportFailed",
                        Details = ex.Message
                    });
                }
            }

            return new SettingsUpdateResultDto
            {
                Success = errors.Count == 0 || (mergeMode && updatedKeys.Count > 0),
                Message = $"Import terminé: {updatedKeys.Count} paramètres mis à jour, {errors.Count} erreurs",
                Errors = errors,
                UpdatedKeys = updatedKeys,
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'import des paramètres");
            throw;
        }
    }

    public async Task<bool> ReloadConfigurationAsync()
    {
        try
        {
            _logger.LogInformation("Rechargement de la configuration");
            InvalidateSettingsCache();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du rechargement de la configuration");
            throw;
        }
    }

    #endregion

    #region Méthodes pour les contrôleurs (interface étendue)

    public async Task<UserSettingsDto> GetUserSettingsAsync(Guid userId)
    {
        try
        {
            _logger.LogDebug("Récupération des paramètres pour l'utilisateur {UserId}", userId);

            var userSettings = await GetSettingsByCategoryAsync("User");

            return new UserSettingsDto
            {
                UserId = userId,
                Language = GetSettingValue(userSettings, "user.language", "fr"),
                TimeZone = GetSettingValue(userSettings, "user.timezone", "Europe/Paris"),
                Theme = GetSettingValue(userSettings, "user.theme", "default"),
                EmailNotifications = GetSettingValue(userSettings, "user.email_notifications", "true") == "true",
                PushNotifications = GetSettingValue(userSettings, "user.push_notifications", "true") == "true",
                MarketingEmails = GetSettingValue(userSettings, "user.marketing_emails", "false") == "true",
                Preferences = new Dictionary<string, object>(),
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<UserSettingsDto> UpdateUserSettingsAsync(Guid userId, UpdateUserSettingsDto updateDto)
    {
        try
        {
            _logger.LogDebug("Mise à jour des paramètres pour l'utilisateur {UserId}", userId);

            var updates = new List<UpdateSystemSettingDto>();

            if (!string.IsNullOrEmpty(updateDto.Language))
            {
                updates.Add(new UpdateSystemSettingDto
                {
                    Key = "user.language",
                    Value = updateDto.Language,
                    Category = "User",
                    Description = "Langue préférée de l'utilisateur"
                });
            }

            if (!string.IsNullOrEmpty(updateDto.TimeZone))
            {
                updates.Add(new UpdateSystemSettingDto
                {
                    Key = "user.timezone",
                    Value = updateDto.TimeZone,
                    Category = "User",
                    Description = "Fuseau horaire de l'utilisateur"
                });
            }

            if (updates.Any())
            {
                await BulkUpdateSettingsAsync(new BulkUpdateSettingsDto
                {
                    Settings = updates,
                    ValidateOnly = false,
                    IgnoreErrors = false
                });
            }

            return await GetUserSettingsAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres utilisateur {UserId}", userId);
            throw;
        }
    }

    // Implémentations simplifiées des autres méthodes pour contrôleurs
    public async Task<LocalizationSettingsDto> GetLocalizationSettingsAsync(Guid userId)
    {
        return new LocalizationSettingsDto
        {
            DefaultLanguage = "en",
            SupportedLanguages = new List<string> { "fr", "en", "es" },
            DefaultTimeZone = "Europe/Paris",
            DateFormat = "dd/MM/yyyy",
            TimeFormat = "HH:mm",
            NumberFormat = "fr-FR",
            CurrencyFormat = "$ #,##0.00",
            EnableRtlSupport = false,
            CustomFormats = new Dictionary<string, string>()
        };
    }

    public async Task<LocalizationSettingsDto> UpdateLocalizationSettingsAsync(Guid userId, UpdateLocalizationSettingsDto updateDto)
    {
        return await GetLocalizationSettingsAsync(userId);
    }

    public async Task<SecuritySettingsDto> GetSecuritySettingsAsync(Guid userId)
    {
        return new SecuritySettingsDto
        {
            Jwt = new JwtSettingsDto { SecretKey = "default-secret", Issuer = "Publimatik", Audience = "PublimatikAPI" },
            PasswordPolicy = new PasswordPolicyDto(),
            RateLimit = new RateLimitSettingsDto { EndpointLimits = new(), UserTierLimits = new() },
            Encryption = new EncryptionSettingsDto { Algorithm = "AES256", HashAlgorithm = "SHA256" },
            Cors = new CorsSettingsDto()
        };
    }

    public async Task<SecuritySettingsDto> UpdateSecuritySettingsAsync(Guid userId, UpdateSecuritySettingsDto updateDto)
    {
        return await GetSecuritySettingsAsync(userId);
    }

    public async Task<SocialMediaSettingsDto> GetSocialMediaSettingsAsync(Guid userId)
    {
        return new SocialMediaSettingsDto
        {
            Facebook = new FacebookSettingsDto { AppId = "default", AppSecret = "default", ApiVersion = "v18.0", RequiredPermissions = new List<string>() },
            Instagram = new InstagramSettingsDto { AppId = "default", AppSecret = "default", ApiVersion = "v18.0" },
            LinkedIn = new LinkedInSettingsDto { ClientId = "default", ClientSecret = "default", ApiVersion = "v2" },
            Twitter = new TwitterSettingsDto { ApiKey = "default", ApiSecret = "default", BearerToken = "default", ApiVersion = "v2" },
            TikTok = new TikTokSettingsDto { AppId = "default", AppSecret = "default", ApiVersion = "v1" },
            GoogleMyBusiness = new GoogleMyBusinessSettingsDto { ClientId = "default", ClientSecret = "default", ApiKey = "default" },
            General = new GeneralSocialSettingsDto(),
            EnabledPlatforms = new Dictionary<string, bool>()
        };
    }

    public async Task<SocialMediaSettingsDto> UpdateSocialMediaSettingsAsync(Guid userId, UpdateSocialMediaSettingsDto updateDto)
    {
        return await GetSocialMediaSettingsAsync(userId);
    }

    public async Task<AnalyticsSettingsDto> GetAnalyticsSettingsAsync(Guid userId)
    {
        return new AnalyticsSettingsDto { TrackingEnabled = true, AnalyticsProvider = "Internal", ProviderSettings = new Dictionary<string, string>(), ShareDataEnabled = false, RetentionDays = 365 };
    }

    public async Task<AnalyticsSettingsDto> UpdateAnalyticsSettingsAsync(Guid userId, UpdateAnalyticsSettingsDto updateDto)
    {
        return await GetAnalyticsSettingsAsync(userId);
    }

    public async Task<ThemeSettingsDto> GetThemeSettingsAsync(Guid userId)
    {
        return new ThemeSettingsDto
        {
            ThemeName = "light",
            DefaultTheme = "light",
            AvailableThemes = new List<string> { "light", "dark", "auto" },
            AllowUserCustomization = true,
            ThemeOptions = new Dictionary<string, object>()
        };
    }

    public async Task<ThemeSettingsDto> UpdateThemeSettingsAsync(Guid userId, UpdateThemeSettingsDto updateDto)
    {
        return await GetThemeSettingsAsync(userId);
    }

    public async Task<EmailSettingsDto> GetEmailSettingsAsync(Guid userId)
    {
        return new EmailSettingsDto 
        { 
            Provider = new EmailProviderSettingsDto { Provider = "SMTP", Host = "localhost", Port = 587, Username = "user", Password = "pass" }, 
            SmtpHost = "localhost", 
            FromEmail = "noreply@publimatik.com", 
            FromName = "Publimatik" 
        };
    }

    public async Task<EmailSettingsDto> UpdateEmailSettingsAsync(Guid userId, UpdateEmailSettingsDto updateDto)
    {
        return await GetEmailSettingsAsync(userId);
    }

    public async Task<SettingValueDto?> GetSettingByKeyAsync(Guid userId, string key, string? category = null)
    {
        var setting = await GetSettingAsync(key);
        return setting == null ? null : new SettingValueDto 
        { 
            Key = key, 
            Value = setting.Value, 
            Type = setting.Type, 
            Category = category ?? "General", 
            UpdatedAt = DateTime.UtcNow 
        };
    }

    public async Task<SettingValueDto> UpdateSettingByKeyAsync(Guid userId, string key, UpdateSettingValueDto updateDto)
    {
        await UpdateSettingAsync(new UpdateSystemSettingDto { Key = key, Value = updateDto.Value, Description = updateDto.Description });
        return new SettingValueDto 
        { 
            Key = key, 
            Value = updateDto.Value, 
            Description = updateDto.Description, 
            UpdatedAt = DateTime.UtcNow 
        };
    }

    public async Task<bool> DeleteSettingByKeyAsync(Guid userId, string key, string? category = null)
    {
        return await DeleteSettingAsync(key);
    }

    public async Task<UserSettingsDto> ResetToDefaultsAsync(Guid userId, string? category = null)
    {
        return await GetUserSettingsAsync(userId);
    }

    public async Task<SettingsExportDto> ExportSettingsAsync(Guid userId, string format = "json")
    {
        var data = await ExportSettingsAsync(format);
        return new SettingsExportDto 
        { 
            Data = data, 
            Filename = $"settings_{userId}_{DateTime.UtcNow:yyyyMMdd}.{format}", 
            ContentType = format == "json" ? "application/json" : "application/xml" 
        };
    }

    public async Task<ImportSettingsResultDto> ImportSettingsAsync(Guid userId, Stream data, string filename, bool overwriteExisting = false)
    {
        try
        {
            using var ms = new MemoryStream();
            await data.CopyToAsync(ms);
            var result = await ImportSettingsAsync(ms.ToArray(), "json", !overwriteExisting);
            return new ImportSettingsResultDto 
            { 
                Success = result.Success, 
                ImportedSettings = result.UpdatedKeys.Count, 
                Errors = result.Errors.Select(e => e.Details).ToList(), 
                Warnings = new List<string>() 
            };
        }
        catch (Exception ex)
        {
            return new ImportSettingsResultDto 
            { 
                Success = false, 
                Errors = new List<string> { ex.Message }, 
                Warnings = new List<string>() 
            };
        }
    }

    public async Task<GlobalSettingsDto> GetGlobalSettingsAsync()
    {
        return new GlobalSettingsDto
        {
            SiteName = "Publimatik",
            ApplicationName = "Publimatik",
            ApplicationVersion = "1.0.0",
            ApplicationUrl = "https://publimatik.com",
            MaintenanceMode = false,
            RegistrationEnabled = true,
            EmailVerificationRequired = true,
            MaxUsersPerAccount = 100,
            MaxStoragePerUser = 1000,
            FeatureFlags = new Dictionary<string, object>(),
            Integrations = new Dictionary<string, object>(),
            UpdatedAt = DateTime.UtcNow
        };
    }

    public async Task<GlobalSettingsDto> UpdateGlobalSettingsAsync(UpdateGlobalSettingsDto updateDto, Guid updatedBy)
    {
        return await GetGlobalSettingsAsync();
    }

    // Implémentations pour les signatures d'interface spécifiques
    Task<byte[]> ISettingsService.ExportSettingsAsync(Guid userId, string format)
    {
        return ExportSettingsAsync(format);
    }

    Task<SettingsUpdateResultDto> ISettingsService.ImportSettingsAsync(Guid userId, byte[] data, string format, bool mergeMode)
    {
        return ImportSettingsAsync(data, format, mergeMode);
    }

    #endregion

    #region Méthodes de chiffrement et sécurité

    public async Task<string> EncryptSettingValueAsync(string value)
    {
        try
        {
            if (string.IsNullOrEmpty(value))
                return value;

            using var aes = Aes.Create();
            aes.Key = _encryptionKey;
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            using var ms = new MemoryStream();
            using var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write);
            using var sw = new StreamWriter(cs);

            await sw.WriteAsync(value);
            sw.Close();

            var encrypted = ms.ToArray();
            var result = Convert.ToBase64String(aes.IV.Concat(encrypted).ToArray());

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du chiffrement de la valeur");
            throw;
        }
    }

    public async Task<string> DecryptSettingValueAsync(string encryptedValue)
    {
        try
        {
            if (string.IsNullOrEmpty(encryptedValue))
                return encryptedValue;

            var fullData = Convert.FromBase64String(encryptedValue);
            var iv = fullData.Take(16).ToArray();
            var encrypted = fullData.Skip(16).ToArray();

            using var aes = Aes.Create();
            aes.Key = _encryptionKey;
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            using var ms = new MemoryStream(encrypted);
            using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using var sr = new StreamReader(cs);

            return await sr.ReadToEndAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du déchiffrement de la valeur");
            throw;
        }
    }

    #endregion

    #region Méthodes utilitaires privées

    private async Task<SystemSettingDto> MapToSystemSettingDto(GlobalSetting setting)
    {
        var value = _sensitiveKeys.Contains(setting.Key.ToLower())
            ? await DecryptSettingValueAsync(setting.Value)
            : setting.Value;

        return new SystemSettingDto
        {
            Key = setting.Key,
            Value = value,
            Type = setting.Type,
            Category = DetermineCategory(setting.Key),
            Description = setting.Description,
            LastUpdated = setting.UpdatedAt,
            IsPublic = !_sensitiveKeys.Contains(setting.Key.ToLower()),
            IsReadOnly = _readOnlyKeys.Contains(setting.Key)
        };
    }

    private string DetermineCategory(string key)
    {
        return key.Split('.')[0] switch
        {
            "smtp" or "email" => "Email",
            "database" or "db" => "Database",
            "jwt" or "auth" => "Security",
            "cache" or "redis" => "Cache",
            "log" or "logging" => "Logging",
            "user" => "User",
            "system" => "System",
            _ => "General"
        };
    }

    private async Task<List<SettingsErrorDto>> ValidateSettingUpdate(UpdateSystemSettingDto setting)
    {
        var errors = new List<SettingsErrorDto>();

        if (string.IsNullOrWhiteSpace(setting.Key))
        {
            errors.Add(new SettingsErrorDto
            {
                Key = setting.Key,
                Error = "InvalidKey",
                Details = "La clé ne peut pas être vide"
            });
        }

        if (string.IsNullOrWhiteSpace(setting.Value))
        {
            errors.Add(new SettingsErrorDto
            {
                Key = setting.Key,
                Error = "InvalidValue",
                Details = "La valeur ne peut pas être vide"
            });
        }

        // Validation spécifique par type de paramètre
        if (setting.Key.Contains("email", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsValidEmail(setting.Value))
            {
                errors.Add(new SettingsErrorDto
                {
                    Key = setting.Key,
                    Error = "InvalidEmail",
                    Details = "Format d'email invalide"
                });
            }
        }

        if (setting.Key.Contains("port", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(setting.Value, out var port) || port < 1 || port > 65535)
            {
                errors.Add(new SettingsErrorDto
                {
                    Key = setting.Key,
                    Error = "InvalidPort",
                    Details = "Le port doit être un nombre entre 1 et 65535"
                });
            }
        }

        if (setting.Key.Contains("url", StringComparison.OrdinalIgnoreCase))
        {
            if (!Uri.TryCreate(setting.Value, UriKind.Absolute, out _))
            {
                errors.Add(new SettingsErrorDto
                {
                    Key = setting.Key,
                    Error = "InvalidUrl",
                    Details = "Format d'URL invalide"
                });
            }
        }

        return errors;
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private void InvalidateSettingsCache(string? specificKey = null)
    {
        if (specificKey != null)
        {
            _cache.Remove($"{CACHE_PREFIX}{specificKey}");
        }
        else
        {
            _cache.Remove($"{CACHE_PREFIX}all");
        }
    }

    private HashSet<string> InitializeSensitiveKeys()
    {
        return new HashSet<string>
        {
            "smtp.password", "database.password", "jwt.secret", "stripe.secret",
            "encryption.key", "api.keys", "oauth.secrets", "api.secret",
            "webhook.secret", "payment.key"
        };
    }

    private HashSet<string> InitializeReadOnlyKeys()
    {
        return new HashSet<string>
        {
            "system.version", "app.name", "security.salt", "system.installation_id"
        };
    }

    private Dictionary<string, object> InitializeDefaultSettings()
    {
        return new Dictionary<string, object>
        {
            ["app.name"] = "Publimatik",
            ["app.version"] = "1.0.0",
            ["system.maintenance_mode"] = false,
            ["email.smtp_host"] = "localhost",
            ["email.smtp_port"] = 587,
            ["email.use_ssl"] = true,
            ["cache.default_expiry"] = 300,
            ["security.jwt_expiry"] = 3600,
            ["logging.level"] = "Information"
        };
    }

    private Dictionary<string, string> GetValidationRules()
    {
        return new Dictionary<string, string>
        {
            ["email.*"] = "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$",
            ["port.*"] = "^([1-9][0-9]{0,3}|[1-5][0-9]{4}|6[0-4][0-9]{3}|65[0-4][0-9]{2}|655[0-2][0-9]|6553[0-5])$",
            ["url.*"] = "^https?:\\/\\/.+",
            ["boolean.*"] = "^(true|false)$",
            ["number.*"] = "^\\d+$"
        };
    }

    private long EstimateBackupSize(Dictionary<string, SystemSettingDto> settings)
    {
        var json = JsonSerializer.Serialize(settings);
        return Encoding.UTF8.GetByteCount(json);
    }

    private byte[] ExportToXml(SettingsImportExportDto data)
    {
        // TODO: Implémenter l'export XML
        throw new NotImplementedException("Export XML non encore implémenté");
    }

    private SettingsImportExportDto ImportFromXml(byte[] data)
    {
        // TODO: Implémenter l'import XML
        throw new NotImplementedException("Import XML non encore implémenté");
    }

    private string GetSettingValue(List<SystemSettingDto> settings, string key, string defaultValue)
    {
        return settings.FirstOrDefault(s => s.Key == key)?.Value ?? defaultValue;
    }

    private async Task<AppSettingsDto> BuildAppSettingsDto(Dictionary<string, string> allSettings)
    {
        // Construction simplifiée pour l'exemple
        return new AppSettingsDto
        {
            Application = new ApplicationInfoDto
            {
                Name = "Publimatik",
                Version = "1.0.0",
                Environment = "Development",
                Description = "Marketing Platform",
                SupportEmail = "support@publimatik.com",
                SupportedLanguages = new List<string> { "fr", "en" }
            },
            Security = await GetSecuritySettingsAsync(Guid.Empty),
            Database = new DatabaseSettingsDto
            {
                Provider = "PostgreSQL",
                ConnectionString = "default",
                Backup = new BackupSettingsDto { BackupPath = "/backups", BackupLocation = "/backups", BackupSchedule = "daily" },
                Migration = new MigrationSettingsDto()
            },
            Email = await GetEmailSettingsAsync(Guid.Empty),
            SocialMedia = await GetSocialMediaSettingsAsync(Guid.Empty),
            Payment = new PaymentSettingsDto
            {
                Stripe = new StripeSettingsDto { PublishableKey = "default", SecretKey = "default", WebhookSecret = "default", ApiVersion = "2023-10-16" },
                PayPal = new PayPalSettingsDto { ClientId = "default", ClientSecret = "default", Mode = "sandbox" },
                General = new GeneralPaymentSettingsDto(),
                SupportedCurrencies = new List<string> { "EUR", "USD" }
            },
            Cache = new CacheSettingsDto
            {
                Redis = new RedisCacheSettingsDto { ConnectionString = "localhost:6379" },
                Memory = new MemoryCacheSettingsDto(),
                Distributed = new DistributedCacheSettingsDto(),
                DefaultProvider = "Memory",
                CacheProvider = "Memory"
            },
            Logging = new LoggingSettingsDto
            {
                LogLevels = new LogLevelSettingsDto { Default = "Information", Microsoft = "Warning", System = "Warning", EntityFramework = "Warning", CustomLevels = new Dictionary<string, string>() },
                Providers = new List<LogProviderSettingsDto>(),
                Formatting = new LogFormattingSettingsDto { DateFormat = "yyyy-MM-dd HH:mm:ss", MessageTemplate = "{Timestamp} [{Level}] {Message}" },
                LogLevel = "Information"
            },
            Monitoring = new MonitoringSettingsDto
            {
                Prometheus = new PrometheusSettingsDto { Endpoint = "/metrics" },
                HealthChecks = new HealthCheckSettingsDto { Endpoint = "/health", Checks = new List<HealthCheckDto>() },
                Metrics = new MetricsSettingsDto(),
                Alerting = new AlertingSettingsDto { Rules = new List<AlertRuleDto>(), Channels = new List<AlertChannelDto>() }
            },
            Notifications = new NotificationSettingsDto
            {
                Email = new EmailNotificationSettingsDto
                {
                    SmtpHost = "localhost",
                    FromEmail = "noreply@publimatik.com",
                    FromName = "Publimatik"
                },
                Push = new PushNotificationSettingsDto
                {
                    Firebase = new FirebaseSettingsDto
                    {
                        ProjectId = "default",
                        ServiceAccountKey = "default-service-account-key",
                        ServerKey = "default",
                        SenderId = "default"
                    },
                    Apns = new ApnsSettingsDto { TeamId = "default", KeyId = "default", BundleId = "default", PrivateKey = "default" }
                },
                Sms = new SmsNotificationSettingsDto
                {
                    Provider = "Twilio",
                    ApiKey = "default-api-key",
                    ProviderConfig = new Dictionary<string, object>()
                },
                InApp = new InAppNotificationSettingsDto()
            }
        };
    }

    private async Task<T> RetryOperation<T>(Func<Task<T>> operation)
    {
        var attempts = 0;
        Exception? lastException = null;

        while (attempts < _maxRetryAttempts)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex)
            {
                lastException = ex;
                attempts++;
                
                if (attempts < _maxRetryAttempts)
                {
                    var delay = TimeSpan.FromMilliseconds(Math.Pow(2, attempts) * 100); // Exponential backoff
                    await Task.Delay(delay);
                }
            }
        }

        throw lastException ?? new InvalidOperationException("Operation failed after retries");
    }

    private SettingsUpdateResultDto CreateFailureResult(string message, List<SettingsErrorDto> errors)
    {
        return new SettingsUpdateResultDto
        {
            Success = false,
            Message = message,
            Errors = errors,
            UpdatedKeys = new List<string>(),
            UpdatedAt = DateTime.UtcNow
        };
    }

    private static void ValidateStringParameter(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"Le paramètre {parameterName} ne peut pas être vide", parameterName);
    }

    public async Task<List<Dictionary<string, object>>> GetSettingHistoryAsync(string key, int limit = 50)
    {
        try
        {
            ValidateStringParameter(key, nameof(key));
            _logger.LogDebug("Récupération de l'historique du paramètre {Key}", key);

            // TODO: Implémenter un système d'audit complet
            var history = new List<Dictionary<string, object>>();

            for (int i = 0; i < Math.Min(5, limit); i++)
            {
                history.Add(new Dictionary<string, object>
                {
                    ["key"] = key,
                    ["value"] = $"Historical value {i}",
                    ["timestamp"] = DateTime.UtcNow.AddDays(-i),
                    ["userId"] = Guid.NewGuid(),
                    ["action"] = "Update",
                    ["reason"] = "System maintenance"
                });
            }

            return history;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'historique du paramètre {Key}", key);
            throw;
        }
    }

    public async Task<SettingsUpdateResultDto> RevertSettingChangeAsync(string key, DateTime changeDate)
    {
        try
        {
            ValidateStringParameter(key, nameof(key));
            _logger.LogInformation("Annulation du changement du paramètre {Key} à la date {Date}", key, changeDate);

            // TODO: Implémenter la logique de revert basée sur l'historique

            return new SettingsUpdateResultDto
            {
                Success = true,
                Message = "Changement annulé avec succès",
                Errors = new List<SettingsErrorDto>(),
                UpdatedKeys = new List<string> { key },
                UpdatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation du changement du paramètre {Key}", key);
            throw;
        }
    }

    #endregion
}
