using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace Publimatik.GestionMarketing.Api.Middleware;

/// <summary>
/// Middleware avancé de gestion des exceptions avec logging et réponses sécurisées
/// </summary>
public class AdvancedExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AdvancedExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public AdvancedExceptionHandlingMiddleware(
        RequestDelegate next, 
        ILogger<AdvancedExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Une exception non gérée s'est produite. Path: {Path}, Method: {Method}, User: {User}", 
                context.Request.Path, 
                context.Request.Method,
                context.User?.Identity?.Name ?? "Anonymous");

            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = new ErrorResponse();

        switch (exception)
        {
            case ValidationException validationEx:
                response.Message = "Erreurs de validation";
                response.Details = validationEx.Errors?.ToList();
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                break;

            case UnauthorizedAccessException:
                response.Message = "Accès non autorisé";
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                break;

            case KeyNotFoundException:
                response.Message = "Ressource introuvable";
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                break;

            case InvalidOperationException invalidOpEx:
                response.Message = "Opération invalide";
                if (_environment.IsDevelopment())
                {
                    response.Details = new List<string> { invalidOpEx.Message };
                }
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                break;

            case ArgumentException argEx:
                response.Message = "Paramètres invalides";
                if (_environment.IsDevelopment())
                {
                    response.Details = new List<string> { argEx.Message };
                }
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                break;

            default:
                response.Message = "Une erreur interne s'est produite";
                if (_environment.IsDevelopment())
                {
                    response.Details = new List<string> 
                    { 
                        exception.Message,
                        exception.StackTrace ?? "Pas de stack trace disponible"
                    };
                }
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                break;
        }

        response.StatusCode = context.Response.StatusCode;
        response.Timestamp = DateTime.UtcNow;
        response.Path = context.Request.Path;

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = _environment.IsDevelopment()
        });

        await context.Response.WriteAsync(jsonResponse);
    }
}

public class ErrorResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string>? Details { get; set; }
    public DateTime Timestamp { get; set; }
    public string Path { get; set; } = string.Empty;
}

public class ValidationException : Exception
{
    public IEnumerable<string> Errors { get; }

    public ValidationException(string message, IEnumerable<string> errors) : base(message)
    {
        Errors = errors;
    }

    public ValidationException(IEnumerable<string> errors) : base("Une ou plusieurs erreurs de validation se sont produites.")
    {
        Errors = errors;
    }
}