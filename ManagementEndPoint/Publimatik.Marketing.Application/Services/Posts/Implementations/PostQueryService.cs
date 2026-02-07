using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using PostSearchCriteria = Publimatik.Marketing.Application.Services.Posts.DTOs.PostSearchCriteria;
using ServicePostQueryCriteria = Publimatik.Marketing.Application.Services.Posts.DTOs.PostQueryCriteria;
using ServicePostQueryStatistics = Publimatik.Marketing.Application.Services.Posts.DTOs.PostQueryStatistics;

namespace Publimatik.Marketing.Application.Services.Posts.Implementations
{
    /// <summary>
    /// Service de requêtes pour les posts - Opérations de lecture et recherche
    /// </summary>
    public class PostQueryService : IPostQueryService
    {
        private readonly IPostRepository _postRepository;
        private readonly ILogger<PostQueryService> _logger;

        public PostQueryService(
            IPostRepository postRepository,
            ILogger<PostQueryService> logger)
        {
            _postRepository = postRepository;
            _logger = logger;
        }

        public async Task<List<Post>> GetUserPostsAsync(
            Guid userId,
            int page = 1,
            int pageSize = 10)
        {
            try
            {
                _logger.LogDebug("Retrieving posts for user {UserId}", userId);

                var userPosts = await _postRepository.GetPostsByUserAsync(userId, page, pageSize);

                _logger.LogDebug("Retrieved {Count} posts for user {UserId}", userPosts.ToList().Count, userId);

                return userPosts.ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving posts for user {UserId}", userId);
                throw;
            }
        }

        public async Task<List<Post>> GetPendingPostsAsync(int maxRetries = 3)
        {
            try
            {
                var posts = await _postRepository.GetAllAsync();

                var pendingPosts = posts.Where(p =>
                    (p.Status == "Pending" || p.Status == "Retrying") &&
                    p.PlatformStatuses.Any(ps =>
                        ps.PublishingAttempts < maxRetries &&
                        (!ps.NextRetryAt.HasValue || ps.NextRetryAt.Value <= DateTime.UtcNow)) &&
                    !p.IsDeleted)
                    .OrderBy(p => p.CreatedAt)
                    .ToList();

                _logger.LogDebug("Retrieved {Count} pending posts with max retries {MaxRetries}",
                    pendingPosts.Count, maxRetries);

                return pendingPosts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving pending posts");
                throw;
            }
        }

        public async Task<List<Post>> GetFailedPostsAsync(Guid userId)
        {
            try
            {
                var posts = await _postRepository.GetAllAsync();

                var failedPosts = posts.Where(p =>
                    p.UserId == userId &&
                    p.Status == "Failed" &&
                    !p.IsDeleted)
                    .OrderByDescending(p => p.UpdatedAt)
                    .ToList();

                _logger.LogDebug("Retrieved {Count} failed posts for user {UserId}", failedPosts.Count, userId);

                return failedPosts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving failed posts for user {UserId}", userId);
                throw;
            }
        }

        public async Task<List<Post>> SearchPostsAsync(string searchTerm, Guid? userId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    return new List<Post>();
                }

                var posts = await _postRepository.GetAllAsync();
                var searchTermLower = searchTerm.ToLower();

                var filteredPosts = posts.Where(p => !p.IsDeleted);

                if (userId.HasValue)
                {
                    filteredPosts = filteredPosts.Where(p => p.UserId == userId.Value);
                }

                var searchResults = filteredPosts.Where(p =>
                    p.Content.ToLower().Contains(searchTermLower) ||
                    (!string.IsNullOrEmpty(p.Title) && p.Title.ToLower().Contains(searchTermLower)) ||
                    (p.PlatformStatuses != null && p.PlatformStatuses.Any(ps => ps.Platform.Name.ToLower().Contains(searchTermLower))))
                    .OrderByDescending(p => p.CreatedAt)
                    .ToList();

                _logger.LogDebug("Search '{SearchTerm}' returned {Count} posts for user {UserId}",
                    searchTerm, searchResults.Count, userId);

