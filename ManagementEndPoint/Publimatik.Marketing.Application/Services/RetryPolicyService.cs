using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion des politiques de retry
/// Implémentation de base - peut être surchargée dans Infrastructure
/// </summary>
// Service de retry simplifié sans Polly
public class RetryPolicyService : IRetryPolicyService
{
    private readonly ILogger<RetryPolicyService> _logger;
    private readonly IRateLimitService _rateLimitService;

    public RetryPolicyService(ILogger<RetryPolicyService> logger, IRateLimitService rateLimitService)
    {
        _logger = logger;
        _rateLimitService = rateLimitService;
    }

    public async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> action, string operationName, string? platform = null)
    {
        var maxRetries = GetMaxRetries(platform);
        Exception lastException = null!;

        for (int attempt = 1; attempt <= maxRetries + 1; attempt++)
        {
            try
            {
                // Vérifier les rate limits avant chaque tentative
                if (!string.IsNullOrEmpty(platform))
                {
                    var additionalWait = await _rateLimitService.GetWaitTimeAsync(platform, operationName);
                    if (additionalWait > TimeSpan.Zero)
                    {
                        _logger.LogInformation("Attente de {WaitTime}ms pour respecter les rate limits avant tentative {Attempt}",
                            additionalWait.TotalMilliseconds, attempt);
                        await Task.Delay(additionalWait);
                    }
                }

                return await action();
            }
            catch (Exception ex) when (attempt <= maxRetries && ShouldRetry(ex))
            {
                lastException = ex;
                var delay = CalculateDelay(attempt, ex, platform);

                _logger.LogWarning("Tentative {Attempt}/{MaxRetries} échouée pour {Operation}. Nouvelle tentative dans {Delay}ms. Erreur: {Error}",
                    attempt, maxRetries, operationName, delay.TotalMilliseconds, ex.Message);

                await Task.Delay(delay);

                // Si c'est un rate limit, l'enregistrer
                if (IsRateLimitException(ex))
                {
                    await _rateLimitService.HandleRateLimitAsync(platform ?? "unknown", operationName, 3600);
                }
            }
        }

        throw lastException ?? new InvalidOperationException("Retry logic error");
    }

    public async Task ExecuteWithRetryAsync(Func<Task> action, string operationName, string? platform = null)
    {
        await ExecuteWithRetryAsync(async () =>
        {
            await action();
            return true;
        }, operationName, platform);
    }

    public async Task<HttpResponseMessage> SendWithRetryAsync(HttpClient httpClient, HttpRequestMessage request, string platform, CancellationToken cancellationToken = default)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            // Cloner la requête pour permettre les retries
            var clonedRequest = await CloneHttpRequestMessageAsync(request);
            var response = await httpClient.SendAsync(clonedRequest, cancellationToken);

            // Vérifier si on doit retry
            if (ShouldRetryHttpResponse(response))
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.StatusCode}: {errorContent}");
            }

            return response;
        }, $"HTTP request to {platform}", platform);
    }

    private static bool ShouldRetry(Exception exception)
    {
        return exception switch
        {
            HttpRequestException httpEx => IsRetryableHttpException(httpEx),
            TaskCanceledException => true, // Timeout
            SocketException => true,
            _ => false
        };
    }

    private static bool IsRetryableHttpException(HttpRequestException httpEx)
    {
        var message = httpEx.Message.ToLower();
        return message.Contains("429") ||  // Too Many Requests
               message.Contains("500") ||  // Internal Server Error
               message.Contains("502") ||  // Bad Gateway
               message.Contains("503") ||  // Service Unavailable
               message.Contains("504") ||  // Gateway Timeout
               message.Contains("408");    // Request Timeout
    }

    private static bool IsRateLimitException(Exception exception)
    {
        return exception is HttpRequestException httpEx && httpEx.Message.Contains("429");
    }

    private static bool ShouldRetryHttpResponse(HttpResponseMessage response)
    {
        var retryableCodes = new[]
        {
            HttpStatusCode.TooManyRequests,     // 429
            HttpStatusCode.InternalServerError, // 500
            HttpStatusCode.BadGateway,          // 502
            HttpStatusCode.ServiceUnavailable,  // 503
            HttpStatusCode.GatewayTimeout,      // 504
            HttpStatusCode.RequestTimeout       // 408
        };

        return retryableCodes.Contains(response.StatusCode);
    }

    private TimeSpan CalculateDelay(int retryAttempt, Exception exception, string? platform)
    {
        // Base delay selon la plateforme
        var baseDelaySeconds = platform?.ToLower() switch
        {
            "facebook" => 2,
            "instagram" => 3,
            "linkedin" => 5,
            "googlemybusiness" => 10,
            "tiktok" => 15,
            _ => 2
        };

        // Backoff exponentiel: base * (2^retry) avec jitter
        var exponentialDelay = baseDelaySeconds * Math.Pow(2, retryAttempt - 1);

        // Ajouter du jitter pour éviter l'effet "thundering herd"
        var jitter = Random.Shared.NextDouble() * 0.3; // ±30% de jitter
        var finalDelay = exponentialDelay * (1 + jitter);

        // Plafonner le délai maximum
        var maxDelaySeconds = platform?.ToLower() switch
        {
            "facebook" => 60,
            "instagram" => 120,
            "linkedin" => 300,
            "googlemybusiness" => 600,
            "tiktok" => 900,
            _ => 120
        };

        finalDelay = Math.Min(finalDelay, maxDelaySeconds);

        _logger.LogDebug("Délai calculé pour {Platform}, tentative {Retry}: {Delay}s",
            platform ?? "unknown", retryAttempt, finalDelay);

        return TimeSpan.FromSeconds(finalDelay);
    }

    private static int GetMaxRetries(string? platform)
    {
        return platform?.ToLower() switch
        {
            "facebook" => 3,
            "instagram" => 3,
            "linkedin" => 4,
            "googlemybusiness" => 5,
            "tiktok" => 5,
            _ => 3
        };
    }

    private static async Task<HttpRequestMessage> CloneHttpRequestMessageAsync(HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Version = request.Version
        };

        // Copier les headers
        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        // Copier le contenu si présent
        if (request.Content != null)
        {
            var content = await request.Content.ReadAsByteArrayAsync();
            clone.Content = new ByteArrayContent(content);

            // Copier les headers de contenu
            foreach (var header in request.Content.Headers)
            {
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        return clone;
    }

    public Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> action, string operationName, string? platform = null, int initialRetryCount = 0, int? maxRetries = null)
    {
        throw new NotImplementedException();
    }

    public Task<HttpResponseMessage> SendWithRetryAsync(HttpClient client, HttpRequestMessage request, string platform)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Configuration de retry pour une plateforme
/// </summary>
public class RetryConfig
{
    public double BaseDelaySeconds { get; set; }
    public int MaxRetries { get; set; }
    public int MaxDelaySeconds { get; set; }
}

