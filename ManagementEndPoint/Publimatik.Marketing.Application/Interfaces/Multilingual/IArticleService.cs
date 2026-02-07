using Publimatik.Marketing.Application.DTOs.Multilingual;

namespace Publimatik.Marketing.Application.Interfaces.Multilingual;

public interface IArticleService
{
    // Gestion des articles
    Task<ArticleDto?> GetByIdAsync(Guid id, string locale = "fr");
    Task<ArticleDto?> GetBySlugAsync(string slug, string locale = "fr");
    Task<List<ArticleDto>> GetAllAsync(string locale = "fr", int page = 1, int pageSize = 10);
    Task<List<ArticleDto>> GetByCategoryAsync(Guid categoryId, string locale = "fr", int page = 1, int pageSize = 10);
    Task<List<ArticleDto>> GetByTagAsync(Guid tagId, string locale = "fr", int page = 1, int pageSize = 10);
    Task<List<ArticleDto>> GetPublishedAsync(string locale = "fr", int page = 1, int pageSize = 10);
    Task<List<ArticleDto>> SearchAsync(string query, string locale = "fr", int page = 1, int pageSize = 10);
    
    Task<ArticleDto> CreateAsync(Guid authorId, CreateArticleDto dto);
    Task<ArticleDto> UpdateAsync(Guid id, UpdateArticleDto dto);
    Task DeleteAsync(Guid id);
    Task<ArticleDto> PublishAsync(Guid id, DateTime? publishedAt = null);
    Task<ArticleDto> UnpublishAsync(Guid id);
    
    // Interactions
    Task<bool> LikeAsync(Guid articleId, Guid userId);
    Task<bool> UnlikeAsync(Guid articleId, Guid userId);
    Task ShareAsync(Guid articleId, string platform, Guid? userId = null, string? sharUSl = null);
    Task RecordViewAsync(Guid articleId, Guid? userId = null, string? sessionId = null, string? ipAddress = null, Dictionary<string, string>? metadata = null);
    
    // Commentaires
    Task<ArticleCommentDto> AddCommentAsync(Guid articleId, Guid userId, CreateArticleCommentDto dto);
    Task<List<ArticleCommentDto>> GetCommentsAsync(Guid articleId, bool approvedOnly = true);
    Task<ArticleCommentDto> ApproveCommentAsync(Guid commentId);
    Task DeleteCommentAsync(Guid commentId);
    
    // Statistiques
    Task<ArticleStatsDto> GetStatsAsync();
    Task<List<PopularArticleDto>> GetPopularArticlesAsync(string locale = "fr", int count = 10);
    Task<List<RecentArticleDto>> GetRecentArticlesAsync(string locale = "fr", int count = 10);
}

public interface IArticleCategoryService
{
    Task<List<ArticleCategoryDto>> GetAllAsync(string locale = "fr");
    Task<ArticleCategoryDto?> GetByIdAsync(Guid id, string locale = "fr");
    Task<ArticleCategoryDto?> GetBySlugAsync(string slug, string locale = "fr");
    Task<ArticleCategoryDto> CreateAsync(CreateArticleCategoryDto dto);
    Task<ArticleCategoryDto> UpdateAsync(Guid id, UpdateArticleCategoryDto dto);
    Task DeleteAsync(Guid id);
}

public interface IArticleTagService
{
    Task<List<ArticleTagDto>> GetAllAsync(string locale = "fr");
    Task<ArticleTagDto?> GetByIdAsync(Guid id, string locale = "fr");
    Task<ArticleTagDto?> GetBySlugAsync(string slug, string locale = "fr");
    Task<ArticleTagDto> CreateAsync(CreateArticleTagDto dto);
    Task<ArticleTagDto> UpdateAsync(Guid id, UpdateArticleTagDto dto);
    Task DeleteAsync(Guid id);
    Task<List<ArticleTagDto>> GetPopularTagsAsync(string locale = "fr", int count = 20);
}

public interface IArticleCollectionService
{
    Task<List<ArticleCollectionDto>> GetAllAsync(string locale = "fr");
    Task<ArticleCollectionDto?> GetByIdAsync(Guid id, string locale = "fr");
    Task<ArticleCollectionDto?> GetBySlugAsync(string slug, string locale = "fr");
    Task<ArticleCollectionDto> CreateAsync(Guid creatorId, CreateArticleCollectionDto dto);
    Task<ArticleCollectionDto> UpdateAsync(Guid id, UpdateArticleCollectionDto dto);
    Task DeleteAsync(Guid id);
    Task AddArticleAsync(Guid collectionId, Guid articleId, int displayOrder = 0);
    Task RemoveArticleAsync(Guid collectionId, Guid articleId);
    Task ReorderArticlesAsync(Guid collectionId, Dictionary<Guid, int> articleOrders);
}