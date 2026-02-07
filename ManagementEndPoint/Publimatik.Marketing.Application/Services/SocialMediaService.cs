using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.SocialMedia;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Domain.Enums;

namespace Publimatik.Marketing.Application.Services
{
    public class SocialMediaService : ISocialMediaService
    {
        private readonly ISocialMediaAccountRepository _accountRepository;
        private readonly IPostRepository _postRepository;
        private readonly IPublishingJobQueueRepository _jobRepository;
        private readonly ISocialMediaPublishLogRepository _logRepository;
        private readonly ISocialMediaPublisher _publisher;
        private readonly ILogger<SocialMediaService> _logger;

        public SocialMediaService(
            ISocialMediaAccountRepository accountRepository,
            IPostRepository postRepository,
            IPublishingJobQueueRepository jobRepository,
            ISocialMediaPublishLogRepository logRepository,
            ISocialMediaPublisher publisher,
            ILogger<SocialMediaService> logger)
        {
            _accountRepository = accountRepository;
            _postRepository = postRepository;
            _jobRepository = jobRepository;
            _logRepository = logRepository;
            _publisher = publisher;
            _logger = logger;
        }

        #region Account Management

        public async Task<SocialMediaAccountDto> ConnectAccountAsync(Guid userId, ConnectSocialMediaAccountRequest request)
        {
            // Check if account already exists for this platform
            var existingAccount = await _accountRepository.GetByUserAndPlatformAsync(userId, request.Platform);
            if (existingAccount != null)
            {
                // Update existing account
                existingAccount.AccessToken = request.AccessToken;
                existingAccount.RefreshToken = request.RefreshToken ?? string.Empty;
                existingAccount.AccountId = request.AccountId ?? existingAccount.AccountId;
                existingAccount.AccountName = request.AccountName ?? existingAccount.AccountName;
                existingAccount.TokenExpiresAt = request.TokenExpiresAt ?? DateTime.UtcNow.AddDays(60);
                existingAccount.PlatformMetadata = request.PlatformMetadata ?? new Dictionary<string, object>();
                existingAccount.IsActive = true;
                existingAccount.UpdatedAt = DateTime.UtcNow;

                await _accountRepository.UpdateAsync(existingAccount);

                _logger.LogInformation("Updated existing social media account for user {UserId} on platform {Platform}",
                    userId, request.Platform);

                return MapToAccountDto(existingAccount);
            }

            // Create new account
            var account = new SocialMediaAccount
            {
                UserId = userId,
                Platform = request.Platform,
                AccessToken = request.AccessToken,
                RefreshToken = request.RefreshToken ?? string.Empty,
                AccountId = request.AccountId ?? Guid.NewGuid().ToString(),
                AccountName = request.AccountName ?? $"{request.Platform} Account",
                TokenExpiresAt = request.TokenExpiresAt ?? DateTime.UtcNow.AddDays(60),
                PlatformMetadata = request.PlatformMetadata ?? new Dictionary<string, object>(),
                IsActive = true
            };

            var createdAccount = await _accountRepository.AddAsync(account);

            _logger.LogInformation("Connected new social media account for user {UserId} on platform {Platform}",
                userId, request.Platform);

            return MapToAccountDto(createdAccount);
        }

        public async Task<IEnumerable<SocialMediaAccountDto>> GetConnectedAccountsAsync(Guid userId)
        {
            var accounts = await _accountRepository.GetByUserIdAsync(userId);
            return accounts.Select(MapToAccountDto);
        }

        public async Task<bool> DisconnectAccountAsync(Guid userId, Guid accountId)
        {
            var account = await _accountRepository.FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);
            if (account == null) return false;

            account.IsActive = false;
            account.UpdatedAt = DateTime.UtcNow;
            await _accountRepository.UpdateAsync(account);

            _logger.LogInformation("Disconnected social media account {AccountId} for user {UserId}", accountId, userId);
            return true;
        }

        public async Task<bool> RefreshTokenAsync(Guid accountId)
        {
            var account = await _accountRepository.GetByIdAsync(accountId);
            if (account == null) return false;

            // TODO: Implement token refresh logic for each platform
            // This would involve calling the respective platform's token refresh endpoint

            _logger.LogInformation("Token refresh requested for account {AccountId}", accountId);
            return true;
        }

