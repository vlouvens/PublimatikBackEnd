using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour les filtres de recherche de posts
/// </summary>
public class PostSearchFilterDto
{
    /// <summary>
    /// Statut du post à rechercher
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Plateforme cible
    /// </summary>
    public string? Platform { get; set; }

    /// <summary>
    /// Date de début de la plage
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Date de fin de la plage
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Terme de recherche dans le titre et contenu
    /// </summary>
    public string? Search { get; set; }

    /// <summary>
    /// Tags à rechercher
    /// </summary>
    public List<string>? Tags { get; set; }

    /// <summary>
    /// Champ de tri
    /// </summary>
    public string? SortBy { get; set; }

    /// <summary>
    /// Direction du tri (asc/desc)
    /// </summary>
    public string? SortDirection { get; set; } = "desc";

    /// <summary>
    /// Alias pour StartDate (compatibilité)
    /// </summary>
    public DateTime? DateFrom => StartDate;

    /// <summary>
    /// Alias pour EndDate (compatibilité)
    /// </summary>
    public DateTime? DateTo => EndDate;

    /// <summary>
    /// Alias pour Search (compatibilité)
    /// </summary>
    public string? SearchTerm => Search;
}
