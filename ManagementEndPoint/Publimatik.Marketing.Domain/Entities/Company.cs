namespace Publimatik.Marketing.Domain.Entities;

public class Company
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Sector { get; set; }
    public string? Size { get; set; } // startup, small, medium, large, enterprise
    public string? Website { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<CompanyActivity> Activities { get; set; } = new List<CompanyActivity>();
    public MarketingPreferences? MarketingPreferences { get; set; }
}

public class CompanyActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Type { get; set; } = string.Empty; // registration, subscription, upgrade, etc.
    public string? Description { get; set; }
    public string? Metadata { get; set; } // JSON
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public Company Company { get; set; } = null!;
}

public class MarketingPreferences
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Goal { get; set; } = string.Empty; // brand_awareness, lead_generation, sales, etc.
    public string? PrimaryChannel { get; set; } // social, email, content, etc.
    public string? Budget { get; set; } // small, medium, large
    public string? TargetAudience { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public Company Company { get; set; } = null!;
}