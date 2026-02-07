using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Reflection;

namespace Publimatik.GestionMarketing.Api.Security;

/// <summary>
/// Middleware double-submit cookie CSRF : compare cookie XSRF-TOKEN et header X-XSRF-TOKEN.
/// Génère un cookie si absent sur requêtes sûres (GET/HEAD/OPTIONS/TRACE).
/// </summary>
public class CsrfProtectionMiddleware
{
    private readonly RequestDelegate _next;
    private const string CookieName = "XSRF-TOKEN"; // Non HttpOnly
    private const string HeaderName = "X-XSRF-TOKEN";
    private static readonly HashSet<string> _safeMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS", "TRACE" };

    public CsrfProtectionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IWebHostEnvironment env, IConfiguration config, ILogger<CsrfProtectionMiddleware> logger)
    {
        if (config.GetValue("Csrf:Enabled", true) == false)
        {
            await _next(context); return;
        }

        var path = context.Request.Path.Value ?? string.Empty;
        
        // EXEMPTIONS PRIORITAIRES : Swagger, Health checks, et TOUS les endpoints API
        if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) || 
            path.StartsWith("/health", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogDebug("CSRF exemption pour le chemin {Path}", path);
            await _next(context); 
            return;
        }
        
        // Vérifier si l'endpoint a l'attribut IgnoreCsrf (pour les chemins non-API)
        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata?.GetMetadata<IgnoreCsrfAttribute>() != null)
        {
            logger.LogDebug("CSRF exemption via attribut IgnoreCsrf pour {Path}", path);
            await _next(context); 
            return;
        }

        var method = context.Request.Method;
        var cookies = context.Request.Cookies;

        logger.LogDebug("CSRF protection activée pour {Method} {Path}", method, path);

        if (_safeMethods.Contains(method))
        {
            if (!cookies.ContainsKey(CookieName))
            {
                var token = GenerateToken();
                AppendCsrfCookie(context, token, env, config);
                logger.LogDebug("CSRF cookie émis sur requête sûre {Path}", path);
            }
            await _next(context); return;
        }

        if (!cookies.TryGetValue(CookieName, out var cookieToken))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = true, message = "CSRF cookie manquant" });
            return;
        }
        if (!context.Request.Headers.TryGetValue(HeaderName, out var headerValues))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = true, message = "En-tête CSRF manquant" });
            return;
        }
        var headerToken = headerValues.FirstOrDefault();
        if (string.IsNullOrEmpty(headerToken) || !CryptographicEquals(cookieToken, headerToken))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = true, message = "CSRF token invalide" });
            return;
        }

        await _next(context);
    }

    private static string GenerateToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    public static void AppendCsrfCookie(HttpContext context, string token, IWebHostEnvironment env, IConfiguration config)
    {
        var isDev = env.IsDevelopment();
        var sameSite = SameSiteMode.Lax;
        if (config.GetValue("Frontend:CrossSite", false)) sameSite = SameSiteMode.None;
        context.Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = false,
            Secure = !isDev,
            SameSite = sameSite,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddHours(8),
            IsEssential = true
        });
    }

    private static bool CryptographicEquals(string a, string b)
    {
        var ba = Encoding.UTF8.GetBytes(a);
        var bb = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(ba, bb);
    }
}
