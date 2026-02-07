using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Configuration;
using System.Text;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services;

public class SocialMediaPublisher : ISocialMediaPublisher
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SocialMediaPublisher> _logger;
    private readonly SocialMediaSettings _settings;

    public SocialMediaPublisher(
        HttpClient httpClient,
        ILogger<SocialMediaPublisher> logger,
        IOptions<SocialMediaSettings> settings)
    {
        _httpClient = httpClient;
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task<bool> PublishToFacebookAsync(string content, string? imageUrl, string accessToken, string pageId)
    {
        try
        {
            _logger.LogInformation("Publishing to Facebook page {PageId}", pageId);

            string? mediaId = null;

            // Upload image first if provided
            if (!string.IsNullOrEmpty(imageUrl))
            {
                mediaId = await UploadImageToFacebookAsync(imageUrl, accessToken, pageId);
                if (mediaId == null)
                {
                    _logger.LogWarning("Failed to upload image to Facebook, proceeding with text-only post");
                }
            }

            // Create the post
            var endpoint = $"{_settings.Facebook.BaseUrl}/{_settings.Facebook.ApiVersion}/{pageId}/feed";

            var payload = new Dictionary<string, object>
            {
                { "message", content },
                { "access_token", accessToken }
            };

            if (!string.IsNullOrEmpty(mediaId))
            {
                payload["attached_media"] = new[] { new { media_fbid = mediaId } };
            }

            var json = JsonSerializer.Serialize(payload);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, httpContent);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                var postId = result.GetProperty("id").GetString();
                _logger.LogInformation("Successfully published to Facebook. Post ID: {PostId}", postId);
                return true;
            }
            else
            {
                _logger.LogError("Failed to publish to Facebook. Status: {Status}, Response: {Response}",
                    response.StatusCode, responseContent);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while publishing to Facebook");
            return false;
        }
    }

    private async Task<string?> UploadImageToFacebookAsync(string imageUrl, string accessToken, string pageId)
    {
        try
        {
            var endpoint = $"{_settings.Facebook.BaseUrl}/{_settings.Facebook.ApiVersion}/{pageId}/photos";

            var payload = new
            {
                url = imageUrl,
                published = false, // Upload but don't publish yet
                access_token = accessToken
            };

            var json = JsonSerializer.Serialize(payload);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, httpContent);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                return result.GetProperty("id").GetString();
            }
            else
            {
                _logger.LogError("Failed to upload image to Facebook. Response: {Response}", responseContent);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while uploading image to Facebook");
            return null;
        }
    }

    public async Task<bool> PublishToInstagramAsync(string content, string? imageUrl, string accessToken, string businessAccountId)
    {
        try
        {
            if (string.IsNullOrEmpty(imageUrl))
            {
                _logger.LogWarning("Instagram requires an image or video. Post not published.");
                return false;
            }

            _logger.LogInformation("Publishing to Instagram business account {AccountId}", businessAccountId);

            // Step 1: Create media container
            var createMediaEndpoint = $"{_settings.Instagram.BaseUrl}/{_settings.Instagram.ApiVersion}/{businessAccountId}/media";
            var createMediaPayload = new
            {
                image_url = imageUrl,
                caption = content,
                access_token = accessToken
            };

            var json = JsonSerializer.Serialize(createMediaPayload);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            var createResponse = await _httpClient.PostAsync(createMediaEndpoint, httpContent);
            var createResponseContent = await createResponse.Content.ReadAsStringAsync();

            if (!createResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to create Instagram media container. Status: {Status}, Response: {Response}",
                    createResponse.StatusCode, createResponseContent);
                return false;
            }

            var createResult = JsonSerializer.Deserialize<JsonElement>(createResponseContent);
            var mediaId = createResult.GetProperty("id").GetString();

            // Step 2: Publish the media
            var publishEndpoint = $"{_settings.Instagram.BaseUrl}/{_settings.Instagram.ApiVersion}/{businessAccountId}/media_publish";
            var publishPayload = new
            {
                creation_id = mediaId,
                access_token = accessToken
            };

            json = JsonSerializer.Serialize(publishPayload);
            httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            var publishResponse = await _httpClient.PostAsync(publishEndpoint, httpContent);
            var publishResponseContent = await publishResponse.Content.ReadAsStringAsync();

            if (publishResponse.IsSuccessStatusCode)
            {
                var publishResult = JsonSerializer.Deserialize<JsonElement>(publishResponseContent);
                var postId = publishResult.GetProperty("id").GetString();
                _logger.LogInformation("Successfully published to Instagram. Post ID: {PostId}", postId);
                return true;
            }
            else
            {
                _logger.LogError("Failed to publish Instagram media. Status: {Status}, Response: {Response}",
                    publishResponse.StatusCode, publishResponseContent);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while publishing to Instagram");
            return false;
        }
    }

    public async Task<bool> PublishToLinkedInAsync(string content, string? imageUrl, string accessToken, string organizationId)
    {
        try
        {
            _logger.LogInformation("Publishing to LinkedIn organization {OrganizationId}", organizationId);

            var endpoint = $"{_settings.LinkedIn.BaseUrl}/{_settings.LinkedIn.ApiVersion}/ugcPosts";

            object payload;

            if (!string.IsNullOrEmpty(imageUrl))
            {
                // Upload image first for LinkedIn
                var imageUrn = await UploadImageToLinkedInAsync(imageUrl, accessToken, organizationId);

                if (!string.IsNullOrEmpty(imageUrn))
                {
                    // Post with image
                    payload = new
                    {
                        author = $"urn:li:organization:{organizationId}",
                        lifecycleState = "PUBLISHED",
                        specificContent = new
                        {
                            comLinkedinUgcShareContent = new
                            {
                                shareCommentary = new
                                {
                                    text = content
                                },
                                shareMediaCategory = "IMAGE",
                                media = new[]
                                {
                                    new
                                    {
                                        status = "READY",
                                        description = new
                                        {
                                            text = content.Length > 100 ? content[..100] : content
                                        },
                                        media = imageUrn,
                                        title = new
                                        {
                                            text = "Published via Publimatik"
                                        }
                                    }
                                }
                            }
                        },
                        visibility = new
                        {
                            comLinkedinUgcMemberNetworkVisibility = "PUBLIC"
                        }
                    };
                }
                else
                {
                    // Fallback to text-only post if image upload failed
                    payload = CreateLinkedInTextOnlyPost(content, organizationId);
                }
            }
            else
            {
                // Text-only post
                payload = CreateLinkedInTextOnlyPost(content, organizationId);
            }

            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            var response = await _httpClient.PostAsync(endpoint, httpContent);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                var postId = result.GetProperty("id").GetString();
                _logger.LogInformation("Successfully published to LinkedIn. Post ID: {PostId}", postId);
                return true;
            }
            else
            {
                _logger.LogError("Failed to publish to LinkedIn. Status: {Status}, Response: {Response}",
                    response.StatusCode, responseContent);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while publishing to LinkedIn");
            return false;
        }
        finally
        {
            // Clean up authorization header
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }
    }

    private object CreateLinkedInTextOnlyPost(string content, string organizationId)
    {
        return new
        {
            author = $"urn:li:organization:{organizationId}",
            lifecycleState = "PUBLISHED",
            specificContent = new
            {
                comLinkedinUgcShareContent = new
                {
                    shareCommentary = new
                    {
                        text = content
                    },
                    shareMediaCategory = "NONE"
                }
            },
            visibility = new
            {
                comLinkedinUgcMemberNetworkVisibility = "PUBLIC"
            }
        };
    }

    private Task<string?> UploadImageToLinkedInAsync(string imageUrl, string accessToken, string organizationId)
    {
        try
        {
            // Note: LinkedIn requires a multi-step process for image upload
            // This is a simplified version - in production, you'd need to:
            // 1. Register the upload
            // 2. Upload the binary data
            // 3. Get the asset URN

            _logger.LogWarning("LinkedIn image upload not fully implemented. Using image URL directly.");
            return Task.FromResult<string?>(null); // For now, fallback to text-only posts
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while uploading image to LinkedIn");
            return Task.FromResult<string?>(null);
        }
    }

    public async Task<bool> PublishToGoogleMyBusinessAsync(string content, string? imageUrl, string accessToken, string locationId)
    {
        try
        {
            _logger.LogInformation("Publishing to Google My Business location {LocationId}", locationId);

            // Note: Google My Business API requires specific account and location structure
            var endpoint = $"{_settings.GoogleMyBusiness.BaseUrl}/{_settings.GoogleMyBusiness.ApiVersion}/accounts/{locationId}/locations/{locationId}/localPosts";

            var payload = new
            {
                summary = content,
                topicType = "STANDARD",
                media = !string.IsNullOrEmpty(imageUrl) ? new[]
                {
                    new
                    {
                        googleUrl = imageUrl,
                        mediaFormat = "PHOTO"
                    }
                } : null
            };

            var json = JsonSerializer.Serialize(payload);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            var response = await _httpClient.PostAsync(endpoint, httpContent);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                var postName = result.GetProperty("name").GetString();
                _logger.LogInformation("Successfully published to Google My Business. Post Name: {PostName}", postName);
                return true;
            }
            else
            {
                _logger.LogError("Failed to publish to Google My Business. Status: {Status}, Response: {Response}",
                    response.StatusCode, responseContent);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while publishing to Google My Business");
            return false;
        }
        finally
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }
    }

    public async Task<bool> PublishToTikTokAsync(string content, string? videoUrl, string accessToken, string userId)
    {
        try
        {
            if (string.IsNullOrEmpty(videoUrl))
            {
                _logger.LogWarning("TikTok requires a video. Post not published.");
                return false;
            }

            _logger.LogInformation("Publishing to TikTok user {UserId}", userId);

            var endpoint = $"{_settings.TikTok.BaseUrl}/{_settings.TikTok.ApiVersion}/share/video/upload/";

            var payload = new
            {
                video = new
                {
                    video_url = videoUrl,
                    caption = content,
                    privacy_level = "MUTUAL_FOLLOW_FRIEND", // Can be "PUBLIC_TO_EVERYONE", "MUTUAL_FOLLOW_FRIEND", "SELF_ONLY"
                    disable_duet = false,
                    disable_comment = false,
                    disable_stitch = false,
                    video_cover_timestamp_ms = 1000
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            var response = await _httpClient.PostAsync(endpoint, httpContent);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<JsonElement>(responseContent);

                // TikTok returns different response structure
                if (result.TryGetProperty("data", out var data) &&
                    data.TryGetProperty("publish_id", out var publishId))
                {
                    _logger.LogInformation("Successfully published to TikTok. Publish ID: {PublishId}", publishId.GetString());
                    return true;
                }

                _logger.LogInformation("Successfully submitted to TikTok. Response: {Response}", responseContent);
                return true;
            }
            else
            {
                _logger.LogError("Failed to publish to TikTok. Status: {Status}, Response: {Response}",
                    response.StatusCode, responseContent);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while publishing to TikTok");
            return false;
        }
        finally
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }
    }
}