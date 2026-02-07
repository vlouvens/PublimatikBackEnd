using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Multilingual
{
    // DTOs pour les profils utilisatUS
    public record UserProfileDto(
        Guid Id,
        string FirstName,
        string LastName,
        string Email,
        string? Phone,
        string? AvatarUrl,
        string PreferredLanguage,
        string TimeZone,
        Guid? CompanyId,
        string? CompanyName,
        List<string> Roles,
        Dictionary<string, object> Preferences,
        bool IsActive,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        DateTime? LastLoginAt
    );

    public record CreateUserProfileDto(
        [Required] string FirstName,
        [Required] string LastName,
        [Required] [EmailAddress] string Email,
        string? Phone = null,
        string? AvatarUrl = null,
        string PreferredLanguage = "fr",
        string TimeZone = "USope/Paris",
        Guid? CompanyId = null,
        Dictionary<string, object>? Preferences = null
    );

    public record UpdateUserProfileDto(
        string? FirstName = null,
        string? LastName = null,
        string? Phone = null,
        string? AvatarUrl = null,
        string? PreferredLanguage = null,
        string? TimeZone = null,
        Guid? CompanyId = null,
        Dictionary<string, object>? Preferences = null
    );

    // DTOs pour les préférences utilisatUS
    public record UserPreferencesDto(
        string Theme,
        string Language,
        string TimeZone,
        bool EmailNotifications,
        bool PushNotifications,
        bool MarketingEmails,
        Dictionary<string, bool> NotificationSettings,
        Dictionary<string, object> CustomSettings
    );

    // DTOs pour les statistiques utilisatUS
    public record UserStatsDto(
        int TotalUsers,
        int ActiveUsers,
        int NewUsersThisMonth,
        Dictionary<string, int> UsersByRole,
        Dictionary<string, int> UsersByLanguage,
        Dictionary<string, int> UsersByCompany,
        List<UserProfileDto> MostRecentUsers
    );

    // DTOs pour les rôles
    public record RoleDto(
        Guid Id,
        string Code,
        bool IsSystemRole,
        bool IsActive,
        List<string> Permissions,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string Name,
        string? Description
    );

    public record CreateRoleDto(
        string Code,
        bool IsActive = true,
        List<string>? Permissions = null,
        Dictionary<string, RoleTranslationData> Translations = null!
    );

    public record UpdateRoleDto(
        bool? IsActive = null,
        List<string>? Permissions = null,
        Dictionary<string, RoleTranslationData>? Translations = null
    );

    public record RoleTranslationData(
        string Name,
        string? Description = null
    );

    // DTOs pour les permissions
    public record PermissionDto(
        Guid Id,
        string Code,
        string Module,
        bool IsActive,
        DateTime CreatedAt,
        // Données traduites
        string Name,
        string? Description
    );

    public record CreatePermissionDto(
        string Code,
        string Module,
        bool IsActive = true,
        Dictionary<string, PermissionTranslationData> Translations = null!
    );

    public record UpdatePermissionDto(
        bool? IsActive = null,
        Dictionary<string, PermissionTranslationData>? Translations = null
    );

    public record PermissionTranslationData(
        string Name,
        string? Description = null
    );

    // DTOs pour les entreprises
    public record CompanyDto(
        Guid Id,
        string Name,
        string Slug,
        string? LogoUrl,
        string? Website,
        string? Phone,
        string? Email,
        string? Address,
        string? City,
        string? Country,
        bool IsActive,
        int EmployeeCount,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record CreateCompanyDto(
        [Required] string Name,
        string? Slug = null,
        string? LogoUrl = null,
        string? Website = null,
        string? Phone = null,
        string? Email = null,
        string? Address = null,
        string? City = null,
        string? Country = null,
        bool IsActive = true
    );

    public record UpdateCompanyDto(
        string? Name = null,
        string? Slug = null,
        string? LogoUrl = null,
        string? Website = null,
        string? Phone = null,
        string? Email = null,
        string? Address = null,
        string? City = null,
        string? Country = null,
        bool? IsActive = null
    );

    // DTOs pour les activités d'entreprise
    public record CompanyActivityDto(
        Guid Id,
        Guid CompanyId,
        string Type,
        string Description,
        Dictionary<string, object>? Data,
        DateTime CreatedAt,
        string CreatedByName
    );

    // DTOs pour les préférences marketing
    public record MarketingPreferencesDto(
        bool AllowEmails,
        bool AllowSms,
        bool AllowPushNotifications,
        List<string> InterestedCategories,
        string PreferredLanguage,
        string? PreferredTimeSlot,
        Dictionary<string, bool> ChannelPreferences
    );

    public record UpdateMarketingPreferencesDto(
        bool? AllowEmails = null,
        bool? AllowSms = null,
        bool? AllowPushNotifications = null,
        List<string>? InterestedCategories = null,
        string? PreferredLanguage = null,
        string? PreferredTimeSlot = null,
        Dictionary<string, bool>? ChannelPreferences = null
    );
}