        // Remplacement de la ligne problématique dans la méthode PublishPostAsync
        public async Task<bool> PublishPostAsync(Guid postId, string? platform = null)
        {
            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null) return false;

            // Correction : on récupère la liste des plateformes à publier en fonction du paramètre
            var platformsToPublish = string.IsNullOrEmpty(platform)
                ? [.. post.PlatformStatuses.Select(ps => ps.Platform?.Name).Where(name => !string.IsNullOrEmpty(name))]
                : new List<string> { platform };

            var success = true;
            foreach (var targetPlatform in platformsToPublish)
            {
                var result = await PublishToPlatformAsync(post, targetPlatform);
                if (!result) success = false;
            }

            return success;
        }

        private async Task<bool> PublishToPlatformAsync(Post post, string platform)
        {
            try
            {
                // Get user's account for this platform
                var account = await _accountRepository.GetByUserAndPlatformAsync(post.UserId, platform);
                if (account == null || !account.IsActive)
                {
                    _logger.LogWarning("No active account found for user {UserId} on platform {Platform}",
                        post.UserId, platform);
                    return false;
                }

                // Check token expiry
                if (account.TokenExpiresAt <= DateTime.UtcNow)
                {
                    _logger.LogWarning("Token expired for account {AccountId} on platform {Platform}",
                        account.Id, platform);
                    return false;
                }

                // Get first image from MediaFiles for legacy publisher compatibility
                var firstImageUrl = post.MediaFiles?.FirstOrDefault(m => m.Type == "Image")?.Url;
            
                bool publishResult = platform.ToLower() switch
                {
                    "facebook" => await _publisher.PublishToFacebookAsync(post.Content, firstImageUrl,
                        account.AccessToken, account.AccountId),
                    "instagram" => await _publisher.PublishToInstagramAsync(post.Content, firstImageUrl,
                        account.AccessToken, account.AccountId),
                    "linkedin" => await _publisher.PublishToLinkedInAsync(post.Content, firstImageUrl,
                        account.AccessToken, account.AccountId),
                    "googlemybusiness" => await _publisher.PublishToGoogleMyBusinessAsync(post.Content, firstImageUrl,
                        account.AccessToken, account.AccountId),
                    "tiktok" => await _publisher.PublishToTikTokAsync(post.Content, firstImageUrl,
                        account.AccessToken, account.AccountId),
                    _ => false
                };

                // Par celle-ci :
                var platformStatus = post.PlatformStatuses.FirstOrDefault(ps => ps.Platform != null && ps.Platform.Name == platform);
                if (platformStatus != null)
                {
                    platformStatus.Status = publishResult ? "Published" : "Failed";
                    platformStatus.PublishedAt = publishResult ? DateTime.UtcNow : null;
                   // platformStatus.Platform. AttemptCount++;
                }

                // Log the result
                await _logRepository.AddAsync(new SocialMediaPublishLog
                {
                    PostId = post.Id,
                    Platform = platform,
                    Action = publishResult ? "Published" : "Failed",
                    Response = publishResult ? "Success" : "Publishing failed",
                    ErrorMessage = publishResult ? null : "Publishing attempt failed"
                });

                await _postRepository.UpdateAsync(post);

                return publishResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing post {PostId} to platform {Platform}", post.Id, platform);
                return false;
            }
        }

        public async Task<bool> RetryFailedPostAsync(Guid postId, string? platform = null)
        {
            //var post = await _postRepository.GetByIdAsync(postId);
            //if (post == null) return false;

            //if (post.PublishingAttempts >= post.MaxRetryAttempts)
            //{
            //    _logger.LogWarning("Maximum retry attempts reached for post {PostId}", postId);
            //    return false;
            //}

            //post.PublishingAttempts++;
            //post.NextRetryAt = DateTime.UtcNow.AddMinutes(Math.Pow(2, post.PublishingAttempts)); // Exponential backoff

            //await _postRepository.UpdateAsync(post);

            return await PublishPostAsync(postId, platform);
        }

        public async Task<PublishingStatsDto> GetPublishingStatsAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var posts = await _postRepository.GetAllAsync();
            var userPosts = posts.Where(p => p.UserId == userId);

            if (fromDate.HasValue)
                userPosts = userPosts.Where(p => p.CreatedAt >= fromDate.Value);
            if (toDate.HasValue)
                userPosts = userPosts.Where(p => p.CreatedAt <= toDate.Value);

            var totalScheduled = userPosts.Count();
            var totalPublished = userPosts.Count(p => p.IsPublished);
            var totalFailed = userPosts.Count(p => p.Status == "Failed");
            // Remplacement de la ligne problématique dans la méthode GetPublishingStatsAsync
            var pendingRetries = userPosts.Sum(p => p.PlatformStatuses.Count(ps => ps.NextRetryAt.HasValue && ps.NextRetryAt > DateTime.UtcNow));

            var platformStats = userPosts
                .SelectMany(p => p.PlatformStatuses.Select(platform => new { Platform = platform, Post = p }))
                .GroupBy(x => x.Platform);
            //.ToDictionary(g => g.Key, g => new PlatformStatsDto(
            //    g.Key,
            //    g.Count(),
            //    g.Count(x => x.Post.PlatformStatuses.Any(ps => ps.Platform == x.Platform && ps.Status == "Published")),
            //    g.Count(x => x.Post.PlatformStatuses.Any(ps => ps.Platform == x.Platform && ps.Status == "Failed")),
            //    g.Count() > 0 ? (double)g.Count(x => x.Post.PlatformStatuses.Any(ps => ps.Platform == x.Platform && ps.Status == "Published")) / g.Count() * 100 : 0
            //));

            return null!;
                //new PublishingStatsDto(totalScheduled, totalPublished, totalFailed, pendingRetries, platformStats);
        }

        #endregion

        #region Queue Management

        public async Task<QueueStatusDto> GetQueueStatusAsync()
        {
            var allJobs = await _jobRepository.GetAllAsync();

            var totalJobs = allJobs.Count();
            var queuedJobs = allJobs.Count(j => j.Status == "Queued");
            var processingJobs = allJobs.Count(j => j.Status == "Processing");
            var completedJobs = allJobs.Count(j => j.Status == "Completed");
            var failedJobs = allJobs.Count(j => j.Status == "Failed");

            var upcomingJobs = allJobs
                .Where(j => j.Status == "Queued" && j.ScheduledFor > DateTime.UtcNow)
                .OrderBy(j => j.ScheduledFor)
                .Take(10)
                .Select(MapToJobDto);

            return new QueueStatusDto(totalJobs, queuedJobs, processingJobs, completedJobs, failedJobs, upcomingJobs.ToList());
        }

        public async Task<bool> ProcessPendingJobsAsync()
        {
            var pendingJobs = await _jobRepository.GetPendingJobsAsync();

            foreach (var job in pendingJobs)
            {
                try
                {
                    job.Status = "Processing";
                    await _jobRepository.UpdateAsync(job);

                    var success = await PublishToPlatformAsync(job.Post, job.Platform);

                    job.Status = success ? "Completed" : "Failed";
                    job.ProcessedAt = DateTime.UtcNow;
                    if (!success)
                    {
                        job.RetryCount++;
                    }

                    await _jobRepository.UpdateAsync(job);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing job {JobId}", job.Id);
                    job.Status = "Failed";
                    job.ErrorMessage = ex.Message;
                    job.ProcessedAt = DateTime.UtcNow;
                    await _jobRepository.UpdateAsync(job);
                }
            }

            return true;
        }

        #endregion

        #region Helper Methods

        private SocialMediaAccountDto MapToAccountDto(SocialMediaAccount account)
        {
            return new SocialMediaAccountDto(
                account.Id,
                account.Platform,
                account.AccountName,
                account.AccountId,
                account.IsActive,
                account.TokenExpiresAt <= DateTime.UtcNow,
                account.CreatedAt,
                account.UpdatedAt
            );
        }

      

        private PublishingJobDto MapToJobDto(PublishingJobQueue job)
        {
            return new PublishingJobDto(
                job.Id,
                job.PostId,
                job.UserId,
                job.Platform,
                job.ScheduledFor,
                job.Status,
                job.RetryCount,
                job.ErrorMessage,
                job.ProcessedAt,
                job.CreatedAt
            );
        }

        public async Task<SocialMediaAccountDto> GetAccountByIdAsync(Guid userId, Guid accountId)
        {
            var account = await _accountRepository.FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);
            if (account == null)
                throw new KeyNotFoundException($"Account {accountId} not found for user {userId}");

            return MapToAccountDto(account);
        }
        #endregion
    }

}
