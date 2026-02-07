using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface IMediaUploadRepository : IGenericRepository<MediaUpload>
{
    Task<MediaUpload?> GetByUploadSessionIdAsync(string uploadSessionId);
    Task<IEnumerable<MediaUpload>> GetPendingProcessingAsync();
    Task<IEnumerable<MediaUpload>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10);
    Task<IEnumerable<MediaUpload>> GetExpiredUploadsAsync(TimeSpan maxAge);
    Task<MediaUpload?> GetWithJobsAsync(Guid mediaUploadId);
}