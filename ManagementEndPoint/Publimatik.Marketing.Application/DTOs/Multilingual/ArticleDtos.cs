using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Multilingual
{
    // DTOs pour les articles
    public record ArticleDto(
        Guid Id,
        string Slug,
        string Status,
        DateTime? PublishedAt,
        int ViewCount,
        Guid? CategoryId,
        string CategoryName,
        List<string> Tags,
        string? FeaturedImageUrl,
        string? MetaDescription,
        string? MetaKeywords,
        bool IsCommentingEnabled,
        int CommentsCount,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string Title,
        string Content,
        string? Excerpt
    );

    public record CreateArticleDto(
        string Slug,
        bool IsCommentingEnabled = true,
        Guid? CategoryId = null,
        List<string>? Tags = null,
        string? FeaturedImageUrl = null,
        string? MetaDescription = null,
        string? MetaKeywords = null,
        Dictionary<string, ArticleTranslationData> Translations = null!
    );

    public record UpdateArticleDto(
        string? Slug = null,
        bool? IsCommentingEnabled = null,
        Guid? CategoryId = null,
        List<string>? Tags = null,
        string? FeaturedImageUrl = null,
        string? MetaDescription = null,
        string? MetaKeywords = null,
        Dictionary<string, ArticleTranslationData>? Translations = null
    );

    public record ArticleTranslationData(
        string Title,
        string Content,
        string? Excerpt = null
    );

    // DTOs pour les commentaires d'articles
    public record ArticleCommentDto(
        Guid Id,
        Guid ArticleId,
        string AuthorName,
        string AuthorEmail,
        string Content,
        bool IsApproved,
        DateTime? ApprovedAt,
        Guid? ApprovedBy,
        DateTime CreatedAt
    );

    public record CreateArticleCommentDto(
        [Required] string AuthorName,
        [Required] [EmailAddress] string AuthorEmail,
        [Required] string Content
    );

    // DTOs pour les catégories d'articles
    public record ArticleCategoryDto(
        Guid Id,
        string Slug,
        int ArticleCount,
        bool IsVisible,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string Name,
        string? Description
    );

    public record CreateArticleCategoryDto(
        string Slug,
        bool IsVisible = true,
        Dictionary<string, CategoryTranslationData> Translations = null!
    );

    public record UpdateArticleCategoryDto(
        string? Slug = null,
        bool? IsVisible = null,
        Dictionary<string, CategoryTranslationData>? Translations = null
    );

    public record CategoryTranslationData(
        string Name,
        string? Description = null
    );

    // DTOs pour les tags d'articles
    public record ArticleTagDto(
        Guid Id,
        string Slug,
        int ArticleCount,
        bool IsVisible,
        string Color,
        DateTime CreatedAt,
        // Données traduites
        string Name,
        string? Description
    );

    public record CreateArticleTagDto(
        string Slug,
        bool IsVisible = true,
        string Color = "#6B7280",
        Dictionary<string, TagTranslationData> Translations = null!
    );

    public record UpdateArticleTagDto(
        string? Slug = null,
        bool? IsVisible = null,
        string? Color = null,
        Dictionary<string, TagTranslationData>? Translations = null
    );

    public record TagTranslationData(
        string Name,
        string? Description = null
    );

    // DTOs pour les collections d'articles
    public record ArticleCollectionDto(
        Guid Id,
        Guid CreatedBy,
        string Slug,
        bool IsPublic,
        List<Guid> ArticleIds,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string Name,
        string? Description
    );

    public record CreateArticleCollectionDto(
        string Slug,
        bool IsPublic = false,
        List<Guid>? ArticleIds = null,
        Dictionary<string, CollectionTranslationData> Translations = null!
    );

    public record UpdateArticleCollectionDto(
        string? Slug = null,
        bool? IsPublic = null,
        List<Guid>? ArticleIds = null,
        Dictionary<string, CollectionTranslationData>? Translations = null
    );

    public record CollectionTranslationData(
        string Name,
        string? Description = null
    );

    // DTOs pour les statistiques
    public record ArticleStatsDto(
        int TotalArticles,
        int PublishedArticles,
        int DraftArticles,
        int TotalViews,
        int TotalComments,
        Dictionary<string, int> ViewsByLanguage,
        Dictionary<string, int> ArticlesByCategory,
        List<PopularArticleDto> MostPopular,
        List<RecentArticleDto> MostRecent
    );

    public record PopularArticleDto(
        Guid Id,
        string Title,
        string Slug,
        int ViewCount,
        DateTime PublishedAt
    );

    public record RecentArticleDto(
        Guid Id,
        string Title,
        string Slug,
        string Status,
        DateTime CreatedAt
    );
}