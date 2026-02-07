using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Posts.DTOs; 
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Collections.Concurrent;
using ApplicationPostPublishingResult = Publimatik.Marketing.Application.Interfaces.PostPublishingResult;
using ApplicationPostSchedulingResult = Publimatik.Marketing.Application.Interfaces.PostSchedulingResult;

namespace Publimatik.Marketing.Application.Services.Posts.Implementations;

/// <summary>
/// Service de gestion des commandes pour les posts.
/// Implémente toutes les opérations d'écriture (création, modification, suppression) sur les posts.
/// </summary>
public class PostCommandService : IPostCommandService
{
    private readonly IPostRepository _postRepository;
    private readonly IPlatformRepository _platformRepository;
    private readonly IPostValidationService _validationService;
    private readonly IPostSecurityService _securityService;
    private readonly IPostWorkflowService _workflowService;
    private readonly IPostPublishingService _publishingService;
    private readonly IPostPlatformStatusRepository _platformStatusRepository;
    private readonly IPostMediaRepository _postMediaRepository;
    private readonly ILogger<PostCommandService> _logger;
    private readonly IMemoryCache _cache;
    
    // Constantes pour les clés et durées de cache
    private const string PLATFORM_CACHE_KEY_PREFIX = "platform_";
    private const string POST_CACHE_KEY_PREFIX = "post_";
    private const string USER_POST_CACHE_KEY_PREFIX = "user_posts_";
    private static readonly TimeSpan PLATFORM_CACHE_DURATION = TimeSpan.FromHours(24);
    private static readonly TimeSpan POST_CACHE_DURATION = TimeSpan.FromMinutes(30);
    
    // Cache thread-safe pour les types de média
    private static readonly ConcurrentDictionary<string, string> _mediaTypeCache = new();

    /// <summary>
    /// Initialise une nouvelle instance du service de commande des posts.
    /// </summary>
    /// <param name="postRepository">Repository pour la gestion des posts</param>
    /// <param name="validationService">Service de validation des posts</param>
    /// <param name="securityService">Service de sécurité pour la sanitisation du contenu</param>
    /// <param name="workflowService">Service de gestion du workflow des posts</param>
    /// <param name="publishingService">Service de publication des posts</param>
    /// <param name="platformRepository">Repository pour la gestion des plateformes</param>
    /// <param name="platformStatusRepository">Repository pour la gestion des statuts par plateforme</param>
    /// <param name="postMediaRepository">Repository pour la gestion des médias des posts</param>
    /// <param name="logger">Logger pour tracer les opérations</param>
    /// <param name="cache">Service de cache mémoire</param>
    public PostCommandService(
        IPostRepository postRepository,
        IPostValidationService validationService,
        IPostSecurityService securityService,
        IPostWorkflowService workflowService,
        IPostPublishingService publishingService,
        IPlatformRepository platformRepository,
        IPostPlatformStatusRepository platformStatusRepository,
        IPostMediaRepository postMediaRepository,
        ILogger<PostCommandService> logger,
        IMemoryCache cache)
    {
        _postRepository = postRepository;
        _validationService = validationService;
        _securityService = securityService;
        _workflowService = workflowService;
        _publishingService = publishingService;
        _platformRepository = platformRepository;
        _platformStatusRepository = platformStatusRepository;
        _postMediaRepository = postMediaRepository;
        _logger = logger;
        _cache = cache;
    }

