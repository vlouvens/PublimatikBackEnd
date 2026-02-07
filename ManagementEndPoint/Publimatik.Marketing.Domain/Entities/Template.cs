using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les templates de contenu
/// </summary>
public class Template
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public string ContentTemplate { get; set; } = string.Empty; // Template with placeholders
    public string[] SupportedPlatforms { get; set; } = Array.Empty<string>(); // Facebook, Instagram, etc.
    public Dictionary<string, object>? Variables { get; set; } // Template variables with default values
    public bool IsPublic { get; set; } = false; // Can be shared with other users
    public bool IsActive { get; set; } = true;
    public int UsageCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAt { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;
}