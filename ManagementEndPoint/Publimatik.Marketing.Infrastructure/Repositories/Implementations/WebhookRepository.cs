using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Impl�mentation compl�te du repository pour les webhooks
/// </summary>
public class WebhookRepository : GenericRepository<Webhook>, IWebhookRepository
{
    public WebhookRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Webhook>> GetByUserIdAsync(Guid userId, bool activeOnly = false)
    {
        var query = _context.Webhooks.Where(w => w.UserId == userId);
        
        if (activeOnly)
        {
            query = query.Where(w => w.IsActive);
        }
        
        return await query
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<object>> GetByUserAsync(Guid userId)
    {
        return await _context.Webhooks
            .Where(w => w.UserId == userId)
            .Select(w => new 
            {
                w.Id,
                w.Name,
                w.Url,
                w.IsActive,
                w.Events,
                w.CreatedAt,
                w.LastTriggeredAt,
                w.SuccessCount,
                w.FailureCount
            })
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Webhook>> GetByEventAsync(string eventType)
    {
        return await _context.Webhooks
            .Where(w => w.IsActive && w.Events.Contains(eventType))
            .ToListAsync();
    }

    public async Task<IEnumerable<Webhook>> GetActiveWebhooksForEventAsync(string eventType, Guid? userId = null)
    {
        var query = _context.Webhooks
            .Where(w => w.IsActive && w.Events.Contains(eventType));
            
        if (userId.HasValue)
        {
            query = query.Where(w => w.UserId == userId.Value);
        }
        
        return await query.ToListAsync();
    }

    public async Task UpdateWebhookStatsAsync(Guid webhookId, bool success)
    {
        var webhook = await _context.Webhooks.FindAsync(webhookId);
        if (webhook != null)
        {
            if (success)
            {
                webhook.SuccessCount++;
            }
            else
            {
                webhook.FailureCount++;
            }
            
            webhook.LastTriggeredAt = DateTime.UtcNow;
            webhook.UpdatedAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();
        }
    }

    public async Task AddWebhookLogAsync(WebhookCallLog log)
    {
        await _context.WebhookCallLogs.AddAsync(log);
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<WebhookCallLog>> GetWebhookLogsAsync(Guid webhookId, int take = 50)
    {
        return await _context.WebhookCallLogs
            .Where(wl => wl.WebhookId == webhookId)
            .OrderByDescending(wl => wl.CreatedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<int> DeleteOldLogsAsync(DateTime cutoffDate)
    {
        var oldLogs = await _context.WebhookCallLogs
            .Where(wl => wl.CreatedAt < cutoffDate)
            .ToListAsync();

        _context.WebhookCallLogs.RemoveRange(oldLogs);
        await _context.SaveChangesAsync();
        
        return oldLogs.Count;
    }

    public async Task<Dictionary<string, object>> GetWebhookStatsAsync(Guid webhookId)
    {
        var webhook = await _context.Webhooks.FindAsync(webhookId);
        if (webhook == null)
            return new Dictionary<string, object>();

        var recentLogs = await _context.WebhookCallLogs
            .Where(wl => wl.WebhookId == webhookId && wl.CreatedAt >= DateTime.UtcNow.AddDays(-7))
            .ToListAsync();

    var stats = new Dictionary<string, object>
        {
            ["TotalSuccess"] = webhook.SuccessCount,
            ["TotalFailures"] = webhook.FailureCount,
            ["SuccessRate"] = webhook.SuccessCount + webhook.FailureCount > 0 
                ? (double)webhook.SuccessCount / (webhook.SuccessCount + webhook.FailureCount) * 100 
                : 0,
            ["LastTriggered"] = webhook.LastTriggeredAt.HasValue ? webhook.LastTriggeredAt.Value : DateTime.MinValue,
            ["RecentCallsCount"] = recentLogs.Count,
            ["AverageResponseTime"] = recentLogs.Where(l => l.ResponseTime.HasValue).Any() 
                ? recentLogs.Where(l => l.ResponseTime.HasValue).Average(l => l.ResponseTime!.Value.TotalMilliseconds)
                : 0
        };

        return stats;
    }

    public async Task<WebhookCallLog?> GetWebhookLogByIdAsync(Guid logId)
    {
        return await _context.WebhookCallLogs
            .Include(wl => wl.Webhook)
            .FirstOrDefaultAsync(wl => wl.Id == logId);
    }

    public async Task<(IEnumerable<WebhookCallLog> logs, int totalCount)> GetWebhookLogsPagedAsync(
        Guid? webhookId = null, 
        int page = 1, 
        int pageSize = 50, 
        bool? isSuccess = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var query = _context.WebhookCallLogs.AsQueryable();

        if (webhookId.HasValue)
            query = query.Where(wl => wl.WebhookId == webhookId.Value);

        if (isSuccess.HasValue)
            query = query.Where(wl => wl.IsSuccess == isSuccess.Value);

        if (fromDate.HasValue)
            query = query.Where(wl => wl.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(wl => wl.CreatedAt <= toDate.Value);

        var totalCount = await query.CountAsync();
        
        var logs = await query
            .OrderByDescending(wl => wl.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (logs, totalCount);
    }

    public async Task<int> CountWebhooksByUserAsync(Guid userId)
    {
        return await _context.Webhooks
            .Where(w => w.UserId == userId)
            .CountAsync();
    }

    public async Task<IEnumerable<Webhook>> GetFailingWebhooksAsync(Guid userId, int minFailures = 5)
    {
        return await _context.Webhooks
            .Where(w => w.UserId == userId && w.FailureCount >= minFailures)
            .OrderByDescending(w => w.FailureCount)
            .ToListAsync();
    }

    public async Task<IEnumerable<Webhook>> GetMostActiveWebhooksAsync(Guid userId, int take = 10)
    {
        return await _context.Webhooks
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.SuccessCount + w.FailureCount)
            .Take(take)
            .ToListAsync();
    }

    public async Task<(IEnumerable<WebhookCallLog> logs, int totalCount)> SearchWebhookLogsAsync(
        string searchTerm, 
        Guid? userId = null, 
        int page = 1, 
        int pageSize = 50)
    {
        var query = _context.WebhookCallLogs.AsQueryable();

        if (userId.HasValue)
        {
            query = query.Where(wl => wl.Webhook.UserId == userId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(wl => 
                wl.EventType.Contains(searchTerm) ||
                wl.RequestBody.Contains(searchTerm) ||
                (wl.ResponseBody != null && wl.ResponseBody.Contains(searchTerm)) ||
                (wl.ErrorMessage != null && wl.ErrorMessage.Contains(searchTerm)));
        }

        var totalCount = await query.CountAsync();
        
        var logs = await query
            .Include(wl => wl.Webhook)
            .OrderByDescending(wl => wl.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (logs, totalCount);
    }

    public async Task<Dictionary<string, object>> GetGlobalMetricsAsync()
    {
        var totalWebhooks = await _context.Webhooks.CountAsync();
        var activeWebhooks = await _context.Webhooks.CountAsync(w => w.IsActive);
        var totalExecutions = await _context.WebhookCallLogs.CountAsync();
        var successfulExecutions = await _context.WebhookCallLogs.CountAsync(wl => wl.IsSuccess);

        var last24HoursExecutions = await _context.WebhookCallLogs
            .Where(wl => wl.CreatedAt >= DateTime.UtcNow.AddHours(-24))
            .CountAsync();

    return new Dictionary<string, object>
        {
            ["totalWebhooks"] = totalWebhooks,
            ["activeWebhooks"] = activeWebhooks,
            ["inactiveWebhooks"] = totalWebhooks - activeWebhooks,
            ["totalExecutions"] = totalExecutions,
            ["successfulExecutions"] = successfulExecutions,
            ["failedExecutions"] = totalExecutions - successfulExecutions,
            ["averageSuccessRate"] = totalExecutions > 0 ? (double)successfulExecutions / totalExecutions * 100 : 0,
            ["last24HoursExecutions"] = last24HoursExecutions
        };
    }

    public async Task<bool> WebhookBelongsToUserAsync(Guid webhookId, Guid userId)
    {
        return await _context.Webhooks
            .Where(w => w.Id == webhookId && w.UserId == userId)
            .AnyAsync();
    }

    public async Task<IEnumerable<(DateTime date, int executions, int successes, int failures)>> GetWebhookTrendsAsync(
        Guid userId, 
        DateTime startDate, 
        DateTime endDate, 
        string granularity = "daily")
    {
        var userWebhookIds = await _context.Webhooks
            .Where(w => w.UserId == userId)
            .Select(w => w.Id)
            .ToListAsync();

        var logs = await _context.WebhookCallLogs
            .Where(wl => userWebhookIds.Contains(wl.WebhookId) && 
                        wl.CreatedAt >= startDate && 
                        wl.CreatedAt <= endDate)
            .ToListAsync();

        var groupedData = granularity.ToLower() switch
        {
            "hourly" => logs.GroupBy(l => new DateTime(l.CreatedAt.Year, l.CreatedAt.Month, l.CreatedAt.Day, l.CreatedAt.Hour, 0, 0)),
            "daily" => logs.GroupBy(l => l.CreatedAt.Date),
            "weekly" => logs.GroupBy(l => l.CreatedAt.Date.AddDays(-(int)l.CreatedAt.DayOfWeek)),
            "monthly" => logs.GroupBy(l => new DateTime(l.CreatedAt.Year, l.CreatedAt.Month, 1)),
            _ => logs.GroupBy(l => l.CreatedAt.Date)
        };

        return groupedData.Select(g => new ValueTuple<DateTime, int, int, int>(
            g.Key,
            g.Count(),
            g.Count(l => l.IsSuccess),
            g.Count(l => !l.IsSuccess)
        )).OrderBy(t => t.Item1);
    }
}