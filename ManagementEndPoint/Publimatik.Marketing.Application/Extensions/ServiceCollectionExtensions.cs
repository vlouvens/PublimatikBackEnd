using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Interfaces.Auth;
using Publimatik.Marketing.Application.Interfaces.Security;
using Publimatik.Marketing.Application.Interfaces.Validation;
using Publimatik.Marketing.Application.Services;
using Publimatik.Marketing.Application.Services.Auth;
using Publimatik.Marketing.Application.Services.BackgroundJobs;
using Publimatik.Marketing.Application.Services.Security;
using Publimatik.Marketing.Application.Services.Validation;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Application.Services.Posts.Implementations;

namespace Publimatik.Marketing.Application.Extensions;

/// <summary>
/// Extensions pour configurer l'injection de dépendances de tous les services d'application
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Ajoute tous les services d'authentification et de sécurité au conteneur DI
    /// </summary>
    /// <param name="services">Collection de services</param>
    /// <returns>Collection de services pour chaînage</returns>
    public static IServiceCollection AddAuthenticationServices(this IServiceCollection services)
    {
        // Services de sécurité de base
        services.AddScoped<IPasswordHashingService, PasswordHashingService>();
        services.AddScoped<IUserSecurityService, UserSecurityService>();
        services.AddScoped<IUserValidationService, UserValidationService>();

        // Services d'authentification
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IVerificationTokenService, VerificationTokenService>();
        
        // Services de session et sécurité
        services.AddScoped<IUserSessionService, UserSessionService>();
        services.AddScoped<IRateLimitingService, RateLimitingService>();
        services.AddScoped<IGeolocationService, GeolocationService>();

        return services;
    }

    /// <summary>
    /// Enregistre tous les services d'application pour la gestion des posts
    /// </summary>
    public static IServiceCollection AddPostManagementServices(
        this IServiceCollection services)
    {
        // Services principaux de posts
        services.AddScoped<IPostService, PostServiceOrchestrator>();
        services.AddScoped<IPostPublishingService, PostPublishingService>();
        services.AddScoped<IPostMediaService, PostMediaService>();
        services.AddScoped<ISubscriptionLimitService, SubscriptionLimitService>();
        
        // ✅ FIX: Services de validation des posts
        services.AddScoped<IPostValidationService, PostValidationService>();
        services.AddScoped<IPostSecurityService, PostSecurityService>();
        services.AddScoped<IPostWorkflowService, PostWorkflowService>();
        services.AddScoped<IPostQueryService, PostQueryService>();
        services.AddScoped<IPostCommandService, PostCommandService>();
        
        // Note: ISocialMediaService temporairement désactivé en raison de DTOs manquants
         services.AddScoped<ISocialMediaService, SocialMediaService>();

        // Services de background
        services.AddPostBackgroundServices();

        return services;
    }

    /// <summary>
    /// Configure le client HTTP pour le service de géolocalisation
    /// </summary>
    /// <param name="services">Collection de services</param>
    /// <returns>Collection de services pour chaînage</returns>
    public static IServiceCollection AddGeolocationHttpClient(this IServiceCollection services)
    {
        services.AddHttpClient<IGeolocationService, GeolocationService>(client =>
        {
            client.BaseAddress = new Uri("http://ip-api.com/");
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.Add("User-Agent", "PublimatikApp/1.0");
        });

        return services;
    }

    /// <summary>
    /// Ajoute tous les services nécessaires pour l'authentification complète
    /// </summary>
    /// <param name="services">Collection de services</param>
    /// <returns>Collection de services pour chaînage</returns>
    public static IServiceCollection AddCompleteAuthenticationStack(this IServiceCollection services)
    {
        services.AddAuthenticationServices();
        services.AddGeolocationHttpClient();
        services.AddPostManagementServices();
        
        return services;
    }
}
