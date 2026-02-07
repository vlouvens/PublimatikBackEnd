namespace Publimatik.Marketing.Application.Services.Posts.DTOs;

/// <summary>
/// Statistiques de requête pour les posts dans les services
/// </summary>
public record PostQueryStatistics
{
    public int TotalPosts { get; set; }
    public int FilteredPosts { get; set; }
    public TimeSpan QueryDuration { get; set; }
    public Dictionary<string, int> StatusDistribution { get; set; } = new();
    public Dictionary<string, int> PlatformDistribution { get; set; } = new();
    public DateTime QueryExecutedAt { get; set; } = DateTime.UtcNow;
    
    // Propriétés de statistiques étendues
    public int PostsCount { get; set; }
    public int PublishedCount { get; set; }
    public int ScheduledCount { get; set; }
    public int DraftCount { get; set; }
    public int FailedCount { get; set; }
    public int PendingCount { get; set; }
    
    public Dictionary<string, int> PlatformPostCounts { get; set; } = new();
    public DateTime? MostRecentPostDate { get; set; }
    public DateTime? MostRecentPublishedDate { get; set; }
    public double AverageAttempts { get; set; }
}
