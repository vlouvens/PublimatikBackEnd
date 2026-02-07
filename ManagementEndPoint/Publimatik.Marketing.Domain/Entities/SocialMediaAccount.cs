using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

public class SocialMediaAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Platform { get; set; } = string.Empty; // Facebook, Instagram, LinkedIn, GoogleMyBusiness, TikTok
    public string AccountName { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime TokenExpiresAt { get; set; }
    public string AccountId { get; set; } = string.Empty; // Platform-specific account ID
    public bool IsActive { get; set; } = true;
    
    // Temporairement ignoré pour résoudre le problème Entity Framework  
    [NotMapped]
    public Dictionary<string, object> PlatformMetadata { get; set; } = new(); // Platform-specific settings
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public User User { get; set; } = null!;
}