using Publimatik.Marketing.Application.DTOs.Templates;
using Publimatik.Marketing.Application.DTOs.Common;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface complète du service de gestion des templates
/// </summary>
public interface ITemplateService
{
    /// <summary>
    /// Récupérer tous les templates d'un utilisateur avec pagination
    /// </summary>
    Task<PagedResult<TemplateDto>> GetTemplatesAsync(Guid userId, int page, int pageSize, string? category, string? type, bool publicOnly, string? search);

    /// <summary>
    /// Récupérer un template par ID avec détails complets
    /// </summary>
    Task<TemplateDetailsDto?> GetTemplateAsync(Guid templateId, Guid userId);

    /// <summary>
    /// Créer un nouveau template
    /// </summary>
    Task<TemplateDto> CreateTemplateAsync(Guid userId, CreateTemplateDto createDto);

    /// <summary>
    /// Mettre à jour un template
    /// </summary>
    Task<TemplateDto?> UpdateTemplateAsync(Guid templateId, Guid userId, UpdateTemplateDto updateDto);

    /// <summary>
    /// Supprimer un template
    /// </summary>
    Task<bool> DeleteTemplateAsync(Guid templateId, Guid userId);

    /// <summary>
    /// Dupliquer un template
    /// </summary>
    Task<TemplateDto?> DuplicateTemplateAsync(Guid templateId, Guid userId, string newName);

    /// <summary>
    /// Récupérer les templates publics avec pagination
    /// </summary>
    Task<PagedResult<PublicTemplateDto>> GetPublicTemplatesAsync(int page, int pageSize, string? category, string? type, string? search, string? sortBy);

    /// <summary>
    /// Évaluer un template public
    /// </summary>
    Task<TemplateRatingDto?> RatePublicTemplateAsync(Guid id, Guid userId, RateTemplateDto rating);

    /// <summary>
    /// Importer un template public dans sa bibliothèque
    /// </summary>
    Task<TemplateDto?> ImportPublicTemplateAsync(Guid id, Guid userId, ImportTemplateDto? customization);

    /// <summary>
    /// Publier un template dans la bibliothèque publique
    /// </summary>
    Task<PublishTemplateResultDto?> PublishTemplateAsync(Guid id, Guid userId, PublishTemplateDto publishData);

    /// <summary>
    /// Statistiques d'utilisation d'un template
    /// </summary>
    Task<TemplateStatsDto?> GetTemplateStatsAsync(Guid id, Guid userId, DateTime? startDate, DateTime? endDate);

    /// <summary>
    /// Catégories de templates disponibles
    /// </summary>
    Task<List<TemplateCategoryDto>> GetTemplateCategoriesAsync();

    /// <summary>
    /// Templates recommandés basés sur l'usage
    /// </summary>
    Task<List<RecommendedTemplateDto>> GetRecommendedTemplatesAsync(Guid userId, string? context, int limit);

    /// <summary>
    /// Templates les plus populaires
    /// </summary>
    Task<List<TrendingTemplateDto>> GetTrendingTemplatesAsync(string? period, string? category, int limit);

    /// <summary>
    /// Recherche avancée de templates
    /// </summary>
    Task<PagedResult<TemplateSearchResultDto>> SearchTemplatesAsync(Guid userId, AdvancedTemplateSearchDto searchDto);

    /// <summary>
    /// Exporter un template
    /// </summary>
    Task<byte[]> ExportTemplateAsync(Guid id, Guid userId, string format);

    /// <summary>
    /// Importer un template depuis un fichier
    /// </summary>
    Task<TemplateDto?> ImportTemplateAsync(Guid userId, Stream stream, string fileName, ImportTemplateSettingsDto? settings);

    /// <summary>
    /// Versions d'un template
    /// </summary>
    Task<PagedResult<TemplateVersionDto>> GetTemplateVersionsAsync(Guid id, Guid userId, int page, int pageSize);

    /// <summary>
    /// Restaurer une version précédente d'un template
    /// </summary>
    Task<TemplateDto?> RestoreTemplateVersionAsync(Guid id, Guid versionId, Guid userId);

    /// <summary>
    /// Gestion des tags de templates
    /// </summary>
    Task<TemplateDto?> UpdateTemplateTagsAsync(Guid id, Guid userId, UpdateTemplateTagsDto tags);

    /// <summary>
    /// Templates favoris de l'utilisateur
    /// </summary>
    Task<PagedResult<TemplateDto>> GetFavoriteTemplatesAsync(Guid userId, int page, int pageSize);

    /// <summary>
    /// Ajouter/Supprimer un template des favoris
    /// </summary>
    Task<FavoriteTemplateResultDto?> ToggleFavoriteTemplateAsync(Guid id, Guid userId, bool isFavorite);

    /// <summary>
    /// Dashboard des templates de l'utilisateur
    /// </summary>
    Task<TemplatesDashboardDto> GetTemplatesDashboardAsync(Guid userId, DateTime? startDate, DateTime? endDate);
}