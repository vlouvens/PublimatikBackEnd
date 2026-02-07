using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Publimatik.Marketing.Infrastructure.DependencyInjection;

/// <summary>
/// Service metrics collector pour Prometheus et autres systèmes de monitoring
/// </summary>
public static partial class AdvancedServicesExtensions
{
    public static IServiceCollection AddAdvancedMonitoring(this IServiceCollection services, IConfiguration configuration)
    {
        // Cache Configuration (optionnel)
        try
        {
            var redisConnection = configuration.GetConnectionString("Redis");
            if (!string.IsNullOrEmpty(redisConnection))
            {
                // Redis si configuré - commenté temporairement
                // services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
                services.AddMemoryCache(); // Fallback vers mémoire
            }
            else
            {
                services.AddMemoryCache();
            }
        }
        catch
        {
            services.AddMemoryCache(); // Fallback sûr
        }

         

        return services;
    }
}