using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

public class Post
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new List<string>();
    public DateTime? ScheduledDate { get; set; }
    public DateTime? ScheduledFor { get; set; }
    public string Status { get; set; } = "Draft"; // Draft, Scheduled, Published, Failed, Publishing, Partial
    public List<PostMedia> MediaFiles { get; set; } = new(); // Images et vidéos multiples
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }

    // Publication status
    public bool IsPublished { get; set; } = false;
    public DateTime? PublishedAt { get; set; }


    // Navigation properties
    public User User { get; set; } = null!;
    public List<PostPlatformStatus> PlatformStatuses { get; set; } = new();

    // Business Methods
    public bool CanBePublished() => (Status == "Draft" || Status == "Failed") && !IsDeleted && !IsPublished;
    public bool CanBeScheduled() => (Status == "Draft" || Status == "Failed") && !IsDeleted && !IsPublished;
    public bool IsScheduledForFuture() => ScheduledFor.HasValue && ScheduledFor.Value > DateTime.UtcNow;
    public bool CanBeModified() => (Status == "Draft" || Status == "Scheduled" || Status == "Failed") && !IsPublished;
}

public class PostPlatformStatus
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PostId { get; set; }
    public Guid PlatformId { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string Status { get; set; } = "Pending"; // e.g., "Pending", "Published", "Failed"
    public string? PublishingError { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public DateTime? ScheduledFor { get; set; }
    public int PublishingAttempts { get; set; } = 0;
    public int MaxRetryAttempts { get; set; } = 3;
    public bool IsDeleted { get; set; } = false;
    // Navigation
    public Post Post { get; set; } = null!;
    public Platform Platform { get; set; } = null!;
}

// NOUVELLE ENTITÉ - Support Multi-Médias
public class PostMedia
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PostId { get; set; }
    public string Type { get; set; } = string.Empty; // Image, Video
    public string Url { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? FileName { get; set; }
    public long FileSize { get; set; } = 0;
    public string? MimeType { get; set; }
    public int Width { get; set; } = 0;
    public int Height { get; set; } = 0;
    public int? Duration { get; set; } // Durée pour vidéos (en secondes)
    public int Order { get; set; } = 0; // Ordre d'affichage
    public string? AltText { get; set; } // Accessibilité
    public bool IsProcessed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation
    public Post Post { get; set; } = null!;
   
}

public class PostEngagement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PostPlatformStatusId { get; set; }
    public int LikesCount { get; set; }
    public int CommentsCount { get; set; }
    public int SharesCount { get; set; }
    public int ViewsCount { get; set; }
    public string OtherJson { get; set; } = "{}"; // JSONB
    public DateTime CollectedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public PostPlatformStatus PostPlatformStatus { get; set; } = null!;
}