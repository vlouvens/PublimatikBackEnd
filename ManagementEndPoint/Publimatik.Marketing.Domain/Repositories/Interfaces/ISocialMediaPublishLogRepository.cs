using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface ISocialMediaPublishLogRepository : IGenericRepository<SocialMediaPublishLog>
{
    Task<IEnumerable<SocialMediaPublishLog>> GetByPublishingJobIdAsync(Guid publishingJobId);
    Task<IEnumerable<SocialMediaPublishLog>> GetByPostIdAsync(Guid postId);
    Task<IEnumerable<SocialMediaPublishLog>> GetByUserIdAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null);
}