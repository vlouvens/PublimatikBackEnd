using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Configuration;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de publication sur les réseaux sociaux avec retry policies et rate limiting intelligents
/// Optimisé pour .NET 9 avec performance et sécurité améliorées
/// </summary>
public class EnhancedSocialMediaPublisher : ISocialMediaPublisher
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<EnhancedSocialMediaPublisher> _logger;
    private readonly SocialMediaSettings _settings;
    private readonly IRateLimitService _rateLimitService;
    private readonly IRetryPolicyService _retryPolicyService;

    // Configuration des rate limits par plateforme (en req/heure)
    private static readonly Dictionary<string, int> PlatformRateLimits = new()
    {
        { "facebook", 600 },
        { "instagram", 240 },
        { "linkedin", 180 },
        { "googlemybusiness", 120 },
        { "tiktok", 100 }
    };

    public EnhancedSocialMediaPublisher(
        HttpClient httpClient,
        ILogger<EnhancedSocialMediaPublisher> logger,
        IOptions<SocialMediaSettings> settings,
        IRateLimitService rateLimitService,
        IRetryPolicyService retryPolicyService)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _rateLimitService = rateLimitService ?? throw new ArgumentNullException(nameof(rateLimitService));
        _retryPolicyService = retryPolicyService ?? throw new ArgumentNullException(nameof(retryPolicyService));
        
        // Configuration du HttpClient pour les performances
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<bool> PublishToFacebookAsync(string content, string? imageUrl, string accessToken, string pageId)
    {
        const string platform = "facebook";
        const string endpoint = "feed";
        
        return await _retryPolicyService.ExecuteWithRetryAsync(async () =>
        {
            // Vérification préalable du rate limit avec attente optimisée
            if (!await CheckRateLimitAsync(platform, endpoint))
                return false;

            try
            {
                _logger.LogInformation("?? Publication Facebook - Page: {PageId}", pageId);

                // Upload image en parallèle si nécessaire
                string? mediaId = null;
                if (!string.IsNullOrEmpty(imageUrl))
                {
                    mediaId = await UploadImageToFacebookAsync(imageUrl, accessToken, pageId);
                    if (mediaId == null)
                    {
                        _logger.LogWarning("?? Échec upload image, publication sans média");
                    }
                }

                // Construction de la requête optimisée
                var requestUrl = $"{_settings.Facebook.BaseUrl}/{_settings.Facebook.ApiVersion}/{pageId}/feed";
                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
                
                var payload = new Dictionary<string, object>
                {
                    { "message", content },
                    { "access_token", accessToken }
                };

                if (!string.IsNullOrEmpty(mediaId))
                {
                    payload["attached_media"] = new[] { new { media_fbid = mediaId } };
                }

                var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                var json = JsonSerializer.Serialize(payload, jsonOptions);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                // Exécution avec monitoring des performances
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                var response = await _httpClient.SendAsync(request, cts.Token);
                var responseContent = await response.Content.ReadAsStringAsync(cts.Token);

                // Traitement intelligent des headers de rate limit
                await ProcessRateLimitHeaders(response, platform, endpoint);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    var postId = result.GetProperty("id").GetString();
                    _logger.LogInformation("? Publication Facebook réussie - Post ID: {PostId}", postId);
                    return true;
                }
                else
                {
                    await HandleApiErrorAsync(response, responseContent, platform, endpoint, "Facebook");
                    return false;
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("?? Timeout lors de la publication Facebook");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "? Erreur critique lors de la publication Facebook");
                throw;
            }
        }, $"Facebook publication to {pageId}", platform);
    }

    public async Task<bool> PublishToInstagramAsync(string content, string? imageUrl, string accessToken, string businessAccountId)
    {
        const string platform = "instagram";
        const string endpoint = "media";

        if (string.IsNullOrEmpty(imageUrl))
        {
            _logger.LogWarning("? Instagram nécessite une image. Publication annulée.");
            return false;
        }

        return await _retryPolicyService.ExecuteWithRetryAsync(async () =>
        {
            if (!await CheckRateLimitAsync(platform, endpoint))
                return false;

            try
            {
                _logger.LogInformation("?? Publication Instagram - Account: {AccountId}", businessAccountId);

                // Étape 1: Créer le conteneur média
                var mediaId = await CreateInstagramMediaContainerAsync(imageUrl, content, accessToken, businessAccountId);
                if (string.IsNullOrEmpty(mediaId))
                {
                    _logger.LogError("? Échec création conteneur média Instagram");
                    return false;
                }

                // Optimisation : délai minimal nécessaire
                await Task.Delay(1500); // Instagram nécessite un délai pour traiter le média

                // Étape 2: Publier le média
                return await PublishInstagramMediaAsync(mediaId, accessToken, businessAccountId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "? Erreur critique lors de la publication Instagram");
                throw;
            }
        }, $"Instagram publication to {businessAccountId}", platform);
    }

    public async Task<bool> PublishToLinkedInAsync(string content, string? imageUrl, string accessToken, string organizationId)
    {
        const string platform = "linkedin";
        const string endpoint = "ugcPosts";

        return await _retryPolicyService.ExecuteWithRetryAsync(async () =>
        {
            if (!await CheckRateLimitAsync(platform, endpoint))
                return false;

            try
            {
                _logger.LogInformation("?? Publication LinkedIn - Org: {OrganizationId}", organizationId);

                var requestUrl = $"{_settings.LinkedIn.BaseUrl}/{_settings.LinkedIn.ApiVersion}/ugcPosts";
                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                var payload = CreateLinkedInPayload(content, imageUrl, organizationId);
                var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                var json = JsonSerializer.Serialize(payload, jsonOptions);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                var response = await _httpClient.SendAsync(request, cts.Token);
                var responseContent = await response.Content.ReadAsStringAsync(cts.Token);

                await ProcessRateLimitHeaders(response, platform, endpoint);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    var postId = result.GetProperty("id").GetString();
                    _logger.LogInformation("? Publication LinkedIn réussie - Post ID: {PostId}", postId);
                    return true;
                }
                else
                {
                    await HandleApiErrorAsync(response, responseContent, platform, endpoint, "LinkedIn");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "? Erreur critique lors de la publication LinkedIn");
                throw;
            }
        }, $"LinkedIn publication to {organizationId}", platform);
    }

    public async Task<bool> PublishToGoogleMyBusinessAsync(string content, string? imageUrl, string accessToken, string locationId)
    {
        const string platform = "googlemybusiness";
        const string endpoint = "localPosts";

        return await _retryPolicyService.ExecuteWithRetryAsync(async () =>
        {
            if (!await CheckRateLimitAsync(platform, endpoint))
                return false;

            try
            {
                _logger.LogInformation("?? Publication Google My Business - Location: {LocationId}", locationId);

                var requestUrl = $"{_settings.GoogleMyBusiness.BaseUrl}/{_settings.GoogleMyBusiness.ApiVersion}/accounts/{locationId}/locations/{locationId}/localPosts";
                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                var payload = new
                {
                    summary = content,
                    topicType = "STANDARD",
                    media = !string.IsNullOrEmpty(imageUrl) ? new []
                    {
                        new { googleUrl = imageUrl, mediaFormat = "PHOTO" }
                    } : null
                };

                var json = JsonSerializer.Serialize(payload);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var response = await _httpClient.SendAsync(request, cts.Token);
                var responseContent = await response.Content.ReadAsStringAsync(cts.Token);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    var postName = result.GetProperty("name").GetString();
                    _logger.LogInformation("? Publication Google My Business réussie - Post Name: {PostName}", postName);
                    return true;
                }
                else
                {
                    await HandleApiErrorAsync(response, responseContent, platform, endpoint, "Google My Business");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "? Erreur critique lors de la publication Google My Business");
                throw;
            }
        }, $"Google My Business publication to {locationId}", platform);
    }

    public async Task<bool> PublishToTikTokAsync(string content, string? videoUrl, string accessToken, string userId)
    {
        const string platform = "tiktok";
        const string endpoint = "video/upload";

        if (string.IsNullOrEmpty(videoUrl))
        {
            _logger.LogWarning("? TikTok nécessite une vidéo. Publication annulée.");
            return false;
        }

        return await _retryPolicyService.ExecuteWithRetryAsync(async () =>
        {
            if (!await CheckRateLimitAsync(platform, endpoint))
                return false;

            try
            {
                _logger.LogInformation("?? Publication TikTok - User: {UserId}", userId);

                var requestUrl = $"{_settings.TikTok.BaseUrl}/{_settings.TikTok.ApiVersion}/share/video/upload/";
                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                var payload = new
                {
                    video = new
                    {
                        video_url = videoUrl,
                        caption = content,
                        privacy_level = "MUTUAL_FOLLOW_FRIEND",
                        disable_duet = false,
                        disable_comment = false,
                        disable_stitch = false,
                        video_cover_timestamp_ms = 1000
                    }
                };

                var json = JsonSerializer.Serialize(payload);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(45)); // TikTok peut être plus lent
                var response = await _httpClient.SendAsync(request, cts.Token);
                var responseContent = await response.Content.ReadAsStringAsync(cts.Token);

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    
                    if (result.TryGetProperty("data", out var data) && 
                        data.TryGetProperty("publish_id", out var publishId))
                    {
                        _logger.LogInformation("? Publication TikTok réussie - Publish ID: {PublishId}", publishId.GetString());
                    }
                    else
                    {
                        _logger.LogInformation("? Soumission TikTok réussie");
                    }
                    return true;
                }
                else
                {
                    await HandleApiErrorAsync(response, responseContent, platform, endpoint, "TikTok");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "? Erreur critique lors de la publication TikTok");
                throw;
            }
        }, $"TikTok publication to {userId}", platform);
    }

    #region Méthodes Helper Optimisées

    private async Task<bool> CheckRateLimitAsync(string platform, string endpoint)
    {
        if (!await _rateLimitService.CanMakeRequestAsync(platform, endpoint))
        {
            var waitTime = await _rateLimitService.GetWaitTimeAsync(platform, endpoint);
            _logger.LogWarning("? Rate limit atteint pour {Platform}, attente de {WaitTime}ms", platform, waitTime.TotalMilliseconds);
            
            // Optimisation : attente non-bloquante pour l'application
            if (waitTime > TimeSpan.FromSeconds(30))
            {
                _logger.LogWarning("? Attente trop longue ({Wait}s), abandon de la publication", waitTime.TotalSeconds);
                return false;
            }
            
            await Task.Delay(waitTime);
        }
        return true;
    }

    private async Task ProcessRateLimitHeaders(HttpResponseMessage response, string platform, string endpoint)
    {
        try
        {
            // Facebook/Instagram
            if (platform is "facebook" or "instagram" && 
                response.Headers.TryGetValues("x-app-usage", out var usageValues))
            {
                var usage = JsonSerializer.Deserialize<Dictionary<string, int>>(usageValues.First());
                if (usage.TryGetValue("call_count", out var callCount))
                {
                    var limit = PlatformRateLimits.GetValueOrDefault(platform, 600);
                    var remaining = Math.Max(0, limit - callCount);
                    await _rateLimitService.RecordRequestAsync(platform, endpoint, remaining, TimeSpan.FromHours(1));
                }
            }
            // LinkedIn
            else if (platform == "linkedin" && response.Headers.TryGetValues("x-restli-protocol-version", out _))
            {
                await _rateLimitService.RecordRequestAsync(platform, endpoint, 180, TimeSpan.FromMinutes(15));
            }
            // Autres plateformes
            else
            {
                var limit = PlatformRateLimits.GetValueOrDefault(platform, 100);
                await _rateLimitService.RecordRequestAsync(platform, endpoint, limit - 1, TimeSpan.FromHours(1));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "?? Erreur lors du traitement des headers de rate limit");
        }
    }

    private async Task HandleApiErrorAsync(HttpResponseMessage response, string responseContent, string platform, string endpoint, string platformName)
    {
        var statusCode = (int)response.StatusCode;
        
        if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            var retryAfter = response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 3600;
            await _rateLimitService.HandleRateLimitAsync(platform, endpoint, (int)retryAfter);
            _logger.LogWarning("?? Rate limit {Platform} - Retry après {RetryAfter}s", platformName, retryAfter);
        }
        else
        {
            // Logs sécurisés sans tokens
            _logger.LogError("? Erreur API {Platform} [{Status}]: {Response}", 
                platformName, statusCode, 
                responseContent.Length > 500 ? responseContent[..500] + "..." : responseContent);
        }
    }

    private async Task<string?> CreateInstagramMediaContainerAsync(string imageUrl, string content, string accessToken, string businessAccountId)
    {
        try
        {
            var createMediaUrl = $"{_settings.Instagram.BaseUrl}/{_settings.Instagram.ApiVersion}/{businessAccountId}/media";
            using var request = new HttpRequestMessage(HttpMethod.Post, createMediaUrl);
            
            var payload = new
            {
                image_url = imageUrl,
                caption = content,
                access_token = accessToken
            };

            var json = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var response = await _httpClient.SendAsync(request, cts.Token);
            var responseContent = await response.Content.ReadAsStringAsync(cts.Token);

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                return result.GetProperty("id").GetString();
            }
            
            _logger.LogWarning("?? Échec création conteneur Instagram: {Response}", responseContent);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "?? Erreur création conteneur Instagram");
            return null;
        }
    }

    private async Task<bool> PublishInstagramMediaAsync(string mediaId, string accessToken, string businessAccountId)
    {
        var publishUrl = $"{_settings.Instagram.BaseUrl}/{_settings.Instagram.ApiVersion}/{businessAccountId}/media_publish";
        using var request = new HttpRequestMessage(HttpMethod.Post, publishUrl);
        
        var payload = new
        {
            creation_id = mediaId,
            access_token = accessToken
        };

        var json = JsonSerializer.Serialize(payload);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var response = await _httpClient.SendAsync(request, cts.Token);
        var responseContent = await response.Content.ReadAsStringAsync(cts.Token);

        if (response.IsSuccessStatusCode)
        {
            var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
            var postId = result.GetProperty("id").GetString();
            _logger.LogInformation("? Publication Instagram réussie - Post ID: {PostId}", postId);
            return true;
        }

        await HandleApiErrorAsync(response, responseContent, "instagram", "media_publish", "Instagram");
        return false;
    }

    private static object CreateLinkedInPayload(string content, string? imageUrl, string organizationId)
    {
        var basePayload = new
        {
            author = $"urn:li:organization:{organizationId}",
            lifecycleState = "PUBLISHED",
            visibility = new { comLinkedinUgcMemberNetworkVisibility = "PUBLIC" }
        };

        if (!string.IsNullOrEmpty(imageUrl))
        {
            return new
            {
                basePayload.author,
                basePayload.lifecycleState,
                specificContent = new
                {
                    comLinkedinUgcShareContent = new
                    {
                        shareCommentary = new { text = content },
                        shareMediaCategory = "IMAGE",
                        media = new[]
                        {
                            new
                            {
                                status = "READY",
                                description = new { text = content.Length > 100 ? content[..100] : content },
                                media = imageUrl,
                                title = new { text = "Published via Publimatik" }
                            }
                        }
                    }
                },
                basePayload.visibility
            };
        }
        
        return new
        {
            basePayload.author,
            basePayload.lifecycleState,
            specificContent = new
            {
                comLinkedinUgcShareContent = new
                {
                    shareCommentary = new { text = content },
                    shareMediaCategory = "NONE"
                }
            },
            basePayload.visibility
        };
    }

    private async Task<string?> UploadImageToFacebookAsync(string imageUrl, string accessToken, string pageId)
    {
        try
        {
            var endpoint = $"{_settings.Facebook.BaseUrl}/{_settings.Facebook.ApiVersion}/{pageId}/photos";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            
            var payload = new
            {
                url = imageUrl,
                published = false,
                access_token = accessToken
            };

            var json = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var response = await _httpClient.SendAsync(request, cts.Token);
            var responseContent = await response.Content.ReadAsStringAsync(cts.Token);

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                return result.GetProperty("id").GetString();
            }
            
            _logger.LogWarning("?? Échec upload image Facebook: {Status}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "?? Erreur upload image Facebook");
            return null;
        }
    }

    #endregion
}