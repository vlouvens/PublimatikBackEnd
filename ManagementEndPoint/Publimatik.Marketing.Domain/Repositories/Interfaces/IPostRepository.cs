using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Interface �tendue du repository pour la gestion des posts
/// </summary>
public interface IPostRepository : IGenericRepository<Post>
{
    /// <summary>
    /// R�cup�re les posts d'un utilisateur avec pagination
    /// </summary>
    Task<IEnumerable<Post>> GetPostsByUserAsync(Guid userId, int page, int pageSize);

    /// <summary>
    /// R�cup�re les posts dans une plage de dates
    /// </summary>
    Task<IEnumerable<Post>> GetPostsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate);

    /// <summary>
    /// R�cup�re les posts programm�s pr�ts � �tre publi�s
    /// </summary>
    Task<IEnumerable<Post>> GetScheduledPostsAsync();

    /// <summary>
    /// Compte le nombre de posts d'un utilisateur
    /// </summary>
    Task<int> GetPostsCountByUserAsync(Guid userId);

    /// <summary>
    /// R�cup�re les posts par statut
    /// </summary>
    Task<IEnumerable<Post>> GetPostsByStatusAsync(Guid userId, string status);

    /// <summary>
    /// R�cup�re les posts par plateforme cible
    /// </summary>
    Task<IEnumerable<Post>> GetPostsByPlatformAsync(Guid userId, string platform);

    /// <summary>
    /// R�cup�re les posts par tag
    /// </summary>
    Task<IEnumerable<Post>> GetPostsByTagAsync(Guid userId, string tag);

    /// <summary>
    /// Recherche des posts par terme de recherche
    /// </summary>
    Task<IEnumerable<Post>> SearchPostsAsync(Guid userId, string searchTerm);

    /// <summary>
    /// R�cup�re les statistiques des posts d'un utilisateur
    /// </summary>
    Task<Dictionary<string, int>> GetPostsStatsByUserAsync(Guid userId);

    /// <summary>
    /// R�cup�re les tags les plus populaires d'un utilisateur
    /// </summary>
    Task<IEnumerable<string>> GetPopularTagsByUserAsync(Guid userId, int limit = 20);

    /// <summary>
    /// R�cup�re les posts r�cents d'un utilisateur
    /// </summary>
    Task<IEnumerable<Post>> GetRecentPostsAsync(Guid userId, int count = 10);

    /// <summary>
    /// R�cup�re les posts en �chec ou en cours de retry
    /// </summary>
    Task<IEnumerable<Post>> GetFailedPostsAsync(Guid userId);

    /// <summary>
    /// Met � jour le statut d'un post
    /// </summary>
    Task<bool> UpdatePostStatusAsync(Guid postId, string status, string? errorMessage = null);

    /// <summary>
    /// R�cup�re les posts �ligibles pour un retry
    /// </summary>
    Task<IEnumerable<Post>> GetPostsForRetryAsync(int maxAttempts = 3);

    /// <summary>
    /// Incr�mente le nombre de tentatives de publication
    /// </summary>
    Task IncrementPublishingAttemptsAsync(Guid postId, DateTime? nextRetryAt = null);

    /// <summary>
    /// R�cup�re le nombre de posts par mois
    /// </summary>
    Task<Dictionary<string, int>> GetMonthlyPostsCountAsync(Guid userId, int months = 12);

    /// <summary>
    /// R�cup�re les posts programm�s pour une date sp�cifique
    /// </summary>
    Task<IEnumerable<Post>> GetPostsScheduledForDateAsync(DateTime date);

    /// <summary>
    /// V�rifie si un post existe pour un utilisateur
    /// </summary>
    Task<bool> PostExistsAsync(Guid postId, Guid userId);

    /// <summary>
    /// Compte les posts actifs (Draft + Scheduled) d'un utilisateur
    /// </summary>
    Task<int> GetActivePostsCountAsync(Guid userId);

    /// <summary>
    /// R�cup�re plusieurs posts par leurs IDs
    /// </summary>
    Task<IEnumerable<Post>> GetPostsByIdsAsync(List<Guid> postIds, Guid userId);

    /// <summary>
    /// Met � jour le statut de plusieurs posts en lot
    /// </summary>
    Task<bool> BulkUpdateStatusAsync(List<Guid> postIds, Guid userId, string status);

    /// <summary>
    /// Supprime plusieurs posts en lot (soft delete)
    /// </summary>
    Task<bool> BulkDeleteAsync(List<Guid> postIds, Guid userId);

    /// <summary>
    /// Récupère les posts publiés récemment dans une période donnée
    /// </summary>
    Task<IEnumerable<Post>> GetRecentPublishedPostsAsync(TimeSpan period);

    /// <summary>
    /// Supprime définitivement les posts marqués comme supprimés avant une date donnée
    /// </summary>
    Task<int> PermanentlyDeleteOldPostsAsync(DateTime cutoffDate);


    Task<IEnumerable<Post>> GetPostStatusPlatformPostMediaByUserAsync(Guid userId);
    Task<Post> GetPostStatusPlatformPostMediaByPostAsync(Guid postId);
    Task<Post> GetPostStatusPlatformPostMediaByUserAsync(Guid postId,Guid userId);
    Task<int> CountPostsByStatusAndPlatformAsync(Guid userId);
    Task<int> CountPostStatusPlatformPostMediaByUserAndStatusPostStatusPlatformAsync(Guid userId, string statusPostStatusPlatform);
    Task<int> CountPostStatusPlatformPostMediaByUserAndStatusPostAsync(Guid userId, string statusPost);

}