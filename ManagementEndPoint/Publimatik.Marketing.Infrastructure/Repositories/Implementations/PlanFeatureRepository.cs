using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

public class PlanFeatureRepository : GenericRepository<PlanFeature>, IPlanFeatureRepository
{
    public PlanFeatureRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<PlanFeature>> GetByPlanAsync(Guid subscriptionPlanId)
    {
        return await _dbSet
        .Where(f => f.SubscriptionPlanId == subscriptionPlanId)
            .OrderBy(f => f.DisplayOrder)
            .ToListAsync();
    }

    public async Task<PlanFeature?> GetByPlanAndCodeAsync(Guid subscriptionPlanId, string featureCode)
    {
        return await _dbSet
        .FirstOrDefaultAsync(f => f.SubscriptionPlanId == subscriptionPlanId && f.FeatureCode == featureCode);
    }

    public async Task<bool> ExistsByPlanAndCodeAsync(Guid subscriptionPlanId, string featureCode, Guid? excludeId = null)
    {
    var query = _dbSet.Where(f => f.SubscriptionPlanId == subscriptionPlanId && f.FeatureCode == featureCode);

        if (excludeId.HasValue)
        {
            query = query.Where(f => f.Id != excludeId.Value);
        }

        return await query.AnyAsync();
    }

    public async Task<int> UpdateLimitsByFeatureCodeAsync(string featureCode, Dictionary<Guid, int> newLimits)
    {
        var features = await _dbSet
            .Where(f => f.FeatureCode == featureCode)
            .ToListAsync();

        int updatedCount = 0;

        foreach (var feature in features)
        {
            if (newLimits.TryGetValue(feature.SubscriptionPlanId, out int newLimit))
            {
                feature.Limit = newLimit;
                feature.UpdatedAt = DateTime.UtcNow;
                updatedCount++;
            }
        }

        if (updatedCount > 0)
        {
            await _context.SaveChangesAsync();
        }

        return updatedCount;
    }
}