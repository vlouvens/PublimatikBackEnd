using System.ComponentModel.DataAnnotations;
namespace Publimatik.Marketing.Application.DTOs.Settings
{
    /// <summary>
    /// DTO pour les paramètres utilisateur
    /// </summary>
    public class UserSettingsDto
    {
        public required Guid UserId { get; set; }
        public string? Language { get; set; }
        public string? Timezone { get; set; }
        public string? TimeZone { get; internal set; }
        public string? DateFormat { get; set; }
        public string? TimeFormat { get; set; }
        public bool EmailNotifications { get; set; }
        public bool PushNotifications { get; set; }
        public Dictionary<string, object>? CustomSettings { get; set; }
        public string? Theme { get; internal set; }
        public bool MarketingEmails { get; internal set; }
        public Dictionary<string, object>? Preferences { get; internal set; }
        public DateTime UpdatedAt { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres utilisateur
    /// </summary>
    public class UpdateUserSettingsDto
    {
        public string? Language { get; set; }
        public string? Timezone { get; set; }
        public string? TimeZone { get; internal set; }
        public string? DateFormat { get; set; }
        public string? TimeFormat { get; set; }
        public bool? EmailNotifications { get; set; }
        public bool? PushNotifications { get; set; }
        public Dictionary<string, object>? CustomSettings { get; set; }
        public string? Theme { get; internal set; }
        public bool? MarketingEmails { get; internal set; }
        public Dictionary<string, object>? Preferences { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de localisation
    /// </summary>
    public class LocalizationSettingsDto
    {
        public required string DefaultLanguage { get; set; }
        public List<string> AvailableLanguages { get; set; } = new();
        public bool AutoDetectLanguage { get; set; }
        public string? DefaultTimezone { get; set; }
        public string? DefaultTimeZone { get; internal set; }
        public string? DefaultDateFormat { get; set; }
        public string? DefaultTimeFormat { get; set; }
        public Dictionary<string, string>? CustomFormats { get; internal set; }
        public bool EnableRtlSupport { get; internal set; }
        public string? CurrencyFormat { get; internal set; }
        public string? NumberFormat { get; internal set; }
        public string? TimeFormat { get; internal set; }
        public string? DateFormat { get; internal set; }
        public List<string>? SupportedLanguages { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres de localisation
    /// </summary>
    public class UpdateLocalizationSettingsDto
    {
        public string? DefaultLanguage { get; set; }
        public List<string>? AvailableLanguages { get; set; }
        public bool? AutoDetectLanguage { get; set; }
        public string? DefaultTimezone { get; set; }
        public string? DefaultTimeZone { get; internal set; }
        public string? DefaultDateFormat { get; set; }
        public string? DefaultTimeFormat { get; set; }
        public List<string>? SupportedLanguages { get; internal set; }
        public string? DateFormat { get; internal set; }
        public string? NumberFormat { get; internal set; }
        public string? TimeFormat { get; internal set; }
        public Dictionary<string, string>? CustomFormats { get; internal set; }
        public bool? EnableRtlSupport { get; internal set; }
        public string? CurrencyFormat { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de thème
    /// </summary>
    public class ThemeSettingsDto
    {
        public required string ThemeName { get; set; }
        public string? PrimaryColor { get; set; }
        public string? SecondaryColor { get; set; }
        public bool DarkMode { get; set; }
        public Dictionary<string, string>? CustomCss { get; set; }
        public string? DefaultTheme { get; internal set; }
        public List<string>? AvailableThemes { get; internal set; }
        public bool? AllowUserCustomization { get; internal set; }
        public Dictionary<string, string>? CustomColors { get; internal set; }
        public Dictionary<string, string>? CustomFonts { get; internal set; }
        public object? CustomLogo { get; internal set; }
        public object? CustomFavicon { get; internal set; }
        public Dictionary<string, object>? ThemeOptions { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres de thème
    /// </summary>
    public class UpdateThemeSettingsDto
    {
        public string? ThemeName { get; set; }
        public string? PrimaryColor { get; set; }
        public string? SecondaryColor { get; set; }
        public bool? DarkMode { get; set; }
        public Dictionary<string, string>? CustomCss { get; set; }
        public string? DefaultTheme { get; internal set; }
        public List<string>? AvailableThemes { get; internal set; }
        public bool? AllowUserCustomization { get; internal set; }
        public Dictionary<string, string>? CustomColors { get; internal set; }
        public Dictionary<string, string>? CustomFonts { get; internal set; }
        public object? CustomLogo { get; internal set; }
        public object? CustomFavicon { get; internal set; }
        public Dictionary<string, object>? ThemeOptions { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres analytics
    /// </summary>
    public class AnalyticsSettingsDto
    {
        public bool EnableTracking { get; set; }
        public bool EnableGoogleAnalytics { get; set; }
        public string? GoogleAnalyticsId { get; set; }
        public bool EnableFacebookPixel { get; set; }
        public string? FacebookPixelId { get; set; }
        public int DataRetentionDays { get; set; }
        public bool? TrackingEnabled { get; internal set; }
        public string? AnalyticsProvider { get; internal set; }
        public bool? ShareDataEnabled { get; internal set; }
        public Dictionary<string, string>? ProviderSettings { get; internal set; }
        public int? RetentionDays { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres analytics
    /// </summary>
    public class UpdateAnalyticsSettingsDto
    {
        public bool? EnableTracking { get; set; }
        public bool? EnableGoogleAnalytics { get; set; }
        public string? GoogleAnalyticsId { get; set; }
        public bool? EnableFacebookPixel { get; set; }
        public string? FacebookPixelId { get; set; }
        public int? DataRetentionDays { get; set; }
        public int? RetentionDays { get; internal set; }
        public bool? ShareDataEnabled { get; internal set; }
        public Dictionary<string, string>? ProviderSettings { get; internal set; }
        public string? AnalyticsProvider { get; internal set; }
        public bool? TrackingEnabled { get; internal set; }
    }

    /// <summary>
    /// DTO pour les valeurs de paramètres
    /// </summary>
    public class SettingValueDto
    {
        public required string Key { get; set; }
        public required string Value { get; set; }
        public string? Description { get; set; }
        public string? Type { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? Category { get; internal set; }
        public bool IsPublic { get; internal set; }
        public bool IsReadOnly { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour une valeur de paramètre
    /// </summary>
    public class UpdateSettingValueDto
    {
        public required string Value { get; set; }
        public string? Description { get; set; }
    }

    /// <summary>
    /// DTO pour les paramètres globaux
    /// </summary>
    public class GlobalSettingsDto
    {
        public required string SiteName { get; set; }
        public string? SiteDescription { get; set; }
        public string? ContactEmail { get; set; }
        public bool MaintenanceMode { get; set; }
        public Dictionary<string, object>? SystemSettings { get; set; }
        public string? ApplicationName { get; internal set; }
        public string? ApplicationVersion { get; internal set; }
        public string? ApplicationUrl { get; internal set; }
        public bool RegistrationEnabled { get; internal set; }
        public bool EmailVerificationRequired { get; internal set; }
        public int MaxUsersPerAccount { get; internal set; }
        public Dictionary<string, object>? FeatureFlags { get; internal set; }
        public int MaxStoragePerUser { get; internal set; }
        public Dictionary<string, object>? Integrations { get; internal set; }
        public DateTime UpdatedAt { get; internal set; }
        public string? MaintenanceMessage { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres globaux
    /// </summary>
    public class UpdateGlobalSettingsDto
    {
        public string? SiteName { get; set; }
        public string? SiteDescription { get; set; }
        public string? ContactEmail { get; set; }
        public bool? MaintenanceMode { get; set; }
        public Dictionary<string, object>? SystemSettings { get; set; }
        public string? ApplicationName { get; internal set; }
        public string? ApplicationVersion { get; internal set; }
        public string? ApplicationUrl { get; internal set; }
        public string? MaintenanceMessage { get; internal set; }
        public bool? RegistrationEnabled { get; internal set; }
        public bool? EmailVerificationRequired { get; internal set; }
        public int? MaxUsersPerAccount { get; internal set; }
        public int? MaxStoragePerUser { get; internal set; }
        public Dictionary<string, object>? FeatureFlags { get; internal set; }
        public Dictionary<string, object>? Integrations { get; internal set; }
    }

    /// <summary>
    /// DTO pour le résultat d'import des paramètres
    /// </summary>
    public class ImportSettingsResultDto
    {
        public bool Success { get; set; }
        public int ImportedCount { get; set; }
        public int SkippedCount { get; set; }
        public int ErrorCount { get; set; }
        public List<string> Errors { get; set; } = new();
        public int TotalSettings { get; internal set; }
        public int ImportedSettings { get; internal set; }
        public int SkippedSettings { get; internal set; }
        public int FailedSettings { get; internal set; }
        public List<string>? Warnings { get; internal set; }
    }

    /// <summary>
    /// DTO pour les para   mètres de sécurité
    /// </summary>
    public class SecuritySettingsDto
    {
        public bool TwoFactorRequired { get; set; }
        public int PasswordMinLength { get; set; }
        public bool PasswordRequireUppercase { get; set; }
        public bool PasswordRequireLowercase { get; set; }
        public bool PasswordRequireNumbers { get; set; }
        public bool PasswordRequireSymbols { get; set; }
        public int MaxLoginAttempts { get; set; }
        public int LockoutDurationMinutes { get; set; }
        public JwtSettingsDto? Jwt { get; internal set; }
        public RateLimitSettingsDto? RateLimit { get; internal set; }
        public PasswordPolicyDto? PasswordPolicy { get; internal set; }
        public EncryptionSettingsDto? Encryption { get; internal set; }
        public CorsSettingsDto? Cors { get; internal set; }
        public bool EnableTwoFactor { get; internal set; }
        public bool RequireUppercase { get; internal set; }
        public List<string> AllowedIpRanges { get; internal set; }
        public int SessionTimeoutMinutes { get; internal set; }
        public int LoginAttemptLimit { get; internal set; }
        public bool RequireSpecialChars { get; internal set; }
        public bool RequireSymbols { get; internal set; }
        public bool RequireNumbers { get; internal set; }
        public bool RequireLowercase { get; internal set; }
    }
    public class JwtSettingsDto
    {
        public string? Issuer { get; set; }
        public string? Audience { get; set; }
        public string? SecretKey { get; set; }
        public int ExpirationMinutes { get; set; }
        public bool ValidateIssuer { get; set; }
        public bool ValidateAudience { get; set; }
        public bool ValidateLifetime { get; set; }
        public int RefreshTokenExpirationDays { get; internal set; }
        public bool EnableRefreshTokens { get; internal set; }
        public bool EnableJwtLogging { get; internal set; }
        public bool EnableJwtValidation { get; internal set; }
        public bool EnableTokenRevocation { get; internal set; }
        public bool EnableTokenBlacklisting { get; internal set; }
        public bool EnableTokenRotation { get; internal set; }
        public bool EnableTokenEncryption { get; internal set; }
        public bool EnableTokenCompression { get; internal set; }
        public bool EnableTokenAudienceValidation { get; internal set; }
        public bool EnableTokenSigning { get; internal set; }
        public bool EnableTokenExpirationValidation { get; internal set; }
        public bool EnableTokenClaimsValidation { get; internal set; }
        public bool EnableTokenReplayProtection { get; internal set; }
        public bool EnableTokenThrottling { get; internal set; }
        public bool EnableTokenRateLimiting { get; internal set; }
        public bool EnableTokenCaching { get; internal set; }
        public bool EnableTokenSignatureValidation { get; internal set; }
        public bool EnableTokenScopeValidation { get; internal set; }
        public bool EnableTokenIssuerValidation { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres de sécurité
    /// </summary>
    public class UpdateSecuritySettingsDto
    {
        public bool? TwoFactorRequired { get; set; }
        public int? PasswordMinLength { get; set; }
        public bool? PasswordRequireUppercase { get; set; }
        public bool? PasswordRequireLowercase { get; set; }
        public bool? PasswordRequireNumbers { get; set; }
        public bool? PasswordRequireSymbols { get; set; }
        public int? MaxLoginAttempts { get; set; }
        public int? LockoutDurationMinutes { get; set; }
        public bool? EnableTwoFactor { get; internal set; }
        public bool? RequireUppercase { get; internal set; }
        public bool? RequireLowercase { get; internal set; }
        public bool? RequireNumbers { get; internal set; }
        public bool? RequireSymbols { get; internal set; }
        public List<string>? AllowedIpRanges { get; internal set; }
        public int? LoginAttemptLimit { get; internal set; }
        public int? SessionTimeoutMinutes { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de réseaux sociaux
    /// </summary>
    public class SocialMediaSettingsDto
    {
        public bool AutoPost { get; set; }
        public Dictionary<string, bool> EnabledPlatforms { get; set; } = new();
        public Dictionary<string, string>? ApiKeys { get; set; }
        public Dictionary<string, Dictionary<string, string>>? PlatformSettings { get; set; }
        public FacebookSettingsDto? Facebook { get; internal set; }
        public InstagramSettingsDto? Instagram { get; internal set; }
        public LinkedInSettingsDto? LinkedIn { get; internal set; }
        public TwitterSettingsDto? Twitter { get; internal set; }
        public TikTokSettingsDto? TikTok { get; internal set; }
        public GoogleMyBusinessSettingsDto? GoogleMyBusiness { get; internal set; }
        public string? DefaultPostingTime { get; internal set; }
        public bool? EnableFacebook { get; internal set; }
        public bool EnableInstagram { get; internal set; }
        public bool? EnableTikTok { get; internal set; }
        public bool EnableTwitter { get; internal set; }
        public bool EnableLinkedIn { get; internal set; }
        public bool? EnableYouTube { get; internal set; }
        public Dictionary<string, string>? ApiSecrets { get; internal set; }
        public int? DefaultPostDelay { get; internal set; }
        public bool? EnableAnalyticsTracking { get; internal set; }
        public bool EnableAutoPublish { get; internal set; }
        public GeneralSocialSettingsDto? General { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres de réseaux sociaux
    /// </summary> 
    public class UpdateSocialMediaSettingsDto
    {
        public bool? AutoPost { get; set; }
        public List<string>? EnabledPlatforms { get; set; }
        public Dictionary<string, string>? ApiKeys { get; set; }
        public Dictionary<string, object>? PlatformSettings { get; set; }
        public bool? EnableFacebook { get; internal set; }
        public bool? EnableTwitter { get; internal set; }
        public bool? EnableInstagram { get; internal set; }
        public bool? EnableLinkedIn { get; internal set; }
        public bool? EnableTikTok { get; internal set; }
        public bool? EnableYouTube { get; internal set; }
        public Dictionary<string, string>? ApiSecrets { get; internal set; }
        public int? DefaultPostDelay { get; internal set; }
        public bool? EnableAutoPublish { get; internal set; }
        public bool? EnableAnalyticsTracking { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres d'email
    /// </summary>
    public class EmailSettingsDto
    {
        public required string SmtpHost { get; set; }
        public int SmtpPort { get; set; }
        public bool UseSsl { get; set; }
        public bool UseSSL { get; internal set; }
        public string? SmtpUsername { get; set; }
        public required string FromEmail { get; set; }
        public required string FromName { get; set; }
        public EmailProviderSettingsDto? Provider { get; internal set; }
        public EmailTemplateSettingsDto? Templates { get; internal set; }
        public EmailDeliverySettingsDto? Delivery { get; internal set; }
        public EmailSecuritySettingsDto Security { get; internal set; }
        public string Username { get; internal set; }
        public string Password { get; internal set; }
        public bool? EnableSsl { get; internal set; }
        public bool UseTLS { get; internal set; }
        public object ReplyToEmail { get; internal set; }
        public bool? EnableEmailTemplates { get; internal set; }
        public Dictionary<string, string> EmailTemplates { get; internal set; }
        public bool? EnableEmailQueue { get; internal set; }
        public int MaxEmailsPerHour { get; internal set; }
    }
    public class EmailSecuritySettingsDto
    {
        public bool EnableTwoFactorAuthentication { get; set; }
        public bool RequireStrongPasswords { get; set; }
        public int MaxFailedLoginAttempts { get; set; }
        public int LockoutDurationMinutes { get; set; }
        public bool EnableEmailVerification { get; set; }
        public bool EnableSsl { get; internal set; }
        public bool UseDefaultCredentials { get; internal set; }
        public int Port { get; internal set; }
    }

    public class EmailDeliverySettingsDto
    {

    }

    public class EmailTemplateSettingsDto
    {
        public string WelcomeTemplate { get; internal set; }
        public string PasswordResetTemplate { get; internal set; }
        public string NotificationTemplate { get; internal set; }
        public string CustomTemplate { get; internal set; }
        public string TemplatesPath { get; internal set; }
        public string DefaultTemplate { get; internal set; }
        public Dictionary<string, string> DefaultTemplates { get; internal set; }
    }

    public class EmailProviderSettingsDto
    {
        public string Provider { get; internal set; }
        public string Host { get; internal set; }
        public int Port { get; internal set; }
        public string Username { get; internal set; }
        public string Password { get; internal set; }
    }

    /// <summary>
    /// DTO pour mettre à jour les paramètres d'email
    /// </summary>
    public class UpdateEmailSettingsDto
    {
        public string? SmtpHost { get; set; }
        public int? SmtpPort { get; set; }
        public bool? UseSsl { get; set; }
        public string? SmtpUsername { get; set; }
        public string? SmtpPassword { get; set; }
        public string? FromEmail { get; set; }
        public string? FromName { get; set; }
        public string? Username { get; internal set; }
        public bool? EnableSsl { get; internal set; }
        public Dictionary<string, string>? Templates { get; internal set; }
        public string? Password { get; internal set; }
        public object ReplyToEmail { get; internal set; }
        public bool? EnableEmailTemplates { get; internal set; }
        public int? MaxEmailsPerHour { get; internal set; }
        public bool? EnableEmailQueue { get; internal set; }
    }
    public class FacebookSettingsDto
    {
        public string AppId { get; set; }
        public string AppSecret { get; set; }
        public string ApiVersion { get; set; }
        public List<string> RequiredPermissions { get; set; }
    }

    public class UpdateFacebookSettingsDto
    {
        public string? AppId { get; set; }
        public string? AppSecret { get; set; }
        public string? ApiVersion { get; set; }
        public List<string>? RequiredPermissions { get; set; }
    }
    public class TwitterSettingsDto
    {
        public string ApiKey { get; set; }
        public string ApiSecretKey { get; set; }
        public string AccessToken { get; set; }
        public string AccessTokenSecret { get; set; }
        public string BearerToken { get; set; }
        public string ApiSecret { get; internal set; }
        public string ApiVersion { get; internal set; }
    }

    public class UpdateTwitterSettingsDto
    {
        public string? ApiKey { get; set; }
        public string? ApiSecretKey { get; set; }
        public string? AccessToken { get; set; }
        public string? AccessTokenSecret { get; set; }
        public string? BearerToken { get; set; }
    }

    public class LinkedInSettingsDto
    {
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }
        public string RedirectUri { get; set; }
        public string ApiVersion { get; set; }
    }
    public class UpdateLinkedInSettingsDto
    {
        public string? ClientId { get; set; }
        public string? ClientSecret { get; set; }
        public string? RedirectUri { get; set; }
        public string? ApiVersion { get; set; }
    }

    public class YouTubeSettingsDto
    {
        public string ApiKey { get; set; }
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }
        public string ChannelId { get; set; }
    }

    public class UpdateYouTubeSettingsDto
    {
        public string? ApiKey { get; set; }
        public string? ClientId { get; set; }
        public string? ClientSecret { get; set; }
        public string? ChannelId { get; set; }
    }

    public class TikTokSettingsDto
    {
        public string ClientKey { get; set; }
        public string ClientSecret { get; set; }
        public string RedirectUri { get; set; }
        public string ApiVersion { get; set; }
        public string AppId { get; internal set; }
        public string AppSecret { get; internal set; }
    }
    public class GoogleMyBusinessSettingsDto
    {
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }
        public string RedirectUri { get; set; }
        public string ApiVersion { get; set; }
        public string BusinessAccountId { get; set; }
        public string ApiKey { get; internal set; }
    }

    public class UpdateTikTokSettingsDto
    {
        public string? ClientKey { get; set; }
        public string? ClientSecret { get; set; }
        public string? RedirectUri { get; set; }
        public string? ApiVersion { get; set; }
    }

    public class InstagramSettingsDto
    {
        public string AppId { get; set; }
        public string AppSecret { get; set; }
        public string ApiVersion { get; set; }
    }

    public class UpdateInstagramSettingsDto
    {
        public string? AppId { get; set; }
        public string? AppSecret { get; set; }
        public string? ApiVersion { get; set; }
    }

    /// <summary>
    /// 🔄 DTO pour l'exportation des paramètres
    /// </summary>
    public class SettingsExportDto
    {
        public required byte[] Data { get; init; }
        public required string Filename { get; init; }
        public required string ContentType { get; init; }
    }

    /// <summary>
    /// 🔄 DTO pour l'importation/exportation des paramètres
    /// </summary>
    public class SettingsImportExportDto
    {
        public Dictionary<string, object> Settings { get; init; } = new();
        public DateTime ExportedAt { get; init; }
        public string? Version { get; init; }
        public List<string>? Categories { get; init; }
    }

    public class SystemSettingDto
    {
        public string AppId { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime LastUpdated { get; set; }
        public bool IsPublic { get; set; }
        public bool IsReadOnly { get; set; }
        public string? DefaultValue { get; set; }
        public string? AllowedValues { get; set; }
        public string? ValidationRegex { get; set; }
        public string? DisplayName { get; set; }
        public string? DisplayOrder { get; set; }
    }

    public class SettingsErrorDto
    {
        public string Key { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string? Type { get; set; }
        public DateTime? LastUpdated { get; set; }
        public string Error { get; internal set; }
        public string Details { get; internal set; }
    }

    public class AppSettingsDto
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Description { get; set; }
        public ApplicationInfoDto Application { get; internal set; }
        public SecuritySettingsDto Security { get; internal set; }
        public DatabaseSettingsDto Database { get; internal set; }
        public EmailSettingsDto Email { get; internal set; }
        public SocialMediaSettingsDto SocialMedia { get; internal set; }
        public PaymentSettingsDto Payment { get; internal set; }
        public CacheSettingsDto Cache { get; internal set; }
        public LoggingSettingsDto Logging { get; internal set; }
        public MonitoringSettingsDto Monitoring { get; internal set; }
        public NotificationSettingsDto Notifications { get; internal set; }
    }

    public class PasswordPolicyDto
    {
        public int MinLength { get; set; }
        public bool RequireUppercase { get; set; }
        public bool RequireLowercase { get; set; }
        public bool RequireNumbers { get; set; }
        public bool RequireSymbols { get; set; }
        public int MaxLoginAttempts { get; set; }
        public int LockoutDurationMinutes { get; set; }
    }

    public class RateLimitSettingsDto
    {
        public int RateLimit { get; set; } = 100; // Default rate limit
        public int TimeWindowInSeconds { get; set; } = 60; // Default time window
        public bool EnableRateLimiting { get; set; } = true; // Default to enabled
        public int BurstLimit { get; set; } = 10; // Default burst limit
        public int RefillRate { get; set; } = 1; // Default refill rate per second
        public bool EnableBurstMode { get; set; } = false; // Default to disabled
        public bool EnableGlobalRateLimit { get; set; } = false; // Default to disabled
        public int GlobalRateLimit { get; set; } = 1000; // Default global rate limit
        public int GlobalTimeWindowInSeconds { get; set; } = 3600; // Default global time window
        public bool EnableClientRateLimiting { get; set; } = false; // Default to disabled
        public int ClientRateLimit { get; set; } = 500; // Default client rate limit
        public int ClientTimeWindowInSeconds { get; set; } = 3600; // Default client time window
        public bool EnableApiKeyRateLimiting { get; set; } = false; // Default to disabled
        public int ApiKeyRateLimit { get; set; } = 1000; // Default API key rate limit
        public int ApiKeyTimeWindowInSeconds { get; set; } = 3600; // Default API key time window
        public bool EnableUserRateLimiting { get; set; } = false; // Default to disabled
        public int UserRateLimit { get; set; } = 1000; // Default user rate limit
        public int UserTimeWindowInSeconds { get; set; } = 3600; // Default user time window
        public bool EnableEndpointRateLimiting { get; set; } = false; // Default to disabled
        public Dictionary<string, int> EndpointRateLimits { get; set; } = new(); // Default empty endpoint rate limits
        public Dictionary<string, int> EndpointTimeWindows { get; set; } = new(); // Default empty endpoint time windows
        public bool EnableDynamicRateLimiting { get; set; } = false; // Default to disabled
        public int DynamicRateLimit { get; set; } = 1000; // Default dynamic rate limit
        public int DynamicTimeWindowInSeconds { get; set; } = 3600; // Default dynamic time window
        public bool EnableCustomRateLimits { get; set; } = false; // Default to disabled
        public Dictionary<string, int> CustomRateLimits { get; set; } = new(); // Default empty custom rate limits
        public Dictionary<string, int> CustomTimeWindows { get; set; } = new(); // Default empty custom time windows
        public bool EnableRateLimitLogging { get; set; } = false; // Default to disabled
        public bool EnableRateLimitNotifications { get; set; } = false; // Default to disabled
        public Dictionary<string, EndpointRateLimitDto> EndpointLimits { get; internal set; }
        public Dictionary<string, UserTierRateLimitDto> UserTierLimits { get; internal set; }
    }

    public class SettingsErrorResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<SettingsErrorDto> Errors { get; set; } = new();
        public DateTime LastUpdated { get; set; }
    }

    public class SettingsUpdateResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<SettingsErrorDto> Errors { get; set; } = new();
        public Dictionary<string, object>? UpdatedSettings { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<string> UpdatedKeys { get; internal set; }
    }
    public class AdvancedSettingsConfigDto
    {
        public Dictionary<string, object> Settings { get; set; } = new();
        public DateTime LastUpdated { get; set; }
        public string? Version { get; set; }
        public List<string>? Categories { get; set; }
        public Dictionary<string, string> ValidationRules { get; internal set; }
        public bool EnableAutoBackup { get; internal set; }
        public TimeSpan AutoBackupInterval { get; internal set; }
        public int MaxBackupsToKeep { get; internal set; }
        public List<string> ReadOnlyKeys { get; internal set; }
        public List<string> SecureKeys { get; internal set; }
        public bool EnableAuditLogging { get; internal set; }
        public bool EnableEncryption { get; internal set; }
        public bool EnableValidation { get; internal set; }
        public bool EnableChangeTracking { get; internal set; }
    }
    public class SettingsUpdateDto
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public bool IsPublic { get; set; }
        public bool IsReadOnly { get; set; }
        public DateTime LastUpdated { get; set; }
    }
    public class SettingsHistoryDto
    {
        public string Key { get; set; } = string.Empty;
        public List<SettingValueDto> Changes { get; set; } = new();
        public DateTime LastUpdated { get; set; }
        public string? Category { get; set; }
        public string? Type { get; set; }
    }
    public class SettingsSearchResultDto
    {
        public List<SystemSettingDto> Settings { get; set; } = new();
        public int TotalCount { get; set; }
        public string? SearchTerm { get; set; }
        public string? Category { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    public class UpdateSystemSettingDto
    {
        [Required]
        public required string Key { get; init; }

        [Required]
        public required string Value { get; init; }

        public string? Description { get; init; }
        public string? Category { get; init; }
        public bool IsEncrypted { get; init; }
        public bool RequiresRestart { get; init; }
    }

    /// <summary>
    /// Mise à jour en lot de paramètres
    /// </summary>
    public class BulkUpdateSettingsDto
    {
        [Required]
        public required List<UpdateSystemSettingDto> Settings { get; init; }

        public bool ValidateOnly { get; init; }
        public bool IgnoreErrors { get; init; }
        public string? Reason { get; init; }
    }

    /// <summary>
    /// Sauvegarde des paramètres
    /// </summary>
    public class SettingsBackupDto
    {
        public required Guid Id { get; init; }
        public required string Name { get; init; }
        public string? Description { get; init; }
        public DateTime CreatedAt { get; init; }
        public required string CreatedBy { get; init; }
        public int SettingsCount { get; init; }
        public long BackupSize { get; init; }
        public required string BackupPath { get; init; }
        public required string Status { get; init; }
        public string? ErrorMessage { get; init; }
        public Dictionary<string, SystemSettingDto> Settings { get; internal set; }
    }

    /// <summary>
    /// Restauration des paramètres
    /// </summary>
    public class RestoreSettingsDto
    {
        [Required]
        public required Guid BackupId { get; init; }

        public bool OverwriteExisting { get; init; } = true;
        public List<string>? IncludeCategories { get; init; }
        public List<string>? ExcludeCategories { get; init; }
        public bool ValidateBeforeRestore { get; init; } = true;
        public string? Reason { get; init; }
    }

    /// <summary>
    /// Limite de taux par endpoint
    /// </summary>
    public class EndpointRateLimitDto
    {
        public required string Endpoint { get; init; }
        public int RequestsPerMinute { get; init; }
        public int BurstLimit { get; init; }
        public bool IsEnabled { get; init; }
    }

    /// <summary>
    /// Limite de taux par niveau utilisateur
    /// </summary>
    public class UserTierRateLimitDto
    {
        public required string Tier { get; init; }
        public int RequestsPerMinute { get; init; }
        public int RequestsPerHour { get; init; }
        public int RequestsPerDay { get; init; }
        public bool IsEnabled { get; init; }
    }

    public class EncryptionSettingsDto
    {
        public string? Algorithm { get; internal set; }
        public string? HashAlgorithm { get; internal set; }
        public string? Key { get; internal set; }
        public string? SecretKey { get; internal set; }
        public string? Username { get; internal set; }

    }

    public class CorsSettingsDto
    {
        public string? Algorithm { get; internal set; }

    }
    public class AuthorizationSettingsDto
    {
        public string? Algorithm { get; set; }
        public string? HashAlgorithm { get; set; }
        public string? Key { get; internal set; }
        public string? SecretKey { get; set; }
        public string? Username { get; set; }
    }

    public class ApplicationInfoDto
    {
        public string? ApplicationId { get; set; }
        public string? Name { get; internal set; }
        public string? Version { get; internal set; }
        public string? Environment { get; internal set; }
        public string? Description { get; internal set; }
        public string? SupportEmail { get; internal set; }
        public List<string?> SupportedLanguages { get; internal set; }
    }

    public class GeneralSocialSettingsDto
    {
        public string? ApplicationId { get; set; }
        public string? ApplicationName { get; set; }
        public string? ApplicationVersion { get; set; }
        public string? ApplicationUrl { get; set; }
        public string? DefaultLanguage { get; set; }
        public List<string>? SupportedLanguages { get; set; }
    }

    public class BackupSettingsDto
    {
        public string BackupPath { get; internal set; }
        public string BackupLocation { get; internal set; }
        public string BackupSchedule { get; internal set; }
    }

    public class MigrationSettingsDto
    {
        public string? MigrationPath { get; internal set; }
        public string? MigrationLocation { get; internal set; }
        public string? MigrationSchedule { get; internal set; }
        public bool EnableAutoMigration { get; internal set; }
        public bool EnableDataValidation { get; internal set; }
        public bool EnableErrorLogging { get; internal set; }
        public bool EnableBackupBeforeMigration { get; internal set; }
        public string? MigrationStrategy { get; internal set; }
    }

    public class DatabaseSettingsDto
    {
        public string? ConnectionString { get; set; }
        public string? DatabaseName { get; set; }
        public string? Provider { get; set; }
        public bool EnableMigrations { get; set; }
        public bool EnableSeeding { get; set; }
        public bool EnableLogging { get; set; }
        public bool EnableCaching { get; set; }
        public int CommandTimeout { get; set; }
        public bool EnableConnectionPooling { get; set; }
        public BackupSettingsDto Backup { get; internal set; }
        public MigrationSettingsDto Migration { get; internal set; }
    }

    public class UpdateDatabaseSettingsDto
    {
        public string? ConnectionString { get; set; }
        public string? DatabaseName { get; set; }
        public string? Provider { get; set; }
        public bool? EnableMigrations { get; set; }
        public bool? EnableSeeding { get; set; }
        public bool? EnableLogging { get; set; }
        public bool? EnableCaching { get; set; }
        public int? CommandTimeout { get; set; }
        public bool? EnableConnectionPooling { get; set; }

    }
    public class StripeSettingsDto
    {
        public string? ApiKey { get; set; }
        public string? ApiSecret { get; set; }
        public string? WebhookSecret { get; set; }
        public string? Currency { get; set; }
        public bool EnableSubscriptions { get; set; }
        public bool EnableOneTimePayments { get; set; }
        public bool EnableTestMode { get; set; }
        public bool EnableLogging { get; set; }
        public int MaxRetries { get; set; }
        public int RetryDelaySeconds { get; set; }
        public string PublishableKey { get; internal set; }
        public string SecretKey { get; internal set; }
        public string ApiVersion { get; internal set; }
    }

    public class UpdateStripeSettingsDto
    {
        public string? ApiKey { get; set; }
        public string? ApiSecret { get; set; }
        public string? WebhookSecret { get; set; }
        public string? Currency { get; set; }
        public bool? EnableSubscriptions { get; set; }
        public bool? EnableOneTimePayments { get; set; }
        public bool? EnableTestMode { get; set; }
        public bool? EnableLogging { get; set; }
        public int? MaxRetries { get; set; }
        public int? RetryDelaySeconds { get; set; }
    }

    public class PayPalSettingsDto
    {
        public string? ClientId { get; set; }
        public string? ClientSecret { get; set; }
        public string? ApiUrl { get; set; }
        public string? Currency { get; set; }
        public bool EnableSubscriptions { get; set; }
        public bool EnableOneTimePayments { get; set; }
        public bool EnableSandboxMode { get; set; }
        public bool EnableLogging { get; set; }
        public int MaxRetries { get; set; }
        public int RetryDelaySeconds { get; set; }
        public string Mode { get; internal set; }
    }

    public class UpdatePayPalSettingsDto
    {
        public string? ClientId { get; set; }
        public string? ClientSecret { get; set; }
        public string? ApiUrl { get; set; }
        public string? Currency { get; set; }
        public bool? EnableSubscriptions { get; set; }
        public bool? EnableOneTimePayments { get; set; }
        public bool? EnableSandboxMode { get; set; }
        public bool? EnableLogging { get; set; }
        public int? MaxRetries { get; set; }
        public int? RetryDelaySeconds { get; set; }
    }

    public class GeneralPaymentSettingsDto
    {
        public string? DefaultCurrency { get; set; }
        public bool EnablePaymentLogging { get; set; }
        public bool EnablePaymentNotifications { get; set; }
        public bool EnablePaymentAnalytics { get; set; }
        public bool EnablePaymentRefunds { get; set; }
        public bool EnablePaymentDisputes { get; set; }
        public bool EnablePaymentFraudDetection { get; set; }
        public bool EnablePaymentReconciliation { get; set; }
        public bool EnablePaymentTokenization { get; set; }
        public bool EnablePayment3DSecure { get; set; }
    }

    public class UpdateGeneralPaymentSettingsDto
    {
        public string? DefaultCurrency { get; set; }
        public bool? EnablePaymentLogging { get; set; }
        public bool? EnablePaymentNotifications { get; set; }
        public bool? EnablePaymentAnalytics { get; set; }
        public bool? EnablePaymentRefunds { get; set; }
        public bool? EnablePaymentDisputes { get; set; }
        public bool? EnablePaymentFraudDetection { get; set; }
        public bool? EnablePaymentReconciliation { get; set; }
        public bool? EnablePaymentTokenization { get; set; }
        public bool? EnablePayment3DSecure { get; set; }

    }
    public class PaymentSettingsDto
    {
        public StripeSettingsDto Stripe { get; internal set; }
        public GeneralPaymentSettingsDto General { get; internal set; }
        public PayPalSettingsDto PayPal { get; internal set; }
        public List<string> SupportedCurrencies { get; internal set; }
    }

    public class RedisCacheSettingsDto
    {
        public string? ConnectionString { get; set; }
        public string? InstanceName { get; set; }
        public int DefaultDatabase { get; set; }
        public bool EnableCompression { get; set; }
        public bool EnableDataProtection { get; set; }
        public bool EnableLogging { get; set; }
        public int ExpirationTimeInMinutes { get; set; }
        public bool EnableDistributedCache { get; set; }
        public bool EnableSlidingExpiration { get; set; }
        public bool EnableCacheInvalidation { get; set; }
    }

    public class MemoryCacheSettingsDto
    {
        public int CacheSizeLimit { get; set; }
        public TimeSpan ExpirationScanFrequency { get; set; }
        public bool EnableMemoryCache { get; set; }
        public bool EnableSlidingExpiration { get; set; }
        public bool EnableCacheInvalidation { get; set; }
        public bool EnableCacheCompression { get; set; }
        public bool EnableCacheLogging { get; set; }
    }

    public class DistributedCacheSettingsDto
    {
        public RedisCacheSettingsDto? Redis { get; internal set; }
        public MemoryCacheSettingsDto? Memory { get; internal set; }
        public bool EnableDistributedCache { get; internal set; }
        public bool EnableCacheCompression { get; internal set; }
        public bool EnableCacheLogging { get; internal set; }
        public bool EnableSlidingExpiration { get; internal set; }
        public bool EnableCacheInvalidation { get; internal set; }
    }


    public class CacheSettingsDto
    {
        public RedisCacheSettingsDto? Redis { get; internal set; }
        public MemoryCacheSettingsDto? Memory { get; internal set; }
        public DistributedCacheSettingsDto? Distributed { get; internal set; }
        public bool EnableCacheCompression { get; internal set; }
        public bool EnableCacheLogging { get; internal set; }
        public bool EnableSlidingExpiration { get; internal set; }
        public bool EnableCacheInvalidation { get; internal set; }
        public string DefaultProvider { get; internal set; }
        public string CacheProvider { get; internal set; }
    }

    public class TokenSettingsDto
    {
        public string? Algorithm { get; internal set; }
        public string? HashAlgorithm { get; internal set; }
        public string? Key { get; internal set; }
        public string? SecretKey { get; internal set; }
        public string? Username { get; internal set; }
        public bool EnableTokenEncryption { get; internal set; }
        public bool EnableTokenCompression { get; internal set; }
        public bool EnableTokenAudienceValidation { get; internal set; }
        public bool EnableTokenSigning { get; internal set; }
        public bool EnableTokenExpirationValidation { get; internal set; }
        public bool EnableTokenClaimsValidation { get; internal set; }
        public bool EnableTokenReplayProtection { get; internal set; }
        public bool EnableTokenThrottling { get; internal set; }
        public bool EnableTokenRateLimiting { get; internal set; }
        public bool EnableTokenCaching { get; internal set; }
        public bool EnableTokenSignatureValidation { get; internal set; }
        public bool EnableTokenScopeValidation { get; internal set; }
        public bool EnableTokenIssuerValidation { get; internal set; }
    }

    public class UpdateTokenSettingsDto
    {
        public string? Algorithm { get; set; }
        public string? HashAlgorithm { get; set; }
        public string? Key { get; set; }
        public string? SecretKey { get; set; }
        public string? Username { get; set; }
        public bool? EnableTokenEncryption { get; set; }
        public bool? EnableTokenCompression { get; set; }
        public bool? EnableTokenAudienceValidation { get; set; }
        public bool? EnableTokenSigning { get; set; }
        public bool? EnableTokenExpirationValidation { get; set; }
        public bool? EnableTokenClaimsValidation { get; set; }
        public bool? EnableTokenReplayProtection { get; set; }
        public bool? EnableTokenThrottling { get; set; }
        public bool? EnableTokenRateLimiting { get; set; }
        public bool? EnableTokenCaching { get; set; }
        public bool? EnableTokenSignatureValidation { get; set; }
        public bool? EnableTokenScopeValidation { get; set; }
        public bool? EnableTokenIssuerValidation { get; set; }

    }

    public class LogLevelSettingsDto
    {
        public string DefaultLogLevel { get; internal set; }
        public Dictionary<string, string> LogLevels { get; internal set; }
        public bool EnableFileLogging { get; internal set; }
        public bool EnableConsoleLogging { get; internal set; }
        public bool EnableDatabaseLogging { get; internal set; }
        public bool EnableEventLog { get; internal set; }
        public bool EnableDebugLogging { get; internal set; }
        public string LogFilePath { get; internal set; }
        public int MaxLogFileSizeMB { get; internal set; }
        public int MaxLogFiles { get; internal set; }
        public string Default { get; internal set; }
        public string Microsoft { get; internal set; }
        public string System { get; internal set; }
        public string EntityFramework { get; internal set; }
        public Dictionary<string, string> CustomLevels { get; internal set; }
    }

    public class UpdateLogLevelSettingsDto
    {
        public string? DefaultLogLevel { get; set; }
        public Dictionary<string, string>? LogLevels { get; set; }
        public bool? EnableFileLogging { get; set; }
        public bool? EnableConsoleLogging { get; set; }
        public bool? EnableDatabaseLogging { get; set; }
        public bool? EnableEventLog { get; set; }
        public bool? EnableDebugLogging { get; set; }
        public string? LogFilePath { get; set; }
        public int? MaxLogFileSizeMB { get; set; }
        public int? MaxLogFiles { get; set; }
    }

    public class ApiSettingsDto
    {
        public string? BaseUrl { get; internal set; }
        public string? ApiKey { get; internal set; }
        public string? ApiSecret { get; internal set; }
        public string? ApiVersion { get; internal set; }
        public bool EnableRateLimiting { get; internal set; }
        public bool EnableCaching { get; internal set; }
        public bool EnableLogging { get; internal set; }
        public bool EnableAuthentication { get; internal set; }
        public bool EnableAuthorization { get; internal set; }
        public List<string>? AllowedOrigins { get; internal set; }
        public List<string>? AllowedMethods { get; internal set; }
        public List<string>? AllowedHeaders { get; internal set; }
        public Dictionary<string, string>? ApiSecrets { get; internal set; }
        public int? DefaultPostDelay { get; internal set; }
        public bool? EnableAutoPublish { get; internal set; }
        public bool? EnableAnalyticsTracking { get; internal set; }
    }


    public class UpdateApiSettingsDto
    {
        public string? BaseUrl { get; set; }
        public string? ApiKey { get; set; }
        public string? ApiSecret { get; set; }
        public string? ApiVersion { get; set; }
        public bool? EnableRateLimiting { get; set; }
        public bool? EnableCaching { get; set; }
        public bool? EnableLogging { get; set; }
        public bool? EnableAuthentication { get; set; }
        public bool? EnableAuthorization { get; set; }
        public List<string>? AllowedOrigins { get; set; }
        public List<string>? AllowedMethods { get; set; }
        public List<string>? AllowedHeaders { get; set; }
        public Dictionary<string, string>? ApiSecrets { get; set; }
        public int? DefaultPostDelay { get; set; }
        public bool? EnableAutoPublish { get; set; }
        public bool? EnableAnalyticsTracking { get; set; }
    }

    public class LogFormattingSettingsDto
    {
        public string? DateFormat { get; internal set; }
        public string? TimeFormat { get; internal set; }
        public string? LogLevelFormat { get; internal set; }
        public string? MessageFormat { get; internal set; }
        public string? ExceptionFormat { get; internal set; }
        public string? CustomFormat { get; internal set; }
        public bool EnableJsonFormatting { get; internal set; }
        public bool EnableXmlFormatting { get; internal set; }
        public bool EnablePlainTextFormatting { get; internal set; }
        public bool EnableCustomFormatting { get; internal set; }
        public string MessageTemplate { get; internal set; }
    }

    public class UpdateLogFormattingSettingsDto
    {
        public string? DateFormat { get; set; }
        public string? TimeFormat { get; set; }
        public string? LogLevelFormat { get; set; }
        public string? MessageFormat { get; set; }
        public string? ExceptionFormat { get; set; }
        public string? CustomFormat { get; set; }
        public bool? EnableJsonFormatting { get; set; }
        public bool? EnableXmlFormatting { get; set; }
        public bool? EnablePlainTextFormatting { get; set; }
        public bool? EnableCustomFormatting { get; set; }
    }

    public class LoggingSettingsDto
    {
        public LogLevelSettingsDto? LogLevels { get; internal set; }
        public LogFormattingSettingsDto? Formatting { get; internal set; }
        public ApiSettingsDto Api { get; internal set; }
        public bool EnableFileLogging { get; internal set; }
        public bool EnableConsoleLogging { get; internal set; }
        public bool EnableDatabaseLogging { get; internal set; }
        public bool EnableEventLog { get; internal set; }
        public bool EnableDebugLogging { get; internal set; }
        public List<LogProviderSettingsDto> Providers { get; internal set; }
        public string LogLevel { get; internal set; }
    }

    public class UpdateLoggingSettingsDto
    {
        public LogLevelSettingsDto? LogLevels { get; set; }
        public LogFormattingSettingsDto? Formatting { get; set; }
        public ApiSettingsDto? Api { get; set; }
        public bool? EnableFileLogging { get; set; }
        public bool? EnableConsoleLogging { get; set; }
        public bool? EnableDatabaseLogging { get; set; }
        public bool? EnableEventLog { get; set; }
        public bool? EnableDebugLogging { get; set; }
    }

    public class LogProviderSettingsDto
    {
        public string? ProviderName { get; set; }
        public string? ConnectionString { get; set; }
        public string? LogFilePath { get; set; }
        public string? LogLevel { get; set; }
        public bool EnableLogging { get; set; }
        public bool EnableFileLogging { get; set; }
        public bool EnableDatabaseLogging { get; set; }
        public bool EnableEventLog { get; set; }
        public bool EnableDebugLogging { get; set; }
    }
    public class UpdateLogProviderSettingsDto
    {
        public string? ProviderName { get; set; }
        public string? ConnectionString { get; set; }
        public string? LogFilePath { get; set; }
        public string? LogLevel { get; set; }
        public bool? EnableLogging { get; set; }
        public bool? EnableFileLogging { get; set; }
        public bool? EnableDatabaseLogging { get; set; }
        public bool? EnableEventLog { get; set; }
        public bool? EnableDebugLogging { get; set; }
    }

    /// <summary>
    /// DTO pour les paramètres Prometheus
    /// </summary>
    public class PrometheusSettingsDto
    {
        public bool EnableMetrics { get; set; }
        public string? MetricsPath { get; set; }
        public int MetricsPort { get; set; }
        public bool EnableAuthentication { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public List<string>? AllowedHosts { get; internal set; }
        public Dictionary<string, string>? CustomLabels { get; internal set; }
        public int ScrapeIntervalSeconds { get; internal set; }
        public bool EnableHistogramMetrics { get; internal set; }
        public bool EnableCounterMetrics { get; internal set; }
        public bool EnableGaugeMetrics { get; internal set; }
        public bool EnableSummaryMetrics { get; internal set; }
        public string Endpoint { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de vérification de santé
    /// </summary>
    public class HealthCheckSettingsDto
    {
        public bool EnableHealthChecks { get; set; }
        public string? HealthCheckPath { get; set; }
        public int TimeoutSeconds { get; set; }
        public bool EnableDetailedErrors { get; set; }
        public List<HealthCheckDto>? Checks { get; internal set; }
        public Dictionary<string, string>? CustomHeaders { get; internal set; }
        public bool EnableCaching { get; internal set; }
        public int CacheDurationSeconds { get; internal set; }
        public bool EnableDatabase { get; internal set; }
        public bool EnableRedis { get; internal set; }
        public bool EnableExternalServices { get; internal set; }
        public string Endpoint { get; internal set; }
    }

    /// <summary>
    /// DTO pour une vérification de santé individuelle
    /// </summary>
    public class HealthCheckDto
    {
        public required string Name { get; set; }
        public required string Type { get; set; }
        public bool IsEnabled { get; set; }
        public int TimeoutSeconds { get; set; }
        public string? ConnectionString { get; set; }
        public Dictionary<string, object>? Parameters { get; set; }
        public List<string>? Tags { get; internal set; }
        public string? Description { get; internal set; }
        public int RetryCount { get; internal set; }
        public int RetryDelaySeconds { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de métriques
    /// </summary>
    public class MetricsSettingsDto
    {
        public bool EnableMetrics { get; set; }
        public string? Provider { get; set; }
        public PrometheusSettingsDto? Prometheus { get; internal set; }
        public bool EnablePerformanceCounters { get; internal set; }
        public bool EnableRequestMetrics { get; internal set; }
        public bool EnableDatabaseMetrics { get; internal set; }
        public bool EnableCacheMetrics { get; internal set; }
        public bool EnableCustomMetrics { get; internal set; }
        public Dictionary<string, object>? CustomSettings { get; internal set; }
        public int CollectionIntervalSeconds { get; internal set; }
        public int RetentionDays { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres d'alerte
    /// </summary>
    public class AlertingSettingsDto
    {
        public bool EnableAlerting { get; set; }
        public List<AlertRuleDto>? Rules { get; internal set; }
        public List<AlertChannelDto>? Channels { get; internal set; }
        public int EvaluationIntervalSeconds { get; internal set; }
        public bool EnableNotifications { get; internal set; }
        public string? DefaultChannel { get; internal set; }
        public Dictionary<string, object>? GlobalSettings { get; internal set; }
        public int MaxAlertsPerMinute { get; internal set; }
        public bool EnableAlertHistory { get; internal set; }
    }

    /// <summary>
    /// DTO pour une règle d'alerte
    /// </summary>
    public class AlertRuleDto
    {
        public required string Name { get; set; }
        public required string Expression { get; set; }
        public required string Severity { get; set; }
        public bool IsEnabled { get; set; }
        public string? Description { get; set; }
        public Dictionary<string, string>? Labels { get; set; }
        public Dictionary<string, string>? Annotations { get; set; }
        public int EvaluationIntervalSeconds { get; internal set; }
        public int ForDurationSeconds { get; internal set; }
        public List<string>? Channels { get; internal set; }
    }

    /// <summary>
    /// DTO pour un canal d'alerte
    /// </summary>
    public class AlertChannelDto
    {
        public required string Name { get; set; }
        public required string Type { get; set; }
        public bool IsEnabled { get; set; }
        public Dictionary<string, object>? Settings { get; set; }
        public string? Description { get; set; }
        public List<string>? Recipients { get; internal set; }
        public Dictionary<string, string>? Headers { get; internal set; }
        public string? Template { get; internal set; }
        public int RetryCount { get; internal set; }
        public int RetryDelaySeconds { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de surveillance
    /// </summary>
    public class MonitoringSettingsDto
    {
        public MetricsSettingsDto? Metrics { get; internal set; }
        public HealthCheckSettingsDto? HealthChecks { get; internal set; }
        public AlertingSettingsDto? Alerting { get; internal set; }
        public LoggingSettingsDto? Logging { get; internal set; }
        public bool EnableMonitoring { get; internal set; }
        public string? Environment { get; internal set; }
        public Dictionary<string, object>? GlobalTags { get; internal set; }
        public int DataRetentionDays { get; internal set; }
        public PrometheusSettingsDto Prometheus { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de notification email
    /// </summary>
    public class EmailNotificationSettingsDto
    {
        public bool EnableEmailNotifications { get; set; }
        public required string SmtpHost { get; set; }
        public int SmtpPort { get; set; }
        public bool UseSsl { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public required string FromEmail { get; set; }
        public required string FromName { get; set; }
        public Dictionary<string, string>? Templates { get; internal set; }
        public int MaxRetriesPerEmail { get; internal set; }
        public int RetryDelaySeconds { get; internal set; }
        public bool EnableBulkSending { get; internal set; }
        public int BulkSizeLimit { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres Firebase
    /// </summary>
    public class FirebaseSettingsDto
    {
        public bool EnableFirebase { get; set; }
        public required string ProjectId { get; set; }
        public required string ServiceAccountKey { get; set; }
        public string? DatabaseUrl { get; set; }
        public string? StorageBucket { get; set; }
        public Dictionary<string, object>? CustomClaims { get; internal set; }
        public bool EnableMessaging { get; internal set; }
        public bool EnableFirestore { get; internal set; }
        public bool EnableRealtimeDatabase { get; internal set; }
        public bool EnableStorage { get; internal set; }
        public Dictionary<string, string>? MessagingTemplates { get; internal set; }
        public string ServerKey { get; internal set; }
        public string SenderId { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres Apple Push Notification Service
    /// </summary>
    public class ApnsSettingsDto
    {
        public bool EnableApns { get; set; }
        public required string TeamId { get; set; }
        public required string KeyId { get; set; }
        public required string BundleId { get; set; }
        public required string PrivateKey { get; set; }
        public bool UseSandbox { get; set; }
        public Dictionary<string, string>? CustomPayload { get; internal set; }
        public int MaxRetries { get; internal set; }
        public int TimeoutSeconds { get; internal set; }
        public bool EnableBadgeCount { get; internal set; }
        public bool EnableSound { get; internal set; }
        public string? DefaultSound { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de notifications push
    /// </summary>
    public class PushNotificationSettingsDto
    {
        public bool EnablePushNotifications { get; set; }
        public FirebaseSettingsDto? Firebase { get; internal set; }
        public ApnsSettingsDto? Apns { get; internal set; }
        public string? DefaultProvider { get; internal set; }
        public Dictionary<string, string>? DefaultPayload { get; internal set; }
        public bool EnableScheduling { get; internal set; }
        public bool EnableTargeting { get; internal set; }
        public bool EnableAnalytics { get; internal set; }
        public int MaxNotificationsPerUser { get; internal set; }
        public Dictionary<string, object>? ProviderSettings { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de notifications SMS
    /// </summary>
    public class SmsNotificationSettingsDto
    {
        public bool EnableSmsNotifications { get; set; }
        public required string Provider { get; set; }
        public required string ApiKey { get; set; }
        public string? ApiSecret { get; set; }
        public string? FromPhoneNumber { get; set; }
        public Dictionary<string, string>? Templates { get; internal set; }
        public List<string>? SupportedCountries { get; internal set; }
        public int MaxRetries { get; internal set; }
        public int TimeoutSeconds { get; internal set; }
        public bool EnableDeliveryReports { get; internal set; }
        public Dictionary<string, object>? ProviderSettings { get; internal set; }
        public Dictionary<string, object> ProviderConfig { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de notifications in-app
    /// </summary>
    public class InAppNotificationSettingsDto
    {
        public bool EnableInAppNotifications { get; set; }
        public int MaxNotificationsPerUser { get; set; }
        public int RetentionDays { get; set; }
        public bool EnableRealTime { get; set; }
        public bool EnableBadgeCount { get; set; }
        public Dictionary<string, string>? Templates { get; internal set; }
        public List<string>? NotificationTypes { get; internal set; }
        public bool EnableGrouping { get; internal set; }
        public bool EnablePriority { get; internal set; }
        public Dictionary<string, object>? CustomSettings { get; internal set; }
    }

    /// <summary>
    /// DTO pour les paramètres de notifications
    /// </summary>
    public class NotificationSettingsDto
    {
        public EmailNotificationSettingsDto? Email { get; internal set; }
        public PushNotificationSettingsDto? Push { get; internal set; }
        public SmsNotificationSettingsDto? Sms { get; internal set; }
        public InAppNotificationSettingsDto? InApp { get; internal set; }
        public bool EnableNotifications { get; internal set; }
        public Dictionary<string, bool>? EnabledChannels { get; internal set; }
        public Dictionary<string, object>? GlobalSettings { get; internal set; }
        public bool EnableNotificationHistory { get; internal set; }
        public int HistoryRetentionDays { get; internal set; }
        public bool EnableUnsubscribe { get; internal set; }
    }
    
    public class SupportedLanguageDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string NativeName { get; set; } = string.Empty;
        public string? RegionCode { get; set; }
        public string Direction { get; set; } = "LTR";
        public int Priority { get; set; }
        public bool IsActive { get; set; }
        public bool IsDefault { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class CreateSupportedLanguageDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string NativeName { get; set; } = string.Empty;
        public string? RegionCode { get; set; }
        public string Direction { get; set; } = "LTR";
        public int Priority { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateSupportedLanguageDto
    {
        public string Name { get; set; } = string.Empty;
        public string NativeName { get; set; } = string.Empty;
        public string? RegionCode { get; set; }
        public string Direction { get; set; } = "LTR";
        public int Priority { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    public class TranslationDto
    {
        public string Key { get; set; } = string.Empty;
        public string Locale { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string? Category { get; set; }
        public DateTime UpdatedAt { get; set; }
    }



}

