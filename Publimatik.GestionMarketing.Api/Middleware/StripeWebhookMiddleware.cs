using Microsoft.AspNetCore.Mvc;
using Stripe;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Publimatik.GestionMarketing.Api.Middleware;

/// <summary>
/// 🔒 Middleware de validation des webhooks Stripe
/// </summary>
public class StripeWebhookValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<StripeWebhookValidationMiddleware> _logger;
    private readonly string? _webhookSecret; // Rendu nullable
    private readonly int _timestampToleranceMinutes;

    public StripeWebhookValidationMiddleware(
        RequestDelegate next,
        ILogger<StripeWebhookValidationMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        // Ne pas lancer d'exception ici, la vérification se fera dans InvokeAsync
        _webhookSecret = configuration["Stripe:WebhookSecret"]; 
        _timestampToleranceMinutes = configuration.GetValue<int>("Stripe:WebhookSettings:TimestampToleranceMinutes", 5);

        if (string.IsNullOrEmpty(_webhookSecret))
        {
            _logger.LogWarning("Le secret du webhook Stripe n'est pas configuré. Le middleware de validation sera inactif.");
        }
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Ne traiter que les webhooks Stripe
        if (!context.Request.Path.StartsWithSegments("/api/subscriptions/webhook"))
        {
            await _next(context);
            return;
        }

        // Si le secret n'est pas configuré, on ne peut pas valider. On logue et on arrête le traitement.
        if (string.IsNullOrEmpty(_webhookSecret))
        {
            _logger.LogError("Impossible de valider le webhook Stripe car le secret n'est pas configuré.");
            context.Response.StatusCode = 500; // Internal Server Error
            await context.Response.WriteAsync("Webhook secret is not configured on the server.");
            return;
        }

        try
        {
            // Lire le body de la requête
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            // Récupérer la signature Stripe
            if (!context.Request.Headers.TryGetValue("Stripe-Signature", out var stripeSignature))
            {
                _logger.LogWarning("Webhook reçu sans signature Stripe de {RemoteIP}", 
                    context.Connection.RemoteIpAddress);
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync("Missing Stripe signature");
                return;
            }

            // Valider la signature
            if (!IsValidStripeSignature(body, stripeSignature!, _webhookSecret, _timestampToleranceMinutes))
            {
                _logger.LogWarning("Signature Stripe invalide pour webhook de {RemoteIP}", 
                    context.Connection.RemoteIpAddress);
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync("Invalid Stripe signature");
                return;
            }

            // Stocker le body validé dans les items du contexte pour éviter de le relire
            context.Items["StripeWebhookBody"] = body;

            _logger.LogDebug("Webhook Stripe validé avec succès");
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du webhook Stripe");
            context.Response.StatusCode = 500;
            await context.Response.WriteAsync("Webhook validation failed");
        }
    }

    private static bool IsValidStripeSignature(string payload, string signature, string secret, int toleranceMinutes)
    {
        try
        {
            var elements = signature.Split(',');
            var timestamp = string.Empty;
            var signatures = new List<string>();

            foreach (var element in elements)
            {
                var keyValue = element.Split('=', 2);
                if (keyValue.Length == 2)
                {
                    switch (keyValue[0])
                    {
                        case "t":
                            timestamp = keyValue[1];
                            break;
                        case "v1":
                            signatures.Add(keyValue[1]);
                            break;
                    }
                }
            }

            if (string.IsNullOrEmpty(timestamp) || signatures.Count == 0)
                return false;

            // Vérifier que le timestamp n'est pas trop ancien
            if (!long.TryParse(timestamp, out var timestampSeconds))
                return false;

            var timestampDateTime = DateTimeOffset.FromUnixTimeSeconds(timestampSeconds);
            var timeDifference = DateTimeOffset.UtcNow - timestampDateTime;
            
            if (Math.Abs(timeDifference.TotalMinutes) > toleranceMinutes)
                return false;

            // Calculer la signature attendue
            var signedPayload = $"{timestamp}.{payload}";
            var secretBytes = Encoding.UTF8.GetBytes(secret);
            var payloadBytes = Encoding.UTF8.GetBytes(signedPayload);

            using var hmac = new HMACSHA256(secretBytes);
            var computedHash = hmac.ComputeHash(payloadBytes);
            var computedSignature = Convert.ToHexString(computedHash).ToLower();

            // Comparer avec les signatures fournies
            return signatures.Any(sig => string.Equals(sig, computedSignature, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception)
        {
            return false;
        }
    }
}

/// <summary>
/// 📊 Middleware de métriques pour les webhooks Stripe
/// </summary>
public class StripeWebhookMetricsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<StripeWebhookMetricsMiddleware> _logger;
    private readonly bool _metricsEnabled;

    // Compteurs de métriques simples sans dépendance Prometheus
    private static readonly Dictionary<string, long> _webhookCounters = new();
    private static readonly object _counterLock = new();

    public StripeWebhookMetricsMiddleware(
        RequestDelegate next, 
        ILogger<StripeWebhookMetricsMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _metricsEnabled = configuration.GetValue<bool>("Stripe:WebhookSettings:EnableMetrics", true);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api/subscriptions/webhook"))
        {
            await _next(context);
            return;
        }

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var eventType = "unknown";
        var status = "unknown";
        var remoteIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        try
        {
            // Tenter d'extraire le type d'événement du body
            if (context.Items.TryGetValue("StripeWebhookBody", out var bodyObj) && bodyObj is string body)
            {
                try
                {
                    eventType = ExtractEventTypeFromJson(body);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Impossible d'extraire le type d'événement pour les métriques");
                }
            }

            await _next(context);

            status = context.Response.StatusCode switch
            {
                200 => "success",
                400 => "bad_request",
                401 => "unauthorized",
                404 => "not_found",
                500 => "error",
                _ => "other"
            };
        }
        catch (Exception ex)
        {
            status = "exception";
            _logger.LogError(ex, "Erreur lors du traitement du webhook Stripe");
            throw;
        }
        finally
        {
            stopwatch.Stop();
            
            if (_metricsEnabled)
            {
                // Enregistrer les métriques simples
                RecordMetrics(eventType, status, stopwatch.ElapsedMilliseconds);
            }

            _logger.LogInformation("Webhook Stripe traité: Type={EventType}, Status={Status}, Duration={Duration}ms, IP={RemoteIP}",
                eventType, status, stopwatch.ElapsedMilliseconds, remoteIp);
        }
    }

    private static string ExtractEventTypeFromJson(string jsonBody)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonBody);
            if (doc.RootElement.TryGetProperty("type", out var typeElement))
            {
                return typeElement.GetString() ?? "unknown";
            }
        }
        catch
        {
            // Ignore les erreurs de parsing
        }
        return "unknown";
    }

    private static void RecordMetrics(string eventType, string status, long durationMs)
    {
        lock (_counterLock)
        {
            var key = $"{eventType}_{status}";
            _webhookCounters.TryGetValue(key, out var currentCount);
            _webhookCounters[key] = currentCount + 1;
        }
    }

    public static Dictionary<string, long> GetMetrics()
    {
        lock (_counterLock)
        {
            return new Dictionary<string, long>(_webhookCounters);
        }
    }
}

