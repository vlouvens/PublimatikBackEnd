using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// Requête de création d'un post avec validation et sécurité
/// </summary>
public class CreatePostRequest
{
    /// <summary>
    /// Titre du post (optionnel, max 200 caractères)
    /// </summary>
    [MaxLength(200, ErrorMessage = "Le titre ne peut pas dépasser 200 caractères")]
    public string? Title { get; set; }

    /// <summary>
    /// Contenu du post (requis, max 10000 caractères)
    /// </summary>
    [Required(ErrorMessage = "Le contenu est requis")]
    [MaxLength(10000, ErrorMessage = "Le contenu ne peut pas dépasser 10000 caractères")]
    [MinLength(1, ErrorMessage = "Le contenu ne peut pas être vide")]
    public string Content { get; set; } = string.Empty;


    /// <summary>
    /// Date de programmation (optionnelle)
    /// </summary>
    public DateTime? ScheduledFor { get; set; }

    /// <summary>
    /// Fichiers média attachés
    /// </summary>
    public List<MediaFileDto>? MediaFiles { get; set; }

    /// <summary>
    /// Action à effectuer lors de la création
    /// </summary>
    public string? Action { get; set; } = "save_draft";

    /// <summary>
    /// Tags associés au post
    /// </summary>
    public List<string>? Tags { get; set; }


    /// <summary>
    /// Indique si le post nécessite une approbation
    /// </summary>
    public bool RequiresApproval { get; set; } = false;

}
