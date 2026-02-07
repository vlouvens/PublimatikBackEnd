using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

public class FeatureUsageRepository : GenericRepository<FeatureUsage>, IFeatureUsageRepository
{
    public FeatureUsageRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<FeatureUsage?> GetCurrentUsageAsync(Guid userId, string featureCode, LimitPeriod period)
    {
        var now = DateTime.UtcNow;
        return await _dbSet
            .Where(u => u.UserId == userId && u.FeatureCode == featureCode && u.Period == period)
            .Where(u => u.PeriodStart <= now && u.PeriodEnd >= now)
            .FirstOrDefaultAsync();
    }

    public async Task<FeatureUsage> IncrementUsageAsync(Guid userId, string featureCode, LimitPeriod period, int incrementBy = 1)
    {
        var now = DateTime.UtcNow;
        var usage = await GetCurrentUsageAsync(userId, featureCode, period);

        if (usage == null)
        {
            // Créer une nouvelle entrée d'utilisation
            var (periodStart, periodEnd) = GetPeriodDates(period, now);
            usage = new FeatureUsage
            {
                UserId = userId,
                FeatureCode = featureCode,
                UsageCount = incrementBy,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                Period = period,
                LastUsed = now
            };
            await _dbSet.AddAsync(usage);
        }
        else
        {
            // Incrémenter l'utilisation existante
            usage.UsageCount += incrementBy;
            usage.LastUsed = now;
            _dbSet.Update(usage);
        }

        await _context.SaveChangesAsync();
        return usage;
    }

    public async Task<IEnumerable<FeatureUsage>> GetUserUsagesAsync(Guid userId, DateTime? fromDate = null)
    {
        var query = _dbSet.Where(u => u.UserId == userId);

        if (fromDate.HasValue)
        {
            query = query.Where(u => u.LastUsed >= fromDate.Value);
        }

        return await query.ToListAsync();
    }

    public async Task<IEnumerable<FeatureUsage>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(u => u.UserId == userId)
            .OrderByDescending(u => u.LastUsed)
            .ToListAsync();
    }

    public async Task<FeatureUsage?> GetByUserAndFeatureAsync(Guid userId, string featureCode, DateTime periodStart)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(u => u.UserId == userId && 
                       u.FeatureCode == featureCode && 
                       u.PeriodStart.Date == periodStart.Date)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> ResetUsageAsync(Guid userId, string featureCode)
    {
        var usages = await _dbSet
            .Where(u => u.UserId == userId && u.FeatureCode == featureCode)
            .ToListAsync();

        if (!usages.Any())
        {
            return false;
        }

        foreach (var usage in usages)
        {
            usage.UsageCount = 0;
            usage.LastUsed = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<Dictionary<Guid, int>> GetFeatureUsageStatsAsync(string featureCode, DateTime fromDate, DateTime toDate)
    {
        var usages = await _dbSet
            .Where(u => u.FeatureCode == featureCode && u.LastUsed >= fromDate && u.LastUsed <= toDate)
            .ToListAsync();

        return usages
            .GroupBy(u => u.UserId)
            .ToDictionary(g => g.Key, g => g.Sum(u => u.UsageCount));
    }

    public async Task<List<(Guid UserId, int UsageCount)>> GetTopUsersByUsageAsync(string featureCode, int limit, DateTime? fromDate = null)
    {
        var query = _dbSet.Where(u => u.FeatureCode == featureCode);

        if (fromDate.HasValue)
        {
            query = query.Where(u => u.LastUsed >= fromDate.Value);
        }

        var topUsers = await query
            .GroupBy(u => u.UserId)
            .Select(g => new { UserId = g.Key, TotalUsage = g.Sum(u => u.UsageCount) })
            .OrderByDescending(x => x.TotalUsage)
            .Take(limit)
            .ToListAsync();

        return topUsers.Select(u => (u.UserId, u.TotalUsage)).ToList();
    }

    public async Task<IEnumerable<FeatureUsage>> GetUsersOverLimitAsync(string? featureCode = null)
    {
        // Cette méthode nécessiterait une logique plus complexe impliquant des joins avec PlanFeature
        // Implémentation simplifiée pour respecter l'interface
        var query = _dbSet.AsQueryable();

        if (!string.IsNullOrEmpty(featureCode))
        {
            query = query.Where(u => u.FeatureCode == featureCode);
        }

        // Pour une implémentation complète, il faudrait joindre avec PlanFeature 
        // et filtrer où UsageCount > PlanFeature.Limit
        return await query
            .Where(u => u.UsageCount > 0) // Placeholder
            .OrderByDescending(u => u.UsageCount)
            .ToListAsync();
    }

    private static (DateTime start, DateTime end) GetPeriodDates(LimitPeriod period, DateTime now)
    {
        switch (period)
        {
            case LimitPeriod.Daily:
                return (now.Date, now.Date.AddDays(1).AddSeconds(-1));

            case LimitPeriod.Weekly:
                var startOfWeek = now.Date.AddDays(-(int)now.DayOfWeek);
                return (startOfWeek, startOfWeek.AddDays(7).AddSeconds(-1));

            case LimitPeriod.Monthly:
                var startOfMonth = new DateTime(now.Year, now.Month, 1);
                return (startOfMonth, startOfMonth.AddMonths(1).AddSeconds(-1));

            case LimitPeriod.Yearly:
                var startOfYear = new DateTime(now.Year, 1, 1);
                return (startOfYear, startOfYear.AddYears(1).AddSeconds(-1));

            case LimitPeriod.Total:
                return (DateTime.MinValue, DateTime.MaxValue);

            default:
                return (now.Date, now.Date.AddDays(1).AddSeconds(-1));
        }
    }
}