using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using Publimatik.GestionMarketing.Api.Filters;
using Publimatik.GestionMarketing.Api.Validators;
using System.Reflection;

namespace Publimatik.GestionMarketing.Api.Extensions;

/// <summary>
/// Extensions pour configurer les services de l'API
/// </summary>
public static class ApiServiceExtensions
{
    // Optimisation : champs readonly pour les collections réutilisées
    private static readonly string[] DefaultAllowedOrigins = ["https://localhost:3000", "https://publimatik.com"];
    private static readonly string[] AllowedHeaders = ["Content-Type", "Authorization", "X-Requested-With"];
    private static readonly string[] AllowedMethods = ["GET", "POST", "PUT", "DELETE"];
    /// <summary>
    /// Configure les validateurs FluentValidation
    /// </summary>
    public static IServiceCollection AddFluentValidation(this IServiceCollection services)
    {
        // Enregistrer les validateurs automatiquement
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        
        // Configuration MVC pour utiliser FluentValidation
        services.Configure<MvcOptions>(options =>
        {
            // Désactiver la validation automatique des DataAnnotations si nécessaire
            // options.ModelValidatorProviders.Clear();
        });

        return services;
    }

    /// <summary>
    /// Configure les filtres de sécurité
    /// </summary>
    public static IServiceCollection AddSecurityFilters(this IServiceCollection services)
    {
        services.AddScoped<ValidateModelAttribute>();
        services.AddScoped<AuditLogAttribute>();
        services.AddScoped<SecureExceptionFilterAttribute>();

        return services;
    }

    /// <summary>
    /// Configure les options MVC avec filtres globaux
    /// </summary>
    public static IServiceCollection AddSecureMvc(this IServiceCollection services)
    {
        services.Configure<MvcOptions>(options =>
        {
            // Filtres globaux de sécurité
            options.Filters.Add<SecureExceptionFilterAttribute>();
            options.Filters.Add<AuditLogAttribute>();
            
            // Filtre de validation de modèle pour les actions spécifiques
            options.Filters.Add<ValidateModelAttribute>();
        });

        return services;
    }

    /// <summary>
    /// Configure Swagger avec sécurité intégrée (ne fait rien si déjà configuré)
    /// </summary>
    public static IServiceCollection AddSecureSwagger(this IServiceCollection services)
    {
        // Cette méthode est maintenant optionnelle car Swagger est déjà configuré dans Program.cs
        // Elle ne fait rien pour éviter les conflits de clés
        return services;
    }

    /// <summary>
    /// Configure la sécurité CORS
    /// </summary>
    public static IServiceCollection AddSecureCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("SecurePolicy", builder =>
            {
                var allowedOrigins = configuration.GetSection("CorsSettings:AllowedOrigins").Get<string[]>() 
                                  ?? DefaultAllowedOrigins;

                builder
                    .WithOrigins(allowedOrigins)
                    .WithHeaders(AllowedHeaders)
                    .WithMethods(AllowedMethods)
                    .AllowCredentials()
                    .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
            });

            // Politique restrictive par défaut
            options.DefaultPolicyName = "SecurePolicy";
        });

        return services;
    }

    /// <summary>
    /// Configure la compression des réponses
    /// </summary>
    public static IServiceCollection AddSecureCompression(this IServiceCollection services)
    {
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
            options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
        });

        services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(options =>
        {
            options.Level = System.IO.Compression.CompressionLevel.Optimal;
        });

        services.Configure<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProviderOptions>(options =>
        {
            options.Level = System.IO.Compression.CompressionLevel.SmallestSize;
        });

        return services;
    }

    /// <summary>
    /// Configure les options de sérialisation JSON sécurisées
    /// </summary>
    public static IServiceCollection AddSecureJsonOptions(this IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            options.SerializerOptions.WriteIndented = false;
            options.SerializerOptions.AllowTrailingCommas = false;
            options.SerializerOptions.PropertyNameCaseInsensitive = true;
            options.SerializerOptions.MaxDepth = 10; // Limite de profondeur pour éviter les attaques
        });

        return services;
    }

    /// <summary>
    /// Configure tous les services de l'API de manière sécurisée
    /// </summary>
    public static IServiceCollection AddSecureApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFluentValidation()
                .AddSecurityFilters()
                .AddSecureMvc()
                // .AddSecureSwagger() // Désactivé temporairement - Swagger déjà configuré dans Program.cs
                .AddSecureCors(configuration)
                .AddSecureCompression()
                .AddSecureJsonOptions();

        return services;
    }

    /// <summary>
    /// Configure le logging structuré
    /// </summary>
    public static IServiceCollection AddStructuredLogging(this IServiceCollection services)
    {
        services.AddLogging(builder =>
        {
            builder.AddConsole()
                   .AddDebug()
                   .AddEventSourceLogger();

            // Configuration pour différents environnements
            builder.Services.Configure<LoggerFilterOptions>(options =>
            {
                // Logs minimum en production
                options.MinLevel = LogLevel.Information;
                
                // Logs détaillés pour l'authentification
                options.Rules.Add(new LoggerFilterRule(
                    "Microsoft", 
                    "Publimatik.GestionMarketing.Api.Controllers.AuthController", 
                    LogLevel.Debug, 
                    null));
            });
        });

        return services;
    }
}
