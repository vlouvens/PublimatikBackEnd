namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour le statut d'une plateforme
/// </summary>
public class PlatformStatusDto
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
}
