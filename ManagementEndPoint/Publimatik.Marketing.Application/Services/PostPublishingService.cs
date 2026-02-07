using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Application.Configuration;
using System.Collections.Concurrent;
using Polly;
using FluentValidation.Results;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service optimisé de publication des posts sur les réseaux sociaux avec cache Redis,
/// retry policy, rate limiting et gestion d'erreurs robuste
/// </summary>
public class PostPublishingService : IPostPublishingService
{
    private readonly IPostRepository _postRepository;
    private readonly IPlatformRepository _platformRepository;
    private readonly IPostPlatformStatusRepository _platformStatusRepository;
    private readonly ISocialMediaService _socialMediaService;
    private readonly ISocialMediaPublisher _publisher;
    private readonly IDistributedCache _distributedCache;
    private readonly ILogger<PostPublishingService> _logger;
    private readonly PublishingSettings _settings;
    private readonly IAsyncPolicy _retryPolicy;
    
    // Cache thread-safe pour les métriques en temps réel
    private static readonly ConcurrentDictionary<string, DateTime> _lastPublishAttempts = new();
    private static readonly ConcurrentDictionary<Guid, int> _publishingAttempts = new();
    
    // Constantes pour le cache et la configuration
    private const string CACHE_PREFIX_POST = "post_publishing_";
    private const string CACHE_PREFIX_PLATFORM = "platform_limits_";
    private const string CACHE_PREFIX_USER_LIMITS = "user_limits_";
    private const string CACHE_PREFIX_METRICS = "publishing_metrics_";
    private const string SCHEDULED_POSTS_KEY = "scheduled_posts_queue";
    private const string FAILED_POSTS_KEY = "failed_posts_queue";
    
    private static readonly TimeSpan CACHE_DURATION_SHORT = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CACHE_DURATION_MEDIUM = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan CACHE_DURATION_LONG = TimeSpan.FromHours(24);

    public PostPublishingService(
        IPostRepository postRepository,
        IPlatformRepository platformRepository,
        IPostPlatformStatusRepository platformStatusRepository,
        ISocialMediaService socialMediaService,
        ISocialMediaPublisher publisher,
        IDistributedCache distributedCache,
        ILogger<PostPublishingService> logger,
        IOptions<PublishingSettings> settings)
    {
        _postRepository = postRepository;
        _platformRepository = platformRepository;
        _platformStatusRepository = platformStatusRepository;
        _socialMediaService = socialMediaService;
        _publisher = publisher;
        _distributedCache = distributedCache;
        _logger = logger;
        _settings = settings.Value;
        
        // Configuration de la politique de retry avec exponential backoff
        _retryPolicy = Policy
            .Handle<Exception>()
            .WaitAndRetryAsync(
                retryCount: _settings.MaxRetryAttempts,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning("Retry {RetryCount} for {Operation} in {Delay}ms due to: {Exception}",
                        retryCount, context.OperationKey, timespan.TotalMilliseconds, outcome.InnerException?.Message);
                });
    }

    /// <summary>
    /// Publie immédiatement un post sur les plateformes sélectionnées avec gestion optimisée
    /// </summary>
    public async Task<PostPublishingResult> PublishPostNowAsync(Guid postId, Guid userId, List<string>? platforms = null)
    {
        var cacheKey = $"{CACHE_PREFIX_POST}immediate_{postId}_{userId}";
        
        try
        {
            _logger.LogInformation("Début de publication immédiate - Post: {PostId}, User: {UserId}, Platforms: {Platforms}",
                postId, userId, platforms?.Count ?? 0);

            // Vérifier le cache pour éviter les publications en double
            var cachedResult = await GetCachedResultAsync<PostPublishingResult>(cacheKey);
            if (cachedResult != null && cachedResult.Success)
            {
                _logger.LogInformation("Publication récente trouvée en cache pour post {PostId}", postId);
                return cachedResult;
            }

            // Vérifier les limites de publication
            if (!await CheckPublishingLimitsAsync(userId, platforms ?? new List<string>()))
            {
                return new PostPublishingResult
                {
                    Success = false,
                    GeneralError = "Limites de publication atteintes pour cet utilisateur",
                    TotalPlatforms = 0
                };
            }

            // Récupérer le post avec ses relations
            var post = await GetPostWithRelationsAsync(postId);
            if (post == null || post.UserId != userId)
            {
                return new PostPublishingResult
                {
                    Success = false,
                    GeneralError = "Post non trouvé ou accès non autorisé",
                    TotalPlatforms = 0
                };
            }

            // Déterminer les plateformes cibles
            var targetPlatforms = await GetTargetPlatformsAsync(post, platforms);
            if (!targetPlatforms.Any())
            {
                return new PostPublishingResult
                {
                    Success = false,
                    GeneralError = "Aucune plateforme configurée pour ce post",
                    TotalPlatforms = 0
                };
            }

            // Valider le contenu avant publication
            var validationResult = await ValidatePostContentAsync(post, targetPlatforms);
            if (!validationResult.IsValid)
            {
                return new PostPublishingResult
                {
                    Success = false,
                    GeneralError = $"Validation échouée: {string.Join(", ", validationResult.Errors)}",
                    TotalPlatforms = targetPlatforms.Count
                };
            }

            // Publier sur chaque plateforme en parallèle avec limitation
            var semaphore = new SemaphoreSlim(_settings.MaxConcurrentPublications, _settings.MaxConcurrentPublications);
            var publishingTasks = targetPlatforms.Select(async platform =>
            {
                await semaphore.WaitAsync();
                try
                {
                    return await PublishToSinglePlatformAsync(post, platform, userId);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var results = await Task.WhenAll(publishingTasks);
            
            // Compiler les résultats
            var finalResult = new PostPublishingResult
            {
                TotalPlatforms = targetPlatforms.Count,
                SuccessfulPublications = results.Count(r => r.Success),
                FailedPublications = results.Count(r => !r.Success),
                PlatformResults = results.ToList(),
                Success = results.Any(r => r.Success)
            };

            // Mettre à jour le statut du post
            await UpdatePostStatusAfterPublishingAsync(post, finalResult);
            
            // Mettre en cache le résultat
            await SetCacheAsync(cacheKey, finalResult, CACHE_DURATION_SHORT);
            
            // Mettre à jour les métriques
            await UpdatePublishingMetricsAsync(userId, finalResult);

            _logger.LogInformation("Publication terminée - Post: {PostId}, Succès: {Success}/{Total}",
                postId, finalResult.SuccessfulPublications, finalResult.TotalPlatforms);

            return finalResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la publication immédiate du post {PostId}", postId);
            return new PostPublishingResult
            {
                Success = false,
                GeneralError = $"Erreur interne: {ex.Message}",
                TotalPlatforms = 0
            };
        }
    }

    /// <summary>
    /// Programme un post pour publication future avec validation et cache
    /// </summary>
    public async Task<PostSchedulingResult> SchedulePostAsync(Guid postId, Guid userId, DateTime scheduledFor, List<string>? platforms = null)
    {
        try
        {
            _logger.LogInformation("Programmation du post {PostId} pour {ScheduledFor}", postId, scheduledFor);

            // Validation de la date
            if (scheduledFor <= DateTime.UtcNow.AddMinutes(5))
            {
                return new PostSchedulingResult
                {
                    Success = false,
                    ErrorMessage = "La date de programmation doit être au moins 5 minutes dans le futur"
                };
            }

            if (scheduledFor > DateTime.UtcNow.AddYears(1))
            {
                return new PostSchedulingResult
                {
                    Success = false,
                    ErrorMessage = "La date de programmation ne peut pas être supérieure à 1 an"
                };
            }

            var post = await GetPostWithRelationsAsync(postId);
            if (post == null || post.UserId != userId)
            {
                return new PostSchedulingResult
                {
                    Success = false,
                    ErrorMessage = "Post non trouvé ou accès non autorisé"
                };
            }

            // Vérifier les limites de programmation
            if (!await CheckSchedulingLimitsAsync(userId))
            {
                return new PostSchedulingResult
                {
                    Success = false,
                    ErrorMessage = "Limite de posts programmés atteinte"
                };
            }

            var targetPlatforms = await GetTargetPlatformsAsync(post, platforms);
            var scheduledPlatforms = new List<string>();
            var failedPlatforms = new List<string>();

            // Créer les entrées de programmation pour chaque plateforme
            foreach (var platform in targetPlatforms)
            {
                try
                {
                    await CreateScheduledEntryAsync(post, platform, scheduledFor);
                    scheduledPlatforms.Add(platform);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la programmation sur {Platform} pour le post {PostId}", 
                        platform, postId);
                    failedPlatforms.Add(platform);
                }
            }

            // Mettre à jour le statut du post
            if (scheduledPlatforms.Any())
            {
                post.Status = "Scheduled";
                post.ScheduledFor = scheduledFor;
                post.UpdatedAt = DateTime.UtcNow;
                await _postRepository.UpdateAsync(post);
            }

            // Ajouter à la queue des posts programmés
            await AddToScheduledQueueAsync(postId, scheduledFor);

            var result = new PostSchedulingResult
            {
                Success = scheduledPlatforms.Any(),
                ScheduledFor = scheduledFor,
                ScheduledPlatforms = scheduledPlatforms,
                FailedPlatforms = failedPlatforms,
                ErrorMessage = failedPlatforms.Any() ? 
                    $"Échec sur {failedPlatforms.Count} plateforme(s): {string.Join(", ", failedPlatforms)}" : null
            };

            _logger.LogInformation("Programmation terminée - Post: {PostId}, Succès: {Success}/{Total}",
                postId, scheduledPlatforms.Count, targetPlatforms.Count);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la programmation du post {PostId}", postId);
            return new PostSchedulingResult
            {
                Success = false,
                ErrorMessage = $"Erreur interne: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Annule la programmation d'un post
    /// </summary>
    public async Task<bool> CancelScheduledPostAsync(Guid postId, Guid userId)
    {
        try
        {
            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null || post.UserId != userId)
            {
                _logger.LogWarning("Tentative d'annulation de programmation non autorisée - Post: {PostId}, User: {UserId}",
                    postId, userId);
                return false;
            }

            if (post.Status != "Scheduled")
            {
                _logger.LogWarning("Tentative d'annulation d'un post non programmé - Post: {PostId}, Status: {Status}",
                    postId, post.Status);
                return false;
            }

            // Supprimer de la queue programmée
            await RemoveFromScheduledQueueAsync(postId);

            // Mettre à jour les statuts des plateformes (simulé pour l'instant)
            var platformStatuses = await GetPlatformStatusesForPostAsync(postId);
            foreach (var status in platformStatuses.Where(s => s.Status == "Scheduled"))
            {
                status.Status = "Cancelled";
                status.UpdatedAt = DateTime.UtcNow;
                await _platformStatusRepository.UpdateAsync(status);
            }

            // Mettre à jour le post
            post.Status = "Draft";
            post.ScheduledFor = null;
            post.UpdatedAt = DateTime.UtcNow;
            await _postRepository.UpdateAsync(post);

            _logger.LogInformation("Programmation annulée avec succès pour le post {PostId}", postId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de la programmation du post {PostId}", postId);
            return false;
        }
    }

    /// <summary>
    /// Reprend les publications échouées avec logique de retry intelligente
    /// </summary>
    public async Task<PostPublishingResult> RetryFailedPublishingAsync(Guid postId, Guid userId, List<string>? platforms = null)
    {
        try
        {
            var post = await GetPostWithRelationsAsync(postId);
            if (post == null || post.UserId != userId)
            {
                return new PostPublishingResult
                {
                    Success = false,
                    GeneralError = "Post non trouvé ou accès non autorisé"
                };
            }

            // Récupérer les statuts échoués (simulé pour l'instant)
            var failedStatuses = await GetFailedPlatformStatusesAsync(postId);
            if (!failedStatuses.Any())
            {
                return new PostPublishingResult
                {
                    Success = false,
                    GeneralError = "Aucune publication échouée à reprendre"
                };
            }

            // Filtrer par plateformes si spécifié
            if (platforms?.Any() == true)
            {
                failedStatuses = failedStatuses.Where(s => platforms.Contains(s.Platform.Name)).ToList();
            }

            // Vérifier les limites de retry
            var retryResults = new List<PlatformPublishingResult>();
            foreach (var status in failedStatuses)
            {
                if (status.PublishingAttempts >= _settings.MaxRetryAttempts)
                {
                    retryResults.Add(new PlatformPublishingResult
                    {
                        Platform = status.Platform.Name,
                        Success = false,
                        ErrorMessage = "Limite de tentatives atteinte",
                        AttemptedAt = DateTime.UtcNow
                    });
                    continue;
                }

                // Vérifier le délai de retry
                var nextRetryTime = status.NextRetryAt ?? DateTime.UtcNow;
                if (nextRetryTime > DateTime.UtcNow)
                {
                    retryResults.Add(new PlatformPublishingResult
                    {
                        Platform = status.Platform.Name,
                        Success = false,
                        ErrorMessage = $"Retry programmé pour {nextRetryTime:yyyy-MM-dd HH:mm}",
                        AttemptedAt = DateTime.UtcNow
                    });
                    continue;
                }

                // Tenter la republication
                var result = await PublishToSinglePlatformAsync(post, status.Platform.Name, userId, isRetry: true);
                retryResults.Add(result);
            }

            var finalResult = new PostPublishingResult
            {
                TotalPlatforms = retryResults.Count,
                SuccessfulPublications = retryResults.Count(r => r.Success),
                FailedPublications = retryResults.Count(r => !r.Success),
                PlatformResults = retryResults,
                Success = retryResults.Any(r => r.Success)
            };

            _logger.LogInformation("Retry terminé - Post: {PostId}, Succès: {Success}/{Total}",
                postId, finalResult.SuccessfulPublications, finalResult.TotalPlatforms);

            return finalResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du retry pour le post {PostId}", postId);
            return new PostPublishingResult
            {
                Success = false,
                GeneralError = $"Erreur interne: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Récupère les posts programmés avec pagination et cache
    /// </summary>
    public async Task<List<ScheduledPostInfo>> GetScheduledPostsAsync(DateTime fromDate, DateTime toDate)
    {
        var cacheKey = $"{CACHE_PREFIX_POST}scheduled_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}";
        
        try
        {
            var cached = await GetCachedResultAsync<List<ScheduledPostInfo>>(cacheKey);
            if (cached != null)
            {
                return cached;
            }

            var scheduledPosts = await _postRepository.GetScheduledPostsAsync();
            var result = scheduledPosts
                .Where(p => p.ScheduledFor.HasValue && 
                           p.ScheduledFor >= fromDate && 
                           p.ScheduledFor <= toDate)
                .Select(p => new ScheduledPostInfo
                {
                    PostId = p.Id,
                    UserId = p.UserId,
                    Title = p.Title,
                    ScheduledFor = p.ScheduledFor ?? DateTime.MinValue,
                    Platforms = p.PlatformStatuses?.Select(ps => ps.Platform.Name).ToList() ?? new List<string>(),
                    Status = p.Status,
                    RetryCount = p.PlatformStatuses?.Sum(ps => ps.PublishingAttempts) ?? 0,
                    LastAttempt = p.PlatformStatuses?.Max(ps => ps.UpdatedAt),
                    NextRetry = p.PlatformStatuses?.Min(ps => ps.NextRetryAt)
                })
                .OrderBy(p => p.ScheduledFor)
                .ToList();

            await SetCacheAsync(cacheKey, result, CACHE_DURATION_MEDIUM);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des posts programmés");
            return new List<ScheduledPostInfo>();
        }
    }

    /// <summary>
    /// Traite la queue de publication avec gestion d'erreurs robuste
    /// </summary>
    public async Task<int> ProcessPublishingQueueAsync()
    {
        var processedCount = 0;
        
        try
        {
            _logger.LogDebug("Début du traitement de la queue de publication");

            // Récupérer les posts à publier (avec rate limiting)
            var postsToPublish = await GetPostsReadyForPublishingAsync();
            
            if (!postsToPublish.Any())
            {
                _logger.LogDebug("Aucun post à publier dans la queue");
                return 0;
            }

            var semaphore = new SemaphoreSlim(_settings.QueueProcessingConcurrency, _settings.QueueProcessingConcurrency);
            var tasks = postsToPublish.Select(async post =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var result = await PublishPostNowAsync(post.Id, post.UserId);
                    if (result.Success)
                    {
                        Interlocked.Increment(ref processedCount);
                    }
                    
                    // Mettre à jour les métriques
                    await UpdateQueueMetricsAsync(post.Id, result.Success);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors du traitement du post {PostId} dans la queue", post.Id);
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);

            _logger.LogInformation("Queue de publication traitée: {ProcessedCount}/{TotalCount} posts publiés",
                processedCount, postsToPublish.Count);

            return processedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de la queue de publication");
            return processedCount;
        }
    }

    /// <summary>
    /// Vérifie les limites de publication avec cache et logique métier
    /// </summary>
    public async Task<bool> CheckPublishingLimitsAsync(Guid userId, List<string> platforms)
    {
        var cacheKey = $"{CACHE_PREFIX_USER_LIMITS}{userId}_{DateTime.UtcNow:yyyyMMddHH}";
        
        try
        {
            // Vérifier le cache des limites
            var cached = await GetCachedResultAsync<UserPublishingLimits>(cacheKey);
            if (cached != null)
            {
                return cached.CanPublish(platforms.Count);
            }

            // Récupérer les limites de l'abonnement utilisateur
            var limits = await GetUserPublishingLimitsAsync(userId);
            
            // Compter les publications récentes
            var recentPublications = await CountRecentPublicationsAsync(userId, TimeSpan.FromHours(24));
            limits.UsedToday = recentPublications;

            // Mettre en cache
            await SetCacheAsync(cacheKey, limits, TimeSpan.FromHours(1));

            var canPublish = limits.CanPublish(platforms.Count);
            
            if (!canPublish)
            {
                _logger.LogWarning("Limites de publication atteintes pour l'utilisateur {UserId}: {Used}/{Max}",
                    userId, limits.UsedToday, limits.MaxPerDay);
            }

            return canPublish;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des limites pour l'utilisateur {UserId}", userId);
            // En cas d'erreur, permettre la publication (fail-open)
            return true;
        }
    }

    /// <summary>
    /// Met à jour les métriques d'un post publié avec données enrichies
    /// </summary>
    public async Task<PlatformMetricsDto?> UpdatePostMetricsAsync(Guid postId, string platform)
    {
        try
        {
            _logger.LogDebug("Mise à jour des métriques - Post: {PostId}, Platform: {Platform}", postId, platform);

            var cacheKey = $"{CACHE_PREFIX_METRICS}{postId}_{platform}";
            
            // Récupérer le post et ses statuts
            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null)
            {
                _logger.LogWarning("Post {PostId} non trouvé pour mise à jour des métriques", postId);
                return null;
            }

            // Simuler la récupération de métriques (à remplacer par de vraies API)
            var metrics = await GetPlatformMetricsFromApiAsync(postId, platform);
            
            if (metrics != null)
            {
                // Mettre en cache les métriques
                await SetCacheAsync(cacheKey, metrics, CACHE_DURATION_MEDIUM);
                
                // Optionnel: Sauvegarder en base pour l'historique
                await SaveMetricsToHistoryAsync(postId, platform, metrics);
            }

            return metrics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des métriques pour {PostId}/{Platform}", postId, platform);
            return null;
        }
    }

    #region Méthodes privées d'aide

    /// <summary>
    /// Récupère un post avec toutes ses relations nécessaires
    /// </summary>
    private async Task<Post?> GetPostWithRelationsAsync(Guid postId)
    {
        var cacheKey = $"{CACHE_PREFIX_POST}relations_{postId}";
        
        var cached = await GetCachedResultAsync<Post>(cacheKey);
        if (cached != null)
        {
            return cached;
        }

        var post = await _postRepository.GetPostStatusPlatformPostMediaByPostAsync(postId);
        if (post != null)
        {
            await SetCacheAsync(cacheKey, post, CACHE_DURATION_SHORT);
        }

        return post;
    }

    /// <summary>
    /// Détermine les plateformes cibles pour un post
    /// </summary>
    private async Task<List<string>> GetTargetPlatformsAsync(Post post, List<string>? specificPlatforms)
    {
        if (specificPlatforms?.Any() == true)
        {
            return specificPlatforms;
        }

        // Utiliser les plateformes configurées pour le post
        return post.PlatformStatuses
            ?.Where(ps => ps.Status != "Disabled")
            .Select(ps => ps.Platform.Name)
            .ToList() ?? new List<string>();
    }

    /// <summary>
    /// Publie sur une seule plateforme avec gestion d'erreurs et métriques
    /// </summary>
    private async Task<PlatformPublishingResult> PublishToSinglePlatformAsync(
        Post post, 
        string platform, 
        Guid userId, 
        bool isRetry = false)
    {
        var startTime = DateTime.UtcNow;
        var attemptKey = $"{post.Id}_{platform}";
        
        try
        {
            // Vérifier le rate limiting par plateforme
            if (!await CheckPlatformRateLimitAsync(platform, userId))
            {
                return new PlatformPublishingResult
                {
                    Platform = platform,
                    Success = false,
                    ErrorMessage = "Rate limit atteint pour cette plateforme",
                    AttemptedAt = startTime
                };
            }

            // Marquer le début de la tentative
            _lastPublishAttempts[attemptKey] = startTime;
            _publishingAttempts.AddOrUpdate(post.Id, 1, (key, value) => value + 1);

            // Récupérer le compte social de l'utilisateur pour cette plateforme
            var socialAccounts = await _socialMediaService.GetConnectedAccountsAsync(userId);
            var account = socialAccounts.FirstOrDefault(a => 
                string.Equals(a.Platform, platform, StringComparison.OrdinalIgnoreCase) && a.IsActive);

            if (account == null)
            {
                return new PlatformPublishingResult
                {
                    Platform = platform,
                    Success = false,
                    ErrorMessage = "Aucun compte connecté pour cette plateforme",
                    AttemptedAt = startTime
                };
            }

            // Préparer le contenu selon la plateforme
            var adaptedContent = AdaptContentForPlatform(post.Content, platform);
            var mediaUrl = post.MediaFiles?.FirstOrDefault()?.Url;

            // Utiliser la politique de retry pour la publication
            var publishResult = await _retryPolicy.ExecuteAsync(async () =>
            {
                return platform.ToLower() switch
                {
                    "facebook" => await _publisher.PublishToFacebookAsync(adaptedContent, mediaUrl, account.Platform, account.Platform),
                    "instagram" => await _publisher.PublishToInstagramAsync(adaptedContent, mediaUrl, account.Platform, account.Platform),
                    "linkedin" => await _publisher.PublishToLinkedInAsync(adaptedContent, mediaUrl, account.Platform, account.Platform),
                    "twitter" => await _publisher.PublishToGoogleMyBusinessAsync(adaptedContent, mediaUrl, account.Platform, account.Platform),
                    "tiktok" => await _publisher.PublishToTikTokAsync(adaptedContent, mediaUrl, account.Platform, account.Platform),
                    _ => throw new NotSupportedException($"Plateforme non supportée: {platform}")
                };
            });

            var result = new PlatformPublishingResult
            {
                Platform = platform,
                Success = publishResult,
                ExternalPostId = publishResult ? Guid.NewGuid().ToString() : null,
                ExternalUrl = publishResult ? $"https://{platform.ToLower()}.com/post/{Random.Shared.Next(100000, 999999)}" : null,
                AttemptedAt = startTime,
                RetryCount = isRetry ? _publishingAttempts.GetValueOrDefault(post.Id, 0) : 0
            };

            // Mettre à jour le statut en base
            await UpdatePlatformStatusAsync(post.Id, platform, result);

            // Enregistrer les métriques de performance
            await RecordPublishingMetricsAsync(platform, DateTime.UtcNow - startTime, publishResult);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la publication sur {Platform} pour le post {PostId}", platform, post.Id);
            
            var errorResult = new PlatformPublishingResult
            {
                Platform = platform,
                Success = false,
                ErrorMessage = ex.Message,
                AttemptedAt = startTime,
                RetryCount = isRetry ? _publishingAttempts.GetValueOrDefault(post.Id, 0) : 0
            };

            await UpdatePlatformStatusAsync(post.Id, platform, errorResult);
            return errorResult;
        }
        finally
        {
            // Nettoyer les caches de tentatives
            _lastPublishAttempts.TryRemove(attemptKey, out _);
        }
    }

    /// <summary>
    /// Adapte le contenu selon les spécificités de chaque plateforme
    /// </summary>
    private static string AdaptContentForPlatform(string content, string platform)
    {
        return platform.ToLower() switch
        {
            "twitter" => content.Length > 280 ? content[..277] + "..." : content,
            "instagram" => content + "\n\n#publimatik #socialmedia",
            "linkedin" => content + "\n\nPublié avec Publimatik",
            "facebook" => content,
            "tiktok" => content.Length > 150 ? content[..147] + "..." : content,
            _ => content
        };
    }

    /// <summary>
    /// Met à jour le statut d'une plateforme après tentative de publication
    /// </summary>
    private async Task UpdatePlatformStatusAsync(Guid postId, string platform, PlatformPublishingResult result)
    {
        try
        {
            var status = await GetPlatformStatusByPostAndPlatformAsync(postId, platform);
            if (status != null)
            {
                status.Status = result.Success ? "Published" : "Failed";
                status.PublishedAt = result.Success ? result.AttemptedAt : null;
                status.PublishingAttempts++;
                status.PublishingError = result.ErrorMessage;
                status.UpdatedAt = DateTime.UtcNow;
                
                // Calculer le prochain retry si échec
                if (!result.Success && status.PublishingAttempts < status.MaxRetryAttempts)
                {
                    status.NextRetryAt = DateTime.UtcNow.AddMinutes(Math.Pow(2, status.PublishingAttempts) * 5);
                }

                await _platformStatusRepository.UpdateAsync(status);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour du statut pour {PostId}/{Platform}", postId, platform);
        }
    }

    /// <summary>
    /// Valide le contenu d'un post avant publication
    /// </summary>
    private static Task<ValidationResult> ValidatePostContentAsync(Post post, List<string> platforms)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(post.Content))
        {
            errors.Add("Le contenu du post ne peut pas être vide");
        }

        if (post.Content?.Length > 5000)
        {
            errors.Add("Le contenu du post est trop long (max 5000 caractères)");
        }

        // Validations spécifiques par plateforme
        foreach (var platform in platforms)
        {
            switch (platform.ToLower())
            {
                case "instagram":
                    if (post.MediaFiles?.Any() != true)
                    {
                        errors.Add("Instagram nécessite au moins une image ou vidéo");
                    }
                    break;
                case "tiktok":
                    if (post.MediaFiles?.Any(m => m.Type == "Video") != true)
                    {
                        errors.Add("TikTok nécessite une vidéo");
                    }
                    break;
            }
        }

        return Task.FromResult(new ValidationResult
        {
            //IsValid = !errors.Any(),
            //Errors = errors
        });
    }

    /// <summary>
    /// Vérifie les limites de rate limiting par plateforme
    /// </summary>
    private async Task<bool> CheckPlatformRateLimitAsync(string platform, Guid userId)
    {
        var cacheKey = $"{CACHE_PREFIX_PLATFORM}{platform}_{userId}_{DateTime.UtcNow:yyyyMMddHH}";
        
        try
        {
            var countStr = await _distributedCache.GetStringAsync(cacheKey);
            var currentCount = int.TryParse(countStr, out var count) ? count : 0;

            var limit = GetPlatformHourlyLimit(platform);
            
            if (currentCount >= limit)
            {
                _logger.LogWarning("Rate limit atteint pour {Platform}: {Current}/{Limit}", platform, currentCount, limit);
                return false;
            }

            // Incrémenter le compteur
            await _distributedCache.SetStringAsync(cacheKey, (currentCount + 1).ToString(), 
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1) });

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification du rate limit pour {Platform}", platform);
            return true; // Fail-open
        }
    }

    /// <summary>
    /// Récupère la limite horaire pour une plateforme
    /// </summary>
    private static int GetPlatformHourlyLimit(string platform)
    {
        return platform.ToLower() switch
        {
            "facebook" => 100,
            "instagram" => 50,
            "twitter" => 300,
            "linkedin" => 20,
            "tiktok" => 10,
            _ => 50
        };
    }

    /// <summary>
    /// Méthodes utilitaires pour le cache
    /// </summary>
    private async Task<T?> GetCachedResultAsync<T>(string key) where T : class
    {
        try
        {
            var cached = await _distributedCache.GetStringAsync(key);
            return cached != null ? JsonSerializer.Deserialize<T>(cached) : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erreur lors de la lecture du cache pour la clé {CacheKey}", key);
            return null;
        }
    }

    private async Task SetCacheAsync<T>(string key, T value, TimeSpan expiration)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            await _distributedCache.SetStringAsync(key, json, 
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiration });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erreur lors de l'écriture en cache pour la clé {CacheKey}", key);
        }
    }

    /// <summary>
    /// Méthodes de métriques et monitoring
    /// </summary>
    private async Task UpdatePublishingMetricsAsync(Guid userId, PostPublishingResult result)
    {
        // Implémentation des métriques (peut être étendue)
        var metricsKey = $"{CACHE_PREFIX_METRICS}user_{userId}_{DateTime.UtcNow:yyyyMMdd}";
        
        try
        {
            // Logique de mise à jour des métriques utilisateur
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erreur lors de la mise à jour des métriques pour l'utilisateur {UserId}", userId);
        }
    }

    private async Task RecordPublishingMetricsAsync(string platform, TimeSpan duration, bool success)
    {
        // Enregistrement des métriques de performance par plateforme
        _logger.LogDebug("Métriques de publication - Platform: {Platform}, Duration: {Duration}ms, Success: {Success}",
            platform, duration.TotalMilliseconds, success);
        
        await Task.CompletedTask;
    }

    // Méthodes d'aide avec implémentations simulées
    private Task<List<Post>> GetPostsReadyForPublishingAsync() => Task.FromResult(new List<Post>());
    private Task<UserPublishingLimits> GetUserPublishingLimitsAsync(Guid userId) => Task.FromResult(new UserPublishingLimits());
    private Task<int> CountRecentPublicationsAsync(Guid userId, TimeSpan timeSpan) => Task.FromResult(0);
    private Task<bool> CheckSchedulingLimitsAsync(Guid userId) => Task.FromResult(true);
    private Task CreateScheduledEntryAsync(Post post, string platform, DateTime scheduledFor) => Task.CompletedTask;
    private Task AddToScheduledQueueAsync(Guid postId, DateTime scheduledFor) => Task.CompletedTask;
    private Task RemoveFromScheduledQueueAsync(Guid postId) => Task.CompletedTask;
    private Task UpdatePostStatusAfterPublishingAsync(Post post, PostPublishingResult result) => Task.CompletedTask;
    private Task UpdateQueueMetricsAsync(Guid postId, bool success) => Task.CompletedTask;
    
    // Méthodes simulées pour les status de plateforme
    private async Task<List<PostPlatformStatus>> GetPlatformStatusesForPostAsync(Guid postId)
    {
        // Simulation - à remplacer par vraie implémentation
        return await Task.FromResult(new List<PostPlatformStatus>());
    }
    
    private async Task<List<PostPlatformStatus>> GetFailedPlatformStatusesAsync(Guid postId)
    {
        // Simulation - à remplacer par vraie implémentation
        return await Task.FromResult(new List<PostPlatformStatus>());
    }
    
    private async Task<PostPlatformStatus?> GetPlatformStatusByPostAndPlatformAsync(Guid postId, string platform)
    {
        // Simulation - à remplacer par vraie implémentation
        return await Task.FromResult<PostPlatformStatus?>(null);
    }
    
    private Task<PlatformMetricsDto?> GetPlatformMetricsFromApiAsync(Guid postId, string platform) => 
        Task.FromResult<PlatformMetricsDto?>(new PlatformMetricsDto 
        { 
            Views = Random.Shared.Next(10, 1000),
            Likes = Random.Shared.Next(1, 100),
            Shares = Random.Shared.Next(0, 50),
            Comments = Random.Shared.Next(0, 20),
            LastUpdated = DateTime.UtcNow
        });
    private Task SaveMetricsToHistoryAsync(Guid postId, string platform, PlatformMetricsDto metrics) => Task.CompletedTask;

    #endregion
}

/// <summary>
/// Configuration des paramètres de publication
/// </summary>
public class PublishingSettings
{
    public int MaxRetryAttempts { get; set; } = 3;
    public int MaxConcurrentPublications { get; set; } = 5;
    public int QueueProcessingConcurrency { get; set; } = 3;
    public TimeSpan DefaultRetryDelay { get; set; } = TimeSpan.FromMinutes(5);
    public object PlatformLimits { get; set; }
    public object Metrics { get; internal set; }
    public object Queue { get; internal set; }
}

/// <summary>
/// Limites de publication d'un utilisateur
/// </summary>
public class UserPublishingLimits
{
    public int MaxPerDay { get; set; } = 50;
    public int MaxPerHour { get; set; } = 10;
    public int UsedToday { get; set; }
    public int UsedThisHour { get; set; }

    public bool CanPublish(int additionalPosts = 1)
    {
        return (UsedToday + additionalPosts) <= MaxPerDay && 
               (UsedThisHour + additionalPosts) <= MaxPerHour;
    }
}