    /// <summary>
    /// Crée un nouveau post avec validation de sécurité et gestion transactionnelle.
    /// </summary>
    /// <param name="userId">Identifiant de l'utilisateur créant le post</param>
    /// <param name="request">Données de création du post incluant contenu, médias et plateformes cibles</param>
    /// <returns>Le post créé avec ses médias associés</returns>
    /// <exception cref="ArgumentException">Levée si le contenu n'est pas sécurisé</exception>
    /// <remarks>
    /// Cette méthode :
    /// - Valide et sanitise le contenu
    /// - Crée le post dans une transaction
    /// - Associe les fichiers médias
    /// - Configure les plateformes de publication
    /// - Applique l'action workflow demandée
    /// </remarks>
    public async Task<PostDto> CreatePostAsync(Guid userId, CreatePostDto request)
    {
        if (!_securityService.IsContentSecure(request.Content))
            throw new ArgumentException("Contenu non sécurisé");

        var post = new Post
        {
            UserId = userId,
            Content = _securityService.SanitizeContent(request.Content),
            Title = string.IsNullOrEmpty(request.Title) ? string.Empty : _securityService.SanitizeInput(request.Title),
            Status = _workflowService.DetermineInitialStatus(request.Action ?? "save_draft", request.ScheduledFor),
            ScheduledFor = request.ScheduledFor,
            Tags = request.Tags ?? new List<string>(),
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        await _postMediaRepository.ExecuteInTransactionAsync(async () =>
        {
            var postId = await _postRepository.AddAndReturnIdAsync(post);

            // Création optimisée des médias avec pré-allocation
            if (request.MediaFiles?.Count > 0)
            {
                var mediaFiles = new List<PostMedia>(request.MediaFiles.Count);
                var utcNow = DateTime.UtcNow;
                
                for (int i = 0; i < request.MediaFiles.Count; i++)
                {
                    var mf = request.MediaFiles[i];
                    mediaFiles.Add(new PostMedia
                    {
                        PostId = postId,
                        Type = DetermineMediaTypeCached(mf.FileType),
                        Url = _securityService.SanitizeUrl(mf.Url) ?? string.Empty,
                        FileName = mf.FileName,
                        FileSize = mf.FileSize,
                        MimeType = mf.FileType,
                        Order = i,
                        CreatedAt = utcNow,
                        IsProcessed = true
                    });
                }
                
                await _postMediaRepository.AddRangeAsync(mediaFiles);
            }

            // Gestion optimisée des plateformes avec cache
            if (request.Platforms?.Count > 0)
            {
                var newStatuses = new List<PostPlatformStatus>(request.Platforms.Count);
                var platformTasks = new Task<Guid>[request.Platforms.Count];
                
                // Lancer les requêtes en parallèle
                for (int i = 0; i < request.Platforms.Count; i++)
                {
                    platformTasks[i] = GetPlatformIdCachedAsync(request.Platforms[i]);
                }
                
                var platformIds = await Task.WhenAll(platformTasks);
                var utcNow = DateTime.UtcNow;
                
                for (int i = 0; i < platformIds.Length; i++)
                {
                    newStatuses.Add(new PostPlatformStatus
                    {
                        PostId = postId,
                        PlatformId = platformIds[i],
                        Status = "Pending",
                        ScheduledFor = post.ScheduledFor,
                        CreatedAt = utcNow,
                        PublishingAttempts = 0,
                        MaxRetryAttempts = 3
                    });
                }
                
                await _platformStatusRepository.AddRangeAsync(newStatuses);
            }

            if (!string.IsNullOrEmpty(request.Action))
            {
                await _workflowService.ProcessPostActionAsync(post, request.Action);
            }
        });

        // Invalider le cache des posts de l'utilisateur
        InvalidateUserPostsCache(userId);

        var resultPost = MapToDto(post);
        resultPost.MediaFiles = MapMediaFileToDtoOptimized(request.MediaFiles);

        return resultPost;
    }

    public async Task<PostDto?> UpdatePostAsync(Guid id, Guid userId, UpdatePostRequest request)
    {
        try
        {
            var post = await GetPostCachedAsync(id);
            if (post == null) return null;
            if (post.UserId != userId) throw new UnauthorizedAccessException();
            if (!_validationService.CanPostBeModified(post.Status, post.IsPublished))
                throw new InvalidOperationException("Post non modifiable dans cet état");

            var hasChanges = false;

            if (!string.IsNullOrEmpty(request.Content))
            {
                if (!_securityService.IsContentSecure(request.Content)) 
                    throw new ArgumentException("Contenu non sécurisé");
                post.Content = _securityService.SanitizeContent(request.Content);
                hasChanges = true;
            }
            
            if (!string.IsNullOrEmpty(request.Title))
            {
                post.Title = _securityService.SanitizeInput(request.Title);
                hasChanges = true;
            }

            if (request.ScheduledFor.HasValue)
            {
                _validationService.ValidateScheduledDate(null, request.ScheduledFor);
                post.ScheduledFor = request.ScheduledFor;
                post.Status = _workflowService.DeterminePostStatus(post.ScheduledDate, request.ScheduledFor);
                hasChanges = true;
            }
            
            if (request.MediaFiles?.Count > 0)
            {
                var mediaFiles = new List<PostMedia>(request.MediaFiles.Count);
                
                for (int i = 0; i < request.MediaFiles.Count; i++)
                {
                    var mf = request.MediaFiles[i];
                    mediaFiles.Add(new PostMedia
                    {
                        Id = Guid.NewGuid(),
                        Type = DetermineMediaTypeCached(mf.FileType),
                        Url = _securityService.SanitizeUrl(mf.Url) ?? string.Empty,
                        FileName = mf.FileName,
                        FileSize = mf.FileSize,
                        MimeType = mf.FileType,
                        Order = i,
                        IsProcessed = true
                    });
                }

                _logger.LogInformation("Mise à jour de {Count} fichiers médias au post {PostId}", mediaFiles.Count, post.Id);
                await _postMediaRepository.UpdateRangeAsync(mediaFiles);
                hasChanges = true;
            }
            
            if (request.Tags != null)
            {
                var sanitizedTags = new List<string>(request.Tags.Count);
                foreach (var tag in request.Tags)
                {
                    var sanitizedTag = _securityService.SanitizeInput(tag);
                    if (!string.IsNullOrWhiteSpace(sanitizedTag))
                        sanitizedTags.Add(sanitizedTag);
                }
                post.Tags = sanitizedTags;
                hasChanges = true;
            }

            if (hasChanges)
            {
                post.UpdatedAt = DateTime.UtcNow;
                await _postRepository.UpdateAsync(post);
                
                // Invalider les caches
                InvalidatePostCache(id);
                InvalidateUserPostsCache(userId);
            }

            if (!string.IsNullOrEmpty(request.Action))
            {
                await _workflowService.ProcessPostActionAsync(post, request.Action);
            }
            
            return MapToDto(post);
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<bool> DeletePostAsync(Guid id, Guid userId) => await DeletePostAsync(id, userId, false);

    public async Task<bool> DeletePostAsync(Guid postId, Guid userId, bool permanentDelete)
    {
        var post = await GetPostCachedAsync(postId);
        if (post == null) return false;
        if (post.UserId != userId) throw new UnauthorizedAccessException();
        
        if (permanentDelete)
        {
            await _postRepository.DeleteAsync(postId);
        }
        else
        {
            post.IsDeleted = true;
            post.Status = "Archived";
            post.UpdatedAt = DateTime.UtcNow;
            await _postRepository.UpdateAsync(post);
        }
        
        // Invalider les caches
        InvalidatePostCache(postId);
        InvalidateUserPostsCache(userId);
        
        return true;
    }

    public async Task<ApplicationPostPublishingResult> PublishPostNowAsync(Guid postId, Guid userId)
    {
        var post = await GetPostCachedAsync(postId);
        if (post == null || post.UserId != userId)
            return new ApplicationPostPublishingResult { Success = false, GeneralError = "Post introuvable" };
        if (post.Status == "Published")
            return new ApplicationPostPublishingResult { Success = false, GeneralError = "Déjà publié" };

        var result = await _publishingService.PublishPostNowAsync(postId, userId);
        post.Status = result.Success ? "Published" : "Failed";
        if (result.Success) post.PublishedAt = DateTime.UtcNow;
        post.UpdatedAt = DateTime.UtcNow;
        await _postRepository.UpdateAsync(post);
        
        // Invalider les caches
        InvalidatePostCache(postId);
        InvalidateUserPostsCache(userId);
        
        return new ApplicationPostPublishingResult
        {
            Success = result.Success,
            GeneralError = result.Success ? null : result.GeneralError,
            TotalPlatforms = result.TotalPlatforms,
            SuccessfulPublications = result.SuccessfulPublications,
            FailedPublications = result.FailedPublications,
            PlatformResults = result.PlatformResults
        };
    }

    public async Task<ApplicationPostSchedulingResult> SchedulePostAsync(Guid postId, Guid userId, DateTime scheduledFor)
    {
        var post = await GetPostCachedAsync(postId);
        if (post == null || post.UserId != userId)
            return new ApplicationPostSchedulingResult { Success = false, ErrorMessage = "Post non trouvé" };
        
        _validationService.ValidateScheduledDate(null, scheduledFor);
        if (!_validationService.CanPostBeScheduled(post.Status, post.IsPublished))
            return new ApplicationPostSchedulingResult { Success = false, ErrorMessage = "Statut incompatible" };
        
        post.ScheduledFor = scheduledFor;
        post.Status = "Scheduled";
        post.UpdatedAt = DateTime.UtcNow;
        await _postRepository.UpdateAsync(post);
        
        // Invalider les caches
        InvalidatePostCache(postId);
        InvalidateUserPostsCache(userId);
        
        var sched = await _publishingService.SchedulePostAsync(postId, userId, scheduledFor);
        return new ApplicationPostSchedulingResult
        {
            Success = sched.Success,
            ScheduledFor = sched.ScheduledFor,
            ScheduledPlatforms = sched.ScheduledPlatforms,
            FailedPlatforms = sched.FailedPlatforms,
            ErrorMessage = sched.ErrorMessage
        };
    }

    public async Task<bool> CancelScheduledPostAsync(Guid id, Guid userId)
    {
        var post = await GetPostCachedAsync(id);
        if (post == null || post.UserId != userId) return false;
        if (post.Status != "Scheduled") throw new InvalidOperationException("Non programmé");
        
        await _publishingService.CancelScheduledPostAsync(id, userId);
        await _workflowService.TransitionPostStatusAsync(id, "Scheduled", "Cancelled");
        
        // Invalider les caches
        InvalidatePostCache(id);
        InvalidateUserPostsCache(userId);
        
        return true;
    }

    public async Task<bool> RetryFailedPostAsync(Guid id, Guid userId)
    {
        var post = await GetPostCachedAsync(id);
        if (post == null || post.UserId != userId) return false;
        if (post.Status != "Failed") throw new InvalidOperationException("Statut non échec");
        
        var result = await _publishingService.PublishPostNowAsync(id, userId);
        post.Status = result.Success ? "Published" : "Failed";
        if (result.Success) post.PublishedAt = DateTime.UtcNow;
        post.UpdatedAt = DateTime.UtcNow;
        await _postRepository.UpdateAsync(post);
        
        // Invalider les caches
        InvalidatePostCache(id);
        InvalidateUserPostsCache(userId);
        
        return result.Success;
    }

    public async Task<bool> ApprovePostAsync(Guid id, Guid userId, string? approverNotes = null)
    {
        var post = await GetPostCachedAsync(id);
        if (post == null) return false;
        if (post.Status != "Pending") throw new InvalidOperationException("Statut différent de Pending");
        
        await _workflowService.TransitionPostStatusAsync(id, "Pending", "Publishing");
        
        // Invalider le cache
        InvalidatePostCache(id);
        
        _ = Task.Run(async () =>
        {
            try { await _publishingService.PublishPostNowAsync(id, post.UserId); }
            catch (Exception ex) { await _workflowService.HandlePostRetryAsync(id, ex.Message); }
        });
        
        return true;
    }

    public async Task<bool> RejectPostAsync(Guid id, Guid userId, string rejectionReason)
    {
        var post = await GetPostCachedAsync(id);
        if (post == null) return false;
        if (post.Status != "Pending") throw new InvalidOperationException("Statut différent de Pending");
        
        await _workflowService.TransitionPostStatusAsync(id, "Pending", "Draft");
        
        // Invalider le cache
        InvalidatePostCache(id);
        
        return true;
    }

    public async Task<PostDto?> DuplicatePostAsync(Guid id, Guid userId, string newTitle)
    {
        var original = await GetPostCachedAsync(id);
        if (original == null || original.UserId != userId) return null;
        if (string.IsNullOrWhiteSpace(newTitle)) throw new ArgumentException("Titre requis");
        
        var duplicate = new Post
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = _securityService.SanitizeInput(newTitle),
            Content = original.Content,
            Status = "Draft",
            ScheduledFor = null,
            Tags = new List<string>(original.Tags),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        
        await _postRepository.AddAsync(duplicate);
        
        // Invalider le cache des posts de l'utilisateur
        InvalidateUserPostsCache(userId);
        
        return MapToDto(duplicate);
    }

    public async Task<bool> ArchivePostAsync(Guid id, Guid userId)
    {
        var post = await GetPostCachedAsync(id);
        if (post == null || post.UserId != userId) return false;
        
        await _workflowService.TransitionPostStatusAsync(id, post.Status, "Archived");
        post.UpdatedAt = DateTime.UtcNow;
        await _postRepository.UpdateAsync(post);
        
        // Invalider les caches
        InvalidatePostCache(id);
        InvalidateUserPostsCache(userId);
        
        return true;
    }

    public async Task<bool> RestorePostAsync(Guid id, Guid userId)
    {
        var post = await GetPostCachedAsync(id);
        if (post == null || post.UserId != userId) return false;
        if (post.Status != "Archived" && !post.IsDeleted) throw new InvalidOperationException("Non archivé/supprimé");
        
        if (post.IsDeleted) post.IsDeleted = false;
        var newStatus = post.ScheduledFor.HasValue && post.ScheduledFor > DateTime.UtcNow ? "Scheduled" : "Draft";
        await _workflowService.TransitionPostStatusAsync(id, post.Status, newStatus);
        post.UpdatedAt = DateTime.UtcNow;
        await _postRepository.UpdateAsync(post);
        
        // Invalider les caches
        InvalidatePostCache(id);
        InvalidateUserPostsCache(userId);
        
        return true;
    }

    // === Helpers avec optimisations ===
    
    private static string DetermineMediaTypeCached(string mimeType)
    {
        if (string.IsNullOrEmpty(mimeType)) return "Unknown";
        
        return _mediaTypeCache.GetOrAdd(mimeType.ToLower(), mt =>
        {
            if (mt.StartsWith("image/")) return "Image";
            if (mt.StartsWith("video/")) return "Video";
            if (mt.StartsWith("audio/")) return "Audio";
            return "Document";
        });
    }

    private async Task<Guid> GetPlatformIdCachedAsync(string platformName)
    {
        var cacheKey = $"{PLATFORM_CACHE_KEY_PREFIX}{platformName}";
        
        if (!_cache.TryGetValue(cacheKey, out Guid platformId))
        {
            platformId = await _platformRepository.GetByNameAsync(platformName);
            _cache.Set(cacheKey, platformId, PLATFORM_CACHE_DURATION);
        }
        
        return platformId;
    }

    private async Task<Post?> GetPostCachedAsync(Guid postId)
    {
        var cacheKey = $"{POST_CACHE_KEY_PREFIX}{postId}";
        
        if (!_cache.TryGetValue(cacheKey, out Post? post))
        {
            post = await _postRepository.GetPostStatusPlatformPostMediaByPostAsync(postId);
            if (post != null)
            {
                _cache.Set(cacheKey, post, POST_CACHE_DURATION);
            }
        }
        
        return post;
    }

    private void InvalidatePostCache(Guid postId)
    {
        _cache.Remove($"{POST_CACHE_KEY_PREFIX}{postId}");
    }

    private void InvalidateUserPostsCache(Guid userId)
    {
        _cache.Remove($"{USER_POST_CACHE_KEY_PREFIX}{userId}");
    }

    private PostDto MapToDto(Post post)
    {
        return new PostDto
        {
            Id = post.Id,
            UserId = post.UserId,
            Title = post.Title,
            Content = post.Content,
            Status = post.Status,
            ScheduledFor = post.ScheduledFor,
            IsPublished = post.IsPublished,
            PublishedAt = post.PublishedAt,
            CreatedAt = post.CreatedAt,
            UpdatedAt = post.UpdatedAt ?? post.CreatedAt
        };
    }

    private PlatformStatusDto MapPlatformStatusToDto(PostPlatformStatus ps)
        => new PlatformStatusDto
        {
            PlatformId = ps.PlatformId,
            PostId = ps.PostId,
            Id = ps.Id,
            CreatedAt = ps.CreatedAt,
            UpdatedAt = ps.UpdatedAt,
            PublishedAt = ps.PublishedAt,
            NextRetryAt = ps.NextRetryAt,
            ScheduledFor = ps.ScheduledFor,
            PublishingAttempts = ps.PublishingAttempts,
            MaxRetryAttempts = ps.MaxRetryAttempts,
            IsDeleted = ps.IsDeleted,
            PublishingError = ps.PublishingError,
            Status = ps.Status
        };

    private MediaFileDto MapMediaFileToDto(PostMedia pm)
        => new MediaFileDto
        {
            Id = pm.Id,
            PostId = pm.PostId,
            Type = pm.Type,
            Url = pm.Url,
            FileName = pm!.FileName,
            FileSize = pm.FileSize,
            MimeType = pm.MimeType,
            Width = pm.Width,
            Height = pm.Height,
            Duration = pm.Duration,
            Order = pm.Order,
            AltText = pm.AltText,
            CreatedAt = pm.CreatedAt,
            IsProcessed = pm.IsProcessed
        };

    private List<MediaFileDto> MapMediaFileToDtoOptimized(List<MediaFileDto>? mediaFiles)
    {
        if (mediaFiles == null || mediaFiles.Count == 0)
            return new List<MediaFileDto>();

        var result = new List<MediaFileDto>(mediaFiles.Count);
        
        for (int i = 0; i < mediaFiles.Count; i++)
        {
            var mf = mediaFiles[i];
            result.Add(new MediaFileDto
            {
                Id = mf.Id,
                PostId = mf.PostId,
                Type = mf.Type,
                Url = mf.Url,
                FileName = mf.FileName,
                FileSize = mf.FileSize,
                MimeType = mf.MimeType,
                Width = mf.Width,
                Height = mf.Height,
                Duration = mf.Duration,
                Order = mf.Order,
                AltText = mf.AltText,
                CreatedAt = mf.CreatedAt,
                IsProcessed = mf.IsProcessed
            });
        }
        
        return result;
    }
}
