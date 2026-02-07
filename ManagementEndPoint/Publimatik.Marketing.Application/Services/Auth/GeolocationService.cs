using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces.Auth;
using System.Net;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services.Auth;

/// <summary>
/// Service de géolocalisation basé sur l'adresse IP
/// </summary>
public class GeolocationService : IGeolocationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GeolocationService> _logger;

    public GeolocationService(HttpClient httpClient, ILogger<GeolocationService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        
        // Configuration du client HTTP
        _httpClient.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<LocationInfo> GetLocationFromIpAsync(string ipAddress)
    {
        try
        {
            // Vérifier les adresses IP locales ou invalides
            if (IsLocalOrInvalidIp(ipAddress))
            {
                return new LocationInfo("", "", "Réseau local", true, "Réseau local");
            }

            // Validation de l'adresse IP
            if (!IPAddress.TryParse(ipAddress, out var parsedIp))
            {
                _logger.LogWarning("Adresse IP invalide fournie: {IpAddress}", ipAddress);
                return new LocationInfo("", "", "Adresse IP invalide", true, "Adresse IP invalide");
            }

            // Pour IPv6 link-local ou autres adresses spéciales
            if (parsedIp.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            {
                if (ipAddress.StartsWith("fe80:") || ipAddress.StartsWith("::"))
                {
                    return new LocationInfo("", "", "Réseau local (IPv6)", true, "Réseau local (IPv6)");
                }
            }

            // Utiliser un service de géolocalisation gratuit (ip-api.com)
            // Note: En production, considérez un service payant pour de meilleures performances
            var response = await _httpClient.GetAsync($"http://ip-api.com/json/{ipAddress}?fields=status,country,regionName,city");

            if (response.IsSuccessStatusCode)
            {
                var jsonContent = await response.Content.ReadAsStringAsync();
                using var document = JsonDocument.Parse(jsonContent);
                var root = document.RootElement;

                if (root.TryGetProperty("status", out var status) && status.GetString() == "success")
                {
                    var country = root.TryGetProperty("country", out var countryProp) ? countryProp.GetString() ?? "" : "";
                    var region = root.TryGetProperty("regionName", out var regionProp) ? regionProp.GetString() ?? "" : "";
                    var city = root.TryGetProperty("city", out var cityProp) ? cityProp.GetString() ?? "" : "";

                    // Construire la localisation d'affichage
                    var displayParts = new List<string>();
                    if (!string.IsNullOrEmpty(city)) displayParts.Add(city);
                    if (!string.IsNullOrEmpty(region) && region != city) displayParts.Add(region);
                    if (!string.IsNullOrEmpty(country)) displayParts.Add(country);

                    var display = displayParts.Count > 0 ? string.Join(", ", displayParts) : "Emplacement inconnu";

                    _logger.LogDebug("Localisation trouvée pour {IpAddress}: {Location}", ipAddress, display);
                    
                    return new LocationInfo(country, region, city, false, display);
                }
            }

            _logger.LogWarning("Impossible de déterminer la localisation pour {IpAddress}", ipAddress);
            return new LocationInfo("", "", "", false, "Emplacement inconnu");
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Timeout lors de la récupération de la géolocalisation pour {IpAddress}", ipAddress);
            return new LocationInfo("", "", "", false, "Emplacement indisponible (timeout)");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Erreur HTTP lors de la géolocalisation pour {IpAddress}", ipAddress);
            return new LocationInfo("", "", "", false, "Emplacement indisponible");
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Erreur de parsing JSON lors de la géolocalisation pour {IpAddress}", ipAddress);
            return new LocationInfo("", "", "", false, "Emplacement indisponible");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur inattendue lors de la géolocalisation pour {IpAddress}", ipAddress);
            return new LocationInfo("", "", "", false, "Emplacement indisponible");
        }
    }

    /// <summary>
    /// Vérifie si l'adresse IP est locale ou invalide
    /// </summary>
    private bool IsLocalOrInvalidIp(string ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
            return true;

        // Adresses IPv4 locales
        if (ipAddress == "127.0.0.1" ||
            ipAddress.StartsWith("192.168.") ||
            ipAddress.StartsWith("10.") ||
            IsPrivateRange172(ipAddress))
        {
            return true;
        }

        // Adresses IPv6 locales
        if (ipAddress == "::1" ||
            ipAddress.StartsWith("fe80:") ||
            ipAddress.StartsWith("::"))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Vérifie si l'adresse IP est dans la plage privée 172.16.0.0/12
    /// </summary>
    private bool IsPrivateRange172(string ipAddress)
    {
        if (!ipAddress.StartsWith("172."))
            return false;

        var parts = ipAddress.Split('.');
        if (parts.Length < 2 || !int.TryParse(parts[1], out var secondOctet))
            return false;

        return secondOctet >= 16 && secondOctet <= 31;
    }
}
