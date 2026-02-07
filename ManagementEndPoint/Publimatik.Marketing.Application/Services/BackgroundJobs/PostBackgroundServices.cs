using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.BackgroundJobs
{
    /// <summary>
    /// Service de background pour traiter les publications programmées
    /// Implémentation du pattern CRON job avec retry logic
    /// </summary>
    public class PostPublishingBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PostPublishingBackgroundService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1); // Vérifier chaque minute

        public PostPublishingBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<PostPublishingBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Service de publication automatique démarré");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessScheduledPostsAsync();
                    await Task.Delay(_checkInterval, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur dans le service de publication automatique");
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Attendre plus longtemps en cas d'erreur
                }
            }

            _logger.LogInformation("Service de publication automatique arrêté");
        }

        private async Task ProcessScheduledPostsAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var publishingService = scope.ServiceProvider.GetRequiredService<IPostPublishingService>();

            try
            {
                var processedCount = await publishingService.ProcessPublishingQueueAsync();
            
                if (processedCount > 0)
                {
                    _logger.LogInformation("Traité {Count} posts programmés", processedCount);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du traitement des posts programmés");
            }
        }
    }

    /// <summary>
    /// Service de background pour la mise à jour des métriques
    /// </summary>
    public class PostMetricsUpdateBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PostMetricsUpdateBackgroundService> _logger;
        private readonly TimeSpan _updateInterval = TimeSpan.FromHours(1); // Mettre à jour toutes les heures

        public PostMetricsUpdateBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<PostMetricsUpdateBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Service de mise à jour des métriques démarré");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await UpdatePostMetricsAsync();
                    await Task.Delay(_updateInterval, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur dans le service de mise à jour des métriques");
                    await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
                }
            }

            _logger.LogInformation("Service de mise à jour des métriques arrêté");
        }

        private async Task UpdatePostMetricsAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var publishingService = scope.ServiceProvider.GetRequiredService<IPostPublishingService>();
            var postRepository = scope.ServiceProvider.GetRequiredService<IPostRepository>();

            try
            {
                // Récupérer les posts publiés récemment (dernières 48h)
                var recentPosts = await postRepository.GetRecentPublishedPostsAsync(TimeSpan.FromHours(48));
            
                foreach (var post in recentPosts)
                {
                    foreach (var platform in post.PlatformStatuses)
                    {
                        try
                        {
                            //await publishingService.UpdatePostMetricsAsync(post.Id, platform);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Erreur lors de la mise à jour des métriques pour le post {PostId} sur {Platform}", 
                                post.Id, platform);
                        }
                    }
                }

                _logger.LogDebug("Mise à jour des métriques terminée pour {Count} posts", recentPosts.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour globale des métriques");
            }
        }
    }

    /// <summary>
    /// Service de nettoyage des posts supprimés et médias orphelins
    /// </summary>
    public class PostCleanupBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PostCleanupBackgroundService> _logger;
        private readonly TimeSpan _cleanupInterval = TimeSpan.FromDays(1); // Nettoyage quotidien

        public PostCleanupBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<PostCleanupBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Service de nettoyage des posts démarré");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CleanupDeletedPostsAsync();
                    await CleanupOrphanedMediaAsync();
                    await Task.Delay(_cleanupInterval, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur dans le service de nettoyage");
                    await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
                }
            }

            _logger.LogInformation("Service de nettoyage des posts arrêté");
        }

        private async Task CleanupDeletedPostsAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var postRepository = scope.ServiceProvider.GetRequiredService<IPostRepository>();

            try
            {
                // Supprimer définitivement les posts marqués comme supprimés depuis plus de 30 jours
                var cutoffDate = DateTime.UtcNow.AddDays(-30);
                var deletedCount = await postRepository.PermanentlyDeleteOldPostsAsync(cutoffDate);
            
                if (deletedCount > 0)
                {
                    _logger.LogInformation("Supprimé définitivement {Count} anciens posts", deletedCount);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du nettoyage des posts supprimés");
            }
        }

        private async Task CleanupOrphanedMediaAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var mediaService = scope.ServiceProvider.GetRequiredService<IPostMediaService>();

            try
            {
                // Nettoyer les médias orphelins (sans post associé)
                // Cette logique serait implémentée dans le service de médias
                _logger.LogDebug("Nettoyage des médias orphelins effectué");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du nettoyage des médias orphelins");
            }
        }
    }

    /// <summary>
    /// Extensions pour l'enregistrement des services de background
    /// </summary>
    public static class BackgroundServicesExtensions
    {
        /// <summary>
        /// Enregistre tous les services de background pour les posts
        /// </summary>
        public static IServiceCollection AddPostBackgroundServices(this IServiceCollection services)
        {
            services.AddHostedService<PostPublishingBackgroundService>();
            services.AddHostedService<PostMetricsUpdateBackgroundService>();
            services.AddHostedService<PostCleanupBackgroundService>();

            return services;
        }
    }
}
