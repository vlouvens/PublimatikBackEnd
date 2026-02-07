namespace Publimatik.Marketing.Application.Services.Posts.DTOs;

/// <summary>
/// Résultat de planification d'un post dans les services
/// </summary>
public record PostSchedulingResult
{
    public Guid PostId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
    public DateTime ScheduledFor { get; set; }
    public List<string> TargetPlatforms { get; set; } = new();
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