/// <summary>
/// 🔄 Middleware de retry automatique pour les webhooks Stripe
/// </summary>
public class StripeWebhookRetryMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<StripeWebhookRetryMiddleware> _logger;
    private readonly int[] _retryDelays;
    private readonly bool _retryEnabled;

    public StripeWebhookRetryMiddleware(
        RequestDelegate next,
        ILogger<StripeWebhookRetryMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _retryEnabled = configuration.GetValue<bool>("Stripe:WebhookSettings:EnableRetry", true);
        _retryDelays = configuration.GetSection("Stripe:WebhookSettings:RetryDelaySeconds")
            .Get<int[]>() ?? new[] { 1, 3, 5 };
    }
     
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api/subscriptions/webhook") || !_retryEnabled)
        {
            await _next(context);
            return;
        }

        Exception? lastException = null;
        var attempt = 0;
        var maxRetries = _retryDelays.Length;

        while (attempt <= maxRetries)
        {
            try
            {
                // Réinitialiser le body stream pour les tentatives suivantes
                if (attempt > 0 && context.Request.Body.CanSeek)
                {
                    context.Request.Body.Position = 0;
                }

                await _next(context);

                // Si on arrive ici sans exception et avec un code de succès, c'est bon
                if (context.Response.StatusCode < 400)
                {
                    if (attempt > 0)
                    {
                        _logger.LogInformation("Webhook Stripe traité avec succès après {Attempts} tentatives", attempt + 1);
                    }
                    return;
                }

                // Code d'erreur client (4xx) - ne pas retry
                if (context.Response.StatusCode >= 400 && context.Response.StatusCode < 500)
                {
                    _logger.LogWarning("Webhook Stripe échoué avec code client {StatusCode} - pas de retry", context.Response.StatusCode);
                    return;
                }

                // Code d'erreur serveur (5xx) - retry possible
                if (attempt < maxRetries)
                {
                    _logger.LogWarning("Webhook Stripe échoué avec code {StatusCode} - tentative {Attempt}/{MaxRetries}", 
                        context.Response.StatusCode, attempt + 1, maxRetries + 1);
                    
                    await Task.Delay(TimeSpan.FromSeconds(_retryDelays[attempt]));
                    attempt++;
                    
                    // Réinitialiser la réponse pour la prochaine tentative
                    if (!context.Response.HasStarted)
                    {
                        context.Response.Clear();
                    }
                    continue;
                }

                break;
            }
            catch (Exception ex)
            {
                lastException = ex;
                
                if (attempt < maxRetries)
                {
                    _logger.LogWarning(ex, "Webhook Stripe échoué - tentative {Attempt}/{MaxRetries}", 
                        attempt + 1, maxRetries + 1);
                    
                    await Task.Delay(TimeSpan.FromSeconds(_retryDelays[attempt]));
                    attempt++;
                    
                    // Réinitialiser la réponse pour la prochaine tentative
                    if (!context.Response.HasStarted)
                    {
                        context.Response.Clear();
                    }
                    continue;
                }

                break;
            }
        }

        // Si on arrive ici, toutes les tentatives ont échoué
        _logger.LogError(lastException, "Webhook Stripe échoué après {MaxRetries} tentatives", maxRetries + 1);
        
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = 500;
            await context.Response.WriteAsync("Webhook processing failed after retries");
        }
    }
}

/// <summary>
/// 🛡️ Middleware de limitation de taux pour les webhooks Stripe
/// </summary>
public class StripeWebhookRateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<StripeWebhookRateLimitMiddleware> _logger;
    private readonly int _maxRequestsPerMinute;
    private readonly Dictionary<string, List<DateTime>> _requestTracker = new();
    private readonly object _trackerLock = new();

    public StripeWebhookRateLimitMiddleware(
        RequestDelegate next,
        ILogger<StripeWebhookRateLimitMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _maxRequestsPerMinute = configuration.GetValue<int>("Stripe:WebhookSettings:MaxRequestsPerMinute", 60);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api/subscriptions/webhook"))
        {
            await _next(context);
            return;
        }

        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var now = DateTime.UtcNow;
        bool rateLimitExceeded = false;

        lock (_trackerLock)
        {
            if (!_requestTracker.ContainsKey(clientIp))
            {
                _requestTracker[clientIp] = new List<DateTime>();
            }

            var requests = _requestTracker[clientIp];
            
            // Supprimer les requêtes anciennes (plus d'une minute)
            requests.RemoveAll(r => (now - r).TotalMinutes > 1);

            // Vérifier la limite
            if (requests.Count >= _maxRequestsPerMinute)
            {
                rateLimitExceeded = true;
                _logger.LogWarning("Rate limit dépassé pour l'IP {ClientIP}: {RequestCount} requêtes", 
                    clientIp, requests.Count);
            }
            else
            {
                // Ajouter la requête actuelle
                requests.Add(now);
            }
        }

        if (rateLimitExceeded)
        {
            context.Response.StatusCode = 429;
            context.Response.Headers.Append("Retry-After", "60");
            await context.Response.WriteAsync("Rate limit exceeded");
            return;
        }

        await _next(context);
    }
}

