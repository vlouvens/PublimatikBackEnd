using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des sauvegardes
/// </summary>
public interface IBackupRepository : IGenericRepository<Backup>
{
    /// <summary>
    /// Récupère les sauvegardes par statut
    /// </summary>
    Task<IEnumerable<Backup>> GetByStatusAsync(string status);
    
    /// <summary>
    /// Récupère les sauvegardes par type
    /// </summary>
    Task<IEnumerable<Backup>> GetByTypeAsync(string type);
    
    /// <summary>
    /// Récupère les sauvegardes récentes
    /// </summary>
    Task<IEnumerable<Backup>> GetRecentBackupsAsync(int days = 30);
    
    /// <summary>
    /// Met à jour le statut d'une sauvegarde
    /// </summary>
    Task<bool> UpdateBackupStatusAsync(Guid backupId, string status, string? errorMessage = null);
    
    /// <summary>
    /// Marque une sauvegarde comme terminée
    /// </summary>
    Task<bool> CompleteBackupAsync(Guid backupId, string filePath, long fileSizeBytes, string? checksum = null);
    
    /// <summary>
    /// Supprime les sauvegardes expirées
    /// </summary>
    Task<int> DeleteExpiredBackupsAsync();
    
    /// <summary>
    /// Récupère les statistiques des sauvegardes
    /// </summary>
    Task<Dictionary<string, object>> GetBackupStatisticsAsync();
    
    /// <summary>
    /// Vérifie l'intégrité d'une sauvegarde
    /// </summary>
    Task<bool> VerifyBackupIntegrityAsync(Guid backupId);
    
    /// <summary>
    /// Récupère la dernière sauvegarde réussie par type
    /// </summary>
    Task<Backup?> GetLatestSuccessfulBackupAsync(string type);
    
    // Methods for BackupSchedule
    /// <summary>
    /// Récupère toutes les planifications de sauvegarde
    /// </summary>
    Task<IEnumerable<BackupSchedule>> GetAllSchedulesAsync();
    
    /// <summary>
    /// Récupère les planifications actives
    /// </summary>
    Task<IEnumerable<BackupSchedule>> GetActiveSchedulesAsync();
    
    /// <summary>
    /// Ajoute une planification de sauvegarde
    /// </summary>
    Task<BackupSchedule> AddScheduleAsync(BackupSchedule schedule);
    
    /// <summary>
    /// Met à jour une planification de sauvegarde
    /// </summary>
    Task<BackupSchedule> UpdateScheduleAsync(BackupSchedule schedule);
    
    /// <summary>
    /// Supprime une planification de sauvegarde
    /// </summary>
    Task<bool> DeleteScheduleAsync(Guid scheduleId);
}