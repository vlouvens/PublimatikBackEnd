using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des templates avec méthodes étendues
/// </summary>
public interface ITemplateRepository : IGenericRepository<Template>
{
    /// <summary>
    /// Récupère les templates par utilisateur
    /// </summary>
    Task<IEnumerable<Template>> GetByUserIdAsync(Guid userId, bool includePublic = true);
    
    /// <summary>
    /// Récupère les templates par catégorie
    /// </summary>
    Task<IEnumerable<Template>> GetByCategoryAsync(string category, Guid? userId = null);
    
    /// <summary>
    /// Récupère les templates publics
    /// </summary>
    Task<IEnumerable<Template>> GetPublicTemplatesAsync();
    
    /// <summary>
    /// Recherche des templates par mots-clés
    /// </summary>
    Task<IEnumerable<Template>> SearchTemplatesAsync(string keywords, Guid? userId = null);
    
    /// <summary>
    /// Récupère les templates pour une plateforme spécifique
    /// </summary>
    Task<IEnumerable<Template>> GetByPlatformAsync(string platform, Guid? userId = null);
    
    /// <summary>
    /// Met à jour les statistiques d'utilisation
    /// </summary>
    Task IncrementUsageAsync(Guid templateId);
    
    /// <summary>
    /// Récupère les templates les plus utilisés
    /// </summary>
    Task<IEnumerable<Template>> GetMostUsedAsync(int count = 10, Guid? userId = null);
    
    /// <summary>
    /// Duplique un template pour un utilisateur
    /// </summary>
    Task<Template> DuplicateTemplateAsync(Guid templateId, Guid newUserId);
    
    /// <summary>
    /// Récupère les templates favoris d'un utilisateur
    /// </summary>
    Task<IEnumerable<Template>> GetFavoriteTemplatesAsync(Guid userId);
    
    /// <summary>
    /// Recherche avancée de templates
    /// </summary>
    Task<(IEnumerable<Template> templates, int totalCount)> SearchTemplatesAdvancedAsync(
        string? query = null,
        IEnumerable<string>? categories = null,
        IEnumerable<string>? platforms = null,
        bool? isPublic = null,
        Guid? authorId = null,
        DateTime? createdAfter = null,
        DateTime? createdBefore = null,
        int? minUsage = null,
        string? sortBy = null,
        string? sortDirection = null,
        int page = 1,
        int pageSize = 20);
    
    /// <summary>
    /// Récupère les templates par tags
    /// </summary>
    Task<IEnumerable<Template>> GetByTagsAsync(IEnumerable<string> tags, Guid? userId = null);
    
    /// <summary>
    /// Récupère les statistiques globales des templates
    /// </summary>
    Task<Dictionary<string, object>> GetGlobalStatsAsync();
    
    /// <summary>
    /// Récupère les templates récemment modifiés
    /// </summary>
    Task<IEnumerable<Template>> GetRecentlyUpdatedAsync(int count = 10, Guid? userId = null);
    
    /// <summary>
    /// Vérifie si un template appartient à un utilisateur
    /// </summary>
    Task<bool> TemplateBelongsToUserAsync(Guid templateId, Guid userId);
    
    /// <summary>
    /// Compte le nombre de templates par utilisateur
    /// </summary>
    Task<int> CountTemplatesByUserAsync(Guid userId);
    
    /// <summary>
    /// Récupère les templates par statut
    /// </summary>
    Task<IEnumerable<Template>> GetByStatusAsync(bool isActive, bool? isPublic = null);
    
    /// <summary>
    /// Nettoie les templates obsolètes
    /// </summary>
    Task<int> CleanupUnusedTemplatesAsync(DateTime cutoffDate, bool dryRun = true);
    
    /// <summary>
    /// Récupère les métriques d'usage pour une période
    /// </summary>
    Task<Dictionary<string, int>> GetUsageMetricsAsync(DateTime startDate, DateTime endDate, Guid? userId = null);
}