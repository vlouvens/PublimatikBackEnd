using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.SocialMedia
{
    // Request DTOs
    public record ConnectSocialMediaAccountRequest(
        [Required] string Platform,
        [Required] string AccessToken,
        string? RefreshToken,
        string? AccountId,
        string? AccountName,
        DateTime? TokenExpiresAt,
        Dictionary<string, object>? PlatformMetadata
    );

    public record CreateSocialMediaPostRequest(
        [Required] string Title,
        [Required] string Content,
        [Required] DateTime? ScheduledDate,
        [Required] List<string> TargetPlatforms,
        string? ImageUrl,
        int MaxRetryAttempts = 3
    );

    public record UpdateSocialMediaPostRequest(
        string? Title,
        string? Content,
        DateTime? ScheduledDate,
        List<string>? TargetPlatforms,
        string? ImageUrl,
        int? MaxRetryAttempts
    );

    // Response DTOs
    public record SocialMediaAccountDto(
        Guid Id,
        string Platform,
        string AccountName,
        string AccountId,
        bool IsActive,
        bool TokenExpired,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record SocialMediaPostDto(
        Guid Id,
        string Title,
        string Content,
        DateTime? ScheduledDate,
        List<string> TargetPlatforms,
        string Status,
        string? ImageUrl,
        bool IsPublished,
        DateTime? PublishedAt,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record SocialMediaPostStatusDto(
        string Platform,
        string Status,
        string? ExternalPostId,
        string? ErrorMessage,
        DateTime? PublishedAt,
        int AttemptCount
    );

    public record SocialMediaPublishLogDto(
        Guid Id,
        Guid PostId,
        string Platform,
        string Action,
        string? Response,
        string? ErrorMessage,
        DateTime CreatedAt
    );

    public record PublishingStatsDto(
        int TotalScheduled,
        int TotalPublished,
        int TotalFailed,
        int PendingRetries,
        Dictionary<string, PlatformStatsDto> PlatformStats
    );

    public record PlatformStatsDto(
        string Platform,
        int Scheduled,
        int Published,
        int Failed,
        double SuccessRate
    );

    public record SocialMediaPostListResponse(
        IEnumerable<SocialMediaPostDto> Posts,
        int TotalCount,
        int Page,
        int PageSize
    );

    // Publishing Job DTOs
    public record PublishingJobDto(
        Guid Id,
        Guid PostId,
        Guid UserId,
        string Platform,
        DateTime? ScheduledFor,
        string Status,
        int RetryCount,
        string? ErrorMessage,
        DateTime? ProcessedAt,
        DateTime CreatedAt
    );

    public record QueueStatusDto(
        int TotalJobs,
        int QueuedJobs,
        int ProcessingJobs,
        int CompletedJobs,
        int FailedJobs,
        List<PublishingJobDto> UpcomingJobs
    );

    // Platform Configuration DTOs
    public class SocialMediaPlatformDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public List<string> SupportedMediaTypes { get; set; } = new();
        public int MaxContentLength { get; set; }
        public long MaxImageSize { get; set; }
        public long MaxVideoSize { get; set; }
        public List<string> SupportedImageFormats { get; set; } = new();
        public List<string> SupportedVideoFormats { get; set; } = new();
        public List<string> RequiredScopes { get; set; } = new();
        public string AuthType { get; set; } = string.Empty;
        public string ApiBaseUrl { get; set; } = string.Empty;
        public string DocumentationUrl { get; set; } = string.Empty;
        public bool RequiresMedia { get; set; }
        public string Color { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public RateLimitDto RateLimit { get; set; } = new();
    }

    public class RateLimitDto
    {
        public int RequestsPerHour { get; set; }
        public int BurstLimit { get; set; }
        public int WindowSizeMinutes { get; set; } = 60;
    }

    // Validation DTOs
    public class PlatformValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public string PlatformName { get; set; } = string.Empty;
        public int ContentLength { get; set; }
        public int MaxContentLength { get; set; }
        public int MediaCount { get; set; }
    }

    // Limits DTOs
    public class PlatformLimitStatus
    {
        public string PlatformName { get; set; } = string.Empty;
        public bool CanPublish { get; set; }
        public string? Reason { get; set; }
        public int HourlyLimit { get; set; }
        public int DailyLimit { get; set; }
        public int HourlyUsed { get; set; }
        public int DailyUsed { get; set; }
        public int RemainingHourly { get; set; }
        public int RemainingDaily { get; set; }
        public DateTime NextResetTime { get; set; }
    }

    // OAuth DTOs
    public class OAuthUrlResult
    {
        public bool Success { get; set; }
        public string? AuthorizationUrl { get; set; }
        public string? State { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string? Error { get; set; }
    }

    // Usage stats DTOs
    public class PlatformUsageStats
    {
        public string PlatformName { get; set; } = string.Empty;
        public string PlatformId { get; set; } = string.Empty;
        public int TotalUsers { get; set; }
        public int TotalAccounts { get; set; }
        public int TotalPublications { get; set; }
        public int SuccessfulPublications { get; set; }
        public int FailedPublications { get; set; }
        public double SuccessRate { get; set; }
        public TimeSpan AverageResponseTime { get; set; }
        public DateTime? LastActivity { get; set; }
        public bool IsActive { get; set; }
    }
}