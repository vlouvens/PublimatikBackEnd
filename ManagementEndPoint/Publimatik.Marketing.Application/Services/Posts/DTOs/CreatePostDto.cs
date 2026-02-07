using System.ComponentModel.DataAnnotations;
using Publimatik.Marketing.Application.DTOs.Posts;

namespace Publimatik.Marketing.Application.Services.Posts.DTOs;

/// <summary>
/// DTO pour la création de posts dans les services
/// </summary>
public class CreatePostDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(10000)]
    public string Content { get; set; } = string.Empty;

    public List<string>? Tags { get; set; }

    public DateTime? ScheduledDate { get; set; }
    public DateTime? ScheduledFor { get; set; }

    public List<string>? Platforms { get; set; }

    public int Priority { get; set; } = 0;
    public bool RequiresApproval { get; set; } = false;

    public List<MediaFileDto>? MediaFiles { get; set; }
    public string? Action { get; set; }
}
