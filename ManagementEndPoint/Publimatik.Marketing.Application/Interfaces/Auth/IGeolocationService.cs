namespace Publimatik.Marketing.Application.Interfaces.Auth;

/// <summary>
/// Interface pour la géolocalisation IP
/// </summary>
public interface IGeolocationService
{
    /// <summary>
    /// Obtient les informations de localisation à partir d'une adresse IP
    /// </summary>
    Task<LocationInfo> GetLocationFromIpAsync(string ipAddress);
}

/// <summary>
/// Informations de localisation
/// </summary>
public record LocationInfo(
    string Country,
    string Region,
    string City,
    bool IsLocal,
    string Display
);
