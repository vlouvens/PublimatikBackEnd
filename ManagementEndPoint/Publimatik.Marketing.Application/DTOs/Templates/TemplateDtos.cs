using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Templates
{
    /// <summary>
    /// DTO de base pour les templates
    /// </summary>
    public class TemplateDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Category { get; set; }
        public required string ContentTemplate { get; set; }
        public bool IsPublic { get; set; }
        public bool IsActive { get; set; }
        public int UsageCount { get; set; }
        public required string[] SupportedPlatforms { get; set; }
        public Dictionary<string, object>? Variables { get; set; }
        public Guid UserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour créer un template
    /// </summary>
    public class CreateTemplateDto
    {
        [Required]
        [MaxLength(255)]
        public required string Name { get; set; }
    
        [MaxLength(1000)]
        public string? Description { get; set; }
    
        [Required]
        [MaxLength(100)]
        public required string Category { get; set; }
    
        [Required]
        public required string ContentTemplate { get; set; }
    
        public bool IsPublic { get; set; } = false;
        public required string[] SupportedPlatforms { get; set; }
        public Dictionary<string, object>? Variables { get; set; }
    }

    /// <summary>
    /// DTO pour mettre à jour un template
    /// </summary>
    public class UpdateTemplateDto
    {
        [MaxLength(255)]
        public string? Name { get; set; }
    
        [MaxLength(1000)]
        public string? Description { get; set; }
    
        [MaxLength(100)]
        public string? Category { get; set; }
    
        public string? ContentTemplate { get; set; }
        public bool? IsPublic { get; set; }
        public bool? IsActive { get; set; }
        public string[]? SupportedPlatforms { get; set; }
        public Dictionary<string, object>? Variables { get; set; }
    }

    /// <summary>
    /// DTO pour les détails d'un template
    /// </summary>
    public class TemplateDetailsDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Category { get; set; }
        public required string ContentTemplate { get; set; }
        public bool IsPublic { get; set; }
        public bool IsActive { get; set; }
        public int UsageCount { get; set; }
        public required string[] SupportedPlatforms { get; set; }
        public Dictionary<string, object>? Variables { get; set; }
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<TemplateVersionDto>? Versions { get; set; }
        public List<TemplateRatingDto>? Ratings { get; set; }
    }

    /// <summary>
    /// DTO pour les versions de template
    /// </summary>
    public class TemplateVersionDto
    {
        public Guid Id { get; set; }
        public required string Version { get; set; }
        public required string ContentTemplate { get; set; }
        public string? ChangeLog { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour les évaluations de template
    /// </summary>
    public class TemplateRatingDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public int Rating { get; set; } // 1-5
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour filtrer les templates
    /// </summary>
    public class TemplateFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? Category { get; set; }
        public string? Platform { get; set; }
        public bool? IsPublic { get; set; }
        public bool? IsActive { get; set; }
        public Guid? UserId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public string? SortDirection { get; set; } = "asc";
    }

    /// <summary>
    /// DTO pour rendre un template
    /// </summary>
    public class TemplateRenderDto
    {
        public Guid TemplateId { get; set; }
        public required Dictionary<string, object> Variables { get; set; }
        public string? Platform { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat du rendu
    /// </summary>
    public class TemplateRenderResultDto
    {
        public bool Success { get; set; }
        public string? RenderedContent { get; set; }
        public string? ErrorMessage { get; set; }
        public List<string>? Warnings { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
    }

    /// <summary>
    /// DTO pour tester un template
    /// </summary>
    public class TemplateTestDto
    {
        public required string ContentTemplate { get; set; }
        public required Dictionary<string, object> TestVariables { get; set; }
        public string? Platform { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat du test
    /// </summary>
    public class TemplateTestResultDto
    {
        public bool IsValid { get; set; }
        public string? RenderedContent { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public List<string> RequiredVariables { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les collections de templates
    /// </summary>
    public class TemplateCollectionDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required List<TemplateDto> Templates { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour rechercher des templates
    /// </summary>
    public class TemplateSearchDto
    {
        public required string Query { get; set; }
        public List<string>? Categories { get; set; }
        public List<string>? Platforms { get; set; }
        public bool? IncludePublic { get; set; } = true;
        public int MaxResults { get; set; } = 50;
    }

    /// <summary>
    /// DTO pour exporter des templates
    /// </summary>
    public class TemplateExportDto
    {
        public required List<Guid> TemplateIds { get; set; }
        public string Format { get; set; } = "json";
        public bool IncludeMetadata { get; set; } = true;
    }

    /// <summary>
    /// DTO pour importer des templates
    /// </summary>
    public class TemplateImportDto
    {
        public required string Data { get; set; }
        public string Format { get; set; } = "json";
        public bool OverwriteExisting { get; set; } = false;
        public bool ValidateBeforeImport { get; set; } = true;
    }

    /// <summary>
    /// DTO pour le résultat d'import
    /// </summary>
    public class TemplateImportResultDto
    {
        public bool Success { get; set; }
        public int TotalTemplates { get; set; }
        public int ImportedTemplates { get; set; }
        public int SkippedTemplates { get; set; }
        public int FailedTemplates { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<Guid> ImportedTemplateIds { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les opérations en lot
    /// </summary>
    public class BulkTemplateOperationDto
    {
        public required List<Guid> TemplateIds { get; set; }
        public required string Operation { get; set; } // activate, deactivate, delete, etc.
        public Dictionary<string, object>? Parameters { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat des opérations en lot
    /// </summary>
    public class BulkTemplateOperationResultDto
    {
        public bool Success { get; set; }
        public int TotalTemplates { get; set; }
        public int ProcessedTemplates { get; set; }
        public int FailedTemplates { get; set; }
        public List<string> Errors { get; set; } = new();
        public Dictionary<Guid, string> Results { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les thèmes de template
    /// </summary>
    public class TemplateThemeDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required Dictionary<string, string> Colors { get; set; }
        public required Dictionary<string, string> Fonts { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// DTO pour appliquer un thème
    /// </summary>
    public class ApplyThemeDto
    {
        public Guid TemplateId { get; set; }
        public Guid ThemeId { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat d'application de thème
    /// </summary>
    public class ApplyThemeResultDto
    {
        public bool Success { get; set; }
        public string? UpdatedTemplate { get; set; }
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// DTO pour noter un template
    /// </summary>
    public class RateTemplateDto
    {
        public int Rating { get; set; } // 1-5
        public string? Comment { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat de notation
    /// </summary>
    public class TemplateRatingResultDto
    {
        public bool Success { get; set; }
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }
        public string? Message { get; set; }
    }

    /// <summary>
    /// DTO pour les recommandations de template
    /// </summary>
    public class TemplateRecommendationDto
    {
        public Guid TemplateId { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public double Score { get; set; }
        public string? Reason { get; set; }
        public string? Category { get; set; }
    }

    /// <summary>
    /// DTO pour les analytics de template
    /// </summary>
    public class TemplateAnalyticsDto
    {
        public Guid TemplateId { get; set; }
        public int UsageCount { get; set; }
        public int UniqueUsers { get; set; }
        public double AverageRating { get; set; }
        public DateTime LastUsed { get; set; }
        public Dictionary<string, int> UsageByPlatform { get; set; } = new();
        public Dictionary<string, int> UsageByMonth { get; set; } = new();
    }

    /// <summary>
    /// DTO pour valider des variables de template
    /// </summary>
    public class TemplateVariableDto
    {
        public required string Name { get; set; }
        public required string Type { get; set; } // string, number, boolean, date, etc.
        public bool IsRequired { get; set; }
        public object? DefaultValue { get; set; }
        public string? Description { get; set; }
        public Dictionary<string, object>? Validation { get; set; }
    }

    /// <summary>
    /// DTO pour les erreurs de validation
    /// </summary>
    public class TemplateValidationErrorDto
    {
        public required string Field { get; set; }
        public required string Message { get; set; }
        public string? Severity { get; set; } = "Error";
        public Dictionary<string, object>? Context { get; set; }
    }

    /// <summary>
    /// DTO pour nettoyer les templates
    /// </summary>
    public class TemplateCleanupDto
    {
        public bool DeleteUnused { get; set; }
        public int UnusedDays { get; set; } = 90;
        public bool DeleteInactive { get; set; }
        public bool ArchiveOld { get; set; }
        public bool DryRun { get; set; } = true;
    }

    /// <summary>
    /// DTO pour le résultat de nettoyage
    /// </summary>
    public class TemplateCleanupResultDto
    {
        public bool Success { get; set; }
        public int DeletedTemplates { get; set; }
        public int ArchivedTemplates { get; set; }
        public long SpaceFreed { get; set; }
        public List<string> Actions { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les tendances d'usage
    /// </summary>
    public class TemplateUsageTrendDto
    {
        public DateTime Date { get; set; }
        public int TotalUsage { get; set; }
        public int UniqueUsers { get; set; }
        public Dictionary<string, int> CategoryUsage { get; set; } = new();
    }

    /// <summary>
    /// DTO pour templates publics
    /// </summary>
    public class PublicTemplateDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Category { get; set; }
        public int UsageCount { get; set; }
        public double AverageRating { get; set; }
        public int RatingCount { get; set; }
        public required string[] SupportedPlatforms { get; set; }
        public string? PreviewUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour importer un template
    /// </summary>
    public class ImportTemplateDto
    {
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Category { get; set; }
        public required string ContentTemplate { get; set; }
        public required string[] SupportedPlatforms { get; set; }
        public Dictionary<string, object>? Variables { get; set; }
        public string? SourceUrl { get; set; }
    }

    /// <summary>
    /// DTO pour publier un template
    /// </summary>
    public class PublishTemplateDto
    {
        public bool MakePublic { get; set; }
        public string? PublicDescription { get; set; }
        public List<string>? Tags { get; set; }
        public string? PreviewImage { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat de publication
    /// </summary>
    public class PublishTemplateResultDto
    {
        public bool Success { get; set; }
        public string? PublicUrl { get; set; }
        public string? Message { get; set; }
        public DateTime? PublishedAt { get; set; }
    }

    /// <summary>
    /// DTO pour dupliquer un template
    /// </summary>
    public class DuplicateTemplateDto
    {
        public required string NewName { get; set; }
        public string? NewDescription { get; set; }
        public string? NewCategory { get; set; }
        public bool MakePrivate { get; set; } = true;
    }

    /// <summary>
    /// DTO pour prévisualiser un template
    /// </summary>
    public class TemplatePreviewRequestDto
    {
        public required string ContentTemplate { get; set; }
        public required Dictionary<string, object> Variables { get; set; }
        public string? Platform { get; set; }
        public string? Format { get; set; } = "html";
    }

    /// <summary>
    /// DTO pour le résultat de prévisualisation
    /// </summary>
    public class TemplatePreviewDto
    {
        public bool Success { get; set; }
        public string? PreviewContent { get; set; }
        public string? PreviewUrl { get; set; }
        public string? ErrorMessage { get; set; }
        public Dictionary<string, object>? Metadata { get; set; }
    }

    /// <summary>
    /// DTO pour templates recommandés
    /// </summary>
    public class RecommendedTemplateDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Category { get; set; }
        public double RecommendationScore { get; set; }
        public string? ReasonForRecommendation { get; set; }
        public double AverageRating { get; set; }
        public int UsageCount { get; set; }
    }

    /// <summary>
    /// DTO pour templates tendance
    /// </summary>
    public class TrendingTemplateDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Category { get; set; }
        public int RecentUsage { get; set; }
        public double TrendScore { get; set; }
        public double AverageRating { get; set; }
    }

    /// <summary>
    /// DTO pour recherche avancée
    /// </summary>
    public class AdvancedTemplateSearchDto
    {
        public string? Query { get; set; }
        public List<string>? Categories { get; set; }
        public List<string>? Platforms { get; set; }
        public List<string>? Tags { get; set; }
        public double? MinRating { get; set; }
        public int? MinUsage { get; set; }
        public DateTime? CreatedAfter { get; set; }
        public DateTime? CreatedBefore { get; set; }
        public bool? IsPublic { get; set; }
        public Guid? AuthorId { get; set; }
        public string? SortBy { get; set; } = "relevance";
        public string? SortDirection { get; set; } = "desc";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    /// <summary>
    /// DTO pour paramètres d'import avancé
    /// </summary>
    public class ImportTemplateSettingsDto
    {
        public bool ValidateVariables { get; set; } = true;
        public bool CheckForDuplicates { get; set; } = true;
        public bool PreprocessContent { get; set; } = true;
        public string? DefaultCategory { get; set; }
        public Dictionary<string, string>? VariableMappings { get; set; }
    }

    /// <summary>
    /// DTO pour gérer les tags
    /// </summary>
    public class UpdateTemplateTagsDto
    {
        public required List<string> Tags { get; set; }
        public bool ReplaceAll { get; set; } = true;
    }

    /// <summary>
    /// DTO pour gérer les favoris
    /// </summary>
    public class ToggleFavoriteDto
    {
        public Guid TemplateId { get; set; }
        public bool IsFavorite { get; set; }
    }

    /// <summary>
    /// DTO pour résultat des favoris
    /// </summary>
    public class FavoriteTemplateResultDto
    {
        public bool Success { get; set; }
        public bool IsFavorite { get; set; }
        public int TotalFavorites { get; set; }
        public string? Message { get; set; }
    }

    /// <summary>
    /// DTO pour le tableau de bord des templates
    /// </summary>
    public class TemplatesDashboardDto
    {
        public int TotalTemplates { get; set; }
        public int PublicTemplates { get; set; }
        public int PrivateTemplates { get; set; }
        public int FavoriteTemplates { get; set; }
        public Dictionary<string, int> TemplatesByCategory { get; set; } = new();
        public List<TrendingTemplateDto> TrendingTemplates { get; set; } = new();
        public List<RecommendedTemplateDto> RecommendedTemplates { get; set; } = new();
        public TemplateUsageTrendDto? UsageTrend { get; set; }
    }

    /// <summary>
    /// DTO pour les catégories de templates
    /// </summary>
    public class TemplateCategoryDto
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public int TemplateCount { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// DTO pour les statistiques de template
    /// </summary>
    public class TemplateStatsDto
    {
        public int TotalTemplates { get; set; }
        public int ActiveTemplates { get; set; }
        public int PublicTemplates { get; set; }
        public int TotalUsage { get; set; }
        public double AverageRating { get; set; }
        public Dictionary<string, int> UsageByCategory { get; set; } = new();
        public Dictionary<string, int> UsageByPlatform { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les résultats de recherche de templates
    /// </summary>
    public class TemplateSearchResultDto
    {
        public required List<TemplateDto> Templates { get; set; }
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public string? Query { get; set; }
        public Dictionary<string, int> FacetCounts { get; set; } = new();
    }

    /// <summary>
    /// DTO pour le résultat d'export de templates
    /// </summary>
    public class TemplateExportResultDto
    {
        public bool Success { get; set; }
        public string? FileName { get; set; }
        public byte[]? Data { get; set; }
        public string? ContentType { get; set; }
        public int TemplateCount { get; set; }
        public DateTime ExportedAt { get; set; }
    }

    /// <summary>
    /// DTO pour le tableau de bord des templates (version simple)
    /// </summary>
    public class TemplateDashboardDto
    {
        public int TotalTemplates { get; set; }
        public int MyTemplates { get; set; }
        public int PublicTemplates { get; set; }
        public int FavoriteTemplates { get; set; }
        public List<TemplateDto> RecentTemplates { get; set; } = new();
        public List<TemplateDto> PopularTemplates { get; set; } = new();
    }

    /// <summary>
    /// DTO pour importer un template via formulaire (compatible Swagger)
    /// </summary>
    public class TemplateImportFormModel
    {
        /// <summary>
        /// Fichier template à importer
        /// </summary>
        [Required]
        public IFormFile File { get; set; } = null!;

        /// <summary>
        /// Valider les variables du template
        /// </summary>
        public bool ValidateVariables { get; set; } = true;

        /// <summary>
        /// Vérifier les doublons avant import
        /// </summary>
        public bool CheckForDuplicates { get; set; } = true;

        /// <summary>
        /// Préprocesser le contenu du template
        /// </summary>
        public bool PreprocessContent { get; set; } = true;

        /// <summary>
        /// Catégorie par défaut si non spécifiée dans le fichier
        /// </summary>
        [MaxLength(100)]
        public string? DefaultCategory { get; set; }
    }
}