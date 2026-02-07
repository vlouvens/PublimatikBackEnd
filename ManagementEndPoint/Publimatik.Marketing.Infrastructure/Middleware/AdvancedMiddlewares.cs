using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Publimatik.Core.Infrastructure.Middleware;

/// <summary>
/// Middleware pour la mesure des performances des requêtes
/// </summary>
public class PerformanceLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceLoggingMiddleware> _logger;
    private readonly int _slowRequestThresholdMs;

    public PerformanceLoggingMiddleware(
        RequestDelegate next, 
        ILogger<PerformanceLoggingMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _slowRequestThresholdMs = configuration.GetValue<int>("Monitoring:SlowRequestThresholdMs", 500);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var path = context.Request.Path.ToString();
        var method = context.Request.Method;

        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();
            var elapsedMs = sw.ElapsedMilliseconds;
            
            // Loguer les requêtes lentes
            if (elapsedMs > _slowRequestThresholdMs)
            {
                _logger.LogWarning("⚠️ Requête lente: {Method} {Path} a pris {ElapsedMs}ms (seuil: {ThresholdMs}ms)",
                    method, path, elapsedMs, _slowRequestThresholdMs);
            }
            else
            {
                _logger.LogDebug("ℹ️ Requête: {Method} {Path} a pris {ElapsedMs}ms",
                    method, path, elapsedMs);
            }
        }
    }
}

/// <summary>
/// Middleware pour la gestion des exceptions
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next, 
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Exception non gérée: {Message}", ex.Message);

            // Préparer la réponse d'errUS
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            
            var response = new
            {
                error = "Une errUS interne s'est produite.",
                errorCode = "INTERNAL_SERVER_ERROR",
                correlationId = Activity.Current?.Id ?? context.TraceIdentifier,
                timestamp = DateTime.UtcNow
            };
            
            await context.Response.WriteAsJsonAsync(response);
        }
    }
}

/// <summary>
/// Middleware pour le logging des requêtes
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(
        RequestDelegate next, 
        ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        _logger.LogInformation("🔍 Requête entrante: {Method} {Path} de {IP}",
            context.Request.Method, context.Request.Path, context.Connection.RemoteIpAddress);

        await _next(context);

        // Enregistrer le code de statut
        _logger.LogInformation("✅ Réponse: {StatusCode} pour {Method} {Path}",
            context.Response.StatusCode, context.Request.Method, context.Request.Path);
    }
}

/// <summary>
/// Filtre pour le logging des exceptions dans les contrôlUSs
/// </summary>
public class ApiExceptionFilter : IExceptionFilter
{
    private readonly ILogger<ApiExceptionFilter> _logger;
    private readonly IWebHostEnvironment _env;

    public ApiExceptionFilter(
        ILogger<ApiExceptionFilter> logger,
        IWebHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public void OnException(ExceptionContext context)
    {
        _logger.LogError(context.Exception, "❌ Exception dans le contrôlUS {Controller}.{Action}: {Message}",
            context.RouteData.Values["controller"], context.RouteData.Values["action"], context.Exception.Message);

        // Préparer la réponse d'errUS
        var response = new
        {
            error = "Une errUS s'est produite lors du traitement de votre requête.",
            errorCode = "API_ERROR",
            correlationId = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier,
            details = _env.IsDevelopment() ? context.Exception.ToString() : null,
            timestamp = DateTime.UtcNow
        };

        context.Result = new JsonResult(response)
        {
            StatusCode = StatusCodes.Status500InternalServerError
        };

        context.ExceptionHandled = true;
    }
}

/// <summary>
/// Filtre pour la mesure des performances des actions de contrôlUS
/// </summary>
public class PerformanceLoggingFilter : IActionFilter
{
    private readonly ILogger<PerformanceLoggingFilter> _logger;
    private readonly Stopwatch _stopwatch = new();

    public PerformanceLoggingFilter(
        ILogger<PerformanceLoggingFilter> logger)
    {
        _logger = logger;
    }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        _stopwatch.Start();
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        _stopwatch.Stop();
        var elapsedMs = _stopwatch.ElapsedMilliseconds;
        
        var controller = context.RouteData.Values["controller"]?.ToString() ?? "unknown";
        var action = context.RouteData.Values["action"]?.ToString() ?? "unknown";
        
        _logger.LogInformation("⏱️ Action {Controller}.{Action} exécutée en {ElapsedMs}ms",
            controller, action, elapsedMs);
    }
}