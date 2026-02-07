using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics;

namespace Publimatik.GestionMarketing.Api.Filters;

/// <summary>
/// Filtre pour la validation des modèles avec réponses standardisées
/// </summary>
public class ValidateModelAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                );

            var response = new
            {
                error = true,
                message = "Données de requête invalides",
                errors = errors,
                timestamp = DateTime.UtcNow
            };

            context.Result = new BadRequestObjectResult(response);
        }
    }
}

/// <summary>
/// Filtre pour les logs d'audit des actions d'authentification
/// </summary>
public class AuditLogAttribute : ActionFilterAttribute
{
    private readonly ILogger<AuditLogAttribute> _logger;
    
    public AuditLogAttribute(ILogger<AuditLogAttribute> logger)
    {
        _logger = logger;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        context.HttpContext.Items["AuditStopwatch"] = stopwatch;

        var request = context.HttpContext.Request;
        var clientIp = GetClientIp(context.HttpContext);
        var userAgent = request.Headers["User-Agent"].FirstOrDefault();
        
        _logger.LogInformation("Début action {Action} depuis {IP} - UserAgent: {UserAgent}",
            GetActionName(context), clientIp, userAgent);
    }

    public override void OnActionExecuted(ActionExecutedContext context)
    {
        if (context.HttpContext.Items["AuditStopwatch"] is Stopwatch stopwatch)
        {
            stopwatch.Stop();
            var duration = stopwatch.ElapsedMilliseconds;
            var clientIp = GetClientIp(context.HttpContext);
            var statusCode = context.HttpContext.Response.StatusCode;

            var logLevel = statusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
            
            _logger.Log(logLevel, "Fin action {Action} depuis {IP} - StatusCode: {StatusCode} - Durée: {Duration}ms",
                GetActionName(context), clientIp, statusCode, duration);

            // Log spécial pour les échecs d'authentification
            if (statusCode is 401 or 403 or 423 or 429)
            {
                _logger.LogWarning("Événement de sécurité - Action: {Action}, IP: {IP}, StatusCode: {StatusCode}",
                    GetActionName(context), clientIp, statusCode);
            }
        }
    }

    private static string GetActionName(ActionContext context)
    {
        return $"{context.ActionDescriptor.RouteValues["controller"]}.{context.ActionDescriptor.RouteValues["action"]}";
    }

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
/// Filtre pour la gestion des exceptions avec réponses sécurisées
/// </summary>
public class SecureExceptionFilterAttribute : ExceptionFilterAttribute
{
    private readonly ILogger<SecureExceptionFilterAttribute> _logger;
    private readonly IWebHostEnvironment _environment;

    public SecureExceptionFilterAttribute(ILogger<SecureExceptionFilterAttribute> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public override void OnException(ExceptionContext context)
    {
        var exception = context.Exception;
        var request = context.HttpContext.Request;
        var clientIp = GetClientIp(context.HttpContext);
        
        _logger.LogError(exception, "Exception non gérée dans {Action} depuis {IP}: {Message}",
            GetActionName(context), clientIp, exception.Message);

        var response = CreateErrorResponse(exception);
        var statusCode = GetStatusCode(exception);

        context.Result = new ObjectResult(response)
        {
            StatusCode = statusCode
        };

        context.ExceptionHandled = true;
    }

    private object CreateErrorResponse(Exception exception)
    {
        var baseResponse = new
        {
            error = true,
            message = GetSafeErrorMessage(exception),
            timestamp = DateTime.UtcNow,
            traceId = Activity.Current?.Id
        };

        // En développement, ajouter plus de détails
        if (_environment.IsDevelopment())
        {
            return new
            {
                baseResponse.error,
                baseResponse.message,
                baseResponse.timestamp,
                baseResponse.traceId,
                details = exception.ToString()
            };
        }

        return baseResponse;
    }

    private static string GetSafeErrorMessage(Exception exception)
    {
        return exception switch
        {
            UnauthorizedAccessException => "Non autorisé",
            ArgumentException => "Données invalides",
            KeyNotFoundException => "Ressource introuvable",
            InvalidOperationException => "Opération non valide",
            TimeoutException => "Délai d'attente dépassé",
            _ => "Erreur interne du serveur"
        };
    }

    private static int GetStatusCode(Exception exception)
    {
        return exception switch
        {
            UnauthorizedAccessException => 401,
            ArgumentException => 400,
            KeyNotFoundException => 404,
            InvalidOperationException => 409,
            TimeoutException => 408,
            _ => 500
        };
    }

    private static string GetActionName(ExceptionContext context)
    {
        return $"{context.ActionDescriptor.RouteValues["controller"]}.{context.ActionDescriptor.RouteValues["action"]}";
    }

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
/// Filtre pour limiter le taux de requêtes par IP
/// </summary>
public class RateLimitAttribute : ActionFilterAttribute
{
    private readonly int _maxRequests;
    private readonly TimeSpan _timeWindow;
    private static readonly Dictionary<string, List<DateTime>> _requests = new();
    private static readonly object _lock = new();

    public RateLimitAttribute(int maxRequests = 10, int timeWindowMinutes = 1)
    {
        _maxRequests = maxRequests;
        _timeWindow = TimeSpan.FromMinutes(timeWindowMinutes);
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var clientIp = GetClientIp(context.HttpContext);
        var now = DateTime.UtcNow;

        lock (_lock)
        {
            if (!_requests.ContainsKey(clientIp))
            {
                _requests[clientIp] = new List<DateTime>();
            }

            var requests = _requests[clientIp];
            
            // Nettoyer les anciennes requêtes
            requests.RemoveAll(r => now - r > _timeWindow);

            // Vérifier la limite
            if (requests.Count >= _maxRequests)
            {
                var response = new
                {
                    error = true,
                    message = "Trop de requêtes. Veuillez réessayer plus tard.",
                    retryAfter = _timeWindow.TotalSeconds,
                    timestamp = now
                };

                context.Result = new ObjectResult(response)
                {
                    StatusCode = 429
                };
                return;
            }

            // Ajouter la requête courante
            requests.Add(now);
        }
    }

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