                return searchResults;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching posts with term '{SearchTerm}' for user {UserId}", searchTerm, userId);
                throw;
            }
        }

        public async Task<ServicePostQueryStatistics> GetUserPostStatisticsAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var from = fromDate ?? DateTime.UtcNow.AddMonths(-1);
                var to = toDate ?? DateTime.UtcNow;

                var posts = await _postRepository.GetAllAsync();
                var userPosts = posts.Where(p =>
                    p.UserId == userId &&
                    !p.IsDeleted &&
                    p.CreatedAt >= from &&
                    p.CreatedAt <= to).ToList();

                var statistics = new ServicePostQueryStatistics
                {
                    PostsCount = userPosts.Count,
                    PublishedCount = userPosts.Count(p => p.Status == "Published"),
                    ScheduledCount = userPosts.Count(p => p.Status == "Scheduled"),
                    DraftCount = userPosts.Count(p => p.Status == "Draft"),
                    FailedCount = userPosts.Count(p => p.Status == "Failed"),
                    PendingCount = userPosts.Count(p => p.Status == "Pending" || p.Status == "Retrying"),

                    // Statistiques par plateforme - utilisation des PlatformStatuses
                    PlatformPostCounts = userPosts
                        .Where(p => p.PlatformStatuses != null)
                        .SelectMany(p => p.PlatformStatuses)
                        .GroupBy(ps => ps.Platform.Name)
                        .ToDictionary(g => g.Key, g => g.Count()),

                    // Dernière activité
                    MostRecentPostDate = userPosts.Max(p => (DateTime?)p.CreatedAt),
                    MostRecentPublishedDate = userPosts.Where(p => p.PublishedAt.HasValue).Max(p => p.PublishedAt),

                    // Moyenne des tentatives de publication - utilisation des PlatformStatuses
                    AverageAttempts = userPosts.Any() ?
                        userPosts.SelectMany(p => p.PlatformStatuses).Average(ps => ps.PublishingAttempts) : 0
                };

                _logger.LogDebug("Generated statistics for user {UserId}: {TotalPosts} total, {PublishedPosts} published",
                    userId, statistics.PostsCount, statistics.PublishedCount);

                return statistics;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating statistics for user {UserId}", userId);
                throw;
            }
        }

        public async Task<List<Post>> GetPostsByPlatformAsync(string platform, Guid? userId = null)
        {
            try
            {
                var posts = await _postRepository.GetAllAsync();

                var filteredPosts = posts.Where(p =>
                    p.PlatformStatuses != null &&
                    p.PlatformStatuses.Any(ps => ps.Platform.Name.Equals(platform, StringComparison.OrdinalIgnoreCase)) &&
                    !p.IsDeleted);

                if (userId.HasValue)
                {
                    filteredPosts = filteredPosts.Where(p => p.UserId == userId.Value);
                }

                var platformPosts = filteredPosts
                    .OrderByDescending(p => p.CreatedAt)
                    .ToList();

                _logger.LogDebug("Retrieved {Count} posts for platform '{Platform}' and user {UserId}",
                    platformPosts.Count, platform, userId);

                return platformPosts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving posts for platform '{Platform}' and user {UserId}", platform, userId);
                throw;
            }
        }

        public async Task<List<Post>> GetPostsByStatusAsync(string status, Guid? userId = null)
        {
            try
            {
                var posts = await _postRepository.GetAllAsync();

                var filteredPosts = posts.Where(p =>
                    p.Status.Equals(status, StringComparison.OrdinalIgnoreCase) &&
                    !p.IsDeleted);

                if (userId.HasValue)
                {
                    filteredPosts = filteredPosts.Where(p => p.UserId == userId.Value);
                }

                var statusPosts = filteredPosts
                    .OrderByDescending(p => p.CreatedAt)
                    .ToList();

                _logger.LogDebug("Retrieved {Count} posts with status '{Status}' for user {UserId}",
                    statusPosts.Count, status, userId);

                return statusPosts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving posts with status '{Status}' for user {UserId}", status, userId);
                throw;
            }
        }

        public async Task<int> GetTotalPostCountAsync(Guid userId)
        {
            try
            {
                var posts = await _postRepository.GetAllAsync();
                var count = posts.Count(p => p.UserId == userId && !p.IsDeleted);

                _logger.LogDebug("Total post count for user {UserId}: {Count}", userId, count);

                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting total post count for user {UserId}", userId);
                throw;
            }
        }

        public async Task<int> GetTodayPostCountAsync(Guid userId)
        {
            try
            {
                var today = DateTime.UtcNow.Date;
                var tomorrow = today.AddDays(1);

                var posts = await _postRepository.GetAllAsync();
                var count = posts.Count(p =>
                    p.UserId == userId &&
                    !p.IsDeleted &&
                    p.CreatedAt >= today &&
                    p.CreatedAt < tomorrow);

                _logger.LogDebug("Today's post count for user {UserId}: {Count}", userId, count);

                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting today's post count for user {UserId}", userId);
                throw;
            }
        }

        // Méthode privée pour appliquer les critères de recherche
        private IEnumerable<Post> ApplyQueryCriteria(IEnumerable<Post> posts, ServicePostQueryCriteria criteria)
        {
            if (criteria == null)
                return posts;

            // Filtrer par titre
            if (!string.IsNullOrWhiteSpace(criteria.Title))
            {
                posts = posts.Where(p => !string.IsNullOrEmpty(p.Title) &&
                    p.Title.Contains(criteria.Title, StringComparison.OrdinalIgnoreCase));
            }

            // Filtrer par contenu
            if (!string.IsNullOrWhiteSpace(criteria.Content))
            {
                posts = posts.Where(p => p.Content.Contains(criteria.Content, StringComparison.OrdinalIgnoreCase));
            }

            // Filtrer par statut
            if (!string.IsNullOrWhiteSpace(criteria.PostStatus))
            {
                posts = posts.Where(p => p.Status.Equals(criteria.PostStatus, StringComparison.OrdinalIgnoreCase));
            }

            // Filtrer par plateforme
            if (!string.IsNullOrWhiteSpace(criteria.TargetPlatform))
            {
                //    posts = posts.Where(p => p.PlatformStatuses != null &&
                //        p.PlatformStatuses.Select.Contains(criteria.TargetPlatform, StringComparer.OrdinalIgnoreCase));
            }

            // Filtrer par période
            if (criteria.StartDate.HasValue)
            {
                posts = posts.Where(p => p.CreatedAt >= criteria.StartDate.Value);
            }

            if (criteria.EndDate.HasValue)
            {
                posts = posts.Where(p => p.CreatedAt <= criteria.EndDate.Value);
            }

            // Filtrer par tags
            if (criteria.Tags != null && criteria.Tags.Any())
            {
                posts = posts.Where(p => p.Tags != null &&
                    criteria.Tags.Any(tag => p.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)));
            }

            return posts;
        }

        // Interface contract implementations - Required by IPostQueryService
        public async Task<PagedResult<PostDto>> GetPostsAsync(
            Guid userId,
            int page = 1,
            int pageSize = 10,
            string? status = null,
            string? platform = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? search = null,
            string? sortBy = null,
            string? sortDirection = "desc")
        {
            try
            {
                _logger.LogInformation("Récupération des posts paginés pour l'utilisateur {UserId}", userId);

                // Validation des paramètres
                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                page = Math.Max(1, page);
                pageSize = Math.Clamp(pageSize, 1, 100);

                // Récupération des posts de l'utilisateur
                var allPosts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);
                var query = allPosts.Where(p => !p.IsDeleted);

                // Application des filtres
                if (!string.IsNullOrWhiteSpace(status))
                {
                    query = query.Where(p => string.Equals(p.Status, status, StringComparison.OrdinalIgnoreCase));
                }

                if (!string.IsNullOrWhiteSpace(platform))
                {
                    query = query.Where(p => p.PlatformStatuses != null &&
                        p.PlatformStatuses.Any(ps => string.Equals(ps.Platform.Name, platform, StringComparison.OrdinalIgnoreCase)));
                }

                if (startDate.HasValue)
                {
                    query = query.Where(p => p.CreatedAt >= startDate.Value);
                }

                if (endDate.HasValue)
                {
                    query = query.Where(p => p.CreatedAt <= endDate.Value);
                }

                if (!string.IsNullOrWhiteSpace(search))
                {
                    var searchLower = search.ToLower();
                    query = query.Where(p =>
                        p.Title.ToLower().Contains(searchLower) ||
                        p.Content.ToLower().Contains(searchLower) ||
                        (p.Tags != null && p.Tags.Any(t => t.ToLower().Contains(searchLower))));
                }

                // Application du tri
                query = sortBy?.ToLower() switch
                {
                    "title" => sortDirection?.ToLower() == "asc"
                        ? query.OrderBy(p => p.Title)
                        : query.OrderByDescending(p => p.Title),
                    "status" => sortDirection?.ToLower() == "asc"
                        ? query.OrderBy(p => p.Status)
                        : query.OrderByDescending(p => p.Status),
                    "scheduled" => sortDirection?.ToLower() == "asc"
                        ? query.OrderBy(p => p.ScheduledDate ?? DateTime.MaxValue)
                        : query.OrderByDescending(p => p.ScheduledDate ?? DateTime.MinValue),
                    "published" => sortDirection?.ToLower() == "asc"
                        ? query.OrderBy(p => p.PublishedAt ?? DateTime.MaxValue)
                        : query.OrderByDescending(p => p.PublishedAt ?? DateTime.MinValue),
                    _ => sortDirection?.ToLower() == "asc"
                        ? query.OrderBy(p => p.CreatedAt)
                        : query.OrderByDescending(p => p.CreatedAt)
                };

                var totalCount = query.Count();
                var pagedPosts = query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(MapToDto)
                    .ToList();

                return new PagedResult<PostDto>
                {
                    Items = pagedPosts,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts paginés pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors de la récupération des posts: {ex.Message}", ex);
            }
        }

        async Task<PostDto?> IPostQueryService.GetPostByIdAsync(Guid id, Guid userId)
        {
            try
            {
                _logger.LogInformation("Récupération du post {PostId} pour l'utilisateur {UserId}", id, userId);

                if (id == Guid.Empty)
                    throw new ArgumentException("PostId ne peut pas être vide", nameof(id));

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                var post = await _postRepository.GetByIdAsync(id);

                if (post == null || post.IsDeleted)
                {
                    _logger.LogWarning("Post {PostId} non trouvé ou supprimé", id);
                    return null;
                }

                if (post.UserId != userId)
                {
                    _logger.LogWarning("Tentative d'accès non autorisé au post {PostId} par l'utilisateur {UserId}", id, userId);
                    throw new UnauthorizedAccessException("Accès non autorisé à ce post");
                }

                return MapToDto(post);
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du post {PostId} pour l'utilisateur {UserId}", id, userId);
                throw new InvalidOperationException($"Erreur lors de la récupération du post: {ex.Message}", ex);
            }
        }

        public async Task<PagedResult<PostDto>> GetScheduledPostsAsync(
            Guid userId,
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                _logger.LogInformation("Récupération des posts programmés pour l'utilisateur {UserId}", userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                return await GetPostsAsync(userId, page, pageSize, status: "Scheduled", sortBy: "scheduled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts programmés pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors de la récupération des posts programmés: {ex.Message}", ex);
            }
        }

        public async Task<PagedResult<PostDto>> GetPostsByDateRangeAsync(
            Guid userId,
            DateTime startDate,
            DateTime endDate,
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                _logger.LogInformation("Récupération des posts entre {StartDate} et {EndDate} pour l'utilisateur {UserId}",
                    startDate, endDate, userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                if (startDate > endDate)
                    throw new ArgumentException("La date de début doit être antérieure à la date de fin");

                return await GetPostsAsync(userId, page, pageSize,
                    startDate: startDate, endDate: endDate, sortBy: "created");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts par plage de dates pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors de la récupération des posts par dates: {ex.Message}", ex);
            }
        }

        public async Task<PostStatsDto> GetPostStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                _logger.LogInformation("Récupération des statistiques de posts pour l'utilisateur {UserId}", userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                var posts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);
                var filteredPosts = posts.Where(p => !p.IsDeleted);

                if (startDate.HasValue)
                    filteredPosts = filteredPosts.Where(p => p.CreatedAt >= startDate.Value);

                if (endDate.HasValue)
                    filteredPosts = filteredPosts.Where(p => p.CreatedAt <= endDate.Value);

                var postsList = filteredPosts.ToList();

                var result = new PostStatsDto
                {
                    TotalPosts = postsList.Count,
                    PublishedPosts = postsList.Count(p => string.Equals(p.Status, "Published", StringComparison.OrdinalIgnoreCase)),
                    ScheduledPosts = postsList.Count(p => string.Equals(p.Status, "Scheduled", StringComparison.OrdinalIgnoreCase)),
                    FailedPosts = postsList.Count(p => string.Equals(p.Status, "Failed", StringComparison.OrdinalIgnoreCase)),
                    DraftPosts = postsList.Count(p => string.Equals(p.Status, "Draft", StringComparison.OrdinalIgnoreCase)),
                    PartiallyPublishedPosts = postsList.Count(p => string.Equals(p.Status, "PartiallyPublished", StringComparison.OrdinalIgnoreCase)),
                    RetryingPosts = postsList.Count(p => string.Equals(p.Status, "Retrying", StringComparison.OrdinalIgnoreCase))
                };

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des statistiques pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors du calcul des statistiques: {ex.Message}", ex);
            }
        }

        public async Task<List<PostDto>> GetPostsByTagAsync(Guid userId, string tag, int limit = 50)
        {
            try
            {
                _logger.LogInformation("Récupération des posts avec le tag '{Tag}' pour l'utilisateur {UserId}", tag, userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                if (string.IsNullOrWhiteSpace(tag))
                    throw new ArgumentException("Tag ne peut pas être vide", nameof(tag));

                limit = Math.Clamp(limit, 1, 200);

                var posts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);
                var taggedPosts = posts
                    .Where(p => !p.IsDeleted &&
                               p.Tags != null &&
                               p.Tags.Any(t => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(limit)
                    .Select(MapToDto)
                    .ToList();

                return taggedPosts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts avec le tag '{Tag}' pour l'utilisateur {UserId}", tag, userId);
                throw new InvalidOperationException($"Erreur lors de la récupération des posts par tag: {ex.Message}", ex);
            }
        }

        public async Task<List<string>> GetPopularTagsAsync(Guid userId, int limit = 20)
        {
            try
            {
                _logger.LogInformation("Récupération des tags populaires pour l'utilisateur {UserId}", userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                limit = Math.Clamp(limit, 1, 100);

                var posts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);
                var tags = posts
                    .Where(p => !p.IsDeleted && p.Tags != null)
                    .SelectMany(p => p.Tags!)
                    .Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .GroupBy(tag => tag.ToLower())
                    .OrderByDescending(g => g.Count())
                    .Take(limit)
                    .Select(g => g.Key)
                    .ToList();

                return tags;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des tags populaires pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors de la récupération des tags populaires: {ex.Message}", ex);
            }
        }

        public async Task<PagedResult<PostDto>> SearchPostsAsync(Guid userId, PostSearchCriteria criteria)
        {
            try
            {
                _logger.LogInformation("Recherche de posts avec PostSearchCriteria pour l'utilisateur {UserId}", userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                if (criteria == null)
                    throw new ArgumentNullException(nameof(criteria));

                var posts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);
                var filteredPosts = posts.Where(p => !p.IsDeleted);

                // Appliquer les filtres
                if (!string.IsNullOrWhiteSpace(criteria.Status))
                {
                    filteredPosts = filteredPosts.Where(p => p.Status.Equals(criteria.Status, StringComparison.OrdinalIgnoreCase));
                }

                if (!string.IsNullOrWhiteSpace(criteria.Platform))
                {
                    filteredPosts = filteredPosts.Where(p => p.PlatformStatuses != null &&
                        p.PlatformStatuses.Any(ps => ps.Platform != null &&
                            string.Equals(ps.Platform.Name, criteria.Platform, StringComparison.OrdinalIgnoreCase)));
                }

                if (criteria.StartDate.HasValue)
                {
                    filteredPosts = filteredPosts.Where(p => p.CreatedAt >= criteria.StartDate.Value);
                }

                if (criteria.EndDate.HasValue)
                {
                    filteredPosts = filteredPosts.Where(p => p.CreatedAt <= criteria.EndDate.Value);
                }

                if (!string.IsNullOrWhiteSpace(criteria.Search))
                {
                    filteredPosts = filteredPosts.Where(p =>
                        p.Title.ToLower().Contains(criteria.Search.ToLower()) ||
                        p.Content.ToLower().Contains(criteria.Search.ToLower()) ||
                        (p.Tags != null && p.Tags.Any(t => t.ToLower().Contains(criteria.Search.ToLower()))));
                }

                if (criteria.Tags != null && criteria.Tags.Any())
                {
                    filteredPosts = filteredPosts.Where(p => p.Tags != null &&
                        criteria.Tags.Any(tag => p.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)));
                }

                var totalCount = filteredPosts.Count();
                var page = Math.Max(1, criteria.Page);
                var pageSize = Math.Clamp(criteria.PageSize, 1, 100);

                var pagedPosts = filteredPosts
                    .OrderByDescending(p => p.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(MapToDto)
                    .ToList();

                return new PagedResult<PostDto>
                {
                    Items = pagedPosts,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recherche de posts avec PostSearchCriteria pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors de la recherche: {ex.Message}", ex);
            }
        }

        public async Task<PagedResult<PostDto>> SearchPostsAsync(Guid userId, ServicePostQueryCriteria criteria)
        {
            try
            {
                _logger.LogInformation("Recherche de posts avec critères pour l'utilisateur {UserId}", userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                if (criteria == null)
                    throw new ArgumentNullException(nameof(criteria));

                var posts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);
                var filteredPosts = ApplyQueryCriteria(posts.Where(p => !p.IsDeleted), criteria);

                var totalCount = filteredPosts.Count();
                var page = Math.Max(1, criteria.PageNumber);
                var pageSize = Math.Clamp(criteria.ItemsPerPage, 1, 100);

                var pagedPosts = filteredPosts
                    .OrderByDescending(p => p.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(MapToDto)
                    .ToList();

                return new PagedResult<PostDto>
                {
                    Items = pagedPosts,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recherche de posts pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors de la recherche: {ex.Message}", ex);
            }
        }

        public async Task<List<PostDto>> GetPostsByCampaignAsync(Guid userId, Guid campaignId)
        {
            try
            {
                _logger.LogInformation("Récupération des posts de la campagne '{CampaignId}' pour l'utilisateur {UserId}",
                    campaignId, userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                if (campaignId == Guid.Empty)
                    throw new ArgumentException("CampaignId ne peut pas être vide", nameof(campaignId));

                var posts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);
                var campaignPosts = posts
                    .Where(p => !p.IsDeleted)
                    .OrderByDescending(p => p.CreatedAt)
                    .Select(MapToDto)
                    .ToList();

                return campaignPosts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts de la campagne '{CampaignId}'", campaignId);
                throw new InvalidOperationException($"Erreur lors de la récupération des posts de campagne: {ex.Message}", ex);
            }
        }

        public async Task<PagedResult<PostDto>> GetPostsPendingApprovalAsync(Guid userId, int page = 1, int pageSize = 20)
        {
            try
            {
                _logger.LogInformation("Récupération des posts en attente d'approbation pour l'utilisateur {UserId}", userId);

                if (userId == Guid.Empty)
                    throw new ArgumentException("UserId ne peut pas être vide", nameof(userId));

                var posts = await _postRepository.GetPostsByUserAsync(userId, 1, int.MaxValue);

                // Simulation des posts en attente d'approbation en utilisant le statut "Pending"
                var pendingPosts = posts
                    .Where(p => !p.IsDeleted && p.Status == "Pending");

                var totalCount = pendingPosts.Count();
                page = Math.Max(1, page);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var pagedPosts = pendingPosts
                    .OrderByDescending(p => p.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(MapToDto)
                    .ToList();

                return new PagedResult<PostDto>
                {
                    Items = pagedPosts,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts en attente d'approbation pour l'utilisateur {UserId}", userId);
                throw new InvalidOperationException($"Erreur lors de la récupération des posts en attente: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Méthode de mapping sécurisée Post -> PostDto
        /// </summary>
        private static PostDto MapToDto(Post post)
        {
            if (post == null)
                throw new ArgumentNullException(nameof(post));

            return new PostDto
            {
                Id = post.Id,
                UserId = post.UserId,
                Title = post.Title ?? string.Empty,
                Content = post.Content ?? string.Empty,
                Tags = post.Tags ?? new List<string>(),
                ScheduledDate = post.ScheduledDate,
                ScheduledFor = post.ScheduledFor,
                Status = post.Status ?? string.Empty,
                IsPublished = post.IsPublished,
                PublishedAt = post.PublishedAt,
                CreatedAt = post.CreatedAt,
                UpdatedAt = post.UpdatedAt ?? post.CreatedAt,
                IsDeleted = post.IsDeleted,

                // Mappings dérivés des PlatformStatuses
                Platforms = post.PlatformStatuses?.Select(ps => ps.Platform?.Name ?? "Unknown").ToList() ?? new List<string>(),
                PlatformStatuses = post.PlatformStatuses?.ToDictionary(
                    ps => ps.Platform?.Name ?? "Unknown",
                    ps => ps.Status) ?? new Dictionary<string, string>(),

                // Agrégation des métriques des platformes
                PublishingAttempts = post.PlatformStatuses?.Sum(ps => ps.PublishingAttempts) ?? 0,
                MaxRetryAttempts = post.PlatformStatuses?.FirstOrDefault()?.MaxRetryAttempts ?? 3,
                PublishingError = post.PlatformStatuses?.FirstOrDefault(ps => !string.IsNullOrEmpty(ps.PublishingError))?.PublishingError,
                NextRetryAt = post.PlatformStatuses?.Where(ps => ps.NextRetryAt.HasValue).Min(ps => ps.NextRetryAt),

                // MediaFiles mapping
                MediaFiles = post.MediaFiles?.Select(mf => new MediaFileDto
                {
                    Id = mf.Id,
                    FileName = mf.FileName ?? string.Empty,
                    Url = mf.Url,
                    FileType = mf.MimeType ?? string.Empty,
                    FileSize = mf.FileSize,
                    MimeType = mf.MimeType,
                    CreatedAt = mf.CreatedAt
                }).ToList() ?? new List<MediaFileDto>(),

                // Métriques par défaut
                Metrics = new PostMetricsDto
                {
                    Views = 0,
                    Likes = 0,
                    Shares = 0,
                    Comments = 0,
                    LastUpdated = post.UpdatedAt ?? post.CreatedAt
                }
            };
        }

        /// <summary>
        /// Calcule un score de pertinence pour la recherche
        /// </summary>
        private static int CalculateRelevanceScore(Post post, string searchTerm)
        {
            var score = 0;
            var term = searchTerm.ToLower();

            // Score basé sur le titre (plus important)
            if (post.Title?.ToLower().Contains(term) == true)
                score += 10;

            // Score basé sur le contenu
            if (post.Content?.ToLower().Contains(term) == true)
                score += 5;

            // Score basé sur les tags
            if (post.Tags?.Any(t => t.ToLower().Contains(term)) == true)
                score += 3;

            // Bonus pour les posts récents
            if (post.CreatedAt > DateTime.UtcNow.AddDays(-7))
                score += 2;

            return score;
        }
    }
}
