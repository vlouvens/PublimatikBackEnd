using System.ComponentModel.DataAnnotations;
using Publimatik.Marketing.Application.DTOs.Posts;

namespace Publimatik.Marketing.Application.Services.Posts.DTOs;

/// <summary>
/// DTO pour la mise à jour de posts dans les services
/// </summary>
public class UpdatePostDto
{
    [MaxLength(200)]
    public string? Title { get; set; }

    [MaxLength(10000)]
    public string? Content { get; set; }

    public List<string>? Tags { get; set; }

    public DateTime? ScheduledDate { get; set; }
    public DateTime? ScheduledFor { get; set; }

    public string? Status { get; set; }

    public string? ImagUrl { get; set; }

    public List<string>? TargetPlatforms { get; set; }
    public List<string>? Platforms { get; set; }

    public int? Priority { get; set; }

    public string? CampaignId { get; set; }

    public bool? RequiresApproval { get; set; }
    
    // Propriétés ajoutées pour compatibilité
    public List<MediaFileDto>? MediaFiles { get; set; }
    public string? Action { get; set; }
}
