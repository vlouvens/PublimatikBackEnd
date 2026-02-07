namespace Publimatik.Marketing.Application.DTOs.Posts;

/// <summary>
/// DTO pour les résultats d'actions en lot
/// </summary>
public class BulkPostActionResultDto
{
    /// <summary>
    /// Indique si l'opération a réussi
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Nombre total de posts traités
    /// </summary>
    public int TotalPosts { get; set; }

    /// <summary>
    /// Nombre de posts traités avec succès
    /// </summary>
    public int ProcessedPosts { get; set; }

    /// <summary>
    /// Nombre de posts en échec
    /// </summary>
    public int FailedPosts { get; set; }

    /// <summary>
    /// Résultats détaillés par post
    /// </summary>
    public Dictionary<Guid, string> Results { get; set; } = new();

    /// <summary>
    /// Erreurs détaillées
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Temps d'exécution total
    /// </summary>
    public TimeSpan? ExecutionTime { get; set; }
}
