namespace Publimatik.Marketing.Domain.Entities.Localization;

public class SessionLanguagePreference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SessionId { get; set; } = string.Empty;
    public string PreferredLocale { get; set; } = string.Empty;
    public string? IpAddressHash { get; set; }
    public string? UserAgent { get; set; }
    public DateTime LastUsedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(30);
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class UserLanguagePreference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Context { get; set; } = string.Empty; // ui, content, notifications
    public string PreferredLocale { get; set; } = string.Empty;
    public string? FallbackLocales { get; set; } // JSON array
    public bool IsSystemGenerated { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class UserLanguageDetection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public string? SessionId { get; set; }
    public string DetectedLocale { get; set; } = string.Empty;
    public string DetectionMethod { get; set; } = string.Empty; // browser, geoip, manual
    public string? BrowserLanguages { get; set; }
    public string? CountryCode { get; set; }
    public string? IpAddress { get; set; }
    public decimal Confidence { get; set; } = 0.50m;
    public bool IsActive { get; set; } = true;
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
