using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Domain.Entities;
using PostSearchCriteria = Publimatik.Marketing.Application.Services.Posts.DTOs.PostSearchCriteria;

namespace Publimatik.Marketing.Application.Services.Posts.Interfaces;

/// <summary>
/// Service de requêtes et recherche - Responsabilité unique de lecture
/// </summary>
public interface IPostQueryService
{
    /// <summary>
    /// Récupère les posts avec filtres et pagination
    /// </summary>
    Task<PagedResult<PostDto>> GetPostsAsync(
        Guid userId, 
        int page = 1, 
        int pageSize = 10,
        string? status = null, 
        string? platform = null, 
        DateTime? startDate = null, 
        DateTime? endDate = null,
        string? search = null, 
        string? sortBy = null, 
        string? sortDirection = "desc");
    
    /// <summary>
    /// Récupère un post par ID
    /// </summary>
    Task<PostDto?> GetPostByIdAsync(Guid id, Guid userId);
    
    /// <summary>
    /// Récupère les posts programmés
    /// </summary>
    Task<PagedResult<PostDto>> GetScheduledPostsAsync(Guid userId, int page = 1, int pageSize = 20);
    
    /// <summary>
    /// Récupère les posts par plage de dates
    /// </summary>
    Task<PagedResult<PostDto>> GetPostsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate, int page = 1, int pageSize = 20);
    
    /// <summary>
    /// Récupère les statistiques des posts
    /// </summary>
    Task<Application.DTOs.Posts.PostStatsDto> GetPostStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Récupère les posts par tag
    /// </summary>
    Task<List<PostDto>> GetPostsByTagAsync(Guid userId, string tag, int limit = 50);
    
    /// <summary>
    /// Récupère les tags populaires
    /// </summary>
    Task<List<string>> GetPopularTagsAsync(Guid userId, int limit = 20);
    
    /// <summary>
    /// Recherche de posts avec critères avancés
    /// </summary>
    Task<PagedResult<PostDto>> SearchPostsAsync(Guid userId, PostSearchCriteria criteria);
    
    /// <summary>
    /// Récupère les posts par campagne
    /// </summary>
    Task<List<PostDto>> GetPostsByCampaignAsync(Guid userId, Guid campaignId);
    
    /// <summary>
    /// Récupère les posts en attente d'approbation
    /// </summary>
    Task<PagedResult<PostDto>> GetPostsPendingApprovalAsync(Guid userId, int page = 1, int pageSize = 20);

    Task<List<Post>> GetUserPostsAsync(
            Guid userId,
            int page = 1,
            int pageSize = 10);
}
