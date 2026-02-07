using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Publimatik.Marketing.Application.Configuration;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.DTOs.SocialMedia;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services.SocialMedia
{
    /// <summary>
    /// Service avancé de gestion des plateformes sociales avec validation,
    /// cache intelligent et gestion des limites par plateforme
    /// </summary>
    public class SocialMediaPlatformService
    {
        private readonly IPlatformRepository _platformRepository;
        private readonly ISocialMediaAccountRepository _accountRepository;
        private readonly IDistributedCache _cache;
        private readonly ILogger<SocialMediaPlatformService> _logger;
        private readonly PublishingSettings _settings;

        // Configuration des plateformes supportées
        private static readonly Dictionary<string, PlatformConfiguration> PlatformConfigs = new()
        {
            ["facebook"] = new()
            {
                Name = "Facebook",
                DisplayName = "Facebook",
                RequiredScopes = new[] { "pages_manage_posts", "pages_read_engagement", "pages_show_list" },
                SupportedMediaTypes = new[] { "image", "video", "link" },
                MaxContentLength = 63206,
                MaxImageSize = 4 * 1024 * 1024, // 4MB
                MaxVideoSize = 1024 * 1024 * 1024, // 1GB
                SupportedImageFormats = new[] { "jpg", "jpeg", "png", "gif" },
                SupportedVideoFormats = new[] { "mp4", "mov" },
                RateLimit = new RateLimitConfig { RequestsPerHour = 200, BurstLimit = 10 },
                AuthType = "OAuth2",
                ApiBaseUrl = "https://graph.facebook.com/v18.0",
                DocumentationUrl = "https://developers.facebook.com/docs/pages-api",
                Color = "#1877F2",
                Icon = "fab fa-facebook-f"
            },
            ["instagram"] = new()
            {
                Name = "Instagram",
                DisplayName = "Instagram",
                RequiredScopes = new[] { "instagram_basic", "instagram_content_publish" },
                SupportedMediaTypes = new[] { "image", "video", "carousel" },
                MaxContentLength = 2200,
                MaxImageSize = 8 * 1024 * 1024, // 8MB
                MaxVideoSize = 100 * 1024 * 1024, // 100MB
                SupportedImageFormats = new[] { "jpg", "jpeg" },
                SupportedVideoFormats = new[] { "mp4", "mov" },
                RateLimit = new RateLimitConfig { RequestsPerHour = 200, BurstLimit = 5 },
                AuthType = "OAuth2",
                ApiBaseUrl = "https://graph.instagram.com/v18.0",
                DocumentationUrl = "https://developers.facebook.com/docs/instagram-api",
                RequiresMedia = true,
                Color = "#E4405F",
                Icon = "fab fa-instagram"
            },
            ["linkedin"] = new()
            {
                Name = "LinkedIn",
                DisplayName = "LinkedIn",
                RequiredScopes = new[] { "w_member_social", "r_liteprofile" },
                SupportedMediaTypes = new[] { "image", "video", "article" },
                MaxContentLength = 3000,
                MaxImageSize = 5 * 1024 * 1024, // 5MB
                MaxVideoSize = 200 * 1024 * 1024, // 200MB
                SupportedImageFormats = new[] { "jpg", "jpeg", "png", "gif" },
                SupportedVideoFormats = new[] { "mp4", "mov", "wmv", "flv" },
                RateLimit = new RateLimitConfig { RequestsPerHour = 100, BurstLimit = 3 },
                AuthType = "OAuth2",
                ApiBaseUrl = "https://api.linkedin.com/v2",
                DocumentationUrl = "https://docs.microsoft.com/en-us/linkedin/",
                Color = "#0A66C2",
                Icon = "fab fa-linkedin-in"
            },
            ["twitter"] = new()
            {
                Name = "Twitter",
                DisplayName = "X (Twitter)",
                RequiredScopes = new[] { "tweet.read", "tweet.write", "users.read" },
                SupportedMediaTypes = new[] { "image", "video", "gif" },
                MaxContentLength = 280,
                MaxImageSize = 5 * 1024 * 1024, // 5MB
                MaxVideoSize = 512 * 1024 * 1024, // 512MB
                SupportedImageFormats = new[] { "jpg", "jpeg", "png", "gif", "webp" },
                SupportedVideoFormats = new[] { "mp4", "mov" },
                RateLimit = new RateLimitConfig { RequestsPerHour = 300, BurstLimit = 25 },
                AuthType = "OAuth2",
                ApiBaseUrl = "https://api.twitter.com/2",
                DocumentationUrl = "https://developer.twitter.com/en/docs",
                Color = "#1DA1F2",
                Icon = "fab fa-twitter"
            },
            ["tiktok"] = new()
            {
                Name = "TikTok",
                DisplayName = "TikTok",
                RequiredScopes = new[] { "video.upload", "user.info.basic" },
                SupportedMediaTypes = new[] { "video" },
                MaxContentLength = 150,
                MaxVideoSize = 287 * 1024 * 1024, // 287MB
                SupportedVideoFormats = new[] { "mp4", "mov", "mpeg", "flv", "avi", "webm", "3gp" },
                RateLimit = new RateLimitConfig { RequestsPerHour = 100, BurstLimit = 2 },
                AuthType = "OAuth2",
                ApiBaseUrl = "https://open-api.tiktok.com",
                DocumentationUrl = "https://developers.tiktok.com/doc/",
                RequiresMedia = true,
                Color = "#000000",
                Icon = "fab fa-tiktok"
            },
            ["youtube"] = new()
            {
                Name = "YouTube",
                DisplayName = "YouTube",
                RequiredScopes = new[] { "https://www.googleapis.com/auth/youtube.upload" },
                SupportedMediaTypes = new[] { "video" },
                MaxContentLength = 5000,
                MaxVideoSize = (long)128 * 1024 * 1024 * 1024, // 128GB
                SupportedVideoFormats = new[] { "mp4", "mov", "avi", "wmv", "flv", "webm" },
                RateLimit = new RateLimitConfig { RequestsPerHour = 1600, BurstLimit = 1 },
                AuthType = "OAuth2",
                ApiBaseUrl = "https://www.googleapis.com/youtube/v3",
                DocumentationUrl = "https://developers.google.com/youtube/v3",
                RequiresMedia = true,
                Color = "#FF0000",
                Icon = "fab fa-youtube"
            }
        };

        private const string PLATFORM_CACHE_PREFIX = "platform_config_";
        private const string LIMITS_CACHE_PREFIX = "platform_limits_";
        private static readonly TimeSpan CACHE_TTL = TimeSpan.FromHours(24);

        public SocialMediaPlatformService(
            IPlatformRepository platformRepository,
            ISocialMediaAccountRepository accountRepository,
            IDistributedCache cache,
            ILogger<SocialMediaPlatformService> logger,
            IOptions<PublishingSettings> settings)
        {
            _platformRepository = platformRepository;
            _accountRepository = accountRepository;
            _cache = cache;
            _logger = logger;
            _settings = settings.Value;
        }

        /// <summary>
        /// Récupère toutes les plateformes supportées avec leur configuration
        /// </summary>
        public async Task<List<SocialMediaPlatformDto>> GetSupportedPlatformsAsync()
        {
            const string cacheKey = "supported_platforms_all";

            try
            {
                // Vérifier le cache
                var cached = await GetCachedObjectAsync<List<SocialMediaPlatformDto>>(cacheKey);
                if (cached != null)
                {
                    return cached;
                }

                var platforms = new List<SocialMediaPlatformDto>();

                foreach (var (key, config) in PlatformConfigs)
                {
                    var platform = new SocialMediaPlatformDto
                    {
                        Id = key,
                        Name = config.Name,
                        DisplayName = config.DisplayName,
                        IsActive = true,
                        SupportedMediaTypes = config.SupportedMediaTypes.ToList(),
                        MaxContentLength = config.MaxContentLength,
                        MaxImageSize = config.MaxImageSize,
                        MaxVideoSize = config.MaxVideoSize,
                        SupportedImageFormats = config.SupportedImageFormats?.ToList() ?? new List<string>(),
                        SupportedVideoFormats = config.SupportedVideoFormats?.ToList() ?? new List<string>(),
                        RequiredScopes = config.RequiredScopes?.ToList() ?? new List<string>(),
                        AuthType = config.AuthType,
                        ApiBaseUrl = config.ApiBaseUrl,
                        DocumentationUrl = config.DocumentationUrl,
                        RequiresMedia = config.RequiresMedia,
                        Color = config.Color,
                        Icon = config.Icon,
                        RateLimit = new RateLimitDto
                        {
                            RequestsPerHour = config.RateLimit.RequestsPerHour,
                            BurstLimit = config.RateLimit.BurstLimit,
                            WindowSizeMinutes = 60
                        }
                    };

                    platforms.Add(platform);
                }

                // Mettre en cache
                await SetCacheObjectAsync(cacheKey, platforms, CACHE_TTL);

                _logger.LogDebug("📋 {Count} plateformes supportées récupérées", platforms.Count);

                return platforms;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la récupération des plateformes supportées");
                return new List<SocialMediaPlatformDto>();
            }
        }

        /// <summary>
        /// Récupère la configuration d'une plateforme spécifique
        /// </summary>
        public async Task<SocialMediaPlatformDto?> GetPlatformConfigurationAsync(string platformName)
        {
            if (string.IsNullOrWhiteSpace(platformName))
            {
                throw new ArgumentException("Le nom de la plateforme ne peut pas être vide", nameof(platformName));
            }

            var cacheKey = $"{PLATFORM_CACHE_PREFIX}{platformName.ToLower()}";

            try
            {
                // Vérifier le cache
                var cached = await GetCachedObjectAsync<SocialMediaPlatformDto>(cacheKey);
                if (cached != null)
                {
                    return cached;
                }

                var normalizedName = platformName.ToLower();
                if (!PlatformConfigs.TryGetValue(normalizedName, out var config))
                {
                    _logger.LogWarning("⚠️ Plateforme non supportée: {Platform}", platformName);
                    return null;
                }

                var platform = new SocialMediaPlatformDto
                {
                    Id = normalizedName,
                    Name = config.Name,
                    DisplayName = config.DisplayName,
                    IsActive = true,
                    SupportedMediaTypes = config.SupportedMediaTypes.ToList(),
                    MaxContentLength = config.MaxContentLength,
                    MaxImageSize = config.MaxImageSize,
                    MaxVideoSize = config.MaxVideoSize,
                    SupportedImageFormats = config.SupportedImageFormats?.ToList() ?? new List<string>(),
                    SupportedVideoFormats = config.SupportedVideoFormats?.ToList() ?? new List<string>(),
                    RequiredScopes = config.RequiredScopes?.ToList() ?? new List<string>(),
                    AuthType = config.AuthType,
                    ApiBaseUrl = config.ApiBaseUrl,
                    DocumentationUrl = config.DocumentationUrl,
                    RequiresMedia = config.RequiresMedia,
                    Color = config.Color,
                    Icon = config.Icon,
                    RateLimit = new RateLimitDto
                    {
                        RequestsPerHour = config.RateLimit.RequestsPerHour,
                        BurstLimit = config.RateLimit.BurstLimit,
                        WindowSizeMinutes = 60
                    }
                };

                // Mettre en cache
                await SetCacheObjectAsync(cacheKey, platform, CACHE_TTL);

                return platform;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la récupération de la configuration de {Platform}", platformName);
                return null;
            }
        }

        /// <summary>
        /// Valide le contenu pour une plateforme spécifique
        /// </summary>
        public async Task<PlatformValidationResult> ValidateContentAsync(string platformName, string content, List<MediaFileDto>? mediaFiles = null)
        {
            try
            {
                var platform = await GetPlatformConfigurationAsync(platformName);
                if (platform == null)
                {
                    return new PlatformValidationResult
                    {
                        IsValid = false,
                        Errors = new List<string> { $"Plateforme '{platformName}' non supportée" }
                    };
                }

                var errors = new List<string>();
                var warnings = new List<string>();

                // Validation du contenu
                if (string.IsNullOrWhiteSpace(content))
                {
                    errors.Add("Le contenu ne peut pas être vide");
                }
                else if (content.Length > platform.MaxContentLength)
                {
                    errors.Add($"Le contenu dépasse la limite de {platform.MaxContentLength} caractères ({content.Length} caractères)");
                }

                // Validation des médias obligatoires
                if (platform.RequiresMedia && (mediaFiles == null || !mediaFiles.Any()))
                {
                    errors.Add($"{platform.DisplayName} nécessite au moins un fichier média");
                }

                // Validation des médias si présents
                if (mediaFiles?.Any() == true)
                {
                    foreach (var media in mediaFiles)
                    {
                        var mediaValidation = ValidateMedia(media, platform);
                        errors.AddRange(mediaValidation.Errors);
                        warnings.AddRange(mediaValidation.Warnings);
                    }
                }

                // Validation spécifique par plateforme
                var platformSpecificValidation = ValidatePlatformSpecificRules(platformName, content, mediaFiles);
                errors.AddRange(platformSpecificValidation.Errors);
                warnings.AddRange(platformSpecificValidation.Warnings);

                return new PlatformValidationResult
                {
                    IsValid = !errors.Any(),
                    Errors = errors,
                    Warnings = warnings,
                    PlatformName = platform.DisplayName,
                    ContentLength = content?.Length ?? 0,
                    MaxContentLength = platform.MaxContentLength,
                    MediaCount = mediaFiles?.Count ?? 0
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la validation du contenu pour {Platform}", platformName);
                return new PlatformValidationResult
                {
                    IsValid = false,
                    Errors = new List<string> { $"Erreur de validation: {ex.Message}" }
                };
            }
        }

        /// <summary>
        /// Vérifie les limites de publication pour un utilisateur sur une plateforme
        /// </summary>
        public async Task<PlatformLimitStatus> CheckPublishingLimitsAsync(Guid userId, string platformName)
        {
            var cacheKey = $"{LIMITS_CACHE_PREFIX}{userId}_{platformName}_{DateTime.UtcNow:yyyy-MM-dd-HH}";

            try
            {
                // Vérifier le cache des limites
                var cached = await GetCachedObjectAsync<PlatformLimitStatus>(cacheKey);
                if (cached != null)
                {
                    return cached;
                }

                var platform = await GetPlatformConfigurationAsync(platformName);
                if (platform == null)
                {
                    return new PlatformLimitStatus
                    {
                        PlatformName = platformName,
                        CanPublish = false,
                        Reason = "Plateforme non supportée"
                    };
                }

                // Compter les publications récentes
                var now = DateTime.UtcNow;
                var hourStart = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0);
                var dayStart = now.Date;

                // Récupérer les comptes connectés de l'utilisateur pour cette plateforme
                var userAccounts = await _accountRepository.GetByUserAndPlatformAsync(userId, platformName);
                if (userAccounts == null)
                {
                    return new PlatformLimitStatus
                    {
                        PlatformName = platform.DisplayName,
                        CanPublish = false,
                        Reason = "Aucun compte connecté pour cette plateforme"
                    };
                }

                // Simuler le comptage des publications (à remplacer par vraie logique)
                var hourlyPublications = await CountPublications(userId, platformName, hourStart, now);
                var dailyPublications = await CountPublications(userId, platformName, dayStart, now);

                var limits = new PlatformLimits { HourlyLimit = 50, DailyLimit = 200 };

                var status = new PlatformLimitStatus
                {
                    PlatformName = platform.DisplayName,
                    HourlyLimit = limits.HourlyLimit,
                    DailyLimit = limits.DailyLimit,
                    HourlyUsed = hourlyPublications,
                    DailyUsed = dailyPublications,
                    CanPublish = hourlyPublications < limits.HourlyLimit && dailyPublications < limits.DailyLimit,
                    NextResetTime = hourStart.AddHours(1),
                    RemainingHourly = Math.Max(0, limits.HourlyLimit - hourlyPublications),
                    RemainingDaily = Math.Max(0, limits.DailyLimit - dailyPublications)
                };

                if (!status.CanPublish)
                {
                    if (hourlyPublications >= limits.HourlyLimit)
                    {
                        status.Reason = $"Limite horaire atteinte ({hourlyPublications}/{limits.HourlyLimit})";
                    }
                    else if (dailyPublications >= limits.DailyLimit)
                    {
                        status.Reason = $"Limite quotidienne atteinte ({dailyPublications}/{limits.DailyLimit})";
                    }
                }

                // Mettre en cache pour 5 minutes
                await SetCacheObjectAsync(cacheKey, status, TimeSpan.FromMinutes(5));

                return status;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la vérification des limites pour {UserId}/{Platform}", userId, platformName);
                return new PlatformLimitStatus
                {
                    PlatformName = platformName,
                    CanPublish = true, // Fail-open en cas d'erreur
                    Reason = "Impossible de vérifier les limites"
                };
            }
        }

        /// <summary>
        /// Génère les URLs d'autorisation OAuth pour une plateforme
        /// </summary>
        public async Task<OAuthUrlResult> GenerateOAuthUrlAsync(string platformName, string redirectUri, string? state = null)
        {
            try
            {
                var platform = await GetPlatformConfigurationAsync(platformName);
                if (platform == null)
                {
                    return new OAuthUrlResult
                    {
                        Success = false,
                        Error = $"Plateforme '{platformName}' non supportée"
                    };
                }

                var authUrl = platformName.ToLower() switch
                {
                    "facebook" => GenerateFacebookOAuthUrl(redirectUri, state),
                    "instagram" => GenerateInstagramOAuthUrl(redirectUri, state),
                    "linkedin" => GenerateLinkedInOAuthUrl(redirectUri, state),
                    "twitter" => GenerateTwitterOAuthUrl(redirectUri, state),
                    "tiktok" => GenerateTikTokOAuthUrl(redirectUri, state),
                    "youtube" => GenerateYouTubeOAuthUrl(redirectUri, state),
                    _ => throw new NotSupportedException($"OAuth non implémenté pour {platformName}")
                };

                return new OAuthUrlResult
                {
                    Success = true,
                    AuthorizationUrl = authUrl,
                    State = state ?? Guid.NewGuid().ToString(),
                    ExpiresAt = DateTime.UtcNow.AddMinutes(10) // Les URLs OAuth expirent rapidement
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la génération de l'URL OAuth pour {Platform}", platformName);
                return new OAuthUrlResult
                {
                    Success = false,
                    Error = ex.Message
                };
            }
        }

        /// <summary>
        /// Récupère les statistiques d'utilisation des plateformes
        /// </summary>
        public async Task<List<PlatformUsageStats>> GetPlatformUsageStatsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            fromDate ??= DateTime.UtcNow.AddDays(-30);
            toDate ??= DateTime.UtcNow;

            try
            {
                var stats = new List<PlatformUsageStats>();

                foreach (var platformName in PlatformConfigs.Keys)
                {
                    var platformStats = new PlatformUsageStats
                    {
                        PlatformName = PlatformConfigs[platformName].DisplayName,
                        PlatformId = platformName,
                        TotalUsers = await CountConnectedUsers(platformName),
                        TotalAccounts = await CountConnectedAccounts(platformName),
                        TotalPublications = await CountTotalPublications(platformName, fromDate.Value, toDate.Value),
                        SuccessfulPublications = await CountSuccessfulPublications(platformName, fromDate.Value, toDate.Value),
                        FailedPublications = await CountFailedPublications(platformName, fromDate.Value, toDate.Value),
                        AverageResponseTime = await GetAverageResponseTime(platformName, fromDate.Value, toDate.Value),
                        LastActivity = await GetLastActivity(platformName),
                        IsActive = true
                    };

                    if (platformStats.TotalPublications > 0)
                    {
                        platformStats.SuccessRate = (double)platformStats.SuccessfulPublications / platformStats.TotalPublications * 100;
                    }

                    stats.Add(platformStats);
                }

                return stats.OrderByDescending(s => s.TotalPublications).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de la récupération des statistiques d'utilisation");
                return new List<PlatformUsageStats>();
            }
        }

        #region Méthodes privées

        private MediaValidationResult ValidateMedia(MediaFileDto media, SocialMediaPlatformDto platform)
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            // Validation du type de média
            if (!platform.SupportedMediaTypes.Contains(media.Type.ToLower()))
            {
                errors.Add($"Type de média '{media.Type}' non supporté par {platform.DisplayName}");
            }

            // Validation de la taille
            if (media.Type.ToLower() == "image" && media.FileSize > platform.MaxImageSize)
            {
                errors.Add($"Image trop volumineuse: {media.FileSize / (1024 * 1024):F1}MB (max: {platform.MaxImageSize / (1024 * 1024)}MB)");
            }
            else if (media.Type.ToLower() == "video" && media.FileSize > platform.MaxVideoSize)
            {
                errors.Add($"Vidéo trop volumineuse: {media.FileSize / (1024 * 1024):F1}MB (max: {platform.MaxVideoSize / (1024 * 1024)}MB)");
            }

            // Validation du format
            var fileExtension = Path.GetExtension(media.FileName)?.TrimStart('.').ToLower();
            if (!string.IsNullOrEmpty(fileExtension))
            {
                if (media.Type.ToLower() == "image" && !platform.SupportedImageFormats.Contains(fileExtension))
                {
                    errors.Add($"Format d'image '{fileExtension}' non supporté par {platform.DisplayName}. Formats acceptés: {string.Join(", ", platform.SupportedImageFormats)}");
                }
                else if (media.Type.ToLower() == "video" && !platform.SupportedVideoFormats.Contains(fileExtension))
                {
                    errors.Add($"Format vidéo '{fileExtension}' non supporté par {platform.DisplayName}. Formats acceptés: {string.Join(", ", platform.SupportedVideoFormats)}");
                }
            }

            // Avertissements pour l'optimisation
            if (media.Type.ToLower() == "image" && media.FileSize > 2 * 1024 * 1024)
            {
                warnings.Add("Image volumineuse détectée. Considérez la compression pour améliorer les performances.");
            }

            return new MediaValidationResult { Errors = errors, Warnings = warnings };
        }

        private PlatformSpecificValidationResult ValidatePlatformSpecificRules(string platformName, string content, List<MediaFileDto>? mediaFiles)
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            switch (platformName.ToLower())
            {
                case "twitter":
                    // Twitter spécifique: limites de caractères strictes
                    if (content.Length > 280)
                    {
                        errors.Add("Le contenu dépasse la limite de 280 caractères de Twitter");
                    }
                    if (mediaFiles?.Count > 4)
                    {
                        errors.Add("Twitter limite à 4 médias par publication");
                    }
                    break;

                case "instagram":
                    // Instagram spécifique: obligatoire d'avoir des médias
                    if (mediaFiles == null || !mediaFiles.Any())
                    {
                        errors.Add("Instagram nécessite au moins une image ou vidéo");
                    }
                    // Avertissement pour les hashtags
                    var hashtagCount = content.Count(c => c == '#');
                    if (hashtagCount > 30)
                    {
                        warnings.Add("Instagram recommande maximum 30 hashtags par publication");
                    }
                    break;

                case "linkedin":
                    // LinkedIn spécifique: contenu professionnel
                    if (content.Length < 50)
                    {
                        warnings.Add("Les publications LinkedIn plus longues (50+ caractères) performent généralement mieux");
                    }
                    break;

                case "tiktok":
                    // TikTok spécifique: vidéo obligatoire
                    if (mediaFiles?.Any(m => m.Type.ToLower() == "video") != true)
                    {
                        errors.Add("TikTok nécessite une vidéo");
                    }
                    break;

                case "youtube":
                    // YouTube spécifique: vidéo obligatoire avec titre
                    if (mediaFiles?.Any(m => m.Type.ToLower() == "video") != true)
                    {
                        errors.Add("YouTube nécessite une vidéo");
                    }
                    if (content.Length < 10)
                    {
                        warnings.Add("Ajoutez une description plus détaillée pour améliorer la découvrabilité sur YouTube");
                    }
                    break;
            }

            return new PlatformSpecificValidationResult { Errors = errors, Warnings = warnings };
        }

        // Méthodes de génération d'URLs OAuth (à implémenter selon les vraies APIs)
        private string GenerateFacebookOAuthUrl(string redirectUri, string? state) =>
            $"https://www.facebook.com/v18.0/dialog/oauth?client_id={{CLIENT_ID}}&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}&scope=pages_manage_posts,pages_read_engagement";

        private string GenerateInstagramOAuthUrl(string redirectUri, string? state) =>
            $"https://api.instagram.com/oauth/authorize?client_id={{CLIENT_ID}}&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}&scope=user_profile,user_media";

        private string GenerateLinkedInOAuthUrl(string redirectUri, string? state) =>
            $"https://www.linkedin.com/oauth/v2/authorization?response_type=code&client_id={{CLIENT_ID}}&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}&scope=w_member_social";

        private string GenerateTwitterOAuthUrl(string redirectUri, string? state) =>
            $"https://twitter.com/i/oauth2/authorize?response_type=code&client_id={{CLIENT_ID}}&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}&scope=tweet.read%20tweet.write%20users.read";

        private string GenerateTikTokOAuthUrl(string redirectUri, string? state) =>
            $"https://www.tiktok.com/auth/authorize/?client_key={{CLIENT_KEY}}&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}&scope=user.info.basic,video.upload";

        private string GenerateYouTubeOAuthUrl(string redirectUri, string? state) =>
            $"https://accounts.google.com/o/oauth2/auth?response_type=code&client_id={{CLIENT_ID}}&redirect_uri={Uri.EscapeDataString(redirectUri)}&state={state}&scope=https://www.googleapis.com/auth/youtube.upload";

        // Méthodes utilitaires pour le cache
        private async Task<T?> GetCachedObjectAsync<T>(string key) where T : class
        {
            try
            {
                var cached = await _cache.GetStringAsync(key);
                return cached != null ? JsonSerializer.Deserialize<T>(cached) : null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ Erreur lors de la lecture du cache pour {Key}", key);
                return null;
            }
        }

        private async Task SetCacheObjectAsync<T>(string key, T value, TimeSpan ttl)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = ttl
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ Erreur lors de l'écriture en cache pour {Key}", key);
            }
        }

        // Méthodes simulées pour les statistiques (à implémenter avec vraies données)
        private async Task<int> CountPublications(Guid userId, string platform, DateTime from, DateTime to) => await Task.FromResult(Random.Shared.Next(0, 10));
        private async Task<int> CountConnectedUsers(string platform) => await Task.FromResult(Random.Shared.Next(100, 1000));
        private async Task<int> CountConnectedAccounts(string platform) => await Task.FromResult(Random.Shared.Next(150, 1200));
        private async Task<int> CountTotalPublications(string platform, DateTime from, DateTime to) => await Task.FromResult(Random.Shared.Next(1000, 10000));
        private async Task<int> CountSuccessfulPublications(string platform, DateTime from, DateTime to) => await Task.FromResult(Random.Shared.Next(900, 9500));
        private async Task<int> CountFailedPublications(string platform, DateTime from, DateTime to) => await Task.FromResult(Random.Shared.Next(10, 500));
        private async Task<TimeSpan> GetAverageResponseTime(string platform, DateTime from, DateTime to) => await Task.FromResult(TimeSpan.FromSeconds(Random.Shared.Next(1, 10)));
        private async Task<DateTime?> GetLastActivity(string platform) => await Task.FromResult(DateTime.UtcNow.AddMinutes(-Random.Shared.Next(1, 1440)));

        #endregion
    }

    #region Configuration et DTOs

    public class PlatformConfiguration
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string[] RequiredScopes { get; set; } = Array.Empty<string>();
        public string[] SupportedMediaTypes { get; set; } = Array.Empty<string>();
        public int MaxContentLength { get; set; }
        public long MaxImageSize { get; set; }
        public long MaxVideoSize { get; set; }
        public string[]? SupportedImageFormats { get; set; }
        public string[]? SupportedVideoFormats { get; set; }
        public RateLimitConfig RateLimit { get; set; } = new();
        public string AuthType { get; set; } = "OAuth2";
        public string ApiBaseUrl { get; set; } = string.Empty;
        public string DocumentationUrl { get; set; } = string.Empty;
        public bool RequiresMedia { get; set; }
        public string Color { get; set; } = "#000000";
        public string Icon { get; set; } = string.Empty;
    }

    public class RateLimitConfig
    {
        public int RequestsPerHour { get; set; }
        public int BurstLimit { get; set; }
    }

    public class PlatformValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public string PlatformName { get; set; } = string.Empty;
        public int ContentLength { get; set; }
        public int MaxContentLength { get; set; }
        public int MediaCount { get; set; }
    }

    public class MediaValidationResult
    {
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class PlatformSpecificValidationResult
    {
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class PlatformLimitStatus
    {
        public string PlatformName { get; set; } = string.Empty;
        public bool CanPublish { get; set; }
        public string? Reason { get; set; }
        public int HourlyLimit { get; set; }
        public int DailyLimit { get; set; }
        public int HourlyUsed { get; set; }
        public int DailyUsed { get; set; }
        public int RemainingHourly { get; set; }
        public int RemainingDaily { get; set; }
        public DateTime NextResetTime { get; set; }
    }

    public class OAuthUrlResult
    {
        public bool Success { get; set; }
        public string? AuthorizationUrl { get; set; }
        public string? State { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string? Error { get; set; }
    }

    public class PlatformUsageStats
    {
        public string PlatformName { get; set; } = string.Empty;
        public string PlatformId { get; set; } = string.Empty;
        public int TotalUsers { get; set; }
        public int TotalAccounts { get; set; }
        public int TotalPublications { get; set; }
        public int SuccessfulPublications { get; set; }
        public int FailedPublications { get; set; }
        public double SuccessRate { get; set; }
        public TimeSpan AverageResponseTime { get; set; }
        public DateTime? LastActivity { get; set; }
        public bool IsActive { get; set; }
    }


    #endregion
}