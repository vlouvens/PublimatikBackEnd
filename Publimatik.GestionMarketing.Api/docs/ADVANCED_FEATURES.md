# ?? Guide des Fonctionnalités Avancées Publimatik API v2.0

Ce guide détaille les nouvelles fonctionnalités avancées implémentées dans Publimatik API v2.0, incluant le rate limiting intelligent, les retry policies sophistiquées et le système d'upload de médias optimisé.

---

## ?? Table des Matières

1. [??? Rate Limiting Intelligent](#-rate-limiting-intelligent)
2. [?? Retry Policies Sophistiquées](#-retry-policies-sophistiquées)
3. [?? Système d'Upload de Médias Avancé](#-système-dupload-de-médias-avancé)
4. [?? Monitoring et Métriques](#-monitoring-et-métriques)
5. [?? Configuration Avancée](#-configuration-avancée)
6. [?? Exemples Pratiques](#-exemples-pratiques)

---

## ??? Rate Limiting Intelligent

### Problématique Résolue

Les APIs des réseaux sociaux imposent des limites strictes sur le nombre de requêtes par hUSe. Sans gestion appropriée, les applications peuvent :
- Recevoir des errUSs HTTP 429 (Too Many Requests)
- Être temporairement bannies
- Perdre des publications importantes
- Dégrader l'expérience utilisatUS

### Solution Implémentée

Notre système de rate limiting intelligent offre :

#### ?? Surveillance Temps Réel des Quotas
```csharp
// Surveillance automatique par plateforme
var canPublish = await rateLimitService.CanMakeRequestAsync("facebook", "posts");
if (!canPublish) {
    var waitTime = await rateLimitService.GetWaitTimeAsync("facebook", "posts");
    // Attendre automatiquement ou programmer pour plus tard
}
```

#### ?? Limites Configurées par Plateforme
```json
{
  "SocialMedia": {
    "RateLimits": {
      "Facebook": {
        "RequestsPerHour": 600,
        "BurstLimit": 20,
        "ResetWindow": "1:00:00"
      },
      "Instagram": {
        "RequestsPerHour": 240,
        "BurstLimit": 10,
        "ResetWindow": "1:00:00"
      },
      "LinkedIn": {
        "RequestsPerHour": 180,
        "BurstLimit": 8,
        "ResetWindow": "0:15:00"
      }
    }
  }
}
```

#### ?? Logique Intelligente

1. **Cache Distribué** : Utilise Redis pour partager les comptUSs entre instances
2. **Délais Préventifs** : Ralentit automatiquement quand on approche des limites
3. **Récupération d'Info API** : Parse les headers de réponse pour ajuster les comptUSs
4. **Gestion Multi-Endpoint** : Limites différentes par type d'opération

#### ?? Intégration Transparente

```csharp
// Le rate limiting est intégré automatiquement
public class EnhancedSocialMediaPublisher : ISocialMediaPublisher 
{
    public async Task<bool> PublishToFacebookAsync(string content, string ImageUrl, 
        string accessToken, string pageId)
    {
        return await _retryPolicyService.ExecuteWithRetryAsync(async () =>
        {
            // Vérification automatique des rate limits
            if (!await _rateLimitService.CanMakeRequestAsync("facebook", "feed"))
            {
                var waitTime = await _rateLimitService.GetWaitTimeAsync("facebook", "feed");
                await Task.Delay(waitTime);
            }

            // Logique de publication...
            var response = await _httpClient.SendAsync(request);
            
            // Enregistrement automatique des quotas
            if (response.Headers.TryGetValues("x-app-usage", out var usageValues))
            {
                await _rateLimitService.RecordRequestAsync("facebook", "feed", 
                    remainingRequests, resetTime);
            }
            
            return response.IsSuccessStatusCode;
        }, "Facebook Publication", "facebook");
    }
}
```

---

## ?? Retry Policies Sophistiquées

### Problématique Résolue

Les appels API peuvent échouer pour diverses raisons :
- ErrUSs temporaires (500, 502, 503, 504)
- Rate limiting (429)
- Timeouts réseau
- Instabilités des services externes

### Solution avec Backoff Exponentiel

#### ?? Stratégie Adaptative par Plateforme

```csharp
// Configuration intelligente selon la plateforme
private TimeSpan CalculateDelay(int retryAttempt, Exception exception, string platform)
{
    var baseDelaySeconds = platform?.ToLower() switch
    {
        "facebook" => 2,        // Facebook : récupération rapide
        "instagram" => 3,       // Instagram : délais moyens
        "linkedin" => 5,        // LinkedIn : plus conservatUS
        "googlemybusiness" => 10, // GMB : très conservatUS
        "tiktok" => 15,         // TikTok : le plus conservatUS
        _ => 2
    };

    // Backoff exponentiel avec jitter
    var exponentialDelay = baseDelaySeconds * Math.Pow(2, retryAttempt - 1);
    var jitter = Random.Shared.NextDouble() * 0.3; // ±30% de jitter
    var finalDelay = exponentialDelay * (1 + jitter);

    // Plafonds maximum par plateforme
    var maxDelaySeconds = platform?.ToLower() switch
    {
        "facebook" => 60,
        "instagram" => 120,
        "linkedin" => 300,
        "googlemybusiness" => 600,
        "tiktok" => 900,
        _ => 120
    };

    return TimeSpan.FromSeconds(Math.Min(finalDelay, maxDelaySeconds));
}
```

#### ?? Détection Intelligente des ErrUSs Récupérables

```csharp
private static bool ShouldRetry(Exception exception)
{
    return exception switch
    {
        HttpRequestException httpEx => IsRetryableHttpException(httpEx),
        TaskCanceledException => true, // Timeout
        SocketException => true,       // ErrUS réseau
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
```

#### ?? Métriques et Logging

```csharp
// Logging détaillé pour chaque tentative
_logger.LogWarning("Tentative {Attempt}/{MaxRetries} échouée pour {Operation}. " +
    "Nouvelle tentative dans {Delay}ms. ErrUS: {Error}",
    attempt, maxRetries, operationName, delay.TotalMilliseconds, ex.Message);

// Intégration avec les rate limits
if (IsRateLimitException(ex))
{
    await _rateLimitService.HandleRateLimitAsync(platform ?? "unknown", 
        operationName, 3600);
}
```

#### ?? Usage Simplifié

```csharp
// Interface simple pour les développUSs
public async Task PublishPostAsync(SocialMediaPost post)
{
    await _retryPolicyService.ExecuteWithRetryAsync(async () =>
    {
        // Votre logique métier ici
        await _publisherService.PublishAsync(post);
    }, 
    operationName: $"Publish to {post.Platform}",
    platform: post.Platform);
}
```

---

## ?? Système d'Upload de Médias Avancé

### Problématique Résolue

L'upload de gros fichiers (vidéos, images haute résolution) pose plusiUSs défis :
- Timeouts sur les connexions lentes
- Interruptions réseau
- Limitations de taille des servUSs web
- Blocage de l'interface utilisatUS
- Manque de feedback de progression

### Solution avec Upload par Chunks

#### ?? Architecture Asynchrone

```mermaid
sequenceDiagram
    participant Client
    participant API
    participant FileStorage
    participant BackgroundWorker
    participant MediaProcessor

    Client->>API: POST /api/media/upload/initiate
    API->>Client: sessionId, chunkSize
    
    loop Pour chaque chunk
        Client->>API: POST /api/media/upload/chunk
        API->>FileStorage: Sauvegarder chunk temporaire
    end
    
    Client->>API: POST /api/media/upload/complete
    API->>FileStorage: Assembler fichier final
    API->>BackgroundWorker: Envoyer vers file de traitement
    API->>Client: mediaId, status
    
    BackgroundWorker->>MediaProcessor: Traiter média
    MediaProcessor->>MediaProcessor: Générer vignette
    MediaProcessor->>MediaProcessor: Optimiser/Compresser
    MediaProcessor->>API: Marquer comme terminé
```

#### ?? Implémentation Côté Client

```javascript
class AdvancedMediaUploader {
    constructor(apiBasUSl, authToken) {
        this.apiBasUSl = apiBasUSl;
        this.authToken = authToken;
        this.chunkSize = 1024 * 1024; // 1MB par chunk
    }

    async uploadFile(file, options = {}) {
        try {
            // 1. Initiation avec métadonnées
            const sessionData = await this.initiateUpload(file);
            
            // 2. Upload par chunks avec progression
            await this.uploadChunks(file, sessionData, options.onProgress);
            
            // 3. Finalisation
            const result = await this.completeUpload(sessionData.sessionId);
            
            // 4. Suivi du traitement
            if (options.waitForProcessing) {
                await this.waitForProcessing(result.mediaId, options.onProcessingProgress);
            }
            
            return result;
        } catch (error) {
            // Nettoyage automatique en cas d'errUS
            if (sessionData?.sessionId) {
                await this.cancelUpload(sessionData.sessionId);
            }
            throw error;
        }
    }

    async initiateUpload(file) {
        const response = await fetch(`${this.apiBasUSl}/api/media/upload/initiate`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${this.authToken}`
            },
            body: JSON.stringify({
                fileName: file.name,
                contentType: file.type,
                fileSize: file.size
            })
        });

        if (!response.ok) {
            throw new Error(`Failed to initiate upload: ${response.status}`);
        }

        return await response.json();
    }

    async uploadChunks(file, sessionData, onProgress) {
        const totalChunks = Math.ceil(file.size / this.chunkSize);
        
        for (let chunkIndex = 0; chunkIndex < totalChunks; chunkIndex++) {
            const start = chunkIndex * this.chunkSize;
            const end = Math.min(start + this.chunkSize, file.size);
            const chunk = file.slice(start, end);

            const formData = new FormData();
            formData.append('sessionId', sessionData.sessionId);
            formData.append('chunkIndex', chunkIndex.toString());
            formData.append('chunkFile', chunk);

            const response = await fetch(`${this.apiBasUSl}/api/media/upload/chunk`, {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${this.authToken}`
                },
                body: formData
            });

            if (!response.ok) {
                throw new Error(`Failed to upload chunk ${chunkIndex}: ${response.status}`);
            }

            // Callback de progression
            const progress = Math.round(((chunkIndex + 1) / totalChunks) * 100);
            onProgress?.(progress);
        }
    }

    async waitForProcessing(mediaId, onProgress) {
        const pollInterval = 2000; // 2 secondes
        
        while (true) {
            const status = await this.getUploadStatus(mediaId);
            
            onProgress?.(status.progress, status.status);
            
            if (status.status === 'Completed') {
                return status;
            }
            
            if (status.status === 'Failed') {
                throw new Error(`Processing failed: ${status.errorMessage}`);
            }
            
            await new Promise(resolve => setTimeout(resolve, pollInterval));
        }
    }
}

// Usage
const uploader = new AdvancedMediaUploader('https://api.publimatik.com', userToken);

const result = await uploader.uploadFile(selectedFile, {
    onProgress: (progress) => {
        console.log(`Upload: ${progress}%`);
        updateProgressBar(progress);
    },
    onProcessingProgress: (progress, status) => {
        console.log(`Processing: ${progress}% (${status})`);
        updateProcessingStatus(progress, status);
    },
    waitForProcessing: true
});

console.log('Media ready:', result.mediaId);
```

#### ??? Traitement Automatique des Médias

```csharp
public class MediaProcessingBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var pendingMedia = await _mediaRepository.GetPendingProcessingAsync();
            
            foreach (var media in pendingMedia)
            {
                await ProcessMediaBasedOnType(media);
            }
            
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ProcessMediaBasedOnType(MediaUpload media)
    {
        switch (media.MediaType)
        {
            case MediaType.Image:
                await ProcessImage(media);
                break;
            case MediaType.Video:
                await ProcessVideo(media);
                break;
            case MediaType.Audio:
                await ProcessAudio(media);
                break;
        }
    }

    private async Task ProcessImage(MediaUpload media)
    {
        // Génération de vignette
        var thumbnailPath = await _mediaProcessor
            .GenerateImageThumbnailAsync(media.StoragePath, 300, 300);
        media.ThumbnailPath = thumbnailPath;

        // Optimisation si fichier volumineux
        if (media.FileSize > 2 * 1024 * 1024) // > 2MB
        {
            var optimizedPath = await _mediaProcessor
                .OptimizeImageAsync(media.StoragePath, quality: 85);
            media.ProcessedPath = optimizedPath;
        }

        // Extraction métadonnées EXIF
        var metadata = await _mediaProcessor.ExtractImageMetadataAsync(media.StoragePath);
        media.Metadata = metadata;
        
        // Mise à jour du statut
        media.Status = UploadStatus.Completed;
        media.ProcessingProgress = 100;
        media.CompletedAt = DateTime.UtcNow;
        
        await _mediaRepository.UpdateAsync(media);
    }
}
```

#### ?? Suivi Détaillé du Progrès

```json
// Réponse API pour le statut
{
  "mediaId": "123e4567-e89b-12d3-a456-426614174000",
  "sessionId": "upload-session-456",
  "fileName": "marketing-video.mp4",
  "status": "Processing",
  "progress": 75,
  "uploadedChunks": 48,
  "totalChunks": 48,
  "fileSize": 50331648,
  "mediaType": "Video",
  "processingSteps": [
    {
      "step": "Upload",
      "status": "Completed",
      "progress": 100,
      "completedAt": "2024-01-15T10:30:00Z"
    },
    {
      "step": "Thumbnail Generation",
      "status": "Completed", 
      "progress": 100,
      "completedAt": "2024-01-15T10:31:15Z"
    },
    {
      "step": "Video Compression",
      "status": "InProgress",
      "progress": 75,
      "startedAt": "2024-01-15T10:31:20Z"
    },
    {
      "step": "Metadata Extraction",
      "status": "Pending",
      "progress": 0
    }
  ],
  "thumbnailUrl": "/api/media/thumbnail/123e4567-e89b-12d3-a456-426614174000",
  "createdAt": "2024-01-15T10:25:30Z",
  "updatedAt": "2024-01-15T10:32:45Z"
}
```

---

## ?? Monitoring et Métriques

### Métriques Exposées

#### ?? Rate Limiting Metrics
```csharp
// ComptUSs de rate limiting par plateforme
public static readonly Counter RateLimitHitsTotal = Metrics
    .CreateCounter("rate_limit_hits_total", 
    "Nombre total de hits de rate limit", 
    new[] { "platform", "endpoint" });

// Temps d'attente dus aux rate limits
public static readonly Histogram RateLimitWaitTime = Metrics
    .CreateHistogram("rate_limit_wait_time_seconds",
    "Temps d'attente dû aux rate limits",
    new[] { "platform", "endpoint" });
```

#### ?? Upload Metrics
```csharp
// Uploads de médias
public static readonly Counter MediaUploadsTotal = Metrics
    .CreateCounter("media_uploads_total",
    "Nombre total d'uploads de médias",
    new[] { "media_type", "status" });

// Durée de traitement des médias
public static readonly Histogram MediaProcessingDuration = Metrics
    .CreateHistogram("media_processing_duration_seconds",
    "Durée de traitement des médias",
    new[] { "media_type", "processing_step" });
```

#### ?? Retry Metrics
```csharp
// Tentatives de retry
public static readonly Counter RetryAttemptsTotal = Metrics
    .CreateCounter("retry_attempts_total",
    "Nombre total de tentatives de retry",
    new[] { "platform", "operation", "attempt_number" });

// Succès après retry
public static readonly Counter RetrySuccessesTotal = Metrics
    .CreateCounter("retry_successes_total",
    "Nombre de succès après retry",
    new[] { "platform", "operation", "final_attempt" });
```

### Dashboard Grafana

```json
{
  "dashboard": {
    "title": "Publimatik API - Advanced Features",
    "panels": [
      {
        "title": "Rate Limiting Overview",
        "type": "graph",
        "targets": [
          {
            "expr": "rate(rate_limit_hits_total[5m])",
            "legendFormat": "Rate Limit Hits/sec - {{platform}}"
          },
          {
            "expr": "rate_limit_wait_time_seconds",
            "legendFormat": "Wait Time - {{platform}}"
          }
        ]
      },
      {
        "title": "Media Upload Performance", 
        "type": "graph",
        "targets": [
          {
            "expr": "rate(media_uploads_total[5m])",
            "legendFormat": "Uploads/sec - {{media_type}}"
          },
          {
            "expr": "histogram_quantile(0.95, media_processing_duration_seconds)",
            "legendFormat": "Processing P95 - {{processing_step}}"
          }
        ]
      },
      {
        "title": "Retry Success Rate",
        "type": "singlestat", 
        "targets": [
          {
            "expr": "rate(retry_successes_total[5m]) / rate(retry_attempts_total[5m]) * 100",
            "legendFormat": "Success Rate %"
          }
        ]
      }
    ]
  }
}
```

---

## ?? Configuration Avancée

### Configuration Complète

```json
{
  "SocialMedia": {
    "Facebook": {
      "AppId": "your_facebook_app_id",
      "AppSecret": "your_facebook_app_secret",
      "ApiVersion": "v18.0",
      "BasUSl": "https://graph.facebook.com",
      "Scopes": "pages_manage_posts,pages_read_engagement,pages_show_list,instagram_basic,instagram_content_publish"
    },
    "PublishingSettings": {
      "MaxRetryAttempts": 3,
      "RetryDelayMinutes": 5,
      "BatchProcessingSize": 10,
      "QueueProcessingIntervalMinutes": 5,
      "FailedPostRetryIntervalMinutes": 30,
      "TokenRefreshThresholdDays": 1
    },
    "RateLimiting": {
      "Facebook": {
        "RequestsPerHour": 600,
        "BurstLimit": 20,
        "BackoffMultiplier": 1.5
      },
      "Instagram": {
        "RequestsPerHour": 240,
        "BurstLimit": 10,
        "BackoffMultiplier": 2.0
      }
    }
  },
  "MediaUpload": {
    "MaxFileSize": 524288000,
    "ChunkSize": 1048576,
    "StoragePath": "media",
    "TempPath": "temp/uploads",
    "SessionTimeout": "24:00:00",
    "SupportedTypes": [
      "image/jpeg",
      "image/png", 
      "image/gif",
      "video/mp4",
      "video/avi",
      "audio/mp3"
    ],
    "Processing": {
      "ImageOptimization": {
        "Enabled": true,
        "Quality": 85,
        "MaxWidth": 1920,
        "MaxHeight": 1080
      },
      "VideoCompression": {
        "Enabled": true,
        "MaxBitrate": 2500,
        "MaxDuration": 300
      },
      "ThumbnailGeneration": {
        "Enabled": true,
        "Sizes": [150, 300, 600]
      }
    }
  },
  "Monitoring": {
    "Prometheus": {
      "Enabled": true,
      "Port": 9090
    },
    "DetailedMetrics": {
      "RateLimit": true,
      "Retry": true, 
      "MediaUpload": true
    }
  }
}
```

### Variables d'Environnement

```bash
# Configuration des APIs sociales
FACEBOOK_APP_ID=your_facebook_app_id
FACEBOOK_APP_SECRET=your_facebook_app_secret
INSTAGRAM_CLIENT_ID=your_instagram_client_id
INSTAGRAM_CLIENT_SECRET=your_instagram_client_secret

# Configuration upload
MAX_FILE_UPLOAD_SIZE=524288000
MEDIA_STORAGE_PATH=/app/media
TEMP_UPLOAD_PATH=/tmp/uploads

# Configuration rate limiting
RATE_LIMIT_REDIS_CONNECTION=localhost:6379
RATE_LIMIT_CACHE_PREFIX=publimatik:ratelimit

# Configuration monitoring
PROMETHEUS_ENABLED=true
GRAFANA_ADMIN_PASSWORD=secure_password_123
```

---

## ?? Exemples Pratiques

### Exemple 1: Publication avec Gestion Complète des ErrUSs

```csharp
public class RobustSocialMediaService 
{
    public async Task<PublicationResult> PublishPostRobustlyAsync(
        CreateSocialMediaPostRequest request, Guid userId)
    {
        var results = new List<PlatformResult>();
        
        foreach (var platform in request.TargetPlatforms)
        {
            try 
            {
                var success = await _retryPolicyService.ExecuteWithRetryAsync(async () =>
                {
                    // Vérification préalable des rate limits
                    if (!await _rateLimitService.CanMakeRequestAsync(platform, "posts"))
                    {
                        var waitTime = await _rateLimitService.GetWaitTimeAsync(platform, "posts");
                        
                        // Log pour traçabilité
                        _logger.LogInformation(
                            "Rate limit atteint pour {Platform}, attente de {WaitTime}ms",
                            platform, waitTime.TotalMilliseconds);
                            
                        await Task.Delay(waitTime);
                    }
                    
                    // Publication avec gestion spécifique par plateforme
                    return await PublishToPlatform(platform, request, userId);
                    
                }, $"Publication vers {platform}", platform);
                
                results.Add(new PlatformResult 
                { 
                    Platform = platform, 
                    Success = success,
                    Message = success ? "Publié avec succès" : "Échec de publication"
                });
                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ErrUS définitive pour {Platform}", platform);
                
                results.Add(new PlatformResult
                {
                    Platform = platform,
                    Success = false,
                    Message = $"ErrUS: {ex.Message}",
                    Exception = ex
                });
            }
        }
        
        return new PublicationResult
        {
            PostId = Guid.NewGuid(),
            PlatformResults = results,
            OverallSuccess = results.Any(r => r.Success),
            PublishedAt = DateTime.UtcNow
        };
    }
}
```

### Exemple 2: Upload avec Reprises d'Interruption

```csharp
public class ResumableUploadService 
{
    public async Task<MediaUpload> UploadWithResumeSupportAsync(
        Stream fileStream, string fileName, string contentType)
    {
        var sessionId = await CreateOrResumeSession(fileName, contentType, fileStream.Length);
        var existingSession = await GetUploadSession(sessionId);
        
        // Reprendre à partir du dernier chunk réussi
        var startChunk = existingSession?.UploadedChunks ?? 0;
        var totalChunks = (int)Math.Ceiling((double)fileStream.Length / _chunkSize);
        
        try
        {
            fileStream.Seek(startChunk * _chunkSize, SeekOrigin.Begin);
            
            for (int chunkIndex = startChunk; chunkIndex < totalChunks; chunkIndex++)
            {
                var chunk = new byte[_chunkSize];
                var bytesRead = await fileStream.ReadAsync(chunk, 0, _chunkSize);
                
                // Retry pour chaque chunk individuel
                await _retryPolicyService.ExecuteWithRetryAsync(async () =>
                {
                    await UploadChunk(sessionId, chunkIndex, chunk, bytesRead);
                }, $"Upload chunk {chunkIndex}", "media_upload");
                
                // Sauvegarder le progrès
                await UpdateSessionProgress(sessionId, chunkIndex + 1);
            }
            
            return await CompleteUpload(sessionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de l'upload {SessionId}", sessionId);
            
            // Marquer la session comme échouée mais la conserver pour reprise
            await MarkSessionAsFailed(sessionId, ex.Message);
            throw;
        }
    }
}
```

### Exemple 3: Monitoring Personnalisé

```csharp
public class CustomMetricsCollector
{
    private static readonly Counter _customPublicationsCounter = Metrics
        .CreateCounter("publimatik_publications_total", 
        "Publications par type de contenu",
        new[] { "content_type", "platform", "user_tier" });
        
    private static readonly Histogram _publicationLatency = Metrics
        .CreateHistogram("publimatik_publication_duration_seconds",
        "Latence de publication",
        new[] { "platform" });

    public async Task<bool> PublishWithMetricsAsync(Post post, string platform)
    {
        using var timer = _publicationLatency.WithLabels(platform).NewTimer();
        
        try
        {
            var success = await _publisher.PublishAsync(post, platform);
            
            var userTier = await GetUserTier(post.UserId);
            var contentType = DetermineContentType(post);
            
            _customPublicationsCounter
                .WithLabels(contentType, platform, userTier)
                .Inc();
                
            return success;
        }
        catch (Exception ex)
        {
            _publicationLatency
                .WithLabels(platform)
                .Observe(timer.ObserveDuration().TotalSeconds);
                
            throw;
        }
    }
}
```

---

## ?? Bonnes Pratiques

### 1. Configuration Rate Limiting
```csharp
// Configurez les limites selon vos besoins réels
services.Configure<RateLimitingOptions>(options =>
{
    options.DefaultPolicy = "Conservative";
    options.Policies["Conservative"] = new RateLimitPolicy
    {
        RequestsPerMinute = 10,
        RequestsPerHour = 300,
        BurstAllowance = 5
    };
});
```

### 2. Gestion des ErrUSs
```csharp
// Loggez suffisamment d'informations pour le debug
_logger.LogWarning("Retry {Attempt}/{Max} pour {Operation} sur {Platform}. " +
    "ErrUS: {Error}. Prochain essai dans {Delay}s",
    attempt, maxRetries, operation, platform, error, delay.TotalSeconds);
```

### 3. Monitoring Proactif
```csharp
// Alertes sur les métriques importantes
if (rateLimitHitRate > 0.1) // Plus de 10% de rate limit hits
{
    await _alertingService.SendAlert(
        "High rate limit hit rate detected",
        AlertSeverity.Warning);
}
```

### 4. Tests de Performance
```csharp
[Fact]
public async Task Upload_LargeFile_ShouldCompleteWithinTimeout()
{
    var largeFile = GenerateTestFile(100 * 1024 * 1024); // 100MB
    
    var stopwatch = Stopwatch.StartNew();
    var result = await _uploadService.UploadAsync(largeFile);
    stopwatch.Stop();
    
    Assert.True(result.Success);
    Assert.True(stopwatch.Elapsed < TimeSpan.FromMinutes(5));
}
```

---

## ?? Support et Ressources

- **Documentation API** : `/swagger` pour l'API interactive
- **Monitoring** : Dashboards Grafana préconfigurés  
- **Logs** : Serilog structuré avec recherche ElasticSearch
- **Métriques** : Prometheus avec alerting configuré

---

**Développé avec ?? par l'équipe Publimatik - Version 2.0 Enhanced**