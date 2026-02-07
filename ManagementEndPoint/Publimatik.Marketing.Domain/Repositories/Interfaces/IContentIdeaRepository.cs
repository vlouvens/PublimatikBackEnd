using Publimatik.Marketing.Domain.Entities;
using System.Linq.Expressions;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des idées de contenu
/// </summary>
public interface IContentIdeaRepository : IGenericRepository<ContentIdea>
{
    /// <summary>
    /// Récupère les idées de contenu par utilisatUS
    /// </summary>
    Task<IEnumerable<ContentIdea>> GetByUserIdAsync(Guid userId);
    
    /// <summary>
    /// Recherche d'idées par mots-clés
    /// </summary>
    Task<IEnumerable<ContentIdea>> SearchAsync(string keywords);
    
    /// <summary>
    /// Récupère les idées populaires/récentes
    /// </summary>
    Task<IEnumerable<ContentIdea>> GetTrendingAsync(int take = 10);
    
    /// <summary>
    /// Récupère les idées par catégorie
    /// </summary>
    Task<IEnumerable<ContentIdea>> GetByCategoryAsync(string category);
    
    /// <summary>
    /// Récupère les statistiques des idées
    /// </summary>
    Task<Dictionary<string, int>> GetIdeasStatisticsAsync();
    
    /// <summary>
    /// Marque une idée comme utilisée
    /// </summary>
    Task MarkAsUsedAsync(Guid ideaId, Guid userId);
}