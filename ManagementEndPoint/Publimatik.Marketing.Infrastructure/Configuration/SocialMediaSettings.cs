namespace Publimatik.Marketing.Infrastructure.Configuration;

public class SocialMediaSettings
{
    public FacebookSettings Facebook { get; set; } = new();
    public InstagramSettings Instagram { get; set; } = new();
    public LinkedInSettings LinkedIn { get; set; } = new();
    public GoogleMyBusinessSettings GoogleMyBusiness { get; set; } = new();
    public TikTokSettings TikTok { get; set; } = new();
    public PublishingSettings PublishingSettings { get; set; } = new();
}

public class FacebookSettings
{
    public string AppId { get; set; } = string.Empty;
    public string AppSecret { get; set; } = string.Empty;
    public string ApiVersion { get; set; } = "v18.0";
    public string BasUSl { get; set; } = "https://graph.facebook.com";
    public string Scopes { get; set; } = string.Empty;
}

public class InstagramSettings
{
    public string ApiVersion { get; set; } = "v18.0";
    public string BasUSl { get; set; } = "https://graph.facebook.com";
    public string RequiredScopes { get; set; } = string.Empty;
}

public class LinkedInSettings
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string BasUSl { get; set; } = "https://api.linkedin.com";
    public string ApiVersion { get; set; } = "v2";
    public string Scopes { get; set; } = string.Empty;
}

public class GoogleMyBusinessSettings
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string BasUSl { get; set; } = "https://mybusiness.googleapis.com";
    public string ApiVersion { get; set; } = "v4";
    public string Scopes { get; set; } = string.Empty;
}

public class TikTokSettings
{
    public string ClientKey { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string BasUSl { get; set; } = "https://open-api.tiktok.com";
    public string ApiVersion { get; set; } = "v1.3";
    public string Scopes { get; set; } = string.Empty;
}

public class PublishingSettings
{
    public int MaxRetryAttempts { get; set; } = 3;
    public int RetryDelayMinutes { get; set; } = 5;
    public int BatchProcessingSize { get; set; } = 10;
    public int QueueProcessingIntervalMinutes { get; set; } = 5;
    public int FailedPostRetryIntervalMinutes { get; set; } = 30;
    public int TokenRefreshThresholdDays { get; set; } = 1;
}