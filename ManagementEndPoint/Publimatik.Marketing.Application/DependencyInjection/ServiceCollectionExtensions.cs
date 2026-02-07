using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Interfaces.Audit;
using Publimatik.Marketing.Application.Interfaces.Auth;
using Publimatik.Marketing.Application.Interfaces.Plateform;
using Publimatik.Marketing.Application.Interfaces.Security;
using Publimatik.Marketing.Application.Services;
using Publimatik.Marketing.Application.Services.Audit;
using Publimatik.Marketing.Application.Services.Auth;
using Publimatik.Marketing.Application.Services.EmailService;
using Publimatik.Marketing.Application.Services.Plateform;
using Publimatik.Marketing.Application.Services.Security;
using Publimatik.Marketing.Application.Services.Subscription;
using Publimatik.Marketing.Domain.Interfaces.Security; // ✅ ITokenRevocationStore depuis Domain
using Publimatik.Marketing.Infrastructure.Services;
using System.Reflection;
// using Publimatik.Marketing.Infrastructure.Security; // déplacé vers Application.Services.Auth

namespace Publimatik.Marketing.Application.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            // MediatR pour CQRS patterns
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

            // AutoMapper pour mapping DTOs/Entities
            services.AddAutoMapper(Assembly.GetExecutingAssembly());

            // Validation et mapping
            //services.AddAutoMapper(typeof(ServiceCollectionExtensions).Assembly);

            // Logging et monitoring
            services.AddLogging();

            // HTTP clients pour APIs externes
            services.AddHttpClient();

            // Background services
            services.AddHostedService<BackgroundPublishingService>();

            // Autres services applicatifs
            services.AddScoped<Application.Interfaces.IRetryPolicyService, Application.Services.RetryPolicyService>();
            // Correction : enregistrer explicitement IRateLimitService pour BackgroundPublishingService
            services.AddScoped<Publimatik.Marketing.Application.Interfaces.IRateLimitService, Publimatik.Marketing.Application.Services.RateLimitService>();

            // Services de fonctionnalités
            services.AddScoped<IPlanFeatureService, PlanFeatureService>();
            services.AddScoped<IFeatureAccessService, FeatureAccessService>();
            services.AddScoped<IPlateformService, PlateformService>();

            // TOUS LES SERVICES MÉTIER
            services.AddScoped<IAuthService, AuthService>(); // Temporairement commenté pour résoudre les dépendances
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IPostService, PostServiceOrchestrator>();
            services.AddScoped<ISocialMediaService, SocialMediaService>();
            services.AddScoped<ICalendarService, CalendarService>();
            services.AddScoped<IContentIdeaService, ContentIdeaService>();
            services.AddScoped<IAsyncMediaUploadService, AsyncMediaUploadService>();
            services.AddScoped<ISuperAdminService, SuperAdminService>();
            services.AddScoped<IAuditLogService, AuditLogService>();
            services.AddScoped<IAuditService, AuditService>();
            // NEW SERVICES - ARCHITECTURE COMPLETE
            services.AddScoped<IIntegrationService, IntegrationService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IAnalyticsService, AnalyticsService>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<IWebhookService, WebhookService>();
            services.AddScoped<ITemplateService, TemplateService>();
            services.AddScoped<IBackupService, BackupService>();
            services.AddScoped<ISettingsService, SettingsService>();
            services.AddScoped<IAppSettingsService, AppSettingsService>();
            services.AddScoped<IHealthService, HealthService>();
            services.AddScoped<IEmailService, EmailService>();

            // HEALTH AND MONITORING SERVICES
            services.AddScoped<IHealthCheckService, HealthCheckService>();
            services.AddScoped<IMonitoringService, MonitoringService>();

            // ✅ AJOUT DU BACKGROUND PUBLISHING SERVICE
            services.AddScoped<IBackgroundPublishingService, BackgroundPublishingService>();
            
            // Enregistrer le service comme HostedService pour qu'il démarre automatiquement
            services.AddHostedService<BackgroundPublishingService>();

            // SERVICES MULTILINGUES ET PROFILS
            services.AddScoped<Publimatik.Marketing.Application.Interfaces.Multilingual.II18nService, Publimatik.Marketing.Application.Services.Multilingual.I18nService>();
            services.AddScoped<Publimatik.Marketing.Application.Interfaces.Multilingual.ISupportedLanguageService, Publimatik.Marketing.Application.Services.Multilingual.SupportedLanguageService>();

            // Advanced Services
            services.AddScoped<ISocialMediaPublisher, EnhancedSocialMediaPublisher>();
            //Auth
            services.AddScoped<IPasswordHashingService, PasswordHashingService>();
            services.AddScoped<IJwtTokenService, JwtTokenService>();
            services.AddScoped<IRefreshTokenService, RefreshTokenService>();
            services.AddScoped<IUserSessionService, UserSessionService>();
            services.AddScoped<IUserSecurityService, UserSecurityService>();
            services.AddScoped<IVerificationTokenService, VerificationTokenService>();
            services.AddScoped<IRateLimitingService, RateLimitingService>();
            
            // ✅ Configuration Token Revocation Store selon Clean Architecture
            services.AddScoped<Domain.Interfaces.Security.ITokenRevocationStore>(sp =>
            {
                var configuration = sp.GetRequiredService<IConfiguration>();
                var mode = configuration["Auth:RevocationStore:Mode"]?.ToLowerInvariant();
                
                if (mode == "inmemory")
                {
                    return new InMemoryTokenRevocationStore();
                }
                
                // Mode Entity Framework par défaut (via reflexion pour éviter dépendance circulaire)
                var context = sp.GetRequiredService<Publimatik.Marketing.Infrastructure.Data.PublimatikDbContext>();
                
                var efStoreType = Type.GetType("Publimatik.Marketing.Infrastructure.Stores.EfTokenRevocationStore, Publimatik.Marketing.Infrastructure");
                if (efStoreType != null)
                {
                    // Créer le logger avec le bon type générique
                    var loggerType = typeof(ILogger<>).MakeGenericType(efStoreType);
                    var logger = sp.GetRequiredService(loggerType);
                    
                    return (Domain.Interfaces.Security.ITokenRevocationStore)Activator.CreateInstance(efStoreType, context, logger)!;
                }
                
                // Fallback vers InMemory si Infrastructure indisponible
                return new InMemoryTokenRevocationStore();
            });
        

            return services;
        }

        public static IServiceCollection AddAdvancedServices(this IServiceCollection services)
        {
            // Services avancés (optionnels) - simplifiés pour le moment
            return services;
        }

        public static IApplicationBuilder UseInfrastructureMiddleware(this IApplicationBuilder app)
        {
            // Middlewares de base seulement
            return app;
        }
    }
}
