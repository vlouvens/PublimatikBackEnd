namespace Publimatik.Marketing.Domain.Enums;

/// <summary>
/// Énumération des plateformes de réseaux sociaux supportées
/// </summary>
public enum Platform
{
    /// <summary>
    /// Facebook - Plateforme de réseau social
    /// </summary>
    Facebook = 1,

    /// <summary>
    /// Instagram - Plateforme de partage de photos et vidéos
    /// </summary>
    Instagram = 2,

    /// <summary>
    /// LinkedIn - Réseau social professionnel
    /// </summary>
    LinkedIn = 3,

    /// <summary>
    /// Twitter/X - Plateforme de microblogging
    /// </summary>
    Twitter = 4,

    /// <summary>
    /// TikTok - Plateforme de vidéos courtes
    /// </summary>
    TikTok = 5,

    /// <summary>
    /// YouTube - Plateforme de partage de vidéos
    /// </summary>
    YouTube = 6,

    /// <summary>
    /// Pinterest - Plateforme de partage d'images et d'idées
    /// </summary>
    Pinterest = 7,

    /// <summary>
    /// Snapchat - Plateforme de messages éphémères
    /// </summary>
    Snapchat = 8
}

/// <summary>
/// Extensions pour l'énumération Platform
/// </summary>
public static class PlatformExtensions
{
    /// <summary>
    /// Convertit une Platform en chaîne de caractères
    /// </summary>
    /// <param name="platform">La plateforme</param>
    /// <returns>Nom de la plateforme en minuscules</returns>
    public static string ToStringValue(this Platform platform)
    {
        return platform switch
        {
            Platform.Facebook => "facebook",
            Platform.Instagram => "instagram",
            Platform.LinkedIn => "linkedin",
            Platform.Twitter => "twitter",
            Platform.TikTok => "tiktok",
            Platform.YouTube => "youtube",
            Platform.Pinterest => "pinterest",
            Platform.Snapchat => "snapchat",
            _ => platform.ToString().ToLower()
        };
    }

    /// <summary>
    /// Parse une chaîne vers Platform
    /// </summary>
    /// <param name="platformString">Nom de la plateforme</param>
    /// <returns>Platform correspondante</returns>
    public static Platform? FromString(string platformString)
    {
        return platformString?.ToLower() switch
        {
            "facebook" => Platform.Facebook,
            "instagram" => Platform.Instagram,
            "linkedin" => Platform.LinkedIn,
            "twitter" or "x" => Platform.Twitter,
            "tiktok" => Platform.TikTok,
            "youtube" => Platform.YouTube,
            "pinterest" => Platform.Pinterest,
            "snapchat" => Platform.Snapchat,
            _ => null
        };
    }

    /// <summary>
    /// Récupère toutes les plateformes supportées
    /// </summary>
    /// <returns>Liste de toutes les plateformes</returns>
    public static List<Platform> GetAllPlatforms()
    {
        return Enum.GetValues<Platform>().ToList();
    }

    /// <summary>
    /// Récupère les noms de toutes les plateformes supportées
    /// </summary>
    /// <returns>Liste des noms de plateformes</returns>
    public static List<string> GetAllPlatformNames()
    {
        return GetAllPlatforms().Select(p => p.ToStringValue()).ToList();
    }
}
