using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour les actions en lot sur les posts
/// </summary>
public class BulkPostActionDto
{
    /// <summary>
    /// Action à effectuer (publish, delete, cancel, reschedule)
    /// </summary>
    [Required]
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Liste des IDs de posts
    /// </summary>
    [Required]
    public List<Guid> PostIds { get; set; } = new();

    /// <summary>
    /// Paramètres additionnels pour l'action
    /// </summary>
    public Dictionary<string, object>? Parameters { get; set; }

    /// <summary>
    /// Indique si l'opération doit continuer en cas d'erreur
    /// </summary>
    public bool ContinueOnError { get; set; } = true;
}
