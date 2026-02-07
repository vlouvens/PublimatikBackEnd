using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Publimatik.GestionMarketing.Api.Middleware;

/// <summary>
/// Middleware de sécurité pour l'API d'authentification
/// </summary>
public class SecurityMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SecurityMiddleware> _logger;
    private readonly IConfiguration _configuration;
    private readonly HashSet<string> _suspiciousPatterns;

    public SecurityMiddleware(
        RequestDelegate next, 
        ILogger<SecurityMiddleware> logger, 
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
        
        // Patterns suspects à détecter
        _suspiciousPatterns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "union select", "drop table", "insert into", "delete from",
            "script>", "<iframe", "javascript:", "onerror=",
            "../", "..\\", "/etc/passwd", "cmd.exe", "powershell"
        };
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Ajouter des headers de sécurité
        AddSecurityHeaders(context);

        // Valider la requête
        if (await IsValidRequest(context))
        {
            await _next(context);
        }
        else
        {
            await RejectRequest(context, "Requête suspecte détectée");
        }
    }

    /// <summary>
    /// Ajoute les headers de sécurité
    /// </summary>
    private static void AddSecurityHeaders(HttpContext context)
    {
        var headers = context.Response.Headers;

        // Headers de sécurité recommandés
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["X-XSS-Protection"] = "1; mode=block";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";
        
        // CSP pour l'API (restrictif)
        if (!headers.ContainsKey("Content-Security-Policy"))
        {
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none';";
        }

        // HSTS pour HTTPS
        if (context.Request.IsHttps)
        {
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains; preload";
        }
    }

    /// <summary>
    /// Valide si la requête est légitime
    /// </summary>
    private async Task<bool> IsValidRequest(HttpContext context)
    {
        var request = context.Request;

        // Vérifier la méthode HTTP
        if (!IsValidHttpMethod(request.Method))
        {
            _logger.LogWarning("Méthode HTTP non autorisée: {Method} depuis {IP}", 
                request.Method, GetClientIp(context));
            return false;
        }

        // Vérifier la longueur de l'URL
        if (request.Path.Value?.Length > 2048)
        {
            _logger.LogWarning("URL trop longue depuis {IP}: {Length} caractères", 
                GetClientIp(context), request.Path.Value.Length);
            return false;
        }

        // Vérifier les headers suspects
        if (HasSuspiciousHeaders(request))
        {
            _logger.LogWarning("Headers suspects détectés depuis {IP}", GetClientIp(context));
            return false;
        }

        // Vérifier le contenu de la requête
        if (request.ContentLength > 0)
        {
            return await IsValidRequestContent(request);
        }

        return true;
    }

    /// <summary>
    /// Vérifie si la méthode HTTP est autorisée
    /// </summary>
    private static bool IsValidHttpMethod(string method)
    {
        var allowedMethods = new[] { "GET", "POST", "PUT", "DELETE", "OPTIONS", "HEAD" };
        return allowedMethods.Contains(method.ToUpperInvariant());
    }

    /// <summary>
    /// Vérifie la présence de headers suspects
    /// </summary>
    private bool HasSuspiciousHeaders(HttpRequest request)
    {
        foreach (var header in request.Headers)
        {
            var headerValue = header.Value.ToString().ToLowerInvariant();
            
            // Vérifier les patterns suspects dans les headers
            if (_suspiciousPatterns.Any(pattern => headerValue.Contains(pattern)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Valide le contenu de la requête
    /// </summary>
    private async Task<bool> IsValidRequestContent(HttpRequest request)
    {
        // Limite de taille du contenu (1MB)
        const long maxContentLength = 1024 * 1024;
        
        if (request.ContentLength > maxContentLength)
        {
            _logger.LogWarning("Contenu de requête trop volumineux depuis {IP}: {Size} bytes", 
                GetClientIp(request.HttpContext), request.ContentLength);
            return false;
        }

        // Vérifier le contenu pour les endpoints sensibles
        if (IsAuthEndpoint(request.Path))
        {
            return await ValidateAuthContent(request);
        }

        return true;
    }

    /// <summary>
    /// Valide le contenu des endpoints d'authentification
    /// </summary>
    private async Task<bool> ValidateAuthContent(HttpRequest request)
    {
        try
        {
            request.EnableBuffering();
            using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
            var content = await reader.ReadToEndAsync();
            request.Body.Position = 0;

            // Vérifier les patterns suspects dans le contenu JSON
            if (_suspiciousPatterns.Any(pattern => content.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("Contenu suspect dans requête d'authentification depuis {IP}", 
                    GetClientIp(request.HttpContext));
                return false;
            }

            // Valider que c'est du JSON valide pour les endpoints POST
            if (request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    JsonDocument.Parse(content);
                }
                catch (JsonException)
                {
                    _logger.LogWarning("JSON invalide dans requête d'authentification depuis {IP}", 
                        GetClientIp(request.HttpContext));
                    return false;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du contenu de requête");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Vérifie si l'endpoint est lié à l'authentification
    /// </summary>
    private static bool IsAuthEndpoint(PathString path)
    {
        return path.StartsWithSegments("/api/auth", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Rejette la requête avec un code d'erreur approprié
    /// </summary>
    private async Task RejectRequest(HttpContext context, string reason)
    {
        _logger.LogWarning("Requête rejetée depuis {IP}: {Reason}", GetClientIp(context), reason);

        context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        context.Response.ContentType = "application/json";

        var response = new
        {
            error = true,
            message = "Requête invalide",
            timestamp = DateTime.UtcNow
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }

    /// <summary>
    /// Récupère l'IP du client
    /// </summary>
    private static string GetClientIp(HttpContext context)
    {
        var headers = new[] { "X-Forwarded-For", "X-Real-IP", "CF-Connecting-IP" };
        
        foreach (var header in headers)
        {
            var value = context.Request.Headers[header].FirstOrDefault();
            if (!string.IsNullOrEmpty(value))
            {
                return value.Split(',')[0].Trim();
            }
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}

/// <summary>
/// Extension pour ajouter le middleware de sécurité
/// </summary>
public static class SecurityMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SecurityMiddleware>();
    }
}