/// <summary>
/// 🔧 Extensions pour enregistrer les middlewares Stripe
/// </summary>
public static class StripeMiddlewareExtensions
{
    /// <summary>
    /// Ajouter tous les middlewares Stripe dans le bon ordre
    /// </summary>
    public static IApplicationBuilder UseStripeWebhooks(this IApplicationBuilder builder)
    {
        return builder
            .UseMiddleware<StripeWebhookRateLimitMiddleware>()
            .UseMiddleware<StripeWebhookValidationMiddleware>()
            .UseMiddleware<StripeWebhookMetricsMiddleware>()
            .UseMiddleware<StripeWebhookRetryMiddleware>();
    }

    /// <summary>
    /// Ajouter seulement la validation Stripe
    /// </summary>
    public static IApplicationBuilder UseStripeWebhookValidation(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<StripeWebhookValidationMiddleware>();
    }

    /// <summary>
    /// Ajouter seulement les métriques Stripe
    /// </summary>
    public static IApplicationBuilder UseStripeWebhookMetrics(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<StripeWebhookMetricsMiddleware>();
    }

    /// <summary>
    /// Ajouter seulement la limitation de taux
    /// </summary>
    public static IApplicationBuilder UseStripeWebhookRateLimit(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<StripeWebhookRateLimitMiddleware>();
    }
}

/// <summary>
/// 🛠️ Helper pour extraire les informations des webhooks Stripe
/// </summary>
public class StripeWebhookHelper
{
    private readonly ILogger<StripeWebhookHelper> _logger;

    public StripeWebhookHelper(ILogger<StripeWebhookHelper> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Extraire l'événement Stripe du contexte HTTP
    /// </summary>
    public Event? GetStripeEvent(HttpContext context)
    {
        if (!context.Items.TryGetValue("StripeWebhookBody", out var bodyObj) || bodyObj is not string body)
        {
            return null;
        }

        try
        {
            return EventUtility.ConstructEvent(body, 
                context.Request.Headers["Stripe-Signature"], 
                GetWebhookSecret(context));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la construction de l'événement Stripe");
            return null;
        }
    }

    /// <summary>
    /// Extraire les métadonnées utiles d'un événement Stripe
    /// </summary>
    public Dictionary<string, object> ExtractEventMetadata(Event stripeEvent)
    {
        var metadata = new Dictionary<string, object>
        {
            ["event_id"] = stripeEvent.Id,
            ["event_type"] = stripeEvent.Type,
            ["created"] = stripeEvent.Created,
            ["livemode"] = stripeEvent.Livemode,
            ["api_version"] = stripeEvent.ApiVersion ?? "unknown"
        };

        try
        {
            // Ajouter des informations spécifiques selon le type d'objet
            switch (stripeEvent.Data.Object)
            {
                case Subscription subscription:
                    metadata["subscription_id"] = subscription.Id;
                    metadata["customer_id"] = subscription.CustomerId;
                    metadata["status"] = subscription.Status;
                    if (subscription.Items?.Data?.Any() == true)
                    {
                        var firstItem = subscription.Items.Data.First();
                        metadata["price_id"] = firstItem.Price.Id;
                        metadata["product_id"] = firstItem.Price.ProductId;
                    }
                    break;

                case Invoice invoice:
                    metadata["invoice_id"] = invoice.Id;
                    metadata["customer_id"] = invoice.CustomerId;
                    metadata["status"] = invoice.Status;
                    metadata["amount_paid"] = invoice.AmountPaid;
                    metadata["currency"] = invoice.Currency;
                    // Vérifier si l'invoice a des lignes avec subscription
                    if (invoice.Lines?.Data?.Any() == true)
                    {
                        var firstLine = invoice.Lines.Data.First();
                        if (!string.IsNullOrEmpty(firstLine.SubscriptionId))
                        {
                            metadata["subscription_id"] = firstLine.SubscriptionId;
                        }
                    }
                    break;

                case Customer customer:
                    metadata["customer_id"] = customer.Id;
                    metadata["email"] = customer.Email ?? "unknown";
                    break;

                case PaymentMethod paymentMethod:
                    metadata["payment_method_id"] = paymentMethod.Id;
                    metadata["payment_method_type"] = paymentMethod.Type;
                    metadata["customer_id"] = paymentMethod.CustomerId ?? "unknown";
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Erreur lors de l'extraction des métadonnées pour l'événement {EventId}", stripeEvent.Id);
        }

        return metadata;
    }

    /// <summary>
    /// Vérifier si un événement doit être traité (éviter les doublons)
    /// </summary>
    public bool ShouldProcessEvent(Event stripeEvent, IServiceProvider serviceProvider)
    {
        // Ici vous pourriez implémenter une logique de déduplication
        // Par exemple, vérifier dans une cache ou base de données si l'événement a déjà été traité
        
        _logger.LogDebug("Vérification de l'événement {EventId} - Type: {EventType}", stripeEvent.Id, stripeEvent.Type);
        
        return true;
    }

    /// <summary>
    /// Marquer un événement comme traité
    /// </summary>
    public async Task MarkEventAsProcessedAsync(Event stripeEvent, bool success, string? error, IServiceProvider serviceProvider)
    {
        _logger.LogInformation("Événement Stripe {EventId} marqué comme {Status}: {Error}",
            stripeEvent.Id, success ? "traité" : "échoué", error ?? "N/A");
        
        // Ici vous pourriez sauvegarder le statut de traitement en base de données
        await Task.CompletedTask;
    }

    private string GetWebhookSecret(HttpContext context)
    {
        var configuration = context.RequestServices.GetRequiredService<IConfiguration>();
        // La validation se fait maintenant dans le middleware, mais on garde une vérification ici pour la construction de l'événement
        return configuration["Stripe:WebhookSecret"] ?? 
            throw new InvalidOperationException("Stripe webhook secret not configured. This should have been caught by the validation middleware.");
    }
}

/// <summary>
/// 📈 Service de métriques pour les webhooks Stripe
/// </summary>
public interface IStripeWebhookMetricsService
{
    Dictionary<string, long> GetWebhookMetrics();
    void RecordWebhookEvent(string eventType, string status, long durationMs);
    Task<Dictionary<string, object>> GetDetailedMetricsAsync();
}

public class StripeWebhookMetricsService : IStripeWebhookMetricsService
{
    private readonly ILogger<StripeWebhookMetricsService> _logger;
    private static readonly Dictionary<string, long> _metrics = new();
    private static readonly object _metricsLock = new();

    public StripeWebhookMetricsService(ILogger<StripeWebhookMetricsService> logger)
    {
        _logger = logger;
    }

    public Dictionary<string, long> GetWebhookMetrics()
    {
        return StripeWebhookMetricsMiddleware.GetMetrics();
    }

    public void RecordWebhookEvent(string eventType, string status, long durationMs)
    {
        lock (_metricsLock)
        {
            var key = $"{eventType}_{status}";
            _metrics.TryGetValue(key, out var currentCount);
            _metrics[key] = currentCount + 1;

            var durationKey = $"{eventType}_duration_total";
            _metrics.TryGetValue(durationKey, out var currentDuration);
            _metrics[durationKey] = currentDuration + durationMs;
        }
    }

    public async Task<Dictionary<string, object>> GetDetailedMetricsAsync()
    {
        var metrics = GetWebhookMetrics();
        var detailedMetrics = new Dictionary<string, object>
        {
            ["total_webhooks"] = metrics.Values.Sum(),
            ["by_event_type"] = new Dictionary<string, object>(),
            ["by_status"] = new Dictionary<string, object>(),
            ["collection_time"] = DateTime.UtcNow
        };

        await Task.CompletedTask;
        return detailedMetrics;
    }
}