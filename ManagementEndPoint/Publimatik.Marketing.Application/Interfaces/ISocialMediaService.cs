using Publimatik.Marketing.Application.DTOs.SocialMedia;

namespace Publimatik.Marketing.Application.Interfaces;

public interface ISocialMediaService
{
    // Account Management
    Task<SocialMediaAccountDto> ConnectAccountAsync(Guid userId, ConnectSocialMediaAccountRequest request);
    Task<IEnumerable<SocialMediaAccountDto>> GetConnectedAccountsAsync(Guid userId);
    Task<bool> DisconnectAccountAsync(Guid userId, Guid accountId);
    Task<bool> RefreshTokenAsync(Guid accountId);
    
    // Publishing
    Task<bool> PublishPostAsync(Guid postId, string? platform = null);
    Task<bool> RetryFailedPostAsync(Guid postId, string? platform = null);
    Task<PublishingStatsDto> GetPublishingStatsAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null);
    
    // Queue Management
    Task<QueueStatusDto> GetQueueStatusAsync();
    Task<bool> ProcessPendingJobsAsync();
    Task<SocialMediaAccountDto> GetAccountByIdAsync(Guid userId, Guid accountId);
}

public interface ISocialMediaPublisher
{
    Task<bool> PublishToFacebookAsync(string content, string? ImageUrl, string accessToken, string pageId);
    Task<bool> PublishToInstagramAsync(string content, string? ImageUrl, string accessToken, string businessAccountId);
    Task<bool> PublishToLinkedInAsync(string content, string? ImageUrl, string accessToken, string organizationId);
    Task<bool> PublishToGoogleMyBusinessAsync(string content, string? ImageUrl, string accessToken, string locationId);
    Task<bool> PublishToTikTokAsync(string content, string? videoUrl, string accessToken, string userId);
}

public interface IBackgroundPublishingService
{
    Task StartAsync(CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
    Task ProcessScheduledPostsAsync();
    Task RetryFailedPostsAsync();
    Task EnqueuePostAsync(Guid postId);
}