using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Repository pour la gestion de l'historique des abonnements
/// </summary>
public class SubscriptionHistoryRepository : GenericRepository<SubscriptionHistory>, ISubscriptionHistoryRepository
{
    public SubscriptionHistoryRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<SubscriptionHistory>> GetBySubscriptionIdAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(sh => sh.Subscription)
            .Where(sh => sh.SubscriptionId == subscriptionId)
            .OrderByDescending(sh => sh.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<SubscriptionHistory>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(sh => sh.Subscription)
            .Where(sh => sh.Subscription.UserId == userId)
            .OrderByDescending(sh => sh.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<SubscriptionHistory>> GetByActionAsync(string action, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(sh => sh.Subscription)
            .Where(sh => sh.Action == action);

        if (fromDate.HasValue)
            query = query.Where(sh => sh.Timestamp >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(sh => sh.Timestamp <= toDate.Value);

        return await query
            .OrderByDescending(sh => sh.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<SubscriptionHistory>> GetRecentHistoryAsync(int count = 50)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(sh => sh.Subscription)
            .OrderByDescending(sh => sh.Timestamp)
            .Take(count)
            .ToListAsync();
    }

    public async Task LogSubscriptionChangeAsync(
        Guid subscriptionId, 
        string action, 
        string? oldValue, 
        string? newValue, 
        string reason, 
        string? changedBy = null,
        decimal? amountChanged = null,
        string? details = null,
        string? ipAddress = null,
        string? userAgent = null)
    {
        var historyEntry = new SubscriptionHistory
        {
            SubscriptionId = subscriptionId,
            Action = action,
            OldValue = oldValue,
            NewValue = newValue,
            Reason = reason,
            ChangedBy = changedBy,
            AmountChanged = amountChanged,
            Details = details,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            Timestamp = DateTime.UtcNow
        };

        await AddAsync(historyEntry);
    }
}