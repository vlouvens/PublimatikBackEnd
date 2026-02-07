using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Impl�mentation compl�te du repository pour la gestion de la queue de publication
/// Optimis�e pour les performances et la scalabilit� avec support monitoring complet
/// </summary>
public class PublishingJobQueueRepository : GenericRepository<PublishingJobQueue>, IPublishingJobQueueRepository
{
    // Constantes pour les status
    private const string StatusQueued = "Queued";
    private const string StatusFailed = "Failed";
    private const string StatusCompleted = "Completed";
    private const string StatusProcessing = "Processing";
    private const string StatusCancelled = "Cancelled";
    private const int MaxRetryCount = 3;
    private const int DefaultPageSize = 50;

    public PublishingJobQueueRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetPendingJobsAsync()
    {
        var now = DateTime.UtcNow;
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Include(j => j.User)
            .Where(j => j.Status == StatusQueued && j.ScheduledFor <= now)
            .OrderBy(j => j.ScheduledFor)
            .ThenBy(j => j.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetJobsForRetryAsync()
    {
        var now = DateTime.UtcNow;
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Include(j => j.User)
            .Where(j => j.Status == StatusFailed && 
                       j.RetryCount < MaxRetryCount && 
                       (j.NextRetryAt == null || j.NextRetryAt <= now))
            .OrderBy(j => j.UpdatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetJobsByPostIdAsync(Guid postId)
    {
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Include(j => j.User)
            .Where(j => j.PostId == postId)
            .OrderBy(j => j.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetJobsByUserIdAsync(Guid userId, string? status = null, 
        string? platform = null, int skip = 0, int take = DefaultPageSize)
    {
        var query = _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Where(j => j.UserId == userId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(j => j.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(platform))
        {
            query = query.Where(j => j.Platform == platform);
        }

        return await query
            .OrderByDescending(j => j.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<bool> UpdateJobStatusAsync(Guid jobId, string status, string? errorMessage = null)
    {
        var now = DateTime.UtcNow;
        
        var updateProperties = new Dictionary<string, object>
        {
            { nameof(PublishingJobQueue.Status), status },
            { nameof(PublishingJobQueue.UpdatedAt), now }
        };

        if (!string.IsNullOrWhiteSpace(errorMessage))
        {
            updateProperties.Add(nameof(PublishingJobQueue.ErrorMessage), errorMessage);
            updateProperties.Add(nameof(PublishingJobQueue.LastError), errorMessage);
        }

        if (status == StatusCompleted || status == StatusFailed)
        {
            updateProperties.Add(nameof(PublishingJobQueue.ProcessedAt), now);
        }

        var rowsAffected = await _context.PublishingJobQueues
            .Where(j => j.Id == jobId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(j => j.Status, status)
                .SetProperty(j => j.ErrorMessage, errorMessage)
                .SetProperty(j => j.LastError, errorMessage)
                .SetProperty(j => j.UpdatedAt, now)
                .SetProperty(j => j.ProcessedAt,
                    status == StatusCompleted || status == StatusFailed ? now : (DateTime?)null));

        return rowsAffected > 0;
    }

    public async Task<bool> ScheduleRetryAsync(Guid jobId, DateTime nextRetryAt, string? errorMessage = null)
    {
        var now = DateTime.UtcNow;
        
        var rowsAffected = await _context.PublishingJobQueues
            .Where(j => j.Id == jobId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(j => j.Status, StatusFailed)
                .SetProperty(j => j.NextRetryAt, nextRetryAt)
                .SetProperty(j => j.RetryCount, j => j.RetryCount + 1)
                .SetProperty(j => j.ErrorMessage, errorMessage)
                .SetProperty(j => j.LastError, errorMessage)
                .SetProperty(j => j.UpdatedAt, now));

        return rowsAffected > 0;
    }

    public async Task<bool> MarkJobAsCompletedAsync(Guid jobId, string? externalId = null)
    {
        var now = DateTime.UtcNow;
        
        var rowsAffected = await _context.PublishingJobQueues
            .Where(j => j.Id == jobId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(j => j.Status, StatusCompleted)
                .SetProperty(j => j.ProcessedAt, now)
                .SetProperty(j => j.UpdatedAt, now)
                .SetProperty(j => j.ErrorMessage, (string?)null)
                .SetProperty(j => j.LastError, (string?)null));

        return rowsAffected > 0;
    }

    public async Task<int> GetQueuedJobsCountAsync()
    {
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .CountAsync(j => j.Status == StatusQueued);
    }

    public async Task<int> GetProcessingJobsCountAsync()
    {
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .CountAsync(j => j.Status == StatusProcessing);
    }

    public async Task<PublishingStatistics> GetPublishingStatisticsAsync(DateTime fromDate, DateTime toDate, Guid? userId = null)
    {
        var query = _context.PublishingJobQueues
            .AsNoTracking()
            .Where(j => j.CreatedAt >= fromDate && j.CreatedAt <= toDate);

        if (userId.HasValue)
        {
            query = query.Where(j => j.UserId == userId.Value);
        }

        var jobs = await query.ToListAsync();

        var statistics = new PublishingStatistics
        {
            FromDate = fromDate,
            ToDate = toDate,
            TotalJobs = jobs.Count,
            CompletedJobs = jobs.Count(j => j.Status == StatusCompleted),
            FailedJobs = jobs.Count(j => j.Status == StatusFailed),
            QueuedJobs = jobs.Count(j => j.Status == StatusQueued),
            ProcessingJobs = jobs.Count(j => j.Status == StatusProcessing),
            CancelledJobs = jobs.Count(j => j.Status == StatusCancelled),
            JobsByPlatform = jobs.GroupBy(j => j.Platform)
                .ToDictionary(g => g.Key, g => g.Count()),
            ErrorsByType = jobs.Where(j => !string.IsNullOrWhiteSpace(j.ErrorMessage))
                .GroupBy(j => ExtractErrorType(j.ErrorMessage))
                .ToDictionary(g => g.Key, g => g.Count())
        };

        return statistics;
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetJobsByStatusAsync(string status, int skip = 0, int take = DefaultPageSize)
    {
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Include(j => j.User)
            .Where(j => j.Status == status)
            .OrderByDescending(j => j.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<int> DeleteOldJobsAsync(DateTime olderThan, CancellationToken cancellationToken = default)
    {
        var jobsToDelete = await _context.PublishingJobQueues
            .Where(j => j.CreatedAt < olderThan && 
                       (j.Status == StatusCompleted || j.Status == StatusFailed || j.Status == StatusCancelled))
            .ToListAsync(cancellationToken);

        if (jobsToDelete.Any())
        {
            _context.PublishingJobQueues.RemoveRange(jobsToDelete);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return jobsToDelete.Count;
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetStuckJobsAsync(TimeSpan processingTimeout)
    {
        var timeoutThreshold = DateTime.UtcNow.Subtract(processingTimeout);
        
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Include(j => j.User)
            .Where(j => j.Status == StatusProcessing && j.UpdatedAt < timeoutThreshold)
            .ToListAsync();
    }

    public async Task<int> ResetStuckJobsAsync(TimeSpan processingTimeout)
    {
        var timeoutThreshold = DateTime.UtcNow.Subtract(processingTimeout);
        var now = DateTime.UtcNow;
        
        var rowsAffected = await _context.PublishingJobQueues
            .Where(j => j.Status == StatusProcessing && j.UpdatedAt < timeoutThreshold)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(j => j.Status, StatusQueued)
                .SetProperty(j => j.UpdatedAt, now)
                .SetProperty(j => j.ErrorMessage, "Job was reset due to processing timeout"));

        return rowsAffected;
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetFailureHistoryAsync(Guid userId, int daysBack = 30)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-daysBack);
        
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Where(j => j.UserId == userId && 
                       j.Status == StatusFailed && 
                       j.CreatedAt >= cutoffDate)
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> HasPendingJobForPostAsync(Guid postId, string platform)
    {
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .AnyAsync(j => j.PostId == postId && 
                          j.Platform == platform && 
                          (j.Status == StatusQueued || j.Status == StatusProcessing));
    }

    public async Task<int> CancelJobsForPostAsync(Guid postId, string reason)
    {
        var now = DateTime.UtcNow;
        
        var rowsAffected = await _context.PublishingJobQueues
            .Where(j => j.PostId == postId && (j.Status == StatusQueued || j.Status == StatusProcessing))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(j => j.Status, StatusCancelled)
                .SetProperty(j => j.UpdatedAt, now)
                .SetProperty(j => j.ErrorMessage, reason)
                .SetProperty(j => j.ProcessedAt, now));

        return rowsAffected;
    }

    /// <summary>
    /// Extrait le type d'erreur � partir du message d'erreur pour les statistiques
    /// </summary>
    private static string ExtractErrorType(string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
            return "Unknown";

        var lowerError = errorMessage.ToLowerInvariant();
        
        if (lowerError.Contains("timeout"))
            return "Timeout";
        if (lowerError.Contains("authentication") || lowerError.Contains("unauthorized"))
            return "Authentication";
        if (lowerError.Contains("rate limit") || lowerError.Contains("too many requests"))
            return "RateLimit";
        if (lowerError.Contains("network") || lowerError.Contains("connection"))
            return "Network";
        if (lowerError.Contains("validation") || lowerError.Contains("invalid"))
            return "Validation";
        if (lowerError.Contains("api") || lowerError.Contains("service"))
            return "ExternalAPI";
        
        return "Other";
    }

    /// <summary>
    /// M�thodes suppl�mentaires pour le monitoring et la maintenance
    /// </summary>
    
    public async Task<Dictionary<string, int>> GetJobCountsByStatusAsync()
    {
        var results = await _context.PublishingJobQueues
            .AsNoTracking()
            .GroupBy(j => j.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return results.ToDictionary(r => r.Status, r => r.Count);
    }

    public async Task<Dictionary<string, int>> GetJobCountsByPlatformAsync(DateTime? fromDate = null)
    {
        var query = _context.PublishingJobQueues.AsNoTracking();
        
        if (fromDate.HasValue)
        {
            query = query.Where(j => j.CreatedAt >= fromDate.Value);
        }

        var results = await query
            .GroupBy(j => j.Platform)
            .Select(g => new { Platform = g.Key, Count = g.Count() })
            .ToListAsync();

        return results.ToDictionary(r => r.Platform, r => r.Count);
    }

    public async Task<IEnumerable<PublishingJobQueue>> GetRecentJobsAsync(int count = 20)
    {
        return await _context.PublishingJobQueues
            .AsNoTracking()
            .Include(j => j.Post)
            .Include(j => j.User)
            .OrderByDescending(j => j.CreatedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<double> GetAverageProcessingTimeAsync(int daysBack = 7)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-daysBack);
        
        var completedJobs = await _context.PublishingJobQueues
            .AsNoTracking()
            .Where(j => j.Status == StatusCompleted && 
                       j.ProcessedAt.HasValue && 
                       j.CreatedAt >= cutoffDate)
            .Select(j => new { 
                CreatedAt = j.CreatedAt, 
                ProcessedAt = j.ProcessedAt!.Value 
            })
            .ToListAsync();

        if (!completedJobs.Any())
            return 0;

        var totalProcessingTime = completedJobs
            .Sum(j => (j.ProcessedAt - j.CreatedAt).TotalSeconds);

        return totalProcessingTime / completedJobs.Count;
    }
}