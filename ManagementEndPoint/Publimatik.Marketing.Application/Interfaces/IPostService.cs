using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Services.Posts.DTOs;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface compl�te du service de gestion des posts
/// </summary>
public interface IPostService
{
    /// <summary>
    /// R�cup�re tous les posts d'un utilisateur avec filtres et pagination
    /// </summary>
    Task<PagedResult<PostDto>> GetPostsAsync(Guid userId, int page = 1, int pageSize = 10, 
        string? status = null, string? platform = null, DateTime? startDate = null, DateTime? endDate = null,
        string? search = null, string? sortBy = null, string? sortDirection = "desc");

    /// <summary>
    /// R�cup�re un post par ID
    /// </summary>
    Task<PostDto?> GetPostByIdAsync(Guid id, Guid userId);

    /// <summary>
    /// Cr�e un nouveau post
    /// </summary>
    Task<PostDto> CreatePostAsync(Guid userId, CreatePostDto request);

    /// <summary>
    /// Met � jour un post
    /// </summary>
    Task<PostDto?> UpdatePostAsync(Guid id, Guid userId, UpdatePostRequest request);

    /// <summary>
    /// Supprime un post (soft delete)
    /// </summary>
    Task<bool> DeletePostAsync(Guid id, Guid userId);

    /// <summary>
    /// Duplique un post existant
    /// </summary>
    Task<PostDto?> DuplicatePostAsync(Guid id, Guid userId, string newTitle);

    /// <summary>
    /// R�cup�re les posts programm�s d'un utilisateur
    /// </summary>
    Task<PagedResult<PostDto>> GetScheduledPostsAsync(Guid userId, int page = 1, int pageSize = 20);

    /// <summary>
    /// R�cup�re les posts dans une plage de dates
    /// </summary>
    Task<PagedResult<PostDto>> GetPostsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate, int page = 1, int pageSize = 20);

    /// <summary>
    /// R�cup�re les statistiques des posts d'un utilisateur
    /// </summary>
    Task<PostStatsDto> GetPostStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// R�cup�re les posts par tag
    /// </summary>
    Task<List<PostDto>> GetPostsByTagAsync(Guid userId, string tag, int limit = 50);

    /// <summary>
    /// R�cup�re les tags les plus populaires de l'utilisateur
    /// </summary>
    Task<List<string>> GetPopularTagsAsync(Guid userId, int limit = 20);

    /// <summary>
    /// Publie un post manuellement
    /// </summary>
    Task<bool> PublishPostAsync(Guid id, Guid userId);

    /// <summary>
    /// Annule la programmation d'un post
    /// </summary>
    Task<bool> CancelScheduledPostAsync(Guid id, Guid userId);

    /// <summary>
    /// Publie immédiatement un post et retourne un résultat détaillé par plateforme
    /// </summary>
    Task<PostPublishingResult> PublishPostNowAsync(Guid id, Guid userId);

    /// <summary>
    /// Programme un post pour publication future
    /// </summary>
    Task<PostSchedulingResult> SchedulePostAsync(Guid id, Guid userId, DateTime scheduledFor, List<string>? platforms = null);
}