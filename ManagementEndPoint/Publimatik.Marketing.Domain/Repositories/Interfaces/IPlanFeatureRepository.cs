using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface IPlanFeatureRepository : IGenericRepository<PlanFeature>
{
    Task<IEnumerable<PlanFeature>> GetByPlanAsync(Guid subscriptionPlanId);
    Task<PlanFeature?> GetByPlanAndCodeAsync(Guid subscriptionPlanId, string featureCode);
    Task<bool> ExistsByPlanAndCodeAsync(Guid subscriptionPlanId, string featureCode, Guid? excludeId = null);
    Task<int> UpdateLimitsByFeatureCodeAsync(string featureCode, Dictionary<Guid, int> newLimits);
}