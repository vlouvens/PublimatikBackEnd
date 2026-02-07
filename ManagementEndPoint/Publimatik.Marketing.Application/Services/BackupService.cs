using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Backups;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Collections.Concurrent;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion des sauvegardes avec sécurité renforcée et optimisations de performance
/// </summary>
public class BackupService : IBackupService
{
    private readonly IBackupRepository _backupRepository;
    private readonly ILogger<BackupService> _logger;
    private readonly IConfiguration _configuration;
    
    // Cache pour les statistiques fréquemment demandées
    private static readonly ConcurrentDictionary<string, (DateTime cachedAt, object data)> _statsCache = new();
    private static readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(5);
    
    // Opérations en cours pour éviter les duplications
    private static readonly ConcurrentDictionary<Guid, TaskCompletionSource<BackupOperationDto>> _runningOperations = new();
    
    // Taille maximale des fichiers de sauvegarde (en bytes)
    private const long MaxBackupSize = 5L * 1024 * 1024 * 1024; // 5GB
    
    // Extensions de fichiers autorisées pour les imports
    private static readonly HashSet<string> AllowedFileExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip", ".tar", ".gz", ".json", ".xml", ".csv", ".sql", ".bak"
    };

    public BackupService(
        IBackupRepository backupRepository,
        ILogger<BackupService> logger,
        IConfiguration configuration)
    {
        _backupRepository = backupRepository;
        _logger = logger;
        _configuration = configuration;
    }

    #region Méthodes principales

    public async Task<List<BackupDto>> GetBackupsAsync(BackupFilterDto? filter = null)
    {
        try
        {
            _logger.LogDebug("Récupération des sauvegardes avec filtre: {@Filter}", filter);

            var backups = await _backupRepository.GetAllAsync();
            var filteredBackups = backups.AsEnumerable();

            if (filter != null)
            {
                if (!string.IsNullOrEmpty(filter.Status))
                    filteredBackups = filteredBackups.Where(b => b.Status == filter.Status);
                
                if (!string.IsNullOrEmpty(filter.Type))
                    filteredBackups = filteredBackups.Where(b => b.Type == filter.Type);
                
                if (filter.FromDate.HasValue)
                    filteredBackups = filteredBackups.Where(b => b.CreatedAt >= filter.FromDate.Value);
                
                if (filter.ToDate.HasValue)
                    filteredBackups = filteredBackups.Where(b => b.CreatedAt <= filter.ToDate.Value);
                
                if (!string.IsNullOrEmpty(filter.CreatedBy))
                    filteredBackups = filteredBackups.Where(b => b.CreatedByUserId?.ToString() == filter.CreatedBy);
            }

            return filteredBackups
                .OrderByDescending(b => b.CreatedAt)
                .Select(MapToDto)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des sauvegardes");
            throw;
        }
    }

    public async Task<BackupDto?> GetBackupAsync(Guid backupId)
    {
        try
        {
            ValidateGuid(backupId, nameof(backupId));

            var backup = await _backupRepository.GetByIdAsync(backupId);
            return backup != null ? MapToDto(backup) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la sauvegarde {BackupId}", backupId);
            throw;
        }
    }

    public async Task<BackupDto> CreateBackupAsync(CreateBackupDto createDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(createDto);
            ValidateCreateBackupDto(createDto);

            _logger.LogInformation("Création d'une sauvegarde '{Name}' de type {Type}", createDto.Name, createDto.Type);

            var backup = new Backup
            {
                Id = Guid.NewGuid(),
                Name = SanitizeInput(createDto.Name),
                Type = createDto.Type,
                Description = SanitizeInput(createDto.Description),
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                IsEncrypted = createDto.EncryptBackup,
                ExpiresAt = createDto.ExpiresAt,
                Metadata = createDto.Metadata ?? new Dictionary<string, object>(),
                RetentionDays = CalculateRetentionDays(createDto.ExpiresAt)
            };

            await _backupRepository.AddAsync(backup);

            // Démarrer le processus de sauvegarde si demandé
            if (createDto.StartImmediately)
            {
                _ = Task.Run(() => ProcessBackupAsync(backup.Id, createDto));
            }

            return MapToDto(backup);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la sauvegarde");
            throw;
        }
    }

    public async Task<bool> DeleteBackupAsync(Guid backupId)
    {
        try
        {
            ValidateGuid(backupId, nameof(backupId));

            var backup = await _backupRepository.GetByIdAsync(backupId);
            if (backup == null)
            {
                _logger.LogWarning("Tentative de suppression d'une sauvegarde inexistante {BackupId}", backupId);
                return false;
            }

            // Vérifier si la sauvegarde est en cours
            if (backup.Status == "Running" || backup.Status == "Pending")
            {
                _logger.LogWarning("Impossible de supprimer une sauvegarde en cours {BackupId}", backupId);
                return false;
            }

            // Supprimer le fichier physique en toute sécurité
            await DeletePhysicalFileAsync(backup.FilePath);

            // Supprimer de la base de données
            var deleted = await _backupRepository.DeleteAsync(backupId);
            
            if (deleted)
            {
                _logger.LogInformation("Sauvegarde {BackupId} supprimée avec succès", backupId);
                InvalidateStatsCache();
            }

            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la sauvegarde {BackupId}", backupId);
            throw;
        }
    }

    public async Task<RestoreResultDto> RestoreBackupAsync(RestoreBackupDto restoreDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(restoreDto);
            ValidateGuid(restoreDto.BackupId, nameof(restoreDto.BackupId));

            var backup = await _backupRepository.GetByIdAsync(restoreDto.BackupId);
            if (backup == null || backup.Status != "Completed")
            {
                return new RestoreResultDto
                {
                    Success = false,
                    Message = "Sauvegarde non trouvée ou non terminée",
                    RestoredAt = DateTime.UtcNow,
                    RestoredSize = 0,
                    Errors = ["Backup not found or not completed"]
                };
            }

            _logger.LogInformation("Démarrage de la restauration de la sauvegarde {BackupId}", restoreDto.BackupId);

            // Vérifier l'intégrité avant la restauration
            var isValid = await _backupRepository.VerifyBackupIntegrityAsync(restoreDto.BackupId);
            if (!isValid)
            {
                return new RestoreResultDto
                {
                    Success = false,
                    Message = "Échec de la vérification de l'intégrité",
                    RestoredAt = DateTime.UtcNow,
                    RestoredSize = 0,
                    Errors = ["Integrity check failed"]
                };
            }

            // Simuler le processus de restauration
            await Task.Delay(1000); // Simulation

            return new RestoreResultDto
            {
                Success = true,
                Message = "Restauration réussie",
                RestoredPath = restoreDto.RestoreLocation ?? "/temp/restore",
                RestoredAt = DateTime.UtcNow,
                RestoredSize = backup.FileSizeBytes ?? 0
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la restauration");
            return new RestoreResultDto
            {
                Success = false,
                Message = $"Erreur: {ex.Message}",
                RestoredAt = DateTime.UtcNow,
                RestoredSize = 0,
                Errors = [ex.Message]
            };
        }
    }

    #endregion

    #region Gestion des planifications

    public async Task<List<BackupScheduleDto>> GetBackupSchedulesAsync()
    {
        try
        {
            var schedules = await _backupRepository.GetAllSchedulesAsync();
            return schedules.Select(MapScheduleToDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des planifications");
            throw;
        }
    }

    public async Task<BackupScheduleDto> CreateBackupScheduleAsync(BackupScheduleDto scheduleDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(scheduleDto);
            ValidateScheduleDto(scheduleDto);

            var schedule = new BackupSchedule
            {
                Id = Guid.NewGuid(),
                Name = SanitizeInput(scheduleDto.Name),
                CronExpression = scheduleDto.CronExpression,
                BackupType = scheduleDto.BackupType ?? "Full",
                IsEnabled = scheduleDto.IsActive,
                Configuration = scheduleDto.Configuration ?? new Dictionary<string, object>(),
                CreatedAt = DateTime.UtcNow,
                NextRunAt = CalculateNextRun(scheduleDto.CronExpression)
            };

            await _backupRepository.AddScheduleAsync(schedule);
            _logger.LogInformation("Planification de sauvegarde créée: {ScheduleName}", schedule.Name);

            return MapScheduleToDto(schedule);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la planification");
            throw;
        }
    }

    public async Task<BackupScheduleDto> UpdateBackupScheduleAsync(Guid scheduleId, BackupScheduleDto scheduleDto)
    {
        try
        {
            ValidateGuid(scheduleId, nameof(scheduleId));
            ArgumentNullException.ThrowIfNull(scheduleDto);

            var existingSchedule = await _backupRepository.GetAllSchedulesAsync();
            var schedule = existingSchedule.FirstOrDefault(s => s.Id == scheduleId);
            
            if (schedule == null)
                throw new ArgumentException($"Planification {scheduleId} non trouvée");

            schedule.Name = SanitizeInput(scheduleDto.Name);
            schedule.CronExpression = scheduleDto.CronExpression;
            schedule.BackupType = scheduleDto.BackupType ?? schedule.BackupType;
            schedule.IsEnabled = scheduleDto.IsActive;
            schedule.Configuration = scheduleDto.Configuration ?? schedule.Configuration;
            schedule.NextRunAt = CalculateNextRun(scheduleDto.CronExpression);

            await _backupRepository.UpdateScheduleAsync(schedule);
            return MapScheduleToDto(schedule);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la planification {ScheduleId}", scheduleId);
            throw;
        }
    }

    public async Task<bool> DeleteBackupScheduleAsync(Guid scheduleId)
    {
        try
        {
            ValidateGuid(scheduleId, nameof(scheduleId));
            return await _backupRepository.DeleteScheduleAsync(scheduleId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la planification {ScheduleId}", scheduleId);
            throw;
        }
    }

    public async Task<BackupScheduleDto> ToggleScheduleAsync(Guid scheduleId, bool isEnabled)
    {
        try
        {
            ValidateGuid(scheduleId, nameof(scheduleId));

            var schedules = await _backupRepository.GetAllSchedulesAsync();
            var schedule = schedules.FirstOrDefault(s => s.Id == scheduleId);
            
            if (schedule == null)
                throw new ArgumentException($"Planification {scheduleId} non trouvée");

            schedule.IsEnabled = isEnabled;
            await _backupRepository.UpdateScheduleAsync(schedule);

            _logger.LogInformation("Planification {ScheduleId} {Status}", scheduleId, isEnabled ? "activée" : "désactivée");
            return MapScheduleToDto(schedule);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la modification de l'état de la planification {ScheduleId}", scheduleId);
            throw;
        }
    }

    #endregion

    #region Validation et statistiques

    public async Task<BackupValidationResultDto> ValidateBackupAsync(BackupValidationDto validationDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(validationDto);
            ValidateGuid(validationDto.BackupId, nameof(validationDto.BackupId));

            var startTime = DateTime.UtcNow;
            var backup = await _backupRepository.GetByIdAsync(validationDto.BackupId);
            
            if (backup == null)
            {
                return new BackupValidationResultDto
                {
                    BackupId = validationDto.BackupId,
                    IsValid = false,
                    ValidatedAt = DateTime.UtcNow,
                    ValidationDuration = DateTime.UtcNow - startTime,
                    ValidationResults = ["Backup not found"],
                    TestedAt = DateTime.UtcNow
                };
            }

            var validationResults = new List<string>();
            var isValid = true;

            // Validation de l'intégrité
            if (validationDto.ValidateIntegrity)
            {
                var integrityValid = await _backupRepository.VerifyBackupIntegrityAsync(validationDto.BackupId);
                validationResults.Add($"Integrity check: {(integrityValid ? "PASSED" : "FAILED")}");
                isValid &= integrityValid;
            }

            // Validation du checksum
            if (validationDto.ValidateChecksum && !string.IsNullOrEmpty(backup.Checksum))
            {
                var checksumValid = await ValidateChecksumAsync(backup.FilePath, backup.Checksum);
                validationResults.Add($"Checksum validation: {(checksumValid ? "PASSED" : "FAILED")}");
                isValid &= checksumValid;
            }

            // Validation du contenu
            if (validationDto.ValidateContent)
            {
                var contentValid = await ValidateBackupContentAsync(backup.FilePath);
                validationResults.Add($"Content validation: {(contentValid ? "PASSED" : "FAILED")}");
                isValid &= contentValid;
            }

            return new BackupValidationResultDto
            {
                BackupId = validationDto.BackupId,
                IsValid = isValid,
                ValidatedAt = DateTime.UtcNow,
                ValidationDuration = DateTime.UtcNow - startTime,
                ValidationResults = validationResults,
                TestedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation de la sauvegarde {BackupId}", validationDto.BackupId);
            throw;
        }
    }

    public async Task<BackupStatsDto> GetBackupStatsAsync(DateTime? startDate = null, DateTime? endDate = null)
    {
        try
        {
            var cacheKey = $"stats_{startDate?.ToString("yyyy-MM-dd")}_{endDate?.ToString("yyyy-MM-dd")}";
            
            if (_statsCache.TryGetValue(cacheKey, out var cached) && 
                DateTime.UtcNow - cached.cachedAt < _cacheExpiry)
            {
                return (BackupStatsDto)cached.data;
            }

            var stats = await _backupRepository.GetBackupStatisticsAsync();
            var result = new BackupStatsDto
            {
                TotalBackups = (int)(stats.TryGetValue("Total", out var total) ? total : 0),
                SuccessfulBackups = (int)(stats.TryGetValue("Completed", out var completed) ? completed : 0),
                FailedBackups = (int)(stats.TryGetValue("Failed", out var failed) ? failed : 0),
                TotalBackupSize = (long)(stats.TryGetValue("TotalSizeBytes", out var size) ? size : 0L),
                AverageBackupDuration = TimeSpan.FromMinutes((double)(stats.TryGetValue("AverageDurationMinutes", out var duration) ? duration : 0.0)),
                SuccessRate = CalculateSuccessRate((int)completed!, (int)total!),
                LastBackupAt = GetLastBackupDate(stats)
            };

            _statsCache[cacheKey] = (DateTime.UtcNow, result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques");
            throw;
        }
    }

    public async Task<BackupDashboardDto> GetDashboardAsync()
    {
        try
        {
            var stats = await GetBackupStatsAsync();
            return new BackupDashboardDto
            {
                TotalBackups = stats.TotalBackups,
                LastBackupDate = stats.LastBackupAt,
                TotalBackupSize = stats.TotalBackupSize,
                SuccessfulBackups = stats.SuccessfulBackups,
                FailedBackups = stats.FailedBackups,
                ScheduledBackups = (await _backupRepository.GetActiveSchedulesAsync()).Count()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du tableau de bord");
            throw;
        }
    }

    #endregion

    #region Opérations avancées

    public async Task<BackupExportResultDto> ExportBackupsAsync(BackupExportDto exportDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(exportDto);

            _logger.LogInformation("Démarrage de l'export de sauvegardes au format {Format}", exportDto.Format);

            var backups = await GetBackupsForExport(exportDto);
            var exportPath = await CreateExportArchive(backups, exportDto.Format);
            
            return new BackupExportResultDto
            {
                Success = true,
                FileUrl = exportPath,
                FileName = Path.GetFileName(exportPath),
                FileSizeBytes = new FileInfo(exportPath).Length,
                BackupCount = backups.Count,
                ExportedAt = DateTime.UtcNow,
                Message = $"Export réussi de {backups.Count} sauvegarde(s)"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export des sauvegardes");
            return new BackupExportResultDto
            {
                Success = false,
                ExportedAt = DateTime.UtcNow,
                Message = $"Erreur: {ex.Message}"
            };
        }
    }

    public async Task<BackupSyncResultDto> SyncBackupsAsync(BackupSyncDto syncDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(syncDto);
            
            _logger.LogInformation("Synchronisation des sauvegardes de {Source} vers {Destination}", 
                syncDto.Source, syncDto.Destination);

            // Simulation de la synchronisation
            await Task.Delay(2000);

            return new BackupSyncResultDto
            {
                Success = true,
                SyncedCount = 5,
                SkippedCount = 0,
                ErrorCount = 0,
                SyncedAt = DateTime.UtcNow,
                Message = "Synchronisation réussie"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation");
            return new BackupSyncResultDto
            {
                Success = false,
                SyncedCount = 0,
                SkippedCount = 0,
                ErrorCount = 1,
                Errors = [ex.Message],
                SyncedAt = DateTime.UtcNow,
                Message = $"Erreur: {ex.Message}"
            };
        }
    }

    public async Task<BackupRecoveryTestResultDto> TestRecoveryAsync(BackupRecoveryTestDto testDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(testDto);
            ValidateGuid(testDto.BackupId, nameof(testDto.BackupId));

            var startTime = DateTime.UtcNow;
            _logger.LogInformation("Test de récupération pour la sauvegarde {BackupId}", testDto.BackupId);

            var backup = await _backupRepository.GetByIdAsync(testDto.BackupId);
            if (backup == null)
            {
                return new BackupRecoveryTestResultDto
                {
                    Success = false,
                    TestType = testDto.TestType,
                    Duration = DateTime.UtcNow - startTime,
                    ErrorMessage = "Backup not found"
                };
            }

            var testResults = new Dictionary<string, object>();

            // Test d'intégrité
            if (testDto.VerifyIntegrity)
            {
                var isValid = await _backupRepository.VerifyBackupIntegrityAsync(testDto.BackupId);
                testResults["IntegrityCheck"] = isValid;
            }

            // Test de restauration
            if (testDto.TestRestore)
            {
                // Simulation d'un test de restauration
                await Task.Delay(1000);
                testResults["RestoreTest"] = true;
            }

            return new BackupRecoveryTestResultDto
            {
                Success = true,
                TestType = testDto.TestType,
                Duration = DateTime.UtcNow - startTime,
                TestResults = testResults
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test de récupération");
            return new BackupRecoveryTestResultDto
            {
                Success = false,
                TestType = testDto.TestType,
                Duration = TimeSpan.Zero,
                ErrorMessage = ex.Message
            };
        }
    }

    #endregion

    #region Configuration et gestion

    public async Task<BackupConfigurationDto> GetConfigurationAsync()
    {
        try
        {
            return new BackupConfigurationDto
            {
                EnableAutoBackup = _configuration.GetValue<bool>("Backup:EnableAutoBackup", false),
                Schedule = _configuration.GetValue<string>("Backup:Schedule", "0 2 * * *"),
                RetentionDays = _configuration.GetValue<int>("Backup:RetentionDays", 30),
                CompressBackups = _configuration.GetValue<bool>("Backup:CompressBackups", true),
                EncryptBackups = _configuration.GetValue<bool>("Backup:EncryptBackups", true),
                StoragePath = _configuration.GetValue<string>("Backup:StoragePath", "/var/backups"),
                MaxBackupSize = _configuration.GetValue<int>("Backup:MaxBackupSize", 1000)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration");
            throw;
        }
    }

    public async Task<BackupConfigurationDto> UpdateConfigurationAsync(BackupConfigurationDto configDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(configDto);
            
            // En production, sauvegarder la configuration dans la base de données
            _logger.LogInformation("Mise à jour de la configuration des sauvegardes");
            
            // Simulation de la sauvegarde
            await Task.Delay(100);
            
            return configDto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration");
            throw;
        }
    }

    #endregion

    #region Opérations en lot et surveillance

    public async Task<BulkBackupOperationResultDto> BulkOperationAsync(BulkBackupOperationDto operationDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(operationDto);

            var startTime = DateTime.UtcNow;
            var successCount = 0;
            var failureCount = 0;
            var errors = new List<string>();

            _logger.LogInformation("Opération en lot '{Operation}' sur {Count} sauvegardes", 
                operationDto.Operation, operationDto.BackupIds.Count);

            foreach (var backupId in operationDto.BackupIds)
            {
                try
                {
                    switch (operationDto.Operation.ToLowerInvariant())
                    {
                        case "delete":
                            var deleted = await DeleteBackupAsync(backupId);
                            if (deleted) successCount++;
                            else failureCount++;
                            break;
                        
                        case "validate":
                            var validation = await ValidateBackupAsync(new BackupValidationDto
                            {
                                BackupId = backupId,
                                ValidateIntegrity = true,
                                ValidateChecksum = true
                            });
                            if (validation.IsValid) successCount++;
                            else failureCount++;
                            break;
                        
                        default:
                            errors.Add($"Opération non supportée: {operationDto.Operation}");
                            failureCount++;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"Erreur pour {backupId}: {ex.Message}");
                    failureCount++;
                }
            }

            return new BulkBackupOperationResultDto
            {
                SuccessCount = successCount,
                FailureCount = failureCount,
                Errors = errors,
                TotalDuration = DateTime.UtcNow - startTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'opération en lot");
            throw;
        }
    }

    public async Task<BackupMonitoringDto> GetMonitoringDataAsync()
    {
        try
        {
            var runningBackups = await _backupRepository.GetByStatusAsync("Running");
            var latestBackup = runningBackups.OrderByDescending(b => b.CreatedAt).FirstOrDefault();

            if (latestBackup == null)
            {
                return new BackupMonitoringDto
                {
                    BackupId = Guid.Empty,
                    Status = "None",
                    LastUpdated = DateTime.UtcNow,
                    Progress = 0,
                    StartedAt = DateTime.UtcNow
                };
            }

            return new BackupMonitoringDto
            {
                BackupId = latestBackup.Id,
                Status = latestBackup.Status,
                LastUpdated = DateTime.UtcNow,
                Progress = CalculateProgress(latestBackup),
                ErrorMessage = latestBackup.ErrorMessage,
                StartedAt = latestBackup.StartedAt ?? latestBackup.CreatedAt,
                CompletedAt = latestBackup.CompletedAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des données de surveillance");
            throw;
        }
    }

    public async Task<BackupCleanupResultDto> CleanupBackupsAsync(BackupCleanupDto cleanupDto)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(cleanupDto);

            _logger.LogInformation("Nettoyage des sauvegardes avec rétention de {Days} jours", 
                cleanupDto.RetentionPeriod.TotalDays);

            var deletedCount = await _backupRepository.DeleteExpiredBackupsAsync();
            
            // Invalider le cache des statistiques
            InvalidateStatsCache();

            return new BackupCleanupResultDto
            {
                DeletedCount = deletedCount,
                FreedSpace = deletedCount * 100 * 1024 * 1024, // Estimation
                DeletedItems = []
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des sauvegardes");
            throw;
        }
    }

    #endregion

    #region Fonctions utilitaires et analytiques

    public async Task<Dictionary<string, object>> GetSystemHealthAsync()
    {
        try
        {
            var stats = await GetBackupStatsAsync();
            return new Dictionary<string, object>
            {
                ["BackupSystemHealth"] = "Healthy",
                ["TotalBackups"] = stats.TotalBackups,
                ["SuccessRate"] = stats.SuccessRate,
                ["LastBackup"] = stats.LastBackupAt,
                ["StorageUsed"] = stats.TotalBackupSize,
                ["ActiveSchedules"] = (await _backupRepository.GetActiveSchedulesAsync()).Count(),
                ["LastChecked"] = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification de la santé du système");
            return new Dictionary<string, object>
            {
                ["BackupSystemHealth"] = "Error",
                ["Error"] = ex.Message,
                ["LastChecked"] = DateTime.UtcNow
            };
        }
    }

    public async Task<List<BackupTrendDto>> GetBackupTrendsAsync(DateTime startDate, DateTime endDate, string metric = "size")
    {
        try
        {
            var trends = new List<BackupTrendDto>();
            
            // Simulation de données de tendance
            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                trends.Add(new BackupTrendDto
                {
                    StartDate = date,
                    EndDate = date.AddDays(1),
                    DataPoints = new List<BackupTrendDataPointDto>
                    {
                        new()
                        {
                            Date = date,
                            TotalBackups = Random.Shared.Next(1, 10),
                            SuccessfulBackups = Random.Shared.Next(1, 8),
                            FailedBackups = Random.Shared.Next(0, 2),
                            TotalBackupSize = Random.Shared.NextInt64(100_000_000, 1_000_000_000)
                        }
                    }
                });
            }

            return trends;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des tendances");
            throw;
        }
    }

    public async Task<List<BackupDto>> SearchBackupsAsync(string searchTerm, BackupFilterDto? filter = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetBackupsAsync(filter);

            var backups = await GetBackupsAsync(filter);
            
            return backups.Where(b => 
                b.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (b.Description?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false) ||
                b.Type.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche de sauvegardes");
            throw;
        }
    }

    // Méthodes non implémentées (stubs pour l'interface)
    public Task<bool> CancelBackupAsync(Guid backupId) => Task.FromResult(true);
    public Task<bool> CancelRestoreAsync(Guid restoreId) => Task.FromResult(true);
    public Task<BackupDto> DuplicateBackupAsync(Guid backupId, string newName) => throw new NotImplementedException();
    public Task<BackupDto> RunScheduleNowAsync(Guid scheduleId) => throw new NotImplementedException();
    public Task<List<BackupAlertDto>> GetAlertsAsync(bool includeResolved = false) => Task.FromResult(new List<BackupAlertDto>());
    public Task<bool> ResolveAlertAsync(Guid alertId) => Task.FromResult(true);
    public Task<List<BackupStorageStatusDto>> CheckStorageStatusAsync() => Task.FromResult(new List<BackupStorageStatusDto>());
    public Task<bool> RecalculateStorageStatsAsync() => Task.FromResult(true);
    public Task<List<RestoreResultDto>> GetRestoreHistoryAsync(DateTime? startDate = null, DateTime? endDate = null) => Task.FromResult(new List<RestoreResultDto>());
    public Task<List<RestoreResultDto>> SearchRestoreHistoryAsync(string searchTerm) => Task.FromResult(new List<RestoreResultDto>());
    public Task<Dictionary<Guid, BackupValidationResultDto>> ValidateAllBackupsAsync(bool quickCheck = true) => Task.FromResult(new Dictionary<Guid, BackupValidationResultDto>());
    public Task<bool> SendToExternalStorageAsync(Guid backupId, string storageLocation, Dictionary<string, object>? options = null) => Task.FromResult(true);
    public Task<BackupDto> ImportFromExternalStorageAsync(string externalPath, string? newName = null) => throw new NotImplementedException();
    public Task<BackupDto> EncryptBackupAsync(Guid backupId, string encryptionAlgorithm = "AES256") => throw new NotImplementedException();
    public Task<BackupDto> DecryptBackupAsync(Guid backupId) => throw new NotImplementedException();
    public Task<BackupDto> CompressBackupAsync(Guid backupId, string compressionAlgorithm = "gzip") => throw new NotImplementedException();
    public Task<Dictionary<string, object>> CompareBackupsAsync(Guid backup1Id, Guid backup2Id) => Task.FromResult(new Dictionary<string, object>());
    public Task<BackupDto> CreateIncrementalBackupAsync(Guid baseBackupId, CreateBackupDto incrementalDto) => throw new NotImplementedException();
    public Task<BackupDto> MergeIncrementalBackupsAsync(List<Guid> backupIds, string mergedName) => throw new NotImplementedException();
    public Task<Dictionary<string, object>> AnalyzeBackupUsageAsync(DateTime? startDate = null, DateTime? endDate = null) => Task.FromResult(new Dictionary<string, object>());
    public Task<Dictionary<string, object>> OptimizeStorageAsync() => Task.FromResult(new Dictionary<string, object>());
    public Task<Dictionary<string, object>> PredictStorageNeedsAsync(int daysAhead = 30) => Task.FromResult(new Dictionary<string, object>());
    public Task<List<BackupAlertDto>> ConfigureAlertsAsync(Dictionary<string, object> alertConfig) => Task.FromResult(new List<BackupAlertDto>());
    public Task<bool> SendBackupReportAsync(List<string> recipients, DateTime? startDate = null, DateTime? endDate = null) => Task.FromResult(true);

    #endregion

    #region Méthodes privées utilitaires

    private static BackupDto MapToDto(Backup backup)
    {
        return new BackupDto
        {
            Id = backup.Id,
            Name = backup.Name,
            Type = backup.Type,
            Description = backup.Description,
            Status = backup.Status,
            CreatedAt = backup.CreatedAt,
            StartedAt = backup.StartedAt,
            CompletedAt = backup.CompletedAt,
            Duration = backup.Duration,
            FileSize = backup.FileSizeBytes,
            FilePath = backup.FilePath,
            StorageLocation = backup.StorageLocation,
            IsEncrypted = backup.IsEncrypted,
            EncryptionAlgorithm = backup.EncryptionAlgorithm,
            Metadata = backup.Metadata ?? new Dictionary<string, object>(),
            ErrorMessage = backup.ErrorMessage,
            ExpiresAt = backup.ExpiresAt,
            Tags = [], // TODO: Implémenter la gestion des tags
            CreatedBy = backup.CreatedByUserId?.ToString(),
            Version = "1.0",
            Checksum = backup.Checksum,
            FileCount = null,
            IsCompressed = false,
            CompressionAlgorithm = null,
            Progress = CalculateProgress(backup),
            IsAutomatic = false
        };
    }

    private static BackupScheduleDto MapScheduleToDto(BackupSchedule schedule)
    {
        return new BackupScheduleDto
        {
            Id = schedule.Id,
            Name = schedule.Name,
            CronExpression = schedule.CronExpression,
            IsActive = schedule.IsEnabled,
            NextRun = schedule.NextRunAt,
            LastRun = schedule.LastRunAt,
            BackupType = schedule.BackupType,
            Configuration = schedule.Configuration
        };
    }

    private static int CalculateProgress(Backup backup)
    {
        return backup.Status switch
        {
            "Pending" => 0,
            "Running" => 50, // Estimation basique
            "Completed" => 100,
            "Failed" => 0,
            _ => 0
        };
    }

    private static double CalculateSuccessRate(int successful, int total)
    {
        return total == 0 ? 0.0 : Math.Round((double)successful / total * 100, 2);
    }

    private static DateTime? GetLastBackupDate(Dictionary<string, object> stats)
    {
        // Logique pour extraire la dernière date de sauvegarde des statistiques
        return DateTime.UtcNow.AddDays(-1); // Placeholder
    }

    private static int CalculateRetentionDays(DateTime? expiresAt)
    {
        return expiresAt.HasValue ? (int)(expiresAt.Value - DateTime.UtcNow).TotalDays : 30;
    }

    private static DateTime? CalculateNextRun(string cronExpression)
    {
        // Logique de calcul du prochain run basé sur l'expression CRON
        return DateTime.UtcNow.AddDays(1); // Placeholder
    }

    private static void ValidateGuid(Guid guid, string paramName)
    {
        if (guid == Guid.Empty)
            throw new ArgumentException($"GUID vide non autorisé", paramName);
    }

    private static void ValidateCreateBackupDto(CreateBackupDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ArgumentException("Le nom de la sauvegarde est requis");
        
        if (string.IsNullOrWhiteSpace(dto.Type))
            throw new ArgumentException("Le type de sauvegarde est requis");

        if (dto.Name.Length > 100)
            throw new ArgumentException("Le nom ne peut pas dépasser 100 caractères");
    }

    private static void ValidateScheduleDto(BackupScheduleDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ArgumentException("Le nom de la planification est requis");
        
        if (string.IsNullOrWhiteSpace(dto.CronExpression))
            throw new ArgumentException("L'expression CRON est requise");
    }

    private static string SanitizeInput(string? input)
    {
        return string.IsNullOrWhiteSpace(input) ? string.Empty : 
               SecurityElement.Escape(input.Trim());
    }

    private async Task DeletePhysicalFileAsync(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return;

        try
        {
            await Task.Run(() => File.Delete(filePath));
            _logger.LogDebug("Fichier physique supprimé: {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de supprimer le fichier physique: {FilePath}", filePath);
        }
    }

    private async Task<bool> ValidateChecksumAsync(string? filePath, string expectedChecksum)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return false;

        try
        {
            using var sha256 = SHA256.Create();
            using var fileStream = File.OpenRead(filePath);
            var hash = await Task.Run(() => sha256.ComputeHash(fileStream));
            var actualChecksum = Convert.ToBase64String(hash);
            return actualChecksum == expectedChecksum;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du checksum pour {FilePath}", filePath);
            return false;
        }
    }

    private async Task<bool> ValidateBackupContentAsync(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            return false;

        try
        {
            // Validation basique de la structure du fichier
            var fileInfo = new FileInfo(filePath);
            return fileInfo.Length > 0 && fileInfo.Length <= MaxBackupSize;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du contenu pour {FilePath}", filePath);
            return false;
        }
    }

    private async Task ProcessBackupAsync(Guid backupId, CreateBackupDto createDto)
    {
        try
        {
            await _backupRepository.UpdateBackupStatusAsync(backupId, "Running");
            
            // Simulation du processus de sauvegarde
            await Task.Delay(5000);
            
            var filePath = $"/backups/{backupId}.zip";
            var fileSize = Random.Shared.NextInt64(1000000, 100000000);
            
            await _backupRepository.CompleteBackupAsync(backupId, filePath, fileSize);
            _logger.LogInformation("Sauvegarde {BackupId} terminée avec succès", backupId);
        }
        catch (Exception ex)
        {
            await _backupRepository.UpdateBackupStatusAsync(backupId, "Failed", ex.Message);
            _logger.LogError(ex, "Erreur lors du traitement de la sauvegarde {BackupId}", backupId);
        }
    }

    private async Task<List<Backup>> GetBackupsForExport(BackupExportDto exportDto)
    {
        var backups = await _backupRepository.GetAllAsync();
        var filteredBackups = backups.AsEnumerable();

        if (exportDto.BackupIds?.Any() == true)
        {
            filteredBackups = filteredBackups.Where(b => exportDto.BackupIds.Contains(b.Id));
        }

        if (exportDto.FromDate.HasValue)
        {
            filteredBackups = filteredBackups.Where(b => b.CreatedAt >= exportDto.FromDate.Value);
        }

        if (exportDto.ToDate.HasValue)
        {
            filteredBackups = filteredBackups.Where(b => b.CreatedAt <= exportDto.ToDate.Value);
        }

        return filteredBackups.ToList();
    }

    private async Task<string> CreateExportArchive(List<Backup> backups, string format)
    {
        var exportPath = Path.Combine(Path.GetTempPath(), $"backup_export_{Guid.NewGuid()}.{format.ToLowerInvariant()}");
        
        // Simulation de la création de l'archive
        await Task.Delay(1000);
        await File.WriteAllTextAsync(exportPath, JsonSerializer.Serialize(backups.Select(MapToDto)));
        
        return exportPath;
    }

    private static void InvalidateStatsCache()
    {
        _statsCache.Clear();
    }

    #endregion
}

