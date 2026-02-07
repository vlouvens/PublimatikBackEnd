using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;
using System.Security.Cryptography;
using System.Text;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation du repository pour les sauvegardes avec sécurité renforcée
/// </summary>
public class BackupRepository : GenericRepository<Backup>, IBackupRepository
{
    public BackupRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Backup>> GetByStatusAsync(string status)
    {
        return await _context.Backups
            .Where(b => b.Status == status)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Backup>> GetByTypeAsync(string type)
    {
        return await _context.Backups
            .Where(b => b.Type == type)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Backup>> GetRecentBackupsAsync(int days = 30)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-days);
        
        return await _context.Backups
            .Where(b => b.CreatedAt >= cutoffDate)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> UpdateBackupStatusAsync(Guid backupId, string status, string? errorMessage = null)
    {
        var backup = await _context.Backups.FindAsync(backupId);
        if (backup == null)
            return false;

        backup.Status = status;
        
        if (status == "Running" && backup.StartedAt == null)
        {
            backup.StartedAt = DateTime.UtcNow;
        }
        
        if (!string.IsNullOrEmpty(errorMessage))
        {
            backup.ErrorMessage = errorMessage;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CompleteBackupAsync(Guid backupId, string filePath, long fileSizeBytes, string? checksum = null)
    {
        var backup = await _context.Backups.FindAsync(backupId);
        if (backup == null)
            return false;

        backup.Status = "Completed";
        backup.CompletedAt = DateTime.UtcNow;
        backup.FilePath = filePath;
        backup.FileSizeBytes = fileSizeBytes;
        backup.Checksum = checksum ?? await GenerateFileChecksumAsync(filePath);
        
        if (backup.StartedAt.HasValue)
        {
            backup.Duration = backup.CompletedAt - backup.StartedAt;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int> DeleteExpiredBackupsAsync()
    {
        var expiredBackups = await _context.Backups
            .Where(b => b.ExpiresAt.HasValue && b.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync();

        // TODO: Delete physical files before removing from database
        foreach (var backup in expiredBackups)
        {
            if (!string.IsNullOrEmpty(backup.FilePath) && File.Exists(backup.FilePath))
            {
                try
                {
                    File.Delete(backup.FilePath);
                }
                catch
                {
                    // Log error but continue with database cleanup
                }
            }
        }

        _context.Backups.RemoveRange(expiredBackups);
        await _context.SaveChangesAsync();
        
        return expiredBackups.Count;
    }

    public async Task<Dictionary<string, object>> GetBackupStatisticsAsync()
    {
        var stats = new Dictionary<string, object>
        {
            ["Total"] = await _context.Backups.CountAsync(),
            ["Completed"] = await _context.Backups.CountAsync(b => b.Status == "Completed"),
            ["Failed"] = await _context.Backups.CountAsync(b => b.Status == "Failed"),
            ["Running"] = await _context.Backups.CountAsync(b => b.Status == "Running"),
            ["ThisMonth"] = await _context.Backups.CountAsync(b => b.CreatedAt >= DateTime.UtcNow.AddDays(-30))
        };

        // Calcul de la taille totale des sauvegardes
        var totalSize = await _context.Backups
            .Where(b => b.FileSizeBytes.HasValue && b.Status == "Completed")
            .SumAsync(b => b.FileSizeBytes ?? 0);
            
        stats["TotalSizeBytes"] = totalSize;
        stats["TotalSizeGB"] = Math.Round(totalSize / (1024.0 * 1024.0 * 1024.0), 2);

        // Temps moyen de sauvegarde
        var avgDuration = await _context.Backups
            .Where(b => b.Duration.HasValue)
            .AverageAsync(b => b.Duration!.Value.TotalMinutes);
            
        stats["AverageDurationMinutes"] = Math.Round(avgDuration, 2);

        return stats;
    }

    public async Task<bool> VerifyBackupIntegrityAsync(Guid backupId)
    {
        var backup = await _context.Backups.FindAsync(backupId);
        if (backup == null || string.IsNullOrEmpty(backup.FilePath) || string.IsNullOrEmpty(backup.Checksum))
            return false;

        if (!File.Exists(backup.FilePath))
            return false;

        var currentChecksum = await GenerateFileChecksumAsync(backup.FilePath);
        return currentChecksum == backup.Checksum;
    }

    public async Task<Backup?> GetLatestSuccessfulBackupAsync(string type)
    {
        return await _context.Backups
            .Where(b => b.Type == type && b.Status == "Completed")
            .OrderByDescending(b => b.CompletedAt)
            .FirstOrDefaultAsync();
    }

    // BackupSchedule methods
    public async Task<IEnumerable<BackupSchedule>> GetAllSchedulesAsync()
    {
        return await _context.BackupSchedules
            .OrderBy(bs => bs.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<BackupSchedule>> GetActiveSchedulesAsync()
    {
        return await _context.BackupSchedules
            .Where(bs => bs.IsEnabled)
            .OrderBy(bs => bs.NextRunAt)
            .ToListAsync();
    }

    public async Task<BackupSchedule> AddScheduleAsync(BackupSchedule schedule)
    {
        await _context.BackupSchedules.AddAsync(schedule);
        await _context.SaveChangesAsync();
        return schedule;
    }

    public async Task<BackupSchedule> UpdateScheduleAsync(BackupSchedule schedule)
    {
        schedule.UpdatedAt = DateTime.UtcNow;
        _context.BackupSchedules.Update(schedule);
        await _context.SaveChangesAsync();
        return schedule;
    }

    public async Task<bool> DeleteScheduleAsync(Guid scheduleId)
    {
        var schedule = await _context.BackupSchedules.FindAsync(scheduleId);
        if (schedule == null)
            return false;

        _context.BackupSchedules.Remove(schedule);
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Génère un checksum SHA256 pour vérifier l'intégrité du fichier
    /// </summary>
    private static async Task<string> GenerateFileChecksumAsync(string filePath)
    {
        if (!File.Exists(filePath))
            return string.Empty;

        try
        {
            using var sha256 = SHA256.Create();
            using var fileStream = File.OpenRead(filePath);
            var hash = await Task.Run(() => sha256.ComputeHash(fileStream));
            return Convert.ToBase64String(hash);
        }
        catch
        {
            return string.Empty;
        }
    }
}