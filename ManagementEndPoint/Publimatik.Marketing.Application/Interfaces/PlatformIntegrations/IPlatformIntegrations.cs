using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Enums;

namespace Publimatik.Marketing.Application.Interfaces.PlatformIntegrations;

/// <summary>
/// Interface de base pour l'intégration avec les plateformes sociales
/// Suit le pattern Strategy pour supporter différentes plateformes
/// </summary>
public interface IPlatformIntegration
{
    Task<bool> IsAvailableAsync();
    Task<PlatformPublishResult> PublishPostAsync(Post post, PlatformCredentials credentials);
    Task<PostMetrics> GetPostMetricsAsync(string platformPostId, PlatformCredentials credentials);
    Task<bool> DeletePostAsync(string platformPostId, PlatformCredentials credentials);
    Task<PlatformValidationResult> ValidatePostAsync(Post post);
}

/// <summary>
/// Interface pour l'intégration Facebook
/// </summary>
public interface IFacebookIntegration : IPlatformIntegration
{
    Task<string> GetPageAccessTokenAsync(string userAccessToken, string pageId);
    Task<IEnumerable<FacebookPage>> GetUserPagesAsync(string userAccessToken);
    Task<PlatformPublishResult> PublishToPageAsync(Post post, string pageAccessToken, string pageId);
    Task<PlatformPublishResult> PublishToGroupAsync(Post post, string userAccessToken, string groupId);
}

/// <summary>
/// Interface pour l'intégration Instagram
/// </summary>
public interface IInstagramIntegration : IPlatformIntegration
{
    Task<PlatformPublishResult> PublishPhotoAsync(Post post, PlatformCredentials credentials);
    Task<PlatformPublishResult> PublishCarouselAsync(Post post, PlatformCredentials credentials);
    Task<PlatformPublishResult> PublishVideoAsync(Post post, PlatformCredentials credentials);
    Task<PlatformPublishResult> PublishStoryAsync(Post post, PlatformCredentials credentials);
}

/// <summary>
/// Interface pour l'intégration LinkedIn
/// </summary>
public interface ILinkedInIntegration : IPlatformIntegration
{
    Task<PlatformPublishResult> PublishToProfileAsync(Post post, PlatformCredentials credentials);
    Task<PlatformPublishResult> PublishToCompanyPageAsync(Post post, string companyId, PlatformCredentials credentials);
    Task<IEnumerable<LinkedInCompany>> GetUserCompaniesAsync(PlatformCredentials credentials);
}

/// <summary>
/// Interface pour l'intégration Twitter/X
/// </summary>
public interface ITwitterIntegration : IPlatformIntegration
{
    Task<PlatformPublishResult> PublishTweetAsync(Post post, PlatformCredentials credentials);
    Task<PlatformPublishResult> PublishThreadAsync(Post post, PlatformCredentials credentials);
    Task<bool> IsThreadNecessaryAsync(string content);
}

/// <summary>
/// Interface pour l'intégration TikTok
/// </summary>
public interface ITikTokIntegration : IPlatformIntegration
{
    Task<PlatformPublishResult> PublishVideoAsync(Post post, PlatformCredentials credentials);
    Task<VideoUploadStatus> GetVideoUploadStatusAsync(string uploadId, PlatformCredentials credentials);
}

/// <summary>
/// Interface pour l'intégration YouTube
/// </summary>
public interface IYouTubeIntegration : IPlatformIntegration
{
    Task<PlatformPublishResult> PublishVideoAsync(Post post, PlatformCredentials credentials);
    Task<PlatformPublishResult> PublishShortsAsync(Post post, PlatformCredentials credentials);
    Task<VideoUploadStatus> GetVideoUploadStatusAsync(string videoId, PlatformCredentials credentials);
}

/// <summary>
/// Classes de données pour les résultats et métadonnées
/// </summary>
public class PlatformPublishResult
{
    public bool Success { get; set; }
    public string? PlatformPostId { get; set; }
    public string? PostUrl { get; set; }
    public string? ErrorMessage { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
    public DateTime PublishedAt { get; set; }
}

public class PlatformValidationResult
{
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
    public Dictionary<string, object> Suggestions { get; set; } = new();
}

public class PlatformCredentials
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public Dictionary<string, string> AdditionalData { get; set; } = new();
}

public class PostMetrics
{
    public int Views { get; set; }
    public int Likes { get; set; }
    public int Comments { get; set; }
    public int Shares { get; set; }
    public int Clicks { get; set; }
    public int Impressions { get; set; }
    public double EngagementRate { get; set; }
    public DateTime LastUpdated { get; set; }
    public Dictionary<string, object> PlatformSpecificMetrics { get; set; } = new();
}

public class FacebookPage
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

public class LinkedInCompany
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
}

public class VideoUploadStatus
{
    public string UploadId { get; set; } = string.Empty;
    public VideoProcessingStatus Status { get; set; }
    public int ProgressPercentage { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum VideoProcessingStatus
{
    Uploading,
    Processing,
    Completed,
    Failed
}
