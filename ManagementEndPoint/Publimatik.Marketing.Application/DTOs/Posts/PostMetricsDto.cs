namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour les métriques d'un post
/// </summary>
public class PostMetricsDto
{
    public int ViewCount { get; set; }
    public int Views { get; set; }
    public int LikeCount { get; set; }
    public int Likes { get; set; }
    public int ShareCount { get; set; }
    public int Shares { get; set; }
    public int CommentCount { get; set; }
    public int Comments { get; set; }
    public int Clicks { get; set; }
    public double EngagementRate { get; set; }
    public DateTime? LastUpdated { get; set; }
    public DateTime LastUpdate { get; set; }
}
