using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Impl�mentation du repository pour les int�grations
/// </summary>
public class IntegrationRepository : GenericRepository<Integration>, IIntegrationRepository
{
    public IntegrationRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Integration>> GetByUserIdAsync(Guid userId, bool activeOnly = false)
    {
        var query = _context.Integrations.Where(i => i.UserId == userId);
        
        if (activeOnly)
        {
            query = query.Where(i => i.IsActive);
        }
        
        return await query
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Integration>> GetByTypeAsync(string type, Guid? userId = null)
    {
        var query = _context.Integrations.Where(i => i.Type == type);
        
        if (userId.HasValue)
        {
            query = query.Where(i => i.UserId == userId.Value);
        }
        
        return await query
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Integration>> GetExpiringSoonAsync(TimeSpan timeSpan)
    {
        var cutoffDate = DateTime.UtcNow.Add(timeSpan);
        
        return await _context.Integrations
            .Where(i => i.IsActive && 
                       i.ExpiresAt.HasValue && 
                       i.ExpiresAt <= cutoffDate)
            .ToListAsync();
    }

    public async Task<bool> UpdateStatusAsync(Guid integrationId, string status, string? errorMessage = null)
    {
        var integration = await _context.Integrations.FindAsync(integrationId);
        if (integration == null)
            return false;

        integration.Status = status;
        integration.UpdatedAt = DateTime.UtcNow;
        
        if (!string.IsNullOrEmpty(errorMessage))
        {
            integration.LastError = errorMessage;
            integration.ErrorCount++;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateLastSyncAsync(Guid integrationId, bool success)
    {
        var integration = await _context.Integrations.FindAsync(integrationId);
        if (integration == null)
            return false;

        integration.LastSyncAt = DateTime.UtcNow;
        integration.UpdatedAt = DateTime.UtcNow;
        
        if (success)
        {
            integration.SyncCount++;
            integration.Status = "Active";
        }
        else
        {
            integration.ErrorCount++;
            integration.Status = "Error";
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task AddIntegrationLogAsync(IntegrationLog log)
    {
        await _context.IntegrationLogs.AddAsync(log);
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<IntegrationLog>> GetIntegrationLogsAsync(Guid integrationId, int take = 50)
    {
        return await _context.IntegrationLogs
            .Where(il => il.IntegrationId == integrationId)
            .OrderByDescending(il => il.StartedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<IntegrationLog?> GetIntegrationLogByIdAsync(Guid logId)
    {
        return await _context.IntegrationLogs
            .FirstOrDefaultAsync(il => il.Id == logId);
    }

    public async Task<IEnumerable<IntegrationLog>> GetIntegrationLogsByDateRangeAsync(Guid integrationId, DateTime startDate, DateTime endDate)
    {
        return await _context.IntegrationLogs
            .Where(il => il.IntegrationId == integrationId &&
                        il.StartedAt >= startDate &&
                        il.StartedAt <= endDate)
            .OrderByDescending(il => il.StartedAt)
            .ToListAsync();
    }

    public async Task UpdateIntegrationLogAsync(IntegrationLog log)
    {
        _context.IntegrationLogs.Update(log);
        await _context.SaveChangesAsync();
    }

    public async Task<int> DeleteOldLogsAsync(DateTime cutoffDate)
    {
        var oldLogs = await _context.IntegrationLogs
            .Where(il => il.StartedAt < cutoffDate)
            .ToListAsync();

        _context.IntegrationLogs.RemoveRange(oldLogs);
        await _context.SaveChangesAsync();
        
        return oldLogs.Count;
    }

    public async Task<int> DeleteOldLogsForUserAsync(Guid userId, DateTime cutoffDate)
    {
        var oldLogs = await _context.IntegrationLogs
            .Where(il => il.Integration.UserId == userId && il.StartedAt < cutoffDate)
            .ToListAsync();

        _context.IntegrationLogs.RemoveRange(oldLogs);
        await _context.SaveChangesAsync();
        
        return oldLogs.Count;
    }

    public async Task<Dictionary<string, object>> GetIntegrationStatsAsync(Guid integrationId)
    {
        var integration = await _context.Integrations.FindAsync(integrationId);
        if (integration == null)
            return new Dictionary<string, object>();

        var logs = await _context.IntegrationLogs
            .Where(il => il.IntegrationId == integrationId)
            .ToListAsync();

        var recentLogs = logs.Where(l => l.StartedAt >= DateTime.UtcNow.AddDays(-30)).ToList();
        var successfulSyncs = logs.Count(l => l.Status == "Completed");
        var failedSyncs = logs.Count(l => l.Status == "Failed");
        var lastSuccessfulSync = logs.Where(l => l.Status == "Completed").MaxBy(l => l.CompletedAt)?.CompletedAt;
        var lastFailedSync = logs.Where(l => l.Status == "Failed").MaxBy(l => l.CompletedAt)?.CompletedAt;

        var stats = new Dictionary<string, object>
        {
            ["Status"] = integration.Status,
            ["TotalSyncs"] = logs.Count,
            ["SuccessfulSyncs"] = successfulSyncs,
            ["FailedSyncs"] = failedSyncs,
            ["TotalErrors"] = integration.ErrorCount,
            ["SuccessRate"] = logs.Count > 0 ? (double)successfulSyncs / logs.Count * 100 : 0,
            ["LastSync"] = integration.LastSyncAt,
            ["LastSuccessfulSync"] = lastSuccessfulSync,
            ["LastFailedSync"] = lastFailedSync,
            ["ExpiresAt"] = integration.ExpiresAt,
            ["RecentActivityCount"] = recentLogs.Count,
            ["AverageProcessingTime"] = recentLogs.Where(l => l.Duration.HasValue).DefaultIfEmpty().Average(l => l?.Duration?.TotalMilliseconds ?? 0)
        };

        return stats;
    }

    public async Task<Dictionary<string, int>> GetIntegrationCountsByStatusAsync(Guid userId)
    {
        var integrations = await _context.Integrations
            .Where(i => i.UserId == userId)
            .GroupBy(i => i.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return integrations.ToDictionary(x => x.Status, x => x.Count);
    }

    public async Task<Dictionary<string, int>> GetIntegrationCountsByTypeAsync(Guid userId)
    {
        var integrations = await _context.Integrations
            .Where(i => i.UserId == userId)
            .GroupBy(i => i.Type)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToListAsync();

        return integrations.ToDictionary(x => x.Type, x => x.Count);
    }

    public async Task<int> GetTotalSyncCountAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _context.IntegrationLogs
            .Where(il => il.Integration.UserId == userId);

        if (startDate.HasValue)
            query = query.Where(il => il.StartedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(il => il.StartedAt <= endDate.Value);

        return await query.CountAsync();
    }

    public async Task<List<Integration>> GetIntegrationsNeedingAttentionAsync(Guid userId)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(7);
        
        return await _context.Integrations
            .Where(i => i.UserId == userId && 
                       (i.Status == "Error" || 
                        (i.ExpiresAt.HasValue && i.ExpiresAt <= cutoffDate)))
            .ToListAsync();
    }

    public async Task<Dictionary<string, object>> GetGlobalStatsAsync()
    {
        var totalIntegrations = await _context.Integrations.CountAsync();
        var activeIntegrations = await _context.Integrations.CountAsync(i => i.IsActive);
        var totalUsers = await _context.Integrations.Select(i => i.UserId).Distinct().CountAsync();
        var totalSyncs = await _context.IntegrationLogs.CountAsync();
        var successfulSyncs = await _context.IntegrationLogs.CountAsync(l => l.Status == "Completed");

        return new Dictionary<string, object>
        {
            ["totalIntegrations"] = totalIntegrations,
            ["activeIntegrations"] = activeIntegrations,
            ["totalUsers"] = totalUsers,
            ["totalSyncs"] = totalSyncs,
            ["successfulSyncs"] = successfulSyncs,
            ["successRate"] = totalSyncs > 0 ? (double)successfulSyncs / totalSyncs * 100 : 0
        };
    }
}