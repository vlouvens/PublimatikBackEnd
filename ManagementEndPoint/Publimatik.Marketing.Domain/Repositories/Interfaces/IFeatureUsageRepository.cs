using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface IFeatureUsageRepository : IGenericRepository<FeatureUsage>
{
    Task<FeatureUsage?> GetCurrentUsageAsync(Guid userId, string featureCode, LimitPeriod period);
    Task<FeatureUsage> IncrementUsageAsync(Guid userId, string featureCode, LimitPeriod period, int incrementBy = 1);
    Task<IEnumerable<FeatureUsage>> GetUserUsagesAsync(Guid userId, DateTime? fromDate = null);
    Task<IEnumerable<FeatureUsage>> GetByUserIdAsync(Guid userId); // Ajout de la méthode manquante
    Task<FeatureUsage?> GetByUserAndFeatureAsync(Guid userId, string featureCode, DateTime periodStart); // Ajout de la méthode manquante
    Task<bool> ResetUsageAsync(Guid userId, string featureCode);
    Task<Dictionary<Guid, int>> GetFeatureUsageStatsAsync(string featureCode, DateTime fromDate, DateTime toDate);
    Task<List<(Guid UserId, int UsageCount)>> GetTopUsersByUsageAsync(string featureCode, int limit, DateTime? fromDate = null);
    Task<IEnumerable<FeatureUsage>> GetUsersOverLimitAsync(string? featureCode = null);
}