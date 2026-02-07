namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour les métriques de plateforme
/// </summary>
public class PlatformMetricsDto
{
    public string Platform { get; set; } = string.Empty;
    public int TotalPosts { get; set; }
    public int SuccessfulPosts { get; set; }
    public int FailedPosts { get; set; }
    public double SuccessRate => TotalPosts > 0 ? (double)SuccessfulPosts / TotalPosts * 100 : 0;
    public DateTime LastUpdated { get; set; }
    
    // Propriétés ajoutées pour compatibilité
    public int Views { get; set; }
    public int Likes { get; set; }
    public int Shares { get; set; }
    public int Comments { get; set; }
    public DateTime LastUpdate { get; set; }
}
