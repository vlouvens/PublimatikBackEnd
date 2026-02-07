using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

public class MediaUploadRepository : GenericRepository<MediaUpload>, IMediaUploadRepository
{
    public MediaUploadRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<MediaUpload?> GetByUploadSessionIdAsync(string uploadSessionId)
    {
        return await _context.MediaUploads
            .Include(m => m.ProcessingJobs)
            .FirstOrDefaultAsync(m => m.UploadSessionId == uploadSessionId);
    }

    public async Task<IEnumerable<MediaUpload>> GetPendingProcessingAsync()
    {
        return await _context.MediaUploads
            .Where(m => m.Status == UploadStatus.Processing ||
                       (m.Status == UploadStatus.Uploading && m.UploadedChunks == m.TotalChunks))
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<MediaUpload>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 10)
    {
        return await _context.MediaUploads
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<MediaUpload>> GetExpiredUploadsAsync(TimeSpan maxAge)
    {
        var cutoffDate = DateTime.UtcNow - maxAge;

        return await _context.MediaUploads
            .Where(m => m.CreatedAt < cutoffDate &&
                       (m.Status == UploadStatus.Pending || m.Status == UploadStatus.Uploading))
            .ToListAsync();
    }

    public async Task<MediaUpload?> GetWithJobsAsync(Guid mediaUploadId)
    {
        return await _context.MediaUploads
            .Include(m => m.ProcessingJobs)
            .FirstOrDefaultAsync(m => m.Id == mediaUploadId);
    }
}