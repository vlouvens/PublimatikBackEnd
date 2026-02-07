namespace Publimatik.Marketing.Application.Options;

/// <summary>
/// Options de configuration pour la gestion des posts
/// </summary>
public class PostManagementOptions
{
    public const string SectionName = "PostManagement";

    /// <summary>
    /// Nombre maximum d'images par post
    /// </summary>
    public int MaxImagesPerPost { get; set; } = 10;

    /// <summary>
    /// Taille maximum des images en Mo
    /// </summary>
    public int MaxImageSizeMB { get; set; } = 10;

    /// <summary>
    /// Taille maximum des vidéos en Mo
    /// </summary>
    public int MaxVideoSizeMB { get; set; } = 100;

    /// <summary>
    /// Formats d'images supportés
    /// </summary>
    public string[] SupportedImageFormats { get; set; } = { "jpg", "jpeg", "png", "gif", "webp" };

    /// <summary>
    /// Formats de vidéos supportés
    /// </summary>
    public string[] SupportedVideoFormats { get; set; } = { "mp4", "mov", "avi", "mkv" };

    /// <summary>
    /// Durée de rétention des posts supprimés (jours)
    /// </summary>
    public int DeletedPostRetentionDays { get; set; } = 30;

    /// <summary>
    /// Intervalle de vérification pour les publications programmées (minutes)
    /// </summary>
    public int PublishingCheckIntervalMinutes { get; set; } = 1;

    /// <summary>
    /// Intervalle de mise à jour des métriques (heures)
    /// </summary>
    public int MetricsUpdateIntervalHours { get; set; } = 1;

    /// <summary>
    /// Nombre maximum de tentatives de publication
    /// </summary>
    public int MaxPublishingRetries { get; set; } = 3;

    /// <summary>
    /// Délai entre les tentatives de publication (minutes)
    /// </summary>
    public int PublishingRetryDelayMinutes { get; set; } = 5;

    /// <summary>
    /// Validation des configurations
    /// </summary>
    public bool IsValid()
    {
        return MaxImagesPerPost > 0 &&
               MaxImageSizeMB > 0 &&
               MaxVideoSizeMB > 0 &&
               SupportedImageFormats.Length > 0 &&
               SupportedVideoFormats.Length > 0 &&
               DeletedPostRetentionDays > 0 &&
               PublishingCheckIntervalMinutes > 0 &&
               MetricsUpdateIntervalHours > 0 &&
               MaxPublishingRetries > 0 &&
               PublishingRetryDelayMinutes > 0;
    }
}

/// <summary>
/// Options pour les limites des plans d'abonnement
/// </summary>
public class SubscriptionPlansOptions
{
    public const string SectionName = "SubscriptionPlans";

    public PlanLimits FreePlan { get; set; } = new();
    public PlanLimits BasicPlan { get; set; } = new();
    public PlanLimits PremiumPlan { get; set; } = new();
    public PlanLimits EnterprisePlan { get; set; } = new();
}

/// <summary>
/// Limites spécifiques à un plan d'abonnement
/// </summary>
public class PlanLimits
{
    /// <summary>
    /// Nombre maximum de posts par mois
    /// </summary>
    public int MaxPostsPerMonth { get; set; }

    /// <summary>
    /// Nombre maximum de posts programmés en attente
    /// </summary>
    public int MaxScheduledPosts { get; set; }

    /// <summary>
    /// Nombre maximum de plateformes par post
    /// </summary>
    public int MaxPlatformsPerPost { get; set; }

    /// <summary>
    /// Taille maximum totale de stockage (en Go)
    /// </summary>
    public int MaxStorageGB { get; set; }

    /// <summary>
    /// Possibilité d'avoir des analytics avancées
    /// </summary>
    public bool AdvancedAnalytics { get; set; }

    /// <summary>
    /// Possibilité de programmer des posts
    /// </summary>
    public bool CanSchedulePosts { get; set; }

    /// <summary>
    /// Support prioritaire
    /// </summary>
    public bool PrioritySupport { get; set; }

    /// <summary>
    /// Nombre maximum de comptes sociaux connectés
    /// </summary>
    public int MaxConnectedAccounts { get; set; }
}

/// <summary>
/// Options de validation et sécurité pour les médias
/// </summary>
public class MediaValidationOptions
{
    public const string SectionName = "MediaValidation";

    /// <summary>
    /// Types MIME autorisés pour les images
    /// </summary>
    public string[] AllowedImageMimeTypes { get; set; } = 
    {
        "image/jpeg",
        "image/png", 
        "image/gif",
        "image/webp"
    };

    /// <summary>
    /// Types MIME autorisés pour les vidéos
    /// </summary>
    public string[] AllowedVideoMimeTypes { get; set; } = 
    {
        "video/mp4",
        "video/quicktime",
        "video/x-msvideo",
        "video/x-matroska"
    };

    /// <summary>
    /// Analyse antivirus activée
    /// </summary>
    public bool EnableAntivirusScanning { get; set; } = true;

    /// <summary>
    /// Détection de contenu inapproprié activée
    /// </summary>
    public bool EnableContentModeration { get; set; } = true;

    /// <summary>
    /// Génération automatique de vignettes
    /// </summary>
    public bool EnableThumbnailGeneration { get; set; } = true;

    /// <summary>
    /// Compression automatique des images
    /// </summary>
    public bool EnableImageCompression { get; set; } = true;

    /// <summary>
    /// Qualité de compression des images (1-100)
    /// </summary>
    public int ImageCompressionQuality { get; set; } = 85;

    /// <summary>
    /// Résolution maximum pour les images (largeur)
    /// </summary>
    public int MaxImageWidth { get; set; } = 2048;

    /// <summary>
    /// Résolution maximum pour les images (hauteur)
    /// </summary>
    public int MaxImageHeight { get; set; } = 2048;

    /// <summary>
    /// Durée maximum des vidéos (en secondes)
    /// </summary>
    public int MaxVideoDurationSeconds { get; set; } = 600; // 10 minutes
}

/// <summary>
/// Options de performance et cache
/// </summary>
public class PerformanceOptions
{
    public const string SectionName = "Performance";

    /// <summary>
    /// Durée de cache pour les posts en mémoire (minutes)
    /// </summary>
    public int PostCacheDurationMinutes { get; set; } = 15;

    /// <summary>
    /// Durée de cache pour les métriques (minutes)
    /// </summary>
    public int MetricsCacheDurationMinutes { get; set; } = 60;

    /// <summary>
    /// Nombre maximum de posts par page
    /// </summary>
    public int MaxPostsPerPage { get; set; } = 50;

    /// <summary>
    /// Timeout pour les requêtes API externes (secondes)
    /// </summary>
    public int ExternalApiTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Nombre de threads pour le traitement parallèle
    /// </summary>
    public int MaxParallelThreads { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Taille du pool de connexions pour le traitement des médias
    /// </summary>
    public int MediaProcessingPoolSize { get; set; } = 5;
}
