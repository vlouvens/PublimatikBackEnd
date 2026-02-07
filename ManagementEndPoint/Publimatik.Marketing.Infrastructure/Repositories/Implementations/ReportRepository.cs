using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation du repository pour les rapports
/// </summary>
public class ReportRepository : GenericRepository<Report>, IReportRepository
{
    public ReportRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Report>> GetByUserIdAsync(Guid userId)
    {
        return await _context.Reports
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Report>> GetByTypeAsync(string type, Guid? userId = null)
    {
        var query = _context.Reports.Where(r => r.Type == type);
        
        if (userId.HasValue)
        {
            query = query.Where(r => r.UserId == userId.Value);
        }
        
        return await query
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Report>> GetByStatusAsync(string status)
    {
        return await _context.Reports
            .Where(r => r.Status == status)
            .OrderBy(r => r.RequestedAt)
            .ToListAsync();
    }

    public async Task<bool> UpdateReportStatusAsync(Guid reportId, string status, string? errorMessage = null)
    {
        var report = await _context.Reports.FindAsync(reportId);
        if (report == null)
            return false;

        report.Status = status;
        
        if (status == "Processing" && report.StartedAt == null)
        {
            report.StartedAt = DateTime.UtcNow;
        }
        
        if (!string.IsNullOrEmpty(errorMessage))
        {
            report.ErrorMessage = errorMessage;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> CompleteReportAsync(Guid reportId, string? reportData, string? filePath, long? fileSizeBytes)
    {
        var report = await _context.Reports.FindAsync(reportId);
        if (report == null)
            return false;

        report.Status = "Completed";
        report.CompletedAt = DateTime.UtcNow;
        report.ReportData = reportData;
        report.FilePath = filePath;
        report.FileSizeBytes = fileSizeBytes;
        
        if (report.StartedAt.HasValue)
        {
            report.GenerationTime = report.CompletedAt - report.StartedAt;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int> DeleteExpiredReportsAsync()
    {
        var expiredReports = await _context.Reports
            .Where(r => r.ExpiresAt.HasValue && r.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync();

        _context.Reports.RemoveRange(expiredReports);
        await _context.SaveChangesAsync();
        
        return expiredReports.Count;
    }

    public async Task<Dictionary<string, object>> GetReportStatisticsAsync(Guid? userId = null)
    {
        var query = _context.Reports.AsQueryable();
        
        if (userId.HasValue)
        {
            query = query.Where(r => r.UserId == userId.Value);
        }

        var stats = new Dictionary<string, object>
        {
            ["Total"] = await query.CountAsync(),
            ["Completed"] = await query.CountAsync(r => r.Status == "Completed"),
            ["Pending"] = await query.CountAsync(r => r.Status == "Pending"),
            ["Processing"] = await query.CountAsync(r => r.Status == "Processing"),
            ["Failed"] = await query.CountAsync(r => r.Status == "Failed"),
            ["ThisMonth"] = await query.CountAsync(r => r.RequestedAt >= DateTime.UtcNow.AddDays(-30))
        };

        // Calcul du temps moyen de génération
        var avgGenerationTime = await query
            .Where(r => r.GenerationTime.HasValue)
            .AverageAsync(r => r.GenerationTime!.Value.TotalSeconds);
            
        stats["AverageGenerationTimeSeconds"] = avgGenerationTime;

        return stats;
    }

    public async Task<int> DeleteOldReportsAsync(DateTime cutoffDate)
    {
        var oldReports = await _context.Reports
            .Where(r => r.RequestedAt < cutoffDate)
            .ToListAsync();

        _context.Reports.RemoveRange(oldReports);
        await _context.SaveChangesAsync();
        
        return oldReports.Count;
    }
}