using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using System.Text.RegularExpressions;

namespace Publimatik.Marketing.Application.Services.Posts.Implementations;

/// <summary>
/// Service de sécurisation et sanitization - Protection contre les attaques
/// </summary>
public class PostSecurityService : IPostSecurityService
{
    private readonly ILogger<PostSecurityService> _logger;
    private readonly HashSet<string> _blockedKeywords;
    private readonly HashSet<string> _allowedDomains;
    private readonly bool _strictMode;

    // Expressions régulières pour la sécurité
    private static readonly Regex ScriptTagRegex = new(@"<script[^>]*>.*?</script>", 
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex JavaScriptRegex = new(@"javascript:", 
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex EventHandlerRegex = new(@"on\w+\s*=\s*[""'][^""']*[""']", 
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DangerousCharRegex = new(@"[<>""'&]", 
        RegexOptions.Compiled);
    private static readonly Regex UrlRegex = new(@"^https?://", 
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public PostSecurityService(
        ILogger<PostSecurityService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _blockedKeywords = configuration.GetSection("Security:BlockedKeywords").Get<HashSet<string>>() ?? 
            new HashSet<string> { "spam", "hack", "illegal", "phishing", "malware", "virus", "trojan" };
        _allowedDomains = configuration.GetSection("Security:AllowedDomains").Get<HashSet<string>>() ?? 
            new HashSet<string> { "facebook.com", "instagram.com", "linkedin.com", "twitter.com", "youtube.com" };
        _strictMode = configuration.GetValue<bool>("Security:StrictMode", true);
    }

    public string SanitizeInput(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            _logger.LogDebug("Input is null or whitespace - returning empty string");
            return string.Empty;
        }

        try
        {
            // Trim des espaces
            var sanitized = input.Trim();
            
            // Suppression des caractères de contrôle
            sanitized = RemoveControlCharacters(sanitized);
            
            // En mode strict, échapper les caractères dangereux
            if (_strictMode)
            {
                sanitized = EscapeDangerousCharacters(sanitized);
            }
            else
            {
                // En mode normal, supprimer seulement les plus dangereux
                sanitized = DangerousCharRegex.Replace(sanitized, "");
            }
            
            // Limitation de longueur pour éviter les attaques DoS
            if (sanitized.Length > 50000)
            {
                _logger.LogWarning("Input too long, truncating from {OriginalLength} to 50000 characters", 
                    sanitized.Length);
                sanitized = sanitized.Substring(0, 50000);
            }
            
            _logger.LogDebug("Input sanitized: original length {OriginalLength}, sanitized length {SanitizedLength}", 
                input.Length, sanitized.Length);
                
            return sanitized;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sanitizing input");
            return string.Empty;
        }
    }

    public string SanitizeContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            _logger.LogDebug("Content is null or whitespace - returning empty string");
            return string.Empty;
        }

        try
        {
            var sanitized = content.Trim();
            
            // Suppression des scripts dangereux
            sanitized = ScriptTagRegex.Replace(sanitized, "");
            sanitized = JavaScriptRegex.Replace(sanitized, "");
            sanitized = EventHandlerRegex.Replace(sanitized, "");
            
            // Suppression d'autres balises dangereuses
            sanitized = RemoveDangerousTags(sanitized);
            
            // Suppression des caractères de contrôle mais préservation des retours à la ligne
            sanitized = RemoveControlCharactersExceptLineBreaks(sanitized);
            
            // Vérification des mots-clés bloqués
            var foundKeywords = DetectBlockedKeywords(sanitized);
            if (foundKeywords.Any())
            {
                _logger.LogWarning("Blocked keywords found in content: {Keywords}", 
                    string.Join(", ", foundKeywords));
                // En mode strict, rejeter le contenu
                if (_strictMode)
                {
                    throw new InvalidOperationException($"Contenu bloqué: {string.Join(", ", foundKeywords)}");
                }
                // En mode normal, remplacer par des étoiles
                foreach (var keyword in foundKeywords)
                {
                    sanitized = sanitized.Replace(keyword, new string('*', keyword.Length), 
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            
            _logger.LogDebug("Content sanitized successfully: {OriginalLength} -> {SanitizedLength}", 
                content.Length, sanitized.Length);
                
            return sanitized;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sanitizing content");
            return string.Empty;
        }
    }

    public string? SanitizeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            _logger.LogDebug("URL is null or whitespace");
            return null;
        }

        try
        {
            // Validation basique d'URL
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                _logger.LogWarning("Invalid URL format: {Url}", url);
                return null;
            }

            // Autoriser seulement HTTP et HTTPS
            if (uri.Scheme != "http" && uri.Scheme != "https")
            {
                _logger.LogWarning("Invalid URL scheme: {Scheme} for URL: {Url}", uri.Scheme, url);
                return null;
            }

            // Vérification des domaines autorisés en mode strict
            if (_strictMode && !_allowedDomains.Any(domain => 
                uri.Host.EndsWith(domain, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("URL domain not allowed: {Host} for URL: {Url}", uri.Host, url);
                return null;
            }

            // Vérification des caractères dangereux dans l'URL
            if (ContainsDangerousUrlContent(uri.ToString()))
            {
                _logger.LogWarning("URL contains dangerous content: {Url}", url);
                return null;
            }

            _logger.LogDebug("URL sanitized successfully: {Url}", uri.ToString());
            return uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sanitizing URL: {Url}", url);
            return null;
        }
    }

    public List<string> DetectBlockedKeywords(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return new List<string>();

        var contentLower = content.ToLower();
        var foundKeywords = _blockedKeywords
            .Where(keyword => contentLower.Contains(keyword.ToLower(), StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (foundKeywords.Any())
        {
            _logger.LogDebug("Blocked keywords detected: {Keywords}", string.Join(", ", foundKeywords));
        }

        return foundKeywords;
    }

    public bool IsContentSecure(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return true;

        try
        {
            // Vérification des scripts dangereux
            if (ScriptTagRegex.IsMatch(content) || 
                JavaScriptRegex.IsMatch(content) || 
                EventHandlerRegex.IsMatch(content))
            {
                _logger.LogDebug("Content contains dangerous scripts");
                return false;
            }

            // Vérification des mots-clés bloqués
            if (DetectBlockedKeywords(content).Any())
            {
                _logger.LogDebug("Content contains blocked keywords");
                return false;
            }

            // Vérification de la structure générale
            if (ContainsSuspiciousPatterns(content))
            {
                _logger.LogDebug("Content contains suspicious patterns");
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking content security");
            return false;
        }
    }

    public string EscapeDangerousCharacters(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        return input
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#x27;");
    }

    // Méthodes privées utilitaires

    private static string RemoveControlCharacters(string input)
    {
        return new string(input.Where(c => !char.IsControl(c) || c == '\r' || c == '\n' || c == '\t').ToArray());
    }

    private static string RemoveControlCharactersExceptLineBreaks(string input)
    {
        return new string(input.Where(c => !char.IsControl(c) || c == '\r' || c == '\n').ToArray());
    }

    private static string RemoveDangerousTags(string content)
    {
        var dangerousTags = new[]
        {
            @"<iframe[^>]*>.*?</iframe>",
            @"<object[^>]*>.*?</object>",
            @"<embed[^>]*>.*?</embed>",
            @"<link[^>]*>",
            @"<meta[^>]*>",
            @"<form[^>]*>.*?</form>",
            @"<input[^>]*>"
        };

        foreach (var pattern in dangerousTags)
        {
            content = Regex.Replace(content, pattern, "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        }

        return content;
    }

    private static bool ContainsDangerousUrlContent(string url)
    {
        var dangerousPatterns = new[]
        {
            "javascript:",
            "vbscript:",
            "data:",
            "file:",
            "%3Cscript",
            "%3Ciframe"
        };

        var urlLower = url.ToLower();
        return dangerousPatterns.Any(pattern => urlLower.Contains(pattern));
    }

    private static bool ContainsSuspiciousPatterns(string content)
    {
        var suspiciousPatterns = new[]
        {
            @"eval\s*\(",
            @"exec\s*\(",
            @"system\s*\(",
            @"shell_exec\s*\(",
            @"base64_decode\s*\(",
            @"<!--[\s\S]*?-->.*?<script",
            @"<\s*\/?\s*[a-z]+[^>]*>.*?<script"
        };

        return suspiciousPatterns.Any(pattern => 
            Regex.IsMatch(content, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline));
    }
}
