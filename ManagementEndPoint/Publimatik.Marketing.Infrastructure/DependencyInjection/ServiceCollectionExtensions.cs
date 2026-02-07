using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Repositories.Implementations;
using Microsoft.AspNetCore.Builder;

namespace Publimatik.Marketing.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database configuration
        services.AddDbContext<PublimatikDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            
            if (string.IsNullOrEmpty(connectionString))
            {
                // Configuration par défaut avec SQLite
                options.UseSqlite("Data Source=publimatik.db");
            }
            else if (connectionString.Contains("Host=") || connectionString.Contains("Server="))
            {
                // PostgreSQL
                options.UseNpgsql(connectionString);
            }
            else
            {
                // SQLite par défaut
                options.UseSqlite(connectionString);
            }

            options.EnableSensitiveDataLogging(false);
            options.EnableServiceProviderCaching();
        });

        // Repository pattern
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPostRepository, PostRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<ISubscriptionHistoryRepository, SubscriptionHistoryRepository>();
        services.AddScoped<IPromotionRepository, PromotionRepository>();
        services.AddScoped<IPromoCodeRepository, PromoCodeRepository>();
        services.AddScoped<ISocialMediaAccountRepository, SocialMediaAccountRepository>();
        services.AddScoped<IPublishingJobQueueRepository, PublishingJobQueueRepository>();
        services.AddScoped<ISocialMediaPublishLogRepository, SocialMediaPublishLogRepository>();
        services.AddScoped<IPlanFeatureRepository, PlanFeatureRepository>();
        services.AddScoped<IFeatureUsageRepository, FeatureUsageRepository>();
        services.AddScoped<IMediaUploadRepository, MediaUploadRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IPostMediaRepository, PostMediaRepository>();
        services.AddScoped<IPostPlatformStatusRepository, PostPlatformStatusRepository>();
        services.AddScoped<ITrialRepository, TrialRepository>();
        services.AddScoped<IPlatformRepository, PlatformRepository>();
        services.AddScoped<ISubscriptionPlanRepository, SubscriptionPlanRepository>();
        services.AddScoped<IFeatureRepository, FeatureRepository> ();

        // === NOUVEAUX REPOSITORIES POUR L'ARCHITECTURE DDD ===

        // Repositories pour les nouveaux services
        services.AddScoped<IContentIdeaRepository, ContentIdeaRepository>();
        services.AddScoped<IGlobalSettingRepository, GlobalSettingRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IWebhookRepository, WebhookRepository>();
        services.AddScoped<ITemplateRepository, TemplateRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IIntegrationRepository, IntegrationRepository>();
        services.AddScoped<IBackupRepository, BackupRepository>();
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();

        // === REPOSITORIES MULTILINGUAUX ===
        services.AddScoped<II18nRepository, I18nRepository>();
        services.AddScoped<ISupportedLanguageRepository, SupportedLanguageRepository>();

        // Cache Configuration avec fallback
        services.AddMemoryCache();
        
        // Configuration du cache distribué avec fallback sécurisé
        services.AddDistributedMemoryCache(); // Fallback par défaut
        
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection) && 
            redisConnection != "localhost:6379" && 
            !redisConnection.StartsWith("localhost"))
        {
            try
            {
                // Note: Redis extension will be added via NuGet package if needed
                // For now, use distributed memory cache as fallback
                // services.AddStackExchangeRedisCache(options => {
                //     options.Configuration = redisConnection;
                //     options.InstanceName = "PublimatikCache";
                // });
            }
            catch
            {
                // Continue with distributed memory cache
            }
        }

        // Advanced monitoring et metrics (optionnel)
        try 
        {
            services.AddAdvancedMonitoring(configuration);
        }
        catch
        {
            // Monitoring optionnel, continue si erreur
        }

        return services;
    }
}