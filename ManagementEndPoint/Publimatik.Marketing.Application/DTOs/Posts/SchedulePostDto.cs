using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour programmer un post
/// </summary>
public class SchedulePostDto
{
    /// <summary>
    /// Date et heure de programmation
    /// </summary>
    [Required]
    public DateTime ScheduledFor { get; set; }

    /// <summary>
    /// Plateformes cibles pour la publication
    /// </summary>
    public List<string>? TargetPlatforms { get; set; }

    /// <summary>
    /// Options spécifiques par plateforme
    /// </summary>
    public Dictionary<string, object>? PlatformOptions { get; set; }

    /// <summary>
    /// Priorité de la programmation
    /// </summary>
    [Range(0, 10)]
    public int Priority { get; set; } = 5;

    /// <summary>
    /// Indique si des notifications doivent être envoyées
    /// </summary>
    public bool SendNotifications { get; set; } = true;
}
