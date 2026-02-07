using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Repository étendu pour la gestion des posts avec fonctionnalités avancées
/// </summary>
public class PostRepository : GenericRepository<Post>, IPostRepository
{
    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="PostRepository"/>
    /// </summary>
    /// <param name="context">Le contexte de base de données à utiliser</param>
    public PostRepository(PublimatikDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Récupère les posts d'un utilisateur avec pagination
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="page">Le numéro de page (commence à 1)</param>
    /// <param name="pageSize">Le nombre d'éléments par page</param>
    /// <returns>Une collection de posts paginée</returns>
    public async Task<IEnumerable<Post>> GetPostsByUserAsync(Guid userId, int page, int pageSize)
    {
        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère les posts d'un utilisateur dans une plage de dates spécifiée
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="startDate">La date de début de la plage</param>
    /// <param name="endDate">La date de fin de la plage</param>
    /// <returns>Une collection de posts dans la plage de dates</returns>
    public async Task<IEnumerable<Post>> GetPostsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate)
    {

        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId &&
                       !p.IsDeleted &&
                       p.CreatedAt >= startDate &&
                       p.CreatedAt <= endDate)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère tous les posts programmés prêts à être publiés
    /// </summary>
    /// <returns>Une collection de posts programmés dont la date de publication est dépassée</returns>
    public async Task<IEnumerable<Post>> GetScheduledPostsAsync()
    {
        var now = DateTime.UtcNow;

        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.Status == "Scheduled" &&
                       !p.IsDeleted &&
                       ((p.ScheduledFor.HasValue && p.ScheduledFor <= now) ||
                        (p.ScheduledDate.HasValue && p.ScheduledDate <= now)))
            .OrderBy(p => p.ScheduledFor ?? p.ScheduledDate)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère le nombre total de posts non supprimés d'un utilisateur
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Le nombre de posts de l'utilisateur</returns>
    public async Task<int> GetPostsCountByUserAsync(Guid userId)
    {
        return await _context.Posts
            .CountAsync(p => p.UserId == userId && !p.IsDeleted);
    }

    /// <summary>
    /// Récupère les posts d'un utilisateur filtrés par statut
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="status">Le statut des posts à récupérer</param>
    /// <returns>Une collection de posts avec le statut spécifié</returns>
    public async Task<IEnumerable<Post>> GetPostsByStatusAsync(Guid userId, string status)
    {

        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && 
                       !p.IsDeleted && 
                       p.Status == status)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère les posts d'un utilisateur filtrés par plateforme cible
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="platform">Le nom de la plateforme</param>
    /// <returns>Une collection de posts ciblant la plateforme spécifiée</returns>
    public async Task<IEnumerable<Post>> GetPostsByPlatformAsync(Guid userId, string platform)
    {

        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && 
                       !p.IsDeleted && 
                       p.PlatformStatuses.Any(ps => ps.Platform.Name == platform))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère les posts d'un utilisateur contenant un tag spécifique
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="tag">Le tag à rechercher</param>
    /// <returns>Une collection de posts contenant le tag spécifié</returns>
    public async Task<IEnumerable<Post>> GetPostsByTagAsync(Guid userId, string tag)
    {

        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && 
                       !p.IsDeleted && 
                       p.Tags.Contains(tag))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Recherche des posts d'un utilisateur par terme de recherche dans le titre, contenu ou tags
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="searchTerm">Le terme de recherche</param>
    /// <returns>Une collection de posts correspondant aux critères de recherche</returns>
    public async Task<IEnumerable<Post>> SearchPostsAsync(Guid userId, string searchTerm)
    {
        var lowerSearchTerm = searchTerm.ToLower();

        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && 
                       !p.IsDeleted && 
                       (p.Title.ToLower().Contains(lowerSearchTerm) ||
                        p.Content.ToLower().Contains(lowerSearchTerm) ||
                        p.Tags.Any(t => t.ToLower().Contains(lowerSearchTerm))))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère les statistiques des posts d'un utilisateur par statut
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Un dictionnaire contenant le nombre de posts par statut</returns>
    public async Task<Dictionary<string, int>> GetPostsStatsByUserAsync(Guid userId)
    {
        var posts = await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .ToListAsync();

        return new Dictionary<string, int>
        {
            { "Total", posts.Count },
            { "Draft", posts.Count(p => p.Status == "Draft") },
            { "Scheduled", posts.Count(p => p.Status == "Scheduled") },
            { "Published", posts.Count(p => p.Status == "Published") },
            { "Failed", posts.Count(p => p.Status == "Failed") },
            { "Partial", posts.Count(p => p.Status == "Partial") },
            { "Retrying", posts.Count(p => p.Status == "Retrying") }
        };
    }

    /// <summary>
    /// Récupère les tags les plus populaires utilisés par un utilisateur
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="limit">Le nombre maximum de tags à retourner (par défaut 20)</param>
    /// <returns>Une collection des tags les plus populaires</returns>
    public async Task<IEnumerable<string>> GetPopularTagsByUserAsync(Guid userId, int limit = 20)
    {
        var posts = await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .ToListAsync();

        return posts
            .SelectMany(p => p.Tags)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .GroupBy(t => t.ToLower())
            .OrderByDescending(g => g.Count())
            .Take(limit)
            .Select(g => g.Key)
            .ToList();
    }

    /// <summary>
    /// Récupère les posts les plus récents d'un utilisateur
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="count">Le nombre de posts à récupérer (par défaut 10)</param>
    /// <returns>Une collection des posts les plus récents</returns>
    public async Task<IEnumerable<Post>> GetRecentPostsAsync(Guid userId, int count = 10)
    {
        return await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère les posts en échec ou en cours de réessai d'un utilisateur
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Une collection de posts ayant échoué ou en cours de réessai</returns>
    public async Task<IEnumerable<Post>> GetFailedPostsAsync(Guid userId)
    {
        return await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && 
                       !p.IsDeleted && 
                       (p.Status == "Failed" || p.Status == "Retrying"))
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Met à jour le statut d'un post avec un message d'erreur optionnel
    /// </summary>
    /// <param name="postId">L'identifiant du post</param>
    /// <param name="status">Le nouveau statut</param>
    /// <param name="errorMessage">Le message d'erreur optionnel à enregistrer</param>
    /// <returns>True si la mise à jour a réussi, false sinon</returns>
    public async Task<bool> UpdatePostStatusAsync(Guid postId, string status, string? errorMessage = null)
    {
        var post = await _context.Posts
            .Include(p => p.PlatformStatuses)
            .FirstOrDefaultAsync(p => p.Id == postId);
        
        if (post == null || post.IsDeleted)
            return false;

        post.Status = status;
        post.UpdatedAt = DateTime.UtcNow;

        // Mettre à jour les erreurs sur les statuts de plateforme si nécessaire
        if (!string.IsNullOrWhiteSpace(errorMessage))
        {
            foreach (var platformStatus in post.PlatformStatuses.Where(ps => ps.Status != "Published"))
            {
                platformStatus.PublishingError = errorMessage;
                platformStatus.UpdatedAt = DateTime.UtcNow;
            }
        }

        if (status == "Published")
        {
            post.IsPublished = true;
            post.PublishedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Récupère les posts éligibles pour un réessai de publication
    /// </summary>
    /// <param name="maxAttempts">Le nombre maximum de tentatives autorisées (par défaut 3)</param>
    /// <returns>Une collection de posts éligibles pour un réessai</returns>
    public async Task<IEnumerable<Post>> GetPostsForRetryAsync(int maxAttempts = 3)
    {
        var now = DateTime.UtcNow;
        return await _context.Posts
            .Include(p => p.PlatformStatuses)
            .Where(p => !p.IsDeleted &&
                       p.Status == "Failed" &&
                       p.PlatformStatuses.Any(ps => 
                           ps.PublishingAttempts < maxAttempts &&
                           (ps.NextRetryAt == null || ps.NextRetryAt <= now)))
            .OrderBy(p => p.UpdatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Incrémente le nombre de tentatives de publication d'un post
    /// </summary>
    /// <param name="postId">L'identifiant du post</param>
    /// <param name="nextRetryAt">La date/heure du prochain réessai optionnel</param>
    public async Task IncrementPublishingAttemptsAsync(Guid postId, DateTime? nextRetryAt = null)
    {
        var post = await _context.Posts
            .Include(p => p.PlatformStatuses)
            .FirstOrDefaultAsync(p => p.Id == postId);
            
        if (post != null && !post.IsDeleted)
        {
            // Incrémenter les tentatives sur les statuts de plateforme échoués
            var failedPlatformStatuses = post.PlatformStatuses.Where(ps => ps.Status == "Failed").ToList();
            
            foreach (var platformStatus in failedPlatformStatuses)
            {
                platformStatus.PublishingAttempts++;
                platformStatus.NextRetryAt = nextRetryAt;
                platformStatus.UpdatedAt = DateTime.UtcNow;
                
                if (platformStatus.PublishingAttempts >= platformStatus.MaxRetryAttempts)
                {
                    platformStatus.Status = "Failed";
                }
                else
                {
                    platformStatus.Status = "Retrying";
                }
            }
            
            // Déterminer le statut global du post
            var allStatuses = post.PlatformStatuses.Select(ps => ps.Status).Distinct().ToList();
            if (allStatuses.All(s => s == "Failed"))
            {
                post.Status = "Failed";
            }
            else if (allStatuses.Any(s => s == "Retrying"))
            {
                post.Status = "Retrying";
            }

            post.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Récupère le nombre de posts créés par mois pour un utilisateur
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="months">Le nombre de mois à analyser (par défaut 12)</param>
    /// <returns>Un dictionnaire avec le nombre de posts par mois (format "yyyy-MM")</returns>
    public async Task<Dictionary<string, int>> GetMonthlyPostsCountAsync(Guid userId, int months = 12)
    {
        var startDate = DateTime.UtcNow.AddMonths(-months);
        var posts = await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && !p.IsDeleted && p.CreatedAt >= startDate)
            .ToListAsync();

        return posts
            .GroupBy(p => p.CreatedAt.ToString("yyyy-MM"))
            .ToDictionary(g => g.Key, g => g.Count());
    }

    /// <summary>
    /// Récupère tous les posts programmés pour une date spécifique
    /// </summary>
    /// <param name="date">La date pour laquelle récupérer les posts programmés</param>
    /// <returns>Une collection de posts programmés pour la date spécifiée</returns>
    public async Task<IEnumerable<Post>> GetPostsScheduledForDateAsync(DateTime date)
    {
        var startOfDay = date.Date;
        var endOfDay = startOfDay.AddDays(1);

        return await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => !p.IsDeleted &&
                       p.Status == "Scheduled" &&
                       ((p.ScheduledFor.HasValue && p.ScheduledFor >= startOfDay && p.ScheduledFor < endOfDay) ||
                        (p.ScheduledDate.HasValue && p.ScheduledDate >= startOfDay && p.ScheduledDate < endOfDay)))
            .OrderBy(p => p.ScheduledFor ?? p.ScheduledDate)
            .ToListAsync();
    }

    /// <summary>
    /// Vérifie si un post existe pour un utilisateur donné
    /// </summary>
    /// <param name="postId">L'identifiant du post</param>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>True si le post existe et appartient à l'utilisateur, false sinon</returns>
    public async Task<bool> PostExistsAsync(Guid postId, Guid userId)
    {
        return await _context.Posts
            .AnyAsync(p => p.Id == postId && p.UserId == userId && !p.IsDeleted);
    }

    /// <summary>
    /// Récupère le nombre de posts actifs (brouillons ou programmés) d'un utilisateur
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Le nombre de posts actifs</returns>
    public async Task<int> GetActivePostsCountAsync(Guid userId)
    {
        return await _context.Posts
            .CountAsync(p => p.UserId == userId && 
                           !p.IsDeleted && 
                           (p.Status == "Draft" || p.Status == "Scheduled"));
    }

    /// <summary>
    /// Récupère plusieurs posts par leurs identifiants pour un utilisateur
    /// </summary>
    /// <param name="postIds">La liste des identifiants de posts</param>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Une collection de posts correspondant aux identifiants fournis</returns>
    public async Task<IEnumerable<Post>> GetPostsByIdsAsync(List<Guid> postIds, Guid userId)
    {
        return await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => postIds.Contains(p.Id) && 
                       p.UserId == userId && 
                       !p.IsDeleted)
            .ToListAsync();
    }

    /// <summary>
    /// Met à jour le statut de plusieurs posts en une seule opération
    /// </summary>
    /// <param name="postIds">La liste des identifiants de posts</param>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="status">Le nouveau statut à appliquer</param>
    /// <returns>True si au moins un post a été mis à jour, false sinon</returns>
    public async Task<bool> BulkUpdateStatusAsync(List<Guid> postIds, Guid userId, string status)
    {
        var posts = await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => postIds.Contains(p.Id) && p.UserId == userId && !p.IsDeleted)
            .ToListAsync();

        if (!posts.Any())
            return false;

        foreach (var post in posts)
        {
            post.Status = status;
            post.UpdatedAt = DateTime.UtcNow;

            if (status == "Published")
            {
                post.IsPublished = true;
                post.PublishedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Supprime logiquement plusieurs posts en une seule opération
    /// </summary>
    /// <param name="postIds">La liste des identifiants de posts</param>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>True si au moins un post a été supprimé, false sinon</returns>
    public async Task<bool> BulkDeleteAsync(List<Guid> postIds, Guid userId)
    {
        var posts = await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => postIds.Contains(p.Id) && p.UserId == userId && !p.IsDeleted)
            .ToListAsync();

        if (!posts.Any())
            return false;

        foreach (var post in posts)
        {
            post.IsDeleted = true;
            post.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Récupère les posts publiés dans une période de temps donnée
    /// </summary>
    /// <param name="period">La période de temps à considérer</param>
    /// <returns>Une collection de posts publiés dans la période spécifiée</returns>
    public async Task<IEnumerable<Post>> GetRecentPublishedPostsAsync(TimeSpan period)
    {
        var cutoffDate = DateTime.UtcNow.Subtract(period);
        return await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => !p.IsDeleted &&
                       p.IsPublished &&
                       p.PublishedAt.HasValue &&
                       p.PublishedAt >= cutoffDate)
            .OrderByDescending(p => p.PublishedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Supprime définitivement les posts marqués comme supprimés avant une date donnée
    /// </summary>
    /// <param name="cutoffDate">La date limite avant laquelle les posts supprimés seront purgés</param>
    /// <returns>Le nombre de posts supprimés définitivement</returns>
    public async Task<int> PermanentlyDeleteOldPostsAsync(DateTime cutoffDate)
    {
        var postsToDelete = await _context.Posts.Include(p => p.PlatformStatuses).ThenInclude(ps => ps.Platform).Include(p => p.MediaFiles)
            .Where(p => p.IsDeleted && p.UpdatedAt < cutoffDate)
            .ToListAsync();

        if (!postsToDelete.Any())
            return 0;

        _context.Posts.RemoveRange(postsToDelete);
        await _context.SaveChangesAsync();
        
        return postsToDelete.Count;
    }

    /// <summary>
    /// Récupère tous les posts d'un utilisateur avec leurs statuts de plateforme et médias associés
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Une collection de posts avec leurs relations chargées</returns>
    public async Task<IEnumerable<Post>> GetPostStatusPlatformPostMediaByUserAsync(Guid userId)
    {
        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Récupère un post spécifique avec ses statuts de plateforme et médias associés
    /// </summary>
    /// <param name="postId">L'identifiant du post</param>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Le post avec ses relations chargées ou null si non trouvé</returns>
    public async Task<Post?> GetPostStatusPlatformPostMediaByUserAsync(Guid postId, Guid userId)
    {
        return await _context.Posts
            .Include(p => p.PlatformStatuses)
                .ThenInclude(ps => ps.Platform)
            .Include(p => p.MediaFiles)
            .FirstOrDefaultAsync(p => p.Id == postId && 
                                    p.UserId == userId && 
                                    !p.IsDeleted);
    }

    /// <summary>
    /// Compte le nombre de combinaisons uniques de statuts de plateforme par statut et plateforme
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <returns>Le nombre de combinaisons uniques statut/plateforme</returns>
    public async Task<int> CountPostsByStatusAndPlatformAsync(Guid userId)
    {
        return await _context.Posts
            .Include(p => p.PlatformStatuses)
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .SelectMany(p => p.PlatformStatuses)
            .GroupBy(ps => new { ps.Status, ps.Platform.Name })
            .CountAsync();
    }

    /// <summary>
    /// Compte le nombre de posts ayant au moins un statut de plateforme spécifique
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="statusPostStatusPlatform">Le statut de plateforme à rechercher</param>
    /// <returns>Le nombre de posts ayant le statut de plateforme spécifié</returns>
    public async Task<int> CountPostStatusPlatformPostMediaByUserAndStatusPostStatusPlatformAsync(Guid userId, string statusPostStatusPlatform)
    {
        return await _context.Posts
            .Include(p => p.PlatformStatuses)
            .Where(p => p.UserId == userId && 
                       !p.IsDeleted &&
                       p.PlatformStatuses.Any(ps => ps.Status == statusPostStatusPlatform))
            .CountAsync();
    }

    /// <summary>
    /// Compte le nombre de posts ayant un statut global spécifique
    /// </summary>
    /// <param name="userId">L'identifiant de l'utilisateur</param>
    /// <param name="statusPost">Le statut global du post</param>
    /// <returns>Le nombre de posts ayant le statut spécifié</returns>
    public async Task<int> CountPostStatusPlatformPostMediaByUserAndStatusPostAsync(Guid userId, string statusPost)
    {
        return await _context.Posts
            .Where(p => p.UserId == userId && 
                       !p.IsDeleted && 
                       p.Status == statusPost)
            .CountAsync();
    }

    public async Task<Post?> GetPostStatusPlatformPostMediaByPostAsync(Guid postId)
    {
        return await _context.Posts
             .Include(p => p.PlatformStatuses)
                 .ThenInclude(ps => ps.Platform)
             .Include(p => p.MediaFiles)
             .FirstOrDefaultAsync(p => p.Id == postId && !p.IsDeleted);
    }
}