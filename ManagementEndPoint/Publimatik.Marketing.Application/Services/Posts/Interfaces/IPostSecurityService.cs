namespace Publimatik.Marketing.Application.Services.Posts.Interfaces;

/// <summary>
/// Service de sécurisation et sanitization - Responsabilité unique de sécurité
/// </summary>
public interface IPostSecurityService
{
    /// <summary>
    /// Sécurise une entrée générique
    /// </summary>
    string SanitizeInput(string? input);
    
    /// <summary>
    /// Sécurise le contenu d'un post
    /// </summary>
    string SanitizeContent(string content);
    
    /// <summary>
    /// Sécurise une URL
    /// </summary>
    string? SanitizeUrl(string? url);
    
    /// <summary>
    /// Détecte les mots-clés interdits
    /// </summary>
    List<string> DetectBlockedKeywords(string content);
    
    /// <summary>
    /// Valide la sécurité du contenu
    /// </summary>
    bool IsContentSecure(string content);
    
    /// <summary>
    /// Échappe les caractères dangereux
    /// </summary>
    string EscapeDangerousCharacters(string input);
}
