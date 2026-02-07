using Publimatik.Marketing.Domain.Entities;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les notifications utilisatUS
/// </summary>
public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "Info"; // Info, Warning, Error, Success
    public string Category { get; set; } = "General"; // General, System, SocialMedia, Billing
    public bool IsRead { get; set; } = false;
    public bool IsImportant { get; set; } = false;
    public string? ActionUrl { get; set; }
    public string? ActionText { get; set; }
    
    // Fixed: Metadata as JSON string instead of object for EF mapping
    public string? MetadataJson { get; set; }
    
    // NotMapped property for easy access to metadata as dictionary
    [NotMapped]
    public Dictionary<string, object>? Metadata 
    { 
        get => string.IsNullOrEmpty(MetadataJson) ? null : JsonSerializer.Deserialize<Dictionary<string, object>>(MetadataJson);
        set => MetadataJson = value == null ? null : JsonSerializer.Serialize(value);
    }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    // Navigation properties
    public User User { get; set; } = null!;
    
    // Fixed: Content as JSON string instead of object
    public string? ContentJson { get; set; }
    
    // NotMapped property for easy access to content as object
    [NotMapped]
    public object? Content 
    { 
        get => string.IsNullOrEmpty(ContentJson) ? null : JsonSerializer.Deserialize<object>(ContentJson);
        set => ContentJson = value == null ? null : JsonSerializer.Serialize(value);
    }
}