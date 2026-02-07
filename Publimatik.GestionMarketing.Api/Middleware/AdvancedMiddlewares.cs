using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog.Context;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Publimatik.GestionMarketing.Api.Middleware;

/// <summary>
/// Middleware pour la gestion centralisée des exceptions
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        
        _logger.LogError(exception, 
            "Exception occurred. TraceId: {TraceId}, Path: {Path}, Method: {Method}",
            traceId, context.Request.Path, context.Request.Method);

        // Only handle exception if response hasn't started
        if (!context.Response.HasStarted)
        {
            var response = new
            {
                traceId,
                error = GetErrorDetails(exception),
                timestamp = DateTime.UtcNow,
                path = context.Request.Path.Value
            };

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = GetStatusCode(exception);

            await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
        }
    }

    private static int GetStatusCode(Exception exception) => exception switch
    {
        ArgumentException => StatusCodes.Status400BadRequest,
        UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
        KeyNotFoundException => StatusCodes.Status404NotFound,
        NotSupportedException => StatusCodes.Status405MethodNotAllowed,
        TimeoutException => StatusCodes.Status408RequestTimeout,
        InvalidOperationException => StatusCodes.Status409Conflict,
        NotImplementedException => StatusCodes.Status501NotImplemented,
        _ => StatusCodes.Status500InternalServerError
    };

    private static object GetErrorDetails(Exception exception)
    {
        return new
        {
            message = exception.Message,
            type = exception.GetType().Name,
            stackTrace = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development" 
                ? exception.StackTrace 
                : null
        };
    }
}

/// <summary>
/// Middleware pour la journalisation des requêtes
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        
        using (LogContext.PushProperty("TraceId", traceId))
        using (LogContext.PushProperty("UserId", context.User?.Identity?.Name))
        using (LogContext.PushProperty("UserAgent", context.Request.Headers.UserAgent.ToString()))
        using (LogContext.PushProperty("IPAddress", GetClientIPAddress(context)))
        {
            if (ShouldLog(context.Request.Path))
            {
                await LogRequestAsync(context);
            }
            
            await _next(context);
        }
    }

    private async Task LogRequestAsync(HttpContext context)
    {
        var request = context.Request;
        var requestBody = string.Empty;

        if (request.ContentType?.Contains("application/json") == true && request.ContentLength > 0)
        {
            request.EnableBuffering();
            var buffer = new byte[Convert.ToInt32(request.ContentLength)];
            await request.Body.ReadAsync(buffer);
            requestBody = Encoding.UTF8.GetString(buffer);
            request.Body.Position = 0;
        }

        _logger.LogInformation("HTTP Request: {Method} {Path} {QueryString} Body: {Body}",
            request.Method, request.Path, request.QueryString, 
            ShouldLogBody(request.Path) ? requestBody : "[REDACTED]");
    }

    private static string GetClientIPAddress(HttpContext context)
    {
        return context.Request.Headers["X-Forwarded-For"].FirstOrDefault() ??
               context.Request.Headers["X-Real-IP"].FirstOrDefault() ??
               context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
    }

    private static bool ShouldLog(PathString path)
    {
        var pathStr = path.Value?.ToLower() ?? "";
        return !pathStr.Contains("/health") && 
               !pathStr.Contains("/metrics") && 
               !pathStr.Contains("/favicon");
    }

    private static bool ShouldLogBody(PathString path)
    {
        var pathStr = path.Value?.ToLower() ?? "";
        return !pathStr.Contains("/auth/login") && 
               !pathStr.Contains("/auth/register") &&
               !pathStr.Contains("/password");
    }
}

/// <summary>
/// Middleware pour la mesure des performances
/// </summary>
public class PerformanceLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceLoggingMiddleware> _logger;

    public PerformanceLoggingMiddleware(RequestDelegate next, ILogger<PerformanceLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            
            var elapsed = stopwatch.ElapsedMilliseconds;
            var statusCode = context.Response.StatusCode;
            var method = context.Request.Method;
            var path = context.Request.Path;

            if (elapsed > 1000) // Log slow requests (> 1s)
            {
                _logger.LogWarning("Slow Request: {Method} {Path} took {ElapsedMs}ms (Status: {StatusCode})",
                    method, path, elapsed, statusCode);
            }
            else if (elapsed > 500) // Log moderately slow requests (> 500ms)
            {
                _logger.LogInformation("Request: {Method} {Path} took {ElapsedMs}ms (Status: {StatusCode})",
                    method, path, elapsed, statusCode);
            }

            // Add performance headers only if response hasn't started
            if (!context.Response.HasStarted)
            {
                context.Response.Headers["X-Response-Time"] = $"{elapsed}ms";
                context.Response.Headers["X-Request-Id"] = context.TraceIdentifier;
            }
        }
    }
}

/// <summary>
/// Filtre d'action pour la gestion des exceptions au niveau des contrôlUSs
/// </summary>
public class ApiExceptionFilter : Microsoft.AspNetCore.Mvc.Filters.IExceptionFilter
{
    private readonly ILogger<ApiExceptionFilter> _logger;

    public ApiExceptionFilter(ILogger<ApiExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(Microsoft.AspNetCore.Mvc.Filters.ExceptionContext context)
    {
        _logger.LogError(context.Exception, 
            "API Exception in {Controller}.{Action}", 
            context.ActionDescriptor.RouteValues["controller"],
            context.ActionDescriptor.RouteValues["action"]);

        // Let the ExceptionHandlingMiddleware handle the response
        // This filter is mainly for additional logging at the controller level
    }
}

/// <summary>
/// Filtre d'action pour la mesure des performances au niveau des contrôlUSs
/// </summary>
public class PerformanceLoggingFilter : Microsoft.AspNetCore.Mvc.Filters.IActionFilter
{
    private readonly ILogger<PerformanceLoggingFilter> _logger;

    public PerformanceLoggingFilter(ILogger<PerformanceLoggingFilter> logger)
    {
        _logger = logger;
    }

    public void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        context.HttpContext.Items["ActionStartTime"] = DateTime.UtcNow;
    }

    public void OnActionExecuted(Microsoft.AspNetCore.Mvc.Filters.ActionExecutedContext context)
    {
        if (context.HttpContext.Items["ActionStartTime"] is DateTime startTime)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            var controller = context.ActionDescriptor.RouteValues["controller"];
            var action = context.ActionDescriptor.RouteValues["action"];

            if (duration > 500)
            {
                _logger.LogWarning("Slow Action: {Controller}.{Action} took {Duration}ms",
                    controller, action, duration);
            }
        }
    }
}