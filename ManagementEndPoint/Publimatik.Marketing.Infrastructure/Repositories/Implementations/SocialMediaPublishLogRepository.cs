using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

public class SocialMediaPublishLogRepository : GenericRepository<SocialMediaPublishLog>, ISocialMediaPublishLogRepository
{
    public SocialMediaPublishLogRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<SocialMediaPublishLog>> GetByPublishingJobIdAsync(Guid publishingJobId)
    {
        return await _context.SocialMediaPublishLogs
            .Where(l => l.PublishingJobId == publishingJobId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<SocialMediaPublishLog>> GetByPostIdAsync(Guid postId)
    {
        return await _context.SocialMediaPublishLogs
            .Where(l => l.PostId == postId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<SocialMediaPublishLog>> GetByUserIdAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.SocialMediaPublishLogs
            .Include(l => l.PublishingJob)
            .Include(l => l.Post)
            .Where(l => l.UserId == userId);

        if (fromDate.HasValue)
            query = query.Where(l => l.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(l => l.CreatedAt <= toDate.Value);

        return await query
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
    }
}