namespace Publimatik.Marketing.Application.DTOs.Multilingual
{
    // DTOs pour les paramètres système
    public record AppSettingDto(
        string Key,
        string Value,
        string? Description,
        string Type,
        string Category,
        bool IsPublic,
        DateTime UpdatedAt
    );

    public record CreateAppSettingDto(
        string Key,
        string Value,
        string? Description = null,
        string Type = "string",
        string Category = "general",
        bool IsPublic = false
    );

    public record UpdateAppSettingDto(
        string? Value = null,
        string? Description = null,
        string? Type = null,
        string? Category = null,
        bool? IsPublic = null
    );

    // DTOs pour l'audit des paramètres
    public record SettingsAuditDto(
        Guid Id,
        string Key,
        string? OldValue,
        string NewValue,
        string Action,
        Guid? UserId,
        string? UserName,
        DateTime CreatedAt,
        Dictionary<string, object>? Metadata
    );

    // DTOs pour les événements analytics
    public record AnalyticsEventDto(
        Guid Id,
        string EventType,
        Guid? UserId,
        string? SessionId,
        Dictionary<string, object> Properties,
        Dictionary<string, object>? Metadata,
        DateTime CreatedAt
    );

    public record CreateAnalyticsEventDto(
        string EventType,
        Guid? UserId = null,
        string? SessionId = null,
        Dictionary<string, object>? Properties = null,
        Dictionary<string, object>? Metadata = null
    );

    // DTOs pour les thèmes
    public record ThemeDto(
        Guid Id,
        string Code,
        bool IsActive,
        bool IsDefault,
        Dictionary<string, string> CssVariables,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string Name,
        string? Description
    );

    public record CreateThemeDto(
        string Code,
        Dictionary<string, string> CssVariables,
        bool IsActive = true,
        Dictionary<string, ThemeTranslationData> Translations = null!
    );

    public record UpdateThemeDto(
        Dictionary<string, string>? CssVariables = null,
        bool? IsActive = null,
        Dictionary<string, ThemeTranslationData>? Translations = null
    );

    public record ThemeTranslationData(
        string Name,
        string? Description = null
    );

    // DTOs pour les webhooks
    public record WebhookDto(
        Guid Id,
        string Name,
        string Url,
        List<string> Events,
        bool IsActive,
        string? Secret,
        Dictionary<string, string>? Headers,
        int RetryCount,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record CreateWebhookDto(
        string Name,
        string Url,
        List<string> Events,
        bool IsActive = true,
        string? Secret = null,
        Dictionary<string, string>? Headers = null
    );

    public record UpdateWebhookDto(
        string? Name = null,
        string? Url = null,
        List<string>? Events = null,
        bool? IsActive = null,
        string? Secret = null,
        Dictionary<string, string>? Headers = null
    );

    // DTOs pour les logs de webhook
    public record WebhookLogDto(
        Guid Id,
        Guid WebhookId,
        string WebhookName,
        string EventType,
        int StatusCode,
        string? Response,
        string? ErrorMessage,
        TimeSpan ResponseTime,
        bool IsSuccess,
        DateTime CreatedAt
    );

    // DTOs pour les préférences de notification
    public record NotificationPreferenceDto(
        Guid Id,
        Guid UserId,
        string Channel,
        string Type,
        bool IsEnabled,
        Dictionary<string, object>? Settings,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record CreateNotificationPreferenceDto(
        string Channel,
        string Type,
        bool IsEnabled = true,
        Dictionary<string, object>? Settings = null
    );

    public record UpdateNotificationPreferenceDto(
        bool? IsEnabled = null,
        Dictionary<string, object>? Settings = null
    );

    // DTOs pour les notifications multilingues
    public record NotificationDto(
        Guid Id,
        Guid UserId,
        string Type,
        string Channel,
        bool IsRead,
        DateTime? ReadAt,
        DateTime CreatedAt,
        // Données traduites
        string Title,
        string Content,
        Dictionary<string, object>? Data
    );

    public record CreateNotificationDto(
        Guid UserId,
        string Type,
        string Channel = "in_app",
        Dictionary<string, NotificationTranslationData> Translations = null!,
        Dictionary<string, object>? Data = null
    );

    public record NotificationTranslationData(
        string Title,
        string Content
    );

    // DTOs pour les médias multilingues
    public record MediaDto(
        Guid Id,
        Guid UserId,
        string FileName,
        string ContentType,
        long FileSize,
        string Status,
        string? ProcessedPath,
        Dictionary<string, object> Metadata,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string? Title,
        string? Description,
        string? AltText
    );

    public record CreateMediaDto(
        string FileName,
        string ContentType,
        long FileSize,
        Dictionary<string, MediaTranslationData>? Translations = null
    );

    public record MediaTranslationData(
        string? Title = null,
        string? Description = null,
        string? AltText = null
    );
}