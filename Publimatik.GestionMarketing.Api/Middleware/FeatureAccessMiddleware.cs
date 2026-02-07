using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Middleware;

/// <summary>
/// Middleware pour vérifier l'accés aux fonctionnalités selon le plan d'abonnement
/// </summary>
public class FeatureAccessMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<FeatureAccessMiddleware> _logger;

    // Configuration des endpoints et lUSs fonctionnalités requises
    private static readonly Dictionary<string, string> FeatureMapping = new()
    {
        // API Médias Sociaux
        { "POST:/api/socialmedia/posts", "social_media_publishing" },
        { "GET:/api/socialmedia/stats", "analytics_reports" },
        
        // API Upload Médias
        { "POST:/api/media/upload/initiate", "media_storage_gb" },
        { "POST:/api/media/upload/simple", "media_storage_gb" },
        
        // API Idées de Contenu
        { "POST:/api/ideas/generate", "ai_content_generation" },
        
        // API Calendrier  
        { "GET:/api/calendar/export/ics", "calendar_export" },
        
        // Fonctionnalités avancées
        { "GET:/api/posts", "basic_posts" },
        { "POST:/api/posts", "basic_posts" }
    };

    public FeatureAccessMiddleware(RequestDelegate next, ILogger<FeatureAccessMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IFeatureAccessService featureAccessService)
    {
        // Ignorer les endpoints non authentifiés ou SuperAdmin
        if (!context.User.Identity?.IsAuthenticated == true ||
            context.User.IsInRole("SuperAdmin"))
        {
            await _next(context);
            return;
        }

        // Construire la clé pour la recherche de fonctionnalité
        var method = context.Request.Method;
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        var key = $"{method}:{path}";

        // Rechercher une correspondance exacte ou par pattern
        var requiredFeature = FindRequiredFeature(key);

        if (!string.IsNullOrEmpty(requiredFeature))
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsync("Utilisateur non authentifié");
                return;
            }

            // Vérifier l'accés é la fonctionnalité
            var hasAccess = await featureAccessService.HasAccessAsync(userId, requiredFeature);

            if (!hasAccess)
            {
                _logger.LogWarning("Accés refusé é {Endpoint} pour l'utilisateur {UserId} - Fonctionnalité: {Feature}",
                    key, userId, requiredFeature);

                context.Response.StatusCode = 403;
                context.Response.ContentType = "application/json";

                var response = System.Text.Json.JsonSerializer.Serialize(new
                {
                    error = "Accés refusé",
                    message = $"Cette fonctionnalité n'est pas disponible dans votre plan d'abonnement",
                    requiredFeature = requiredFeature,
                    upgradUrl = "/pricing" // URL vers la page de tarification
                });

                await context.Response.WriteAsync(response);
                return; 
            }

            // Consommer automatiquement la fonctionnalité si configurée
            if (ShouldConsumeFeature(requiredFeature))
            {
                var consumed = await featureAccessService.ConsumeFeatureAsync(userId, requiredFeature);
                if (!consumed)
                {
                    _logger.LogWarning("Limite d'utilisation atteinte pour {Feature} par l'utilisateur {UserId}",
                        requiredFeature, userId);

                    context.Response.StatusCode = 429;
                    context.Response.ContentType = "application/json";

                    var limitResponse = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        error = "Limite d'utilisation atteinte",
                        message = "Vous avez atteint la limite d'utilisation pour cette fonctionnalité",
                        feature = requiredFeature,
                        upgradUSl = "/pricing"
                    });

                    await context.Response.WriteAsync(limitResponse);
                    return;
                }
            }
        }

        // Continuer vers le prochain middleware
        await _next(context);
    }

    /// <summary>
    /// Recherche la fonctionnalité requise pour un endpoint donné
    /// </summary>
    private static string? FindRequiredFeature(string key)
    {
        // Recherche exacte
        if (FeatureMapping.TryGetValue(key, out var feature))
        {
            return feature;
        }

        // Recherche par pattern pour les endpoints dynamiques
        foreach (var (pattern, featureCode) in FeatureMapping)
        {
            if (MatchesPattern(key, pattern))
            {
                return featureCode;
            }
        }

        return null;
    }

    /// <summary>
    /// Vérifie si une clé correspond é un pattern
    /// </summary>
    private static bool MatchesPattern(string key, string pattern)
    {
        // Gestion simple des patterns avec wildcards
        if (pattern.Contains("{"))
        {
            var patternParts = pattern.Split('/');
            var keyParts = key.Split('/');

            if (patternParts.Length != keyParts.Length)
                return false;

            for (int i = 0; i < patternParts.Length; i++)
            {
                if (!patternParts[i].StartsWith("{") && patternParts[i] != keyParts[i])
                    return false;
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Détermine si une fonctionnalité doit étre automatiquement consommée
    /// </summary>
    private static bool ShouldConsumeFeature(string featureCode)
    {
        // Fonctionnalités qui consomment du quota automatiquement
        return featureCode switch
        {
            "basic_posts" => true,
            "social_media_publishing" => true,
            "ai_content_generation" => true,
            "media_storage_gb" => false, // Géré différemment (par taille)
            "analytics_reports" => true,
            _ => false
        };
    }
}

/// <summary>
/// Attribut pour marquer les actions qui nécessitent une fonctionnalité spécifique
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequireFeatureAttribute : Attribute
{
    public string FeatureCode { get; }
    public bool ConsumeQuota { get; }

    public RequireFeatureAttribute(string featureCode, bool consumeQuota = true)
    {
        FeatureCode = featureCode;
        ConsumeQuota = consumeQuota;
    }
}

/// <summary>
/// Filter pour vérifier l'accés aux fonctionnalités au niveau des actions
/// </summary>
public class FeatureAccessActionFilter : IAsyncActionFilter
{
    private readonly IFeatureAccessService _featureAccessService;
    private readonly ILogger<FeatureAccessActionFilter> _logger;

    public FeatureAccessActionFilter(
        IFeatureAccessService featureAccessService,
        ILogger<FeatureAccessActionFilter> logger)
    {
        _featureAccessService = featureAccessService;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Vérifier si l'action a l'attribut RequireFeature
        var requireFeatureAttribute = context.ActionDescriptor.EndpointMetadata
            .OfType<RequireFeatureAttribute>()
            .FirstOrDefault();

        if (requireFeatureAttribute == null)
        {
            await next();
            return;
        }

        // Vérifier l'authentification
        if (!context.HttpContext.User.Identity?.IsAuthenticated == true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // Ignorer pour les SuperAdmins
        if (context.HttpContext.User.IsInRole("SuperAdmin"))
        {
            await next();
            return;
        }

        var userIdClaim = context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // Vérifier l'accés
        var hasAccess = await _featureAccessService.HasAccessAsync(userId, requireFeatureAttribute.FeatureCode);

        if (!hasAccess)
        {
            _logger.LogWarning("Accés refusé é l'action {Action} pour l'utilisateur {UserId} - Fonctionnalité: {Feature}",
                context.ActionDescriptor.DisplayName, userId, requireFeatureAttribute.FeatureCode);

            context.Result = new ObjectResult(new
            {
                error = "Accés refusé",
                message = "Cette fonctionnalité n'est pas disponible dans votre plan d'abonnement",
                requiredFeature = requireFeatureAttribute.FeatureCode,
                upgradUrl = "/pricing"
            })
            {
                StatusCode = 403
            };
            return;
        }

        // Consommer le quota si nécessaire
        if (requireFeatureAttribute.ConsumeQuota)
        {
            var consumed = await _featureAccessService.ConsumeFeatureAsync(userId, requireFeatureAttribute.FeatureCode);
            if (!consumed)
            {
                _logger.LogWarning("Limite d'utilisation atteinte pour {Feature} par l'utilisateur {UserId}",
                    requireFeatureAttribute.FeatureCode, userId);

                context.Result = new ObjectResult(new
                {
                    error = "Limite d'utilisation atteinte",
                    message = "Vous avez atteint la limite d'utilisation pour cette fonctionnalité",
                    feature = requireFeatureAttribute.FeatureCode,
                    upgradUrl = "/pricing"
                })
                {
                    StatusCode = 429
                };
                return;
            }
        }

        await next();
    }
}
