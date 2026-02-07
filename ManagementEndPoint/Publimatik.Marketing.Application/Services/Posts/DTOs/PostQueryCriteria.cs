namespace Publimatik.Marketing.Application.Services.Posts.DTOs;

/// <summary>
/// Critères de requête pour les posts dans les services
/// </summary>
public record PostQueryCriteria
{
    public List<Guid>? PostIds { get; set; }
    public List<string>? Statuses { get; set; }
    public List<string>? Platforms { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public DateTime? ScheduledAfter { get; set; }
    public DateTime? ScheduledBefore { get; set; }
    public Guid? UserId { get; set; }
    public string? CampaignId { get; set; }
    public Guid? CampaignIdGuid { get; set; }
    public bool? RequiresApproval { get; set; }
    public int? MinPriority { get; set; }
    public int? MaxPriority { get; set; }
    
    // Propriétés pour la pagination
    public int PageNumber { get; set; } = 1;
    public int ItemsPerPage { get; set; } = 20;
    
    // Propriétés de recherche
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? PostStatus { get; set; }
    public string? TargetPlatform { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public List<string>? Tags { get; set; }
}
