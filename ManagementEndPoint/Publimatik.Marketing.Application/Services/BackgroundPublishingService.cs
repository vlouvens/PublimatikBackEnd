using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.AuditLogs;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de publication en arrière-plan robuste et sécurisé
/// Gère la publication automatique des posts programmés avec retry intelligent
/// et monitoring complet des performances
/// </summary>
public class BackgroundPublishingService : BackgroundService, IBackgroundPublishingService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BackgroundPublishingService> _logger;
    private readonly IConfiguration _configuration;
    
    // Configuration de sécurité et performance
    private readonly BackgroundServiceConfig _config;
    private readonly SemaphoreSlim _processingLimiter;
    private readonly ConcurrentDictionary<Guid, DateTime> _processingJobs;
    private readonly Timer _healthCheckTimer;

    // Métriques et monitoring
    private long _totalJobsProcessed;
    private long _successfulJobs;
    private long _failedJobs;
    private DateTime _lastHealthCheck;
    private readonly TimeSpan _processingTimeout;

    public BackgroundPublishingService(
        IServiceProvider serviceProvider, 
        ILogger<BackgroundPublishingService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        
        // Configuration avec valeurs par défaut sécurisées
        _config = new BackgroundServiceConfig
        {
            ProcessingInterval = TimeSpan.FromSeconds(_configuration.GetValue<int>("BackgroundService:ProcessingIntervalSeconds", 30)),
            MaxConcurrentJobs = _configuration.GetValue<int>("BackgroundService:MaxConcurrentJobs", 5),
            MaxRetryAttempts = _configuration.GetValue<int>("BackgroundService:MaxRetryAttempts", 3),
            RetryDelayMultiplier = _configuration.GetValue<double>("BackgroundService:RetryDelayMultiplier", 2.0),
            BaseRetryDelay = TimeSpan.FromMinutes(_configuration.GetValue<int>("BackgroundService:BaseRetryDelayMinutes", 5)),
            JobTimeoutMinutes = _configuration.GetValue<int>("BackgroundService:JobTimeoutMinutes", 15),
            HealthCheckInterval = TimeSpan.FromMinutes(_configuration.GetValue<int>("BackgroundService:HealthCheckIntervalMinutes", 5)),
            EnableDetailedLogging = _configuration.GetValue<bool>("BackgroundService:EnableDetailedLogging", false)
        };
        
        _processingLimiter = new SemaphoreSlim(_config.MaxConcurrentJobs, _config.MaxConcurrentJobs);
        _processingJobs = new ConcurrentDictionary<Guid, DateTime>();
        _processingTimeout = TimeSpan.FromMinutes(_config.JobTimeoutMinutes);
        _lastHealthCheck = DateTime.UtcNow;
        
        // Timer pour health check automatique
        _healthCheckTimer = new Timer(PerformHealthCheck, null, _config.HealthCheckInterval, _config.HealthCheckInterval);
        
        _logger.LogInformation("🚀 Background Publishing Service initialized with {MaxConcurrent} max concurrent jobs", 
            _config.MaxConcurrentJobs);
    }

    /// <summary>
    /// Point d'entrée principal du service background
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("✅ Background Publishing Service started successfully");
        
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var processingStartTime = DateTime.UtcNow;
                
                try
                {
                    // Traitement des posts programmés
                    await ProcessScheduledPostsInternalAsync(stoppingToken);
                    
                    // Retry des jobs échoués
                    await RetryFailedPostsInternalAsync(stoppingToken);
                    
                    // Nettoyage des jobs anciens
                    await CleanupOldJobsAsync(stoppingToken);
                    
                    var processingDuration = DateTime.UtcNow - processingStartTime;
                    
                    if (_config.EnableDetailedLogging)
                    {
                        _logger.LogDebug("🔄 Processing cycle completed in {Duration}ms", 
                            processingDuration.TotalMilliseconds);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    _logger.LogInformation("🛑 Background service cancellation requested");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error during background processing cycle");
                    
                    // En cas d'erreur, attendre plus longtemps avant le prochain cycle
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
                
                // Attendre avant le prochain cycle
                await Task.Delay(_config.ProcessingInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("🏁 Background Publishing Service stopped gracefully");
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "💥 Critical error in Background Publishing Service");
            throw;
        }
    }

    /// <summary>
    /// Traite les posts programmés prêts à être publiés
    /// </summary>
    public async Task ProcessScheduledPostsAsync()
    {
        await ProcessScheduledPostsInternalAsync(CancellationToken.None);
    }

    /// <summary>
    /// Relance les posts qui ont échoué
    /// </summary>
    public async Task RetryFailedPostsAsync()
    {
        await RetryFailedPostsInternalAsync(CancellationToken.None);
    }

    /// <summary>
    /// Implémentation interne pour traiter les posts programmés
    /// </summary>
    private async Task ProcessScheduledPostsInternalAsync(CancellationToken cancellationToken)
    {        
        try
        {
            // ✅ UTILISATION DE CREATESCOPE POUR ACCÉDER AUX SERVICES SCOPED
            using var scope = _serviceProvider.CreateScope();
            var jobQueueRepository = scope.ServiceProvider.GetRequiredService<IPublishingJobQueueRepository>();
            
            var pendingJobs = await jobQueueRepository.GetPendingJobsAsync();
            var jobsToProcess = pendingJobs.Where(j => !_processingJobs.ContainsKey(j.Id)).ToList();
            
            if (jobsToProcess.Any())
            {
                _logger.LogInformation("📋 Found {Count} scheduled posts ready for processing", jobsToProcess.Count);
                
                var tasks = jobsToProcess.Select(async job =>
                {
                    if (await _processingLimiter.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken))
                    {
                        try
                        {
                            await ProcessSingleJobAsync(job, cancellationToken);
                        }
                        finally
                        {
                            _processingLimiter.Release();
                        }
                    }
                    else
                    {
                        _logger.LogWarning("⏰ Timeout waiting for processing slot for job {JobId}", job.Id);
                    }
                });
                
                await Task.WhenAll(tasks);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error processing scheduled posts");
        }
    }

    /// <summary>
    /// Implémentation interne pour retry des posts échoués
    /// </summary>
    private async Task RetryFailedPostsInternalAsync(CancellationToken cancellationToken)
    {
        try
        {
            // ✅ UTILISATION DE CREATESCOPE POUR ACCÉDER AUX SERVICES SCOPED
            using var scope = _serviceProvider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IPublishingJobQueueRepository>();
            
            var failedJobs = await repository.GetJobsForRetryAsync();
            var retryableJobs = failedJobs
                .Where(j => j.NextRetryAt <= DateTime.UtcNow && !_processingJobs.ContainsKey(j.Id))
                .ToList();
            
            if (retryableJobs.Any())
            {
                _logger.LogInformation("🔄 Found {Count} failed posts ready for retry", retryableJobs.Count);
                
                var tasks = retryableJobs.Select(async job =>
                {
                    if (await _processingLimiter.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken))
                    {
                        try
                        {
                            await ProcessSingleJobAsync(job, cancellationToken, isRetry: true);
                        }
                        finally
                        {
                            _processingLimiter.Release();
                        }
                    }
                });
                
                await Task.WhenAll(tasks);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error retrying failed posts");
        }
    }

    /// <summary>
    /// Traite un job individuel avec gestion d'erreurs et timeout
    /// </summary>
    private async Task ProcessSingleJobAsync(PublishingJobQueue job,
        CancellationToken cancellationToken, bool isRetry = false)
    {
        var stopwatch = Stopwatch.StartNew();
        var jobId = job.Id;
        
        // Ajouter le job à la liste des jobs en cours
        _processingJobs.TryAdd(jobId, DateTime.UtcNow);
        
        try
        {
            _logger.LogInformation("🎯 {Action} job {JobId} for post {PostId} on platform {Platform}", 
                isRetry ? "Retrying" : "Processing", jobId, job.PostId, job.Platform);
            
            // ✅ UTILISATION DE CREATESCOPE POUR CHAQUE JOB
            using var scope = _serviceProvider.CreateScope();
            var jobQueueRepository = scope.ServiceProvider.GetRequiredService<IPublishingJobQueueRepository>();
            var socialMediaPublisher = scope.ServiceProvider.GetRequiredService<ISocialMediaPublisher>();
            var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
            
            // Marquer le job comme en cours de traitement
            await jobQueueRepository.UpdateJobStatusAsync(jobId, "Processing");
            
            // Timeout de sécurité pour éviter les jobs bloqués
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_processingTimeout);
            
            try
            {
                // Valider les données du job
                await ValidateJobDataAsync(job);
                
                // Publier sur la plateforme sociale
                var publishResult = await PublishToSocialMediaAsync(job, socialMediaPublisher, timeoutCts.Token);
                
                if (publishResult.IsSuccess)
                {
                    // Succès - marquer comme terminé
                    await jobQueueRepository.MarkJobAsCompletedAsync(jobId, publishResult.ExternalId);
                    
                    // Log d'audit pour succès
                    await CreateAuditLogAsync(auditLogService, job.UserId, "PublishPost", 
                        $"Post:{job.PostId}", $"Successfully published to {job.Platform}", 
                        new { jobId, platform = job.Platform, duration = stopwatch.ElapsedMilliseconds });
                    
                    Interlocked.Increment(ref _successfulJobs);
                    
                    _logger.LogInformation("✅ Job {JobId} completed successfully in {Duration}ms", 
                        jobId, stopwatch.ElapsedMilliseconds);
                }
                else
                {
                    // Échec - décider si retry ou abandon
                    await HandleJobFailureAsync(job, jobQueueRepository, publishResult.ErrorMessage);
                }
            }
            catch (OperationCanceledException) when (timeoutCts.Token.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                // Timeout du job
                var errorMessage = $"Job timed out after {_processingTimeout.TotalMinutes} minutes";
                await HandleJobFailureAsync(job, jobQueueRepository, errorMessage);
                
                _logger.LogWarning("⏰ Job {JobId} timed out after {Timeout} minutes", 
                    jobId, _processingTimeout.TotalMinutes);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "💥 Unexpected error processing job {JobId}", jobId);
            
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var jobQueueRepository = scope.ServiceProvider.GetRequiredService<IPublishingJobQueueRepository>();
                await HandleJobFailureAsync(job, jobQueueRepository, ex.Message);
            }
            catch (Exception innerEx)
            {
                _logger.LogError(innerEx, "💥 Error handling job failure for {JobId}", jobId);
            }
        }
        finally
        {
            // Retirer le job de la liste des jobs en cours
            _processingJobs.TryRemove(jobId, out _);
            
            Interlocked.Increment(ref _totalJobsProcessed);
            stopwatch.Stop();
        }
    }

    /// <summary>
    /// Publie le contenu sur la plateforme sociale
    /// </summary>
    private async Task<PublishResult> PublishToSocialMediaAsync(PublishingJobQueue job, ISocialMediaPublisher socialMediaPublisher, CancellationToken cancellationToken)
    {
        try
        {
            // ✅ CORRECTION: Utiliser Post navigation property au lieu des colonnes supprimées
            var post = job.Post;
            if (post == null)
            {
                throw new InvalidOperationException("Post data not available for publishing job");
            }
            
            // Publier selon la plateforme via le service spécialisé
            bool success = false;
            
            switch (job.Platform.ToLowerInvariant())
            {
                case "facebook":
                    success = await socialMediaPublisher.PublishToFacebookAsync(
                        post.Content, post.MediaFiles?.FirstOrDefault()?.Url, 
                        GetAccessTokenForUser(job.UserId, "facebook"), 
                        GetPageIdForUser(job.UserId, "facebook"));
                    break;
                    
                case "instagram":
                    success = await socialMediaPublisher.PublishToInstagramAsync(
                        post.Content, post.MediaFiles?.FirstOrDefault()?.Url, 
                        GetAccessTokenForUser(job.UserId, "instagram"), 
                        GetBusinessAccountIdForUser(job.UserId, "instagram"));
                    break;
                    
                case "linkedin":
                    success = await socialMediaPublisher.PublishToLinkedInAsync(
                        post.Content, post.MediaFiles?.FirstOrDefault()?.Url,
                        GetAccessTokenForUser(job.UserId, "linkedin"), 
                        GetOrganizationIdForUser(job.UserId, "linkedin"));
                    break;
                    
                case "tiktok":
                    success = await socialMediaPublisher.PublishToTikTokAsync(
                        post.Content, post.MediaFiles?.FirstOrDefault()?.Url,
                        GetAccessTokenForUser(job.UserId, "tiktok"),
                        GetUserIdForUser(job.UserId, "tiktok"));
                    break;
                    
                default:
                    throw new NotSupportedException($"Platform {job.Platform} is not supported");
            }
            
            return new PublishResult
            {
                IsSuccess = success,
                ErrorMessage = success ? null : $"Failed to publish to {job.Platform}",
                ExternalId = success ? Guid.NewGuid().ToString() : null,
                PublishedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error publishing to {Platform} for job {JobId}", job.Platform, job.Id);
            
            return new PublishResult
            {
                IsSuccess = false,
                ErrorMessage = $"Publication error: {ex.Message}",
                PublishedAt = DateTime.UtcNow
            };
        }
    }

    /// <summary>
    /// Valide les données du job avant traitement
    /// </summary>
    private async Task ValidateJobDataAsync(PublishingJobQueue job)
    {
        var validationErrors = new List<string>();
        
        // ✅ CORRECTION: Validation via Post navigation property
        if (job.Post == null)
        {
            validationErrors.Add("Post data is required");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(job.Post.Content))
                validationErrors.Add("Post content is required");
        }
        
        if (string.IsNullOrWhiteSpace(job.Platform))
            validationErrors.Add("Platform is required");
        
        if (job.UserId == Guid.Empty)
            validationErrors.Add("Valid UserId is required");
        
        if (job.PostId == Guid.Empty)
            validationErrors.Add("Valid PostId is required");
        
        // Validation spécifique par plateforme
        if (job.Post != null)
        {
            switch (job.Platform.ToLowerInvariant())
            {
                case "twitter":
                    if (job.Post.Content.Length > 280)
                        validationErrors.Add("Twitter content exceeds 280 characters");
                    break;
                    
                case "instagram":
                    if (string.IsNullOrWhiteSpace(job.Post.MediaFiles?.FirstOrDefault()?.Url))
                        validationErrors.Add("Instagram posts require an image");
                    break;
                    
                case "linkedin":
                    if (job.Post.Content.Length > 3000)
                        validationErrors.Add("LinkedIn content exceeds 3000 characters");
                    break;
            }
        }
        
        if (validationErrors.Any())
        {
            throw new InvalidOperationException($"Job validation failed: {string.Join(", ", validationErrors)}");
        }
        
        await Task.CompletedTask;
    }

    /// <summary>
    /// Gère l'échec d'un job avec retry intelligent
    /// </summary>
    private async Task HandleJobFailureAsync(PublishingJobQueue job, IPublishingJobQueueRepository repository, string? errorMessage)
    {
        job.RetryCount++;
        job.LastError = errorMessage;
        job.ErrorMessage = errorMessage;
        
        if (job.RetryCount >= _config.MaxRetryAttempts)
        {
            // Abandon définitif
            await repository.UpdateJobStatusAsync(job.Id, "Failed", errorMessage);
            
            _logger.LogWarning("❌ Job {JobId} permanently failed after {RetryCount} attempts: {Error}", 
                job.Id, job.RetryCount, errorMessage);
            
            // Log d'audit pour échec définitif
            using var scope = _serviceProvider.CreateScope();
            var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
            await CreateAuditLogAsync(auditLogService, job.UserId, "PublishPostFailed", 
                $"Post:{job.PostId}", $"Post publication permanently failed: {errorMessage}", 
                new { jobId = job.Id, retryCount = job.RetryCount, platform = job.Platform });
        }
        else
        {
            // Programmer un retry avec backoff exponentiel
            var delay = TimeSpan.FromTicks((long)(_config.BaseRetryDelay.Ticks * Math.Pow(_config.RetryDelayMultiplier, job.RetryCount - 1)));
            var nextRetryAt = DateTime.UtcNow.Add(delay);
            
            await repository.ScheduleRetryAsync(job.Id, nextRetryAt, errorMessage);
            
            _logger.LogInformation("🔄 Job {JobId} scheduled for retry {RetryCount}/{MaxRetries} in {Delay} minutes", 
                job.Id, job.RetryCount, _config.MaxRetryAttempts, delay.TotalMinutes);
        }
        
        Interlocked.Increment(ref _failedJobs);
    }

    /// <summary>
    /// Crée un log d'audit de manière sécurisée
    /// </summary>
    private async Task CreateAuditLogAsync(IAuditLogService auditLogService, Guid userId, 
        string action, string entityId, string details, object metadata)
    {
        try
        {
            var createDto = new CreateAuditLogDto
            {
                Action = action,
                EntityType = "Post",
                EntityId = entityId,
                Metadata = ConvertMetadataToDictionary(metadata),
                OldValues = new Dictionary<string, object>(),
                NewValues = new Dictionary<string, object> { ["details"] = details }
            };
            
            await auditLogService.CreateAuditLogAsync(createDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to create audit log for user {UserId}", userId);
        }
    }

    /// <summary>
    /// Convertit les métadonnées en dictionnaire pour l'audit log
    /// </summary>
    private static Dictionary<string, object> ConvertMetadataToDictionary(object metadata)
    {
        if (metadata == null)
            return new Dictionary<string, object>();
            
        try
        {
            var json = JsonSerializer.Serialize(metadata);
            var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(json);
            return dict ?? new Dictionary<string, object>();
        }
        catch
        {
            return new Dictionary<string, object> { ["raw"] = metadata.ToString() ?? "null" };
        }
    }

    /// <summary>
    /// Nettoie les anciens jobs pour éviter l'accumulation
    /// </summary>
    private async Task CleanupOldJobsAsync(CancellationToken cancellationToken)
    {
        try
        {
            // ✅ UTILISATION DE CREATESCOPE POUR CLEANUP
            using var scope = _serviceProvider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IPublishingJobQueueRepository>();
            
            // Supprimer les jobs terminés depuis plus de 30 jours
            var cutoffDate = DateTime.UtcNow.AddDays(-30);
            var deletedCount = await repository.DeleteOldJobsAsync(cutoffDate, cancellationToken);
            
            if (deletedCount > 0 && _config.EnableDetailedLogging)
            {
                _logger.LogDebug("🧹 Cleanup deleted {Count} old jobs older than {CutoffDate}", deletedCount, cutoffDate);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during cleanup of old jobs");
        }
    }

    /// <summary>
    /// Health check automatique du service
    /// </summary>
    private void PerformHealthCheck(object? state)
    {
        try
        {
            var now = DateTime.UtcNow;
            var timeSinceLastCheck = now - _lastHealthCheck;
            
            var metrics = new
            {
                IsHealthy = true,
                TotalJobsProcessed = _totalJobsProcessed,
                SuccessfulJobs = _successfulJobs,
                FailedJobs = _failedJobs,
                SuccessRate = _totalJobsProcessed > 0 ? (double)_successfulJobs / _totalJobsProcessed * 100 : 0,
                ActiveJobs = _processingJobs.Count,
                MaxConcurrentJobs = _config.MaxConcurrentJobs,
                AvailableSlots = _processingLimiter.CurrentCount,
                TimeSinceLastCheck = timeSinceLastCheck.TotalMinutes,
                ConfiguredInterval = _config.ProcessingInterval.TotalSeconds
            };
            
            _logger.LogInformation("💗 Health Check - Processed: {Total}, Success: {Success}%, Active: {Active}/{Max}", 
                metrics.TotalJobsProcessed, 
                Math.Round(metrics.SuccessRate, 1), 
                metrics.ActiveJobs, 
                metrics.MaxConcurrentJobs);
            
            _lastHealthCheck = now;
            
            // Nettoyer les jobs qui semblent bloqués (plus de 2x le timeout)
            var stuckJobThreshold = DateTime.UtcNow.Subtract(TimeSpan.FromMinutes(_config.JobTimeoutMinutes * 2));
            var stuckJobs = _processingJobs.Where(kvp => kvp.Value < stuckJobThreshold).ToList();
            
            foreach (var stuckJob in stuckJobs)
            {
                _processingJobs.TryRemove(stuckJob.Key, out _);
                _logger.LogWarning("🧹 Cleaned up stuck job {JobId} that started at {StartTime}", 
                    stuckJob.Key, stuckJob.Value);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during health check");
        }
    }

    /// <summary>
    /// Méthodes helper pour obtenir les tokens et IDs des plateformes sociales
    /// Ces méthodes devraient être implémentées pour récupérer les vraies données des utilisateurs
    /// </summary>
    private string GetAccessTokenForUser(Guid userId, string platform)
    {
        // TODO: Implémenter la récupération du token d'accès depuis le SocialMediaAccountRepository
        return $"fake_access_token_{platform}_{userId}";
    }

    private string GetPageIdForUser(Guid userId, string platform)
    {
        // TODO: Implémenter la récupération de l'ID de page depuis le SocialMediaAccountRepository
        return $"fake_page_id_{platform}_{userId}";
    }

    private string GetBusinessAccountIdForUser(Guid userId, string platform)
    {
        // TODO: Implémenter la récupération de l'ID de compte business depuis le SocialMediaAccountRepository
        return $"fake_business_account_id_{platform}_{userId}";
    }

    private string GetOrganizationIdForUser(Guid userId, string platform)
    {
        // TODO: Implémenter la récupération de l'ID d'organisation depuis le SocialMediaAccountRepository
        return $"fake_organization_id_{platform}_{userId}";
    }

    private string GetUserIdForUser(Guid userId, string platform)
    {
        // TODO: Implémenter la récupération de l'ID utilisateur depuis le SocialMediaAccountRepository
        return $"fake_user_id_{platform}_{userId}";
    }

    /// <summary>
    /// Dispose des ressources
    /// </summary>
    public override void Dispose()
    {
        try
        {
            _healthCheckTimer?.Dispose();
            _processingLimiter?.Dispose();
            
            _logger.LogInformation("🛑 Background Publishing Service disposed - Final stats: Processed {Total}, Success: {Success}, Failed: {Failed}", 
                _totalJobsProcessed, _successfulJobs, _failedJobs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error during disposal");
        }
        finally
        {
            base.Dispose();
        }
    }

    public Task EnqueuePostAsync(Guid postId)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Configuration du service background
/// </summary>
public class BackgroundServiceConfig
{
    public TimeSpan ProcessingInterval { get; set; } = TimeSpan.FromSeconds(30);
    public int MaxConcurrentJobs { get; set; } = 5;
    public int MaxRetryAttempts { get; set; } = 3;
    public double RetryDelayMultiplier { get; set; } = 2.0;
    public TimeSpan BaseRetryDelay { get; set; } = TimeSpan.FromMinutes(5);
    public int JobTimeoutMinutes { get; set; } = 15;
    public TimeSpan HealthCheckInterval { get; set; } = TimeSpan.FromMinutes(5);
    public bool EnableDetailedLogging { get; set; } = false;
}

/// <summary>
/// Résultat de publication
/// </summary>
public class PublishResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ExternalId { get; set; }
    public DateTime PublishedAt { get; set; }
}

/// <summary>
/// Statistiques de publication pour le monitoring
/// </summary>
public class PublishingStatistics
{
    public int TotalJobs { get; set; }
    public int CompletedJobs { get; set; }
    public int FailedJobs { get; set; }
    public int QueuedJobs { get; set; }
    public int ProcessingJobs { get; set; }
    public int CancelledJobs { get; set; }
    
    public double SuccessRate => TotalJobs > 0 ? (double)CompletedJobs / TotalJobs * 100 : 0;
    public double FailureRate => TotalJobs > 0 ? (double)FailedJobs / TotalJobs * 100 : 0;
    
    public Dictionary<string, int> JobsByPlatform { get; set; } = new();
    public Dictionary<string, int> ErrorsByType { get; set; } = new();
    
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public TimeSpan Period => ToDate - FromDate;
    
    public double AverageJobsPerDay => Period.TotalDays > 0 ? TotalJobs / Period.TotalDays : 0;
}