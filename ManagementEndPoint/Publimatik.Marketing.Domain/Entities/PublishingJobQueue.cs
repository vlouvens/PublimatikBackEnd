namespace Publimatik.Marketing.Domain.Entities;

public class PublishingJobQueue
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PostId { get; set; }
    public string Platform { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public DateTime? ScheduledFor { get; set; }
    public string Status { get; set; } = "Pending";
    public int RetryCount { get; set; }
    public int MaxRetryAttempts { get; set; } = 3;
    public DateTime? NextRetryAt { get; set; }
    public string? LastError { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties - accès aux données via Post
    public Post Post { get; set; } = null!;
    public User User { get; set; } = null!;

    // Proprietes de commodite pour acceder aux donnees du Post
    public string Title => Post?.Title ?? string.Empty;
    public string Content => Post?.Content ?? string.Empty;
    public List<string>? ImageUrls => Post?.MediaFiles?.Select(m => m.Url).ToList();
}