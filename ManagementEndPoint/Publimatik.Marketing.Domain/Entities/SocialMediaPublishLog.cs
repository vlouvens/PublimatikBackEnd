namespace Publimatik.Marketing.Domain.Entities;

public class SocialMediaPublishLog
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PublishingJobId { get; set; }
    public Guid PostId { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty; // Publishing, Published, Failed, Retry
    public string? PostIdOnPlatform { get; set; }
    public string? Response { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ImageUrl { get; set; }
    public string? VideoUrl { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;
    public PublishingJobQueue PublishingJob { get; set; } = null!;
    public Post Post { get; set; } = null!;
}