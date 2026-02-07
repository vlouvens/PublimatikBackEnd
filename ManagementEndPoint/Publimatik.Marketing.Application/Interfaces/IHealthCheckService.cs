using Publimatik.Marketing.Application.DTOs.Health;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface pour les services de vérification de santé
/// </summary>
public interface IHealthCheckService
{
    /// <summary>
    /// Obtient l'état de santé basique du système
    /// </summary>
    Task<BasicHealthDto> GetBasicHealthAsync();

    /// <summary>
    /// Obtient l'état de santé détaillé du système
    /// </summary>
    Task<DetailedHealthDto> GetDetailedHealthAsync();

    /// <summary>
    /// Obtient l'état de santé de la base de données
    /// </summary>
    Task<DatabaseHealthDto> GetDatabaseHealthAsync();

    /// <summary>
    /// Obtient l'état de santé du cache
    /// </summary>
    Task<CacheHealthDto> GetCacheHealthAsync();

    /// <summary>
    /// Obtient l'état de santé des services externes
    /// </summary>
    Task<ExternalServicesHealthDto> GetExternalServicesHealthAsync();

    /// <summary>
    /// Obtient l'état des services d'arrière-plan
    /// </summary>
    Task<BackgroundServicesStatusDto> GetBackgroundServicesStatusAsync();

    /// <summary>
    /// Obtient la connectivité réseau
    /// </summary>
    Task<NetworkConnectivityDto> GetNetworkConnectivityAsync();

    /// <summary>
    /// Obtient le diagnostic système complet
    /// </summary>
    Task<FullSystemDiagnosticDto> GetFullSystemDiagnosticAsync();
}
