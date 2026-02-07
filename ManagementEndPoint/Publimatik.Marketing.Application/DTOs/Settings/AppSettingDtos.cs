using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Settings;

public class AppSettingDto
{
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? Category { get; set; }
    public bool IsPublic { get; set; }
    public bool IsSensitive { get; set; }
    public bool IsEncrypted { get; set; }
    public string? DefaultValue { get; set; }
    public string? Constraints { get; set; }
    public IEnumerable<string>? Tags { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public IEnumerable<AppSettingTranslationDto>? Translations { get; set; }
}

public class AppSettingTranslationDto
{
    public string Locale { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? HelpText { get; set; }
}

public class CreateAppSettingDto
{
    [Required, StringLength(100)]
    public string Key { get; set; } = string.Empty;
    [StringLength(30)]
    public string Type { get; set; } = "String";
    [StringLength(50)]
    public string? Category { get; set; }
    public string? Value { get; set; }
    public bool IsPublic { get; set; }
    public bool IsSensitive { get; set; }
    public bool IsEncrypted { get; set; }
    public string? DefaultValue { get; set; }
    public string? Constraints { get; set; }
    public IEnumerable<string>? Tags { get; set; }
    public List<CreateAppSettingTranslationDto>? Translations { get; set; }
}

public class CreateAppSettingTranslationDto
{
    [Required, StringLength(10)]
    public string Locale { get; set; } = "en";
    [Required, StringLength(200)]
    public string Label { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Description { get; set; }
    public string? HelpText { get; set; }
}

public class UpdateAppSettingDto
{
    public string? Value { get; set; }
    public bool? IsPublic { get; set; }
    public bool? IsSensitive { get; set; }
    public bool? IsEncrypted { get; set; }
    public string? DefaultValue { get; set; }
    public string? Constraints { get; set; }
    public IEnumerable<string>? Tags { get; set; }
    public List<CreateAppSettingTranslationDto>? Translations { get; set; }
}

public class SettingsAuditDto
{
    public Guid Id { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string NewValue { get; set; } = string.Empty;
    public Guid? ChangedByUserId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}
