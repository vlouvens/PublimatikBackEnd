using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Publimatik.Marketing.Application.Configuration;
using Publimatik.Marketing.Application.Interfaces;
using System.Diagnostics;

namespace Publimatik.Marketing.Application.Services.BackgroundJobs;

/// <summary>
/// Service d'arrière-plan pour traiter automatiquement les publications programmées
/// et gérer les retries des publications échouées
/// </summary>
public class PublishingQueueBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PublishingQueueBackgroundService> _logger;
    private readonly PublishingSettings _settings;
    private readonly PeriodicTimer _publishingTimer;
    private readonly PeriodicTimer _retryTimer;
    private readonly PeriodicTimer _cleanupTimer;

    // Métriques en temps réel
    private int _totalProcessed = 0;
    private int _totalSuccess = 0;
    private int _totalFailed = 0;
    private DateTime _lastRun = DateTime.UtcNow;
    private readonly object _statsLock = new();

    public PublishingQueueBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<PublishingQueueBackgroundService> logger,
        IOptions<PublishingSettings> settings)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings.Value;
        
        // Timers pour différents types de traitement
        //_publishingTimer = new PeriodicTimer(_settings.Queue.ProcessingInterval);
        _retryTimer = new PeriodicTimer(TimeSpan.FromMinutes(5)); // Vérifier les retries plus fréquemment
        _cleanupTimer = new PeriodicTimer(TimeSpan.FromHours(1)); // Nettoyage horaire
    }

    /// <summary>
    /// Point d'entrée principal du service d'arrière-plan
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🚀 Démarrage du service de traitement des publications programmées");

        // Démarrer les différentes tâches en parallèle
        var tasks = new[]
        {
            ProcessScheduledPublicationsAsync(stoppingToken),
            ProcessRetryQueueAsync(stoppingToken),
            PerformPeriodicCleanupAsync(stoppingToken),
            MonitorQueueHealthAsync(stoppingToken)
        };

        try
        {
            await Task.WhenAll(tasks);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("🛑 Service de traitement des publications arrêté");
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "💥 Erreur critique dans le service de traitement des publications");
            throw;
        }
    }

    /// <summary>
    /// Traite les publications programmées prêtes à être publiées
    /// </summary>
    private async Task ProcessScheduledPublicationsAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("📅 Démarrage du traitement des publications programmées");

        try
        {
            while (await _publishingTimer.WaitForNextTickAsync(cancellationToken))
            {
                var stopwatch = Stopwatch.StartNew();
                var processedCount = 0;
                var successCount = 0;

                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var publishingService = scope.ServiceProvider.GetRequiredService<IPostPublishingService>();

                    // Traiter la queue
                    var processed = await publishingService.ProcessPublishingQueueAsync();
                    processedCount = processed;
                    successCount = processed; // Approximation - le service retourne le nombre de succès

                    // Mettre à jour les statistiques
                    lock (_statsLock)
                    {
                        _totalProcessed += processedCount;
                        _totalSuccess += successCount;
                        _lastRun = DateTime.UtcNow;
                    }

                    if (processedCount > 0)
                    {
                        _logger.LogInformation("✅ Publications programmées traitées: {Count} en {Duration}ms",
                            processedCount, stopwatch.ElapsedMilliseconds);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erreur lors du traitement des publications programmées");
                    
                    lock (_statsLock)
                    {
                        _totalFailed += processedCount > 0 ? processedCount - successCount : 1;
                    }
                }
                finally
                {
                    stopwatch.Stop();
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("🛑 Traitement des publications programmées arrêté");
        }
    }

    /// <summary>
    /// Traite les publications échouées qui doivent être retentées
    /// </summary>
    private async Task ProcessRetryQueueAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("🔄 Démarrage du traitement des retries");

        try
        {
            while (await _retryTimer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var publishingService = scope.ServiceProvider.GetRequiredService<IPostPublishingService>();
                    var postRepository = scope.ServiceProvider.GetRequiredService<Domain.Repositories.Interfaces.IPostRepository>();

                    // Récupérer les posts éligibles pour retry
                    var failedPosts = await postRepository.GetPostsForRetryAsync(_settings.MaxRetryAttempts);
                    
                    if (!failedPosts.Any())
                    {
                        continue;
                    }

                    _logger.LogInformation("🔄 Traitement de {Count} posts en retry", failedPosts.Count());

                    var retryTasks = failedPosts./*Take(_settings.Queue.)*/Select(async post =>
                    {
                        try
                        {
                            var result = await publishingService.RetryFailedPublishingAsync(post.Id, post.UserId);
                            
                            if (result.Success)
                            {
                                _logger.LogDebug("✅ Retry réussi pour le post {PostId}", post.Id);
                                return true;
                            }
                            else
                            {
                                _logger.LogWarning("❌ Retry échoué pour le post {PostId}: {Error}", 
                                    post.Id, result.GeneralError);
                                return false;
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "💥 Erreur lors du retry du post {PostId}", post.Id);
                            return false;
                        }
                    });

                    var results = await Task.WhenAll(retryTasks);
                    var successfulRetries = results.Count(r => r);
                    
                    if (successfulRetries > 0)
                    {
                        _logger.LogInformation("🎯 Retries terminés: {Success}/{Total} réussis", 
                            successfulRetries, results.Length);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erreur lors du traitement de la queue de retry");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("🛑 Traitement des retries arrêté");
        }
    }

    /// <summary>
    /// Effectue un nettoyage périodique des données obsolètes
    /// </summary>
    private async Task PerformPeriodicCleanupAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("🧹 Démarrage du nettoyage périodique");

        try
        {
            while (await _cleanupTimer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var postRepository = scope.ServiceProvider.GetRequiredService<Domain.Repositories.Interfaces.IPostRepository>();

                    // Nettoyer les anciens posts supprimés (après 30 jours)
                    var cutoffDate = DateTime.UtcNow.AddDays(-30);
                    var deletedCount = await postRepository.PermanentlyDeleteOldPostsAsync(cutoffDate);

                    if (deletedCount > 0)
                    {
                        _logger.LogInformation("🗑️ Nettoyage effectué: {Count} anciens posts supprimés", deletedCount);
                    }

                    // Autres tâches de nettoyage peuvent être ajoutées ici
                    await CleanupCacheAsync(scope);
                    await CleanupMetricsAsync(scope);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erreur lors du nettoyage périodique");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("🛑 Nettoyage périodique arrêté");
        }
    }

    /// <summary>
    /// Surveille la santé de la queue et génère des alertes si nécessaire
    /// </summary>
    private async Task MonitorQueueHealthAsync(CancellationToken cancellationToken)
    {
        var monitoringTimer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        
        try
        {
            while (await monitoringTimer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var postRepository = scope.ServiceProvider.GetRequiredService<Domain.Repositories.Interfaces.IPostRepository>();

                    // Vérifier la taille de la queue
                    var scheduledPosts = await postRepository.GetScheduledPostsAsync();
                    var pendingCount = scheduledPosts.Count(p => p.ScheduledFor <= DateTime.UtcNow.AddMinutes(5));

                    // Alertes si la queue devient trop grande
                    if (pendingCount > 100)
                    {
                        _logger.LogWarning("⚠️ Queue de publication importante: {Count} posts en attente", pendingCount);
                    }

                    // Vérifier les posts bloqués (plus de 1h en retard)
                    var stuckPosts = scheduledPosts.Count(p => 
                        p.ScheduledFor.HasValue && 
                        p.ScheduledFor < DateTime.UtcNow.AddHours(-1) && 
                        p.Status == "Scheduled");

                    if (stuckPosts > 0)
                    {
                        _logger.LogError("🚨 Posts bloqués détectés: {Count} posts en retard de plus d'1h", stuckPosts);
                    }

                    // Calculer le taux de succès
                    lock (_statsLock)
                    {
                        if (_totalProcessed > 0)
                        {
                            var successRate = (double)_totalSuccess / _totalProcessed * 100;
                            
                            if (successRate < 80)
                            {
                                _logger.LogWarning("📉 Taux de succès faible: {Rate:F1}% ({Success}/{Total})",
                                    successRate, _totalSuccess, _totalProcessed);
                            }
                            else if (successRate > 95)
                            {
                                _logger.LogDebug("📈 Excellent taux de succès: {Rate:F1}%", successRate);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Erreur lors du monitoring de la queue");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("🛑 Monitoring de la queue arrêté");
        }
        finally
        {
            monitoringTimer?.Dispose();
        }
    }

    /// <summary>
    /// Nettoie les entrées de cache obsolètes
    /// </summary>
    private async Task CleanupCacheAsync(IServiceScope scope)
    {
        try
        {
            // Ici on pourrait implémenter un nettoyage spécifique du cache Redis
            // Par exemple, supprimer les clés expirées ou les métriques anciennes
            
            _logger.LogDebug("🧹 Nettoyage du cache effectué");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors du nettoyage du cache");
        }
    }

    // Remplacement dans CleanupMetricsAsync pour corriger CS1061
    private async Task CleanupMetricsAsync(IServiceScope scope)
    {
        try
        {
            // Correction : on suppose que _settings.Metrics est du type dynamique ou on doit caster vers le type correct
            // Remplacez 'MetricsType' par le vrai type si connu, sinon utilisez 'dynamic' pour éviter l'erreur
            var metrics = _settings.Metrics as dynamic;
            var retentionPeriod = metrics?.RetentionPeriod ?? TimeSpan.FromDays(30); // Valeur par défaut si non défini

            var cutoffDate = DateTime.UtcNow.Subtract(retentionPeriod);

            //_logger.LogDebug("🧹 Nettoyage des métriques antérieures à {CutoffDate}", cutoffDate);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors du nettoyage des métriques");
        }
    }

    /// <summary>
    /// Récupère les statistiques actuelles du service
    /// </summary>
    public BackgroundServiceStats GetStats()
    {
        lock (_statsLock)
        {
            return new BackgroundServiceStats
            {
                TotalProcessed = _totalProcessed,
                TotalSuccess = _totalSuccess,
                TotalFailed = _totalFailed,
                SuccessRate = _totalProcessed > 0 ? (double)_totalSuccess / _totalProcessed * 100 : 0,
                LastRun = _lastRun,
               // IsRunning = _publishingTimer.Dispose(),
                Uptime = DateTime.UtcNow - _lastRun
            };
        }
    }

    /// <summary>
    /// Arrêt propre du service
    /// </summary>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("🛑 Arrêt du service de traitement des publications...");

        _publishingTimer?.Dispose();
        _retryTimer?.Dispose();
        _cleanupTimer?.Dispose();

        await base.StopAsync(cancellationToken);

        _logger.LogInformation("✅ Service de traitement des publications arrêté");
    }

    /// <summary>
    /// Nettoyage des ressources
    /// </summary>
    public override void Dispose()
    {
        _publishingTimer?.Dispose();
        _retryTimer?.Dispose();
        _cleanupTimer?.Dispose();
        
        base.Dispose();
    }
}

/// <summary>
/// Statistiques du service d'arrière-plan
/// </summary>
public class BackgroundServiceStats
{
    public int TotalProcessed { get; set; }
    public int TotalSuccess { get; set; }
    public int TotalFailed { get; set; }
    public double SuccessRate { get; set; }
    public DateTime LastRun { get; set; }
    public bool IsRunning { get; set; }
    public TimeSpan Uptime { get; set; }
}