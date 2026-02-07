namespace Publimatik.Marketing.Application.Configuration;

/// <summary>
/// Configuration complète pour le système de publication des posts
/// </summary>
public class PublishingSettings
{
    public const string SectionName = "Publishing";

    /// <summary>
    /// Nombre maximum de tentatives de retry pour une publication échouée
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Nombre maximum de publications simultanées
    /// </summary>
    public int MaxConcurrentPublications { get; set; } = 5;

    /// <summary>
    /// Niveau de concurrence pour le traitement de la queue
    /// </summary>
    public int QueueProcessingConcurrency { get; set; } = 3;

    /// <summary>
    /// Délai par défaut entre les tentatives de retry
    /// </summary>
    public TimeSpan DefaultRetryDelay { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Durée de cache pour les résultats de publication
    /// </summary>
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Limites de rate limiting par plateforme
    /// </summary>
    public Dictionary<string, PlatformLimits> PlatformLimits { get; set; } = new()
    {
        ["facebook"] = new() { HourlyLimit = 100, DailyLimit = 500, BurstLimit = 10 },
        ["instagram"] = new() { HourlyLimit = 50, DailyLimit = 200, BurstLimit = 5 },
        ["twitter"] = new() { HourlyLimit = 300, DailyLimit = 1000, BurstLimit = 25 },
        ["linkedin"] = new() { HourlyLimit = 20, DailyLimit = 100, BurstLimit = 3 },
        ["tiktok"] = new() { HourlyLimit = 10, DailyLimit = 50, BurstLimit = 2 },
        ["youtube"] = new() { HourlyLimit = 5, DailyLimit = 25, BurstLimit = 1 }
    };

    /// <summary>
    /// Configuration des timeouts par plateforme
    /// </summary>
    public Dictionary<string, TimeSpan> PlatformTimeouts { get; set; } = new()
    {
        ["facebook"] = TimeSpan.FromSeconds(30),
        ["instagram"] = TimeSpan.FromSeconds(45),
        ["twitter"] = TimeSpan.FromSeconds(20),
        ["linkedin"] = TimeSpan.FromSeconds(35),
        ["tiktok"] = TimeSpan.FromSeconds(60),
        ["youtube"] = TimeSpan.FromMinutes(2)
    };

    /// <summary>
    /// Limites globales pour l'utilisateur
    /// </summary>
    public UserLimits DefaultUserLimits { get; set; } = new();

    /// <summary>
    /// Configuration des métriques
    /// </summary>
    public MetricsSettings Metrics { get; set; } = new();

    /// <summary>
    /// Configuration du cache
    /// </summary>
    public CacheSettings Cache { get; set; } = new();

    /// <summary>
    /// Configuration de la queue de traitement
    /// </summary>
    public QueueSettings Queue { get; set; } = new();

    /// <summary>
    /// Configuration de la sécurité
    /// </summary>
    public SecuritySettings Security { get; set; } = new();
}

/// <summary>
/// Limites spécifiques à une plateforme
/// </summary>
public class PlatformLimits
{
    /// <summary>
    /// Nombre maximum de publications par heure
    /// </summary>
    public int HourlyLimit { get; set; } = 50;

    /// <summary>
    /// Nombre maximum de publications par jour
    /// </summary>
    public int DailyLimit { get; set; } = 200;

    /// <summary>
    /// Limite de burst (publications rapides successives)
    /// </summary>
    public int BurstLimit { get; set; } = 5;

    /// <summary>
    /// Délai minimum entre deux publications
    /// </summary>
    public TimeSpan MinInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Taille maximale du contenu en caractères
    /// </summary>
    public int MaxContentLength { get; set; } = 5000;

    /// <summary>
    /// Types de médias supportés
    /// </summary>
    public List<string> SupportedMediaTypes { get; set; } = new() { "image", "video" };

    /// <summary>
    /// Taille maximale des médias en bytes
    /// </summary>
    public long MaxMediaSize { get; set; } = 50 * 1024 * 1024; // 50MB

    /// <summary>
    /// Formats d'image supportés
    /// </summary>
    public List<string> SupportedImageFormats { get; set; } = new() { "jpg", "jpeg", "png", "gif", "webp" };

    /// <summary>
    /// Formats vidéo supportés
    /// </summary>
    public List<string> SupportedVideoFormats { get; set; } = new() { "mp4", "mov", "avi", "webm" };
}

/// <summary>
/// Limites utilisateur par défaut
/// </summary>
public class UserLimits
{
    /// <summary>
    /// Nombre maximum de publications par jour
    /// </summary>
    public int MaxPostsPerDay { get; set; } = 100;

    /// <summary>
    /// Nombre maximum de publications par heure
    /// </summary>
    public int MaxPostsPerHour { get; set; } = 20;

    /// <summary>
    /// Nombre maximum de posts programmés
    /// </summary>
    public int MaxScheduledPosts { get; set; } = 500;

    /// <summary>
    /// Nombre maximum de comptes de réseaux sociaux connectés
    /// </summary>
    public int MaxConnectedAccounts { get; set; } = 10;

    /// <summary>
    /// Limites par plan d'abonnement
    /// </summary>
    public Dictionary<string, PlanLimits> PlanLimits { get; set; } = new()
    {
        ["free"] = new() 
        { 
            MaxPostsPerMonth = 5, 
            MaxScheduledPosts = 5, 
            MaxConnectedAccounts = 1,
            CanUseAdvancedFeatures = false
        },
        ["basic"] = new() 
        { 
            MaxPostsPerMonth = 50, 
            MaxScheduledPosts = 50, 
            MaxConnectedAccounts = 3,
            CanUseAdvancedFeatures = false
        },
        ["pro"] = new() 
        { 
            MaxPostsPerMonth = 200, 
            MaxScheduledPosts = 200, 
            MaxConnectedAccounts = 10,
            CanUseAdvancedFeatures = true
        },
        ["enterprise"] = new() 
        { 
            MaxPostsPerMonth = -1, // Illimité
            MaxScheduledPosts = -1, 
            MaxConnectedAccounts = -1,
            CanUseAdvancedFeatures = true
        }
    };
}

/// <summary>
/// Limites par plan d'abonnement
/// </summary>
public class PlanLimits
{
    public int MaxPostsPerMonth { get; set; }
    public int MaxScheduledPosts { get; set; }
    public int MaxConnectedAccounts { get; set; }
    public bool CanUseAdvancedFeatures { get; set; }
    public bool CanUseAnalytics { get; set; } = true;
    public bool CanUseBulkOperations { get; set; } = false;
    public bool CanUseCustomBranding { get; set; } = false;
    public int MaxTeamMembers { get; set; } = 1;
}

/// <summary>
/// Configuration des métriques de publication
/// </summary>
public class MetricsSettings
{
    /// <summary>
    /// Activer la collecte de métriques
    /// </summary>
    public bool EnableMetrics { get; set; } = true;

    /// <summary>
    /// Intervalle de collecte des métriques
    /// </summary>
    public TimeSpan CollectionInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Durée de rétention des métriques
    /// </summary>
    public TimeSpan RetentionPeriod { get; set; } = TimeSpan.FromDays(90);

    /// <summary>
    /// Activer l'export des métriques vers des systèmes externes
    /// </summary>
    public bool EnableExport { get; set; } = false;

    /// <summary>
    /// URL d'export des métriques (ex: Prometheus, InfluxDB)
    /// </summary>
    public string? ExportUrl { get; set; }

    /// <summary>
    /// Métriques à collecter
    /// </summary>
    public List<string> EnabledMetrics { get; set; } = new()
    {
        "publication_attempts",
        "publication_successes",
        "publication_failures",
        "publication_duration",
        "platform_response_time",
        "queue_size",
        "retry_attempts"
    };
}

/// <summary>
/// Configuration du cache pour les publications
/// </summary>
public class CacheSettings
{
    /// <summary>
    /// Activer le cache distribué
    /// </summary>
    public bool EnableDistributedCache { get; set; } = true;

    /// <summary>
    /// Durée de cache pour les résultats de publication
    /// </summary>
    public TimeSpan PublishingResultTtl { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Durée de cache pour les limites utilisateur
    /// </summary>
    public TimeSpan UserLimitsTtl { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Durée de cache pour les métriques de plateforme
    /// </summary>
    public TimeSpan PlatformMetricsTtl { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Durée de cache pour les posts programmés
    /// </summary>
    public TimeSpan ScheduledPostsTtl { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Préfixe pour les clés de cache
    /// </summary>
    public string KeyPrefix { get; set; } = "publimatik:publishing:";

    /// <summary>
    /// Activer la compression des données en cache
    /// </summary>
    public bool EnableCompression { get; set; } = true;

    /// <summary>
    /// Taille maximale d'une entrée de cache en bytes
    /// </summary>
    public int MaxEntrySize { get; set; } = 1024 * 1024; // 1MB
}

/// <summary>
/// Configuration de la queue de traitement
/// </summary>
public class QueueSettings
{
    /// <summary>
    /// Intervalle de traitement de la queue
    /// </summary>
    public TimeSpan ProcessingInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Nombre maximum d'éléments traités par batch
    /// </summary>
    public int BatchSize { get; set; } = 20;

    /// <summary>
    /// Timeout pour le traitement d'un élément de la queue
    /// </summary>
    public TimeSpan ItemTimeout { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Nombre maximum de tentatives pour un élément échoué
    /// </summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>
    /// Délai d'attente avant retry
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Activer la priorité dans la queue
    /// </summary>
    public bool EnablePriority { get; set; } = true;

    /// <summary>
    /// Activer la persistence de la queue
    /// </summary>
    public bool EnablePersistence { get; set; } = true;

    /// <summary>
    /// Activer le monitoring de la queue
    /// </summary>
    public bool EnableMonitoring { get; set; } = true;
}

/// <summary>
/// Configuration de sécurité pour les publications
/// </summary>
public class SecuritySettings
{
    /// <summary>
    /// Activer la validation du contenu
    /// </summary>
    public bool EnableContentValidation { get; set; } = true;

    /// <summary>
    /// Activer la sanitisation du contenu
    /// </summary>
    public bool EnableContentSanitization { get; set; } = true;

    /// <summary>
    /// Activer la détection de spam
    /// </summary>
    public bool EnableSpamDetection { get; set; } = true;

    /// <summary>
    /// Activer la validation des URLs
    /// </summary>
    public bool EnableUrlValidation { get; set; } = true;

    /// <summary>
    /// Activer la signature des requêtes
    /// </summary>
    public bool EnableRequestSigning { get; set; } = false;

    /// <summary>
    /// Clé pour la signature des requêtes
    /// </summary>
    public string? SigningKey { get; set; }

    /// <summary>
    /// Activer le rate limiting de sécurité
    /// </summary>
    public bool EnableSecurityRateLimit { get; set; } = true;

    /// <summary>
    /// Nombre maximum de tentatives de publication par IP
    /// </summary>
    public int MaxAttemptsPerIp { get; set; } = 100;

    /// <summary>
    /// Fenêtre de temps pour le rate limiting de sécurité
    /// </summary>
    public TimeSpan SecurityRateLimitWindow { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Mots interdits dans le contenu
    /// </summary>
    public List<string> ForbiddenWords { get; set; } = new();

    /// <summary>
    /// Domaines d'URLs interdits
    /// </summary>
    public List<string> ForbiddenDomains { get; set; } = new();

    /// <summary>
    /// Activer le logging des activités de sécurité
    /// </summary>
    public bool EnableSecurityLogging { get; set; } = true;
}