namespace Publimatik.Marketing.Application.Services.Posts.DTOs;

/// <summary>
/// Résultat de publication d'un post dans les services
/// </summary>
public record PostPublishingResult
{
    public Guid PostId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
    public Dictionary<string, string> PlatformResults { get; set; } = new();
    public DateTime PublishedAt { get; set; }
    public TimeSpan ProcessingTime { get; set; }
    public int RetryCount { get; set; }
}
