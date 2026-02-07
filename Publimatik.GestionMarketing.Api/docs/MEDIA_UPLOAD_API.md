# ?? API Upload de Médias - Guide DéveloppUS

Documentation complète de l'API d'upload de médias avec support des gros fichiers, traitement asynchrone et suivi du progrès en temps réel.

---

## ?? Vue d'Ensemble

L'API Upload de Médias de Publimatik offre :

- **?? Upload par Chunks** - Support des fichiers jusqu'à 500MB
- **? Traitement Asynchrone** - Processing en arrière-plan non-bloquant  
- **?? Suivi Temps Réel** - Progression détaillée de l'upload et du traitement
- **?? Reprise d'Upload** - Possibilité de reprendre les uploads interrompus
- **??? Traitement Automatique** - Génération de vignettes et optimisation
- **??? Sécurité** - URLs temporaires et validation des types de fichiers

---

## ?? Démarrage Rapide

### Upload Simple (< 10MB)

```javascript
const uploadSimple = async (file) => {
    const formData = new FormData();
    formData.append('file', file);
    
    const response = await fetch('/api/media/upload/simple', {
        method: 'POST',
        headers: {
            'Authorization': `Bearer ${token}`
        },
        body: formData
    });
    
    return await response.json();
};
```

### Upload par Chunks (Recommandé pour > 10MB)

```javascript
const uploadChunked = async (file, onProgress) => {
    // 1. Initiation
    const initResponse = await fetch('/api/media/upload/initiate', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${token}`
        },
        body: JSON.stringify({
            fileName: file.name,
            contentType: file.type,
            fileSize: file.size
        })
    });
    
    const { sessionId } = await initResponse.json();
    
    // 2. Upload chunks
    const chunkSize = 1024 * 1024; // 1MB
    const totalChunks = Math.ceil(file.size / chunkSize);
    
    for (let i = 0; i < totalChunks; i++) {
        const start = i * chunkSize;
        const end = Math.min(start + chunkSize, file.size);
        const chunk = file.slice(start, end);
        
        const formData = new FormData();
        formData.append('sessionId', sessionId);
        formData.append('chunkIndex', i.toString());
        formData.append('chunkFile', chunk);
        
        await fetch('/api/media/upload/chunk', {
            method: 'POST',
            headers: {
                'Authorization': `Bearer ${token}`
            },
            body: formData
        });
        
        onProgress?.((i + 1) / totalChunks * 100);
    }
    
    // 3. Finalisation
    const completeResponse = await fetch('/api/media/upload/complete', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${token}`
        },
        body: JSON.stringify({ sessionId })
    });
    
    return await completeResponse.json();
};
```

---

## ?? Référence API

### POST /api/media/upload/initiate

Initie une session d'upload pour un fichier.

**Request Body:**
```json
{
  "fileName": "marketing-video.mp4",
  "contentType": "video/mp4", 
  "fileSize": 52428800
}
```

**Response:**
```json
{
  "sessionId": "upload-session-123",
  "message": "Upload initié avec succès",
  "nextAction": "Utilisez POST /api/media/upload/chunk pour envoyer les chunks"
}
```

**Codes d'ErrUS:**
- `400` - Fichier trop volumineux ou type non supporté
- `401` - Token d'authentification manquant/invalide
- `429` - Trop de sessions d'upload actives

---

### POST /api/media/upload/chunk

Upload un chunk de fichier dans une session existante.

**Form Data:**
- `sessionId` (string) - ID de la session d'upload
- `chunkIndex` (int) - Index du chunk (commence à 0)
- `chunkFile` (file) - Données binaires du chunk

**Response:**
```json
{
  "message": "Chunk 5 uploadé avec succès",
  "chunkIndex": 5
}
```

**Limitations:**
- Taille max par chunk : 50MB
- Chunks doivent être envoyés dans l'ordre
- Session expire après 24h d'inactivité

---

### POST /api/media/upload/complete

Finalise l'upload et démarre le traitement automatique.

**Request Body:**
```json
{
  "sessionId": "upload-session-123"
}
```

**Response:**
```json
{
  "mediaId": "123e4567-e89b-12d3-a456-426614174000",
  "fileName": "marketing-video.mp4",
  "status": "Processing",
  "message": "Upload complété. Le fichier est en cours de traitement.",
  "statusUrl": "/api/media/status/123e4567-e89b-12d3-a456-426614174000"
}
```

---

### GET /api/media/status/{sessionIdOrMediaId}

Récupère le statut d'un upload ou d'un traitement en cours.

**Response:**
```json
{
  "mediaId": "123e4567-e89b-12d3-a456-426614174000",
  "sessionId": "upload-session-123",
  "fileName": "marketing-video.mp4",
  "status": "Processing",
  "progress": 75,
  "uploadedChunks": 48,
  "totalChunks": 48,
  "fileSize": 52428800,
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
    }
  ],
  "errorMessage": null,
  "createdAt": "2024-01-15T10:25:30Z",
  "updatedAt": "2024-01-15T10:32:45Z",
  "completedAt": null
}
```

**États Possibles:**
- `Pending` - En attente de chunks
- `Uploading` - Upload en cours
- `Processing` - Traitement en cours  
- `Completed` - Terminé avec succès
- `Failed` - Échec (voir errorMessage)
- `Cancelled` - Annulé par l'utilisatUS

---

### POST /api/media/upload/cancel

Annule un upload en cours et nettoie les fichiers temporaires.

**Request Body:**
```json
{
  "sessionId": "upload-session-123"
}
```

**Response:**
```json
{
  "message": "Upload annulé avec succès"
}
```

---

### POST /api/media/upload/simple

Upload direct pour les petits fichiers (< 10MB).

**Form Data:**
- `file` (file) - Fichier à uploader

**Response:**
```json
{
  "mediaId": "123e4567-e89b-12d3-a456-426614174000",
  "fileName": "image.jpg",
  "status": "Processing",
  "message": "Fichier uploadé et en cours de traitement",
  "statusUrl": "/api/media/status/123e4567-e89b-12d3-a456-426614174000"
}
```

---

### GET /api/media/download/{mediaId}

Télécharge un fichier traité avec URL signée temporaire.

**Query Parameters:**
- `signature` (string) - Signature de sécurité
- `expires` (long) - Timestamp d'expiration

**Response:** 
- Redirection vers l'URL du fichier ou stream binaire direct

---

## ?? Types de Fichiers Supportés

### Images
- **JPEG** (.jpg, .jpeg) - Jusqu'à 50MB
- **PNG** (.png) - Jusqu'à 50MB  
- **GIF** (.gif) - Jusqu'à 20MB
- **WebP** (.webp) - Jusqu'à 30MB

**Traitement Automatique:**
- Génération de vignettes (150px, 300px, 600px)
- Optimisation JPEG (qualité 85%)
- Redimensionnement si > 1920x1080px
- Extraction métadonnées EXIF

### Vidéos
- **MP4** (.mp4) - Jusqu'à 500MB
- **AVI** (.avi) - Jusqu'à 500MB
- **MOV** (.mov) - Jusqu'à 500MB
- **WMV** (.wmv) - Jusqu'à 300MB

**Traitement Automatique:**
- Génération vignette à partir de la première seconde
- Compression H.264 si fichier > 50MB
- Extraction métadonnées (durée, résolution, framerate)
- Génération versions basse qualité pour prévisualisation

### Audio
- **MP3** (.mp3) - Jusqu'à 100MB
- **WAV** (.wav) - Jusqu'à 100MB
- **OGG** (.ogg) - Jusqu'à 100MB

**Traitement Automatique:**
- Compression MP3 320kbps si fichier > 10MB
- Extraction métadonnées (durée, bitrate, artiste)
- Génération forme d'onde pour visualisation

---

## ?? Exemples d'Implémentation

### React Hook pour Upload

```typescript
import { useState, useCallback } from 'react';

interface UploadProgress {
  uploadProgress: number;
  processingProgress: number;
  status: string;
}

interface UseMediaUpload {
  upload: (file: File) => Promise<string>;
  progress: UploadProgress;
  isUploading: boolean;
  cancel: () => Promise<void>;
}

export const useMediaUpload = (): UseMediaUpload => {
  const [progress, setProgress] = useState<UploadProgress>({
    uploadProgress: 0,
    processingProgress: 0,
    status: 'idle'
  });
  const [isUploading, setIsUploading] = useState(false);
  const [currentSessionId, setCurrentSessionId] = useState<string | null>(null);

  const upload = useCallback(async (file: File): Promise<string> => {
    setIsUploading(true);
    setProgress({ uploadProgress: 0, processingProgress: 0, status: 'starting' });

    try {
      // Upload simple pour petits fichiers
      if (file.size < 10 * 1024 * 1024) {
        const result = await uploadSimple(file);
        await waitForProcessing(result.mediaId);
        return result.mediaId;
      }

      // Upload par chunks pour gros fichiers
      const result = await uploadChunked(file, (uploadProgress) => {
        setProgress(prev => ({ ...prev, uploadProgress, status: 'uploading' }));
      });

      await waitForProcessing(result.mediaId);
      return result.mediaId;

    } finally {
      setIsUploading(false);
      setCurrentSessionId(null);
    }
  }, []);

  const waitForProcessing = async (mediaId: string) => {
    setProgress(prev => ({ ...prev, status: 'processing' }));

    const pollInterval = 2000; // 2 secondes

    while (true) {
      const status = await fetch(`/api/media/status/${mediaId}`)
        .then(r => r.json());

      setProgress(prev => ({
        ...prev,
        processingProgress: status.progress,
        status: status.status.toLowerCase()
      }));

      if (status.status === 'Completed' || status.status === 'Failed') {
        break;
      }

      await new Promise(resolve => setTimeout(resolve, pollInterval));
    }
  };

  const cancel = useCallback(async () => {
    if (currentSessionId) {
      await fetch('/api/media/upload/cancel', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ sessionId: currentSessionId })
      });
      setCurrentSessionId(null);
      setIsUploading(false);
    }
  }, [currentSessionId]);

  return { upload, progress, isUploading, cancel };
};
```

### Composant Upload avec Drag & Drop

```tsx
import React, { useCallback } from 'react';
import { useDropzone } from 'react-dropzone';
import { useMediaUpload } from './useMediaUpload';

const MediaUploader: React.FC = () => {
  const { upload, progress, isUploading, cancel } = useMediaUpload();

  const onDrop = useCallback(async (acceptedFiles: File[]) => {
    for (const file of acceptedFiles) {
      try {
        const mediaId = await upload(file);
        console.log('Upload terminé:', mediaId);
      } catch (error) {
        console.error('ErrUS upload:', error);
      }
    }
  }, [upload]);

  const { getRootProps, getInputProps, isDragActive } = useDropzone({
    onDrop,
    accept: {
      'image/*': ['.jpeg', '.jpg', '.png', '.gif', '.webp'],
      'video/*': ['.mp4', '.avi', '.mov', '.wmv'],
      'audio/*': ['.mp3', '.wav', '.ogg']
    },
    maxSize: 500 * 1024 * 1024, // 500MB
    disabled: isUploading
  });

  return (
    <div>
      <div {...getRootProps()} className={`upload-zone ${isDragActive ? 'active' : ''}`}>
        <input {...getInputProps()} />
        {isDragActive ? (
          <p>Déposez les fichiers ici...</p>
        ) : (
          <p>Glissez-déposez des fichiers ici, ou cliquez pour sélectionner</p>
        )}
      </div>

      {isUploading && (
        <div className="upload-progress">
          <div className="progress-bar">
            <div 
              className="progress-fill upload" 
              style={{ width: `${progress.uploadProgress}%` }}
            />
          </div>
          <div className="progress-bar">
            <div 
              className="progress-fill processing" 
              style={{ width: `${progress.processingProgress}%` }}
            />
          </div>
          <div className="progress-text">
            {progress.status === 'uploading' && `Upload: ${progress.uploadProgress}%`}
            {progress.status === 'processing' && `Traitement: ${progress.processingProgress}%`}
            {progress.status === 'completed' && 'Terminé!'}
          </div>
          <button onClick={cancel} disabled={progress.status === 'completed'}>
            Annuler
          </button>
        </div>
      )}
    </div>
  );
};
```

### Service C# pour Intégration Backend

```csharp
public class MediaUploadIntegrationService
{
    private readonly IAsyncMediaUploadService _uploadService;
    private readonly ILogger<MediaUploadIntegrationService> _logger;

    public async Task<MediaUpload> UploadFromUrlAsync(string ImageUrl, Guid userId)
    {
        try
        {
            using var httpClient = new HttpClient();
            using var response = await httpClient.GetAsync(ImageUrl);
            using var stream = await response.Content.ReadAsStreamAsync();

            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var fileName = Path.GetFileName(new Uri(ImageUrl).LocalPath) ?? $"download_{Guid.NewGuid()}";

            // Initier l'upload
            var sessionId = await _uploadService.InitiateUploadAsync(
                userId, fileName, contentType, stream.Length);

            // Upload en un chunk pour les URLs
            var buffer = new byte[stream.Length];
            await stream.ReadAsync(buffer, 0, (int)stream.Length);
            
            await _uploadService.UploadChunkAsync(sessionId, 0, buffer);
            var result = await _uploadService.CompleteUploadAsync(sessionId);

            _logger.LogInformation("Upload depuis URL terminé: {MediaId} pour {UserId}", 
                result.Id, userId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS upload depuis URL {Url}", ImageUrl);
            throw;
        }
    }

    public async Task<IEnumerable<MediaUpload>> BatchUploadAsync(
        IEnumerable<IFormFile> files, Guid userId)
    {
        var results = new List<MediaUpload>();
        var uploadTasks = files.Select(async file =>
        {
            try
            {
                using var stream = file.OpenReadStream();
                var sessionId = await _uploadService.InitiateUploadAsync(
                    userId, file.FileName, file.ContentType, file.Length);

                // Upload par chunks
                const int chunkSize = 1024 * 1024; // 1MB
                var totalChunks = (int)Math.Ceiling((double)file.Length / chunkSize);
                
                for (int i = 0; i < totalChunks; i++)
                {
                    var buffer = new byte[Math.Min(chunkSize, (int)file.Length - i * chunkSize)];
                    await stream.ReadAsync(buffer, 0, buffer.Length);
                    await _uploadService.UploadChunkAsync(sessionId, i, buffer);
                }

                return await _uploadService.CompleteUploadAsync(sessionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ErrUS upload batch pour {FileName}", file.FileName);
                return null;
            }
        });

        var uploadResults = await Task.WhenAll(uploadTasks);
        return uploadResults.Where(r => r != null)!;
    }
}
```

---

## ??? Sécurité et Bonnes Pratiques

### Validation des Fichiers

```csharp
public class MediaValidationService
{
    private static readonly Dictionary<string, List<byte[]>> FileSignatures = new()
    {
        { "image/jpeg", new List<byte[]> { 
            new byte[] { 0xFF, 0xD8, 0xFF },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xDB },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }
        }},
        { "image/png", new List<byte[]> { 
            new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
        }},
        { "video/mp4", new List<byte[]> {
            new byte[] { 0x66, 0x74, 0x79, 0x70 } // ftyp
        }}
    };

    public bool ValidateFileType(byte[] fileHeader, string contentType)
    {
        if (!FileSignatures.ContainsKey(contentType))
            return false;

        return FileSignatures[contentType].Any(signature =>
            fileHeader.Take(signature.Length).SequenceEqual(signature));
    }

    public bool ValidateFileSize(long fileSize, string contentType)
    {
        var maxSize = contentType.Split('/')[0] switch
        {
            "image" => 50 * 1024 * 1024,  // 50MB
            "video" => 500 * 1024 * 1024, // 500MB  
            "audio" => 100 * 1024 * 1024, // 100MB
            _ => 10 * 1024 * 1024         // 10MB par défaut
        };

        return fileSize <= maxSize;
    }
}
```

### Nettoyage Automatique

```csharp
public class MediaCleanupBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Nettoyer les uploads expirés (> 24h)
                await CleanupExpiredUploads();
                
                // Nettoyer les fichiers temporaires orphelins
                await CleanupOrphanedTempFiles();
                
                // Nettoyer les sessions inactives
                await CleanupInactiveSessions();
                
                // Attendre 1 hUSe avant le prochain nettoyage
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ErrUS lors du nettoyage automatique");
                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
        }
    }
}
```

---

## ?? Monitoring et Débogage

### Métriques Importantes

```csharp
// Nombre d'uploads par type
public static readonly Counter MediaUploadsTotal = Metrics
    .CreateCounter("media_uploads_total",
    "Nombre total d'uploads de médias",
    new[] { "media_type", "status", "upload_method" });

// Durée des uploads
public static readonly Histogram UploadDuration = Metrics
    .CreateHistogram("media_upload_duration_seconds",
    "Durée des uploads de médias", 
    new[] { "media_type", "file_size_range" });

// Échecs d'upload
public static readonly Counter UploadFailures = Metrics
    .CreateCounter("media_upload_failures_total",
    "Nombre d'échecs d'upload",
    new[] { "error_type", "media_type" });
```

### Logs Structurés

```csharp
_logger.LogInformation("Upload initié: {SessionId} pour {UserId}. " +
    "Fichier: {FileName} ({FileSize} bytes, {ContentType})",
    sessionId, userId, fileName, fileSize, contentType);

_logger.LogWarning("Upload chunk échoué: {SessionId}, chunk {ChunkIndex}. " +
    "Retry {RetryAttempt}/3. ErrUS: {Error}",
    sessionId, chunkIndex, retryAttempt, error);

_logger.LogInformation("Upload terminé: {MediaId} pour {UserId}. " +
    "Durée totale: {Duration}ms, chunks: {ChunkCount}",
    mediaId, userId, duration.TotalMilliseconds, chunkCount);
```

---

## ?? Intégrations

### Intégration avec Publication Sociale

```csharp
public class SocialMediaWithUploadService
{
    public async Task<SocialMediaPostDto> CreatePostWithMediaAsync(
        CreatePostWithMediaRequest request, Guid userId)
    {
        MediaUpload? uploadedMedia = null;
        
        // Upload du média si fourni
        if (request.MediaFile != null)
        {
            uploadedMedia = await _mediaUploadService.UploadSimpleAsync(
                request.MediaFile, userId);
                
            // Attendre que le traitement soit terminé
            await WaitForMediaProcessing(uploadedMedia.Id);
        }
        
        // Créer le post avec le média
        var postRequest = new CreateSocialMediaPostRequest(
            Title: request.Title,
            Content: request.Content, 
            ScheduledDate: request.ScheduledDate,
            TargetPlatforms: request.TargetPlatforms,
            ImageUrl: uploadedMedia?.ProcessedPath ?? request.ImageUrl
        );
        
        return await _socialMediaService.CreatePostAsync(userId, postRequest);
    }
}
```

### Webhooks pour Suivi External

```csharp
public class MediaUploadWebhookService
{
    public async Task SendUploadCompletedWebhook(MediaUpload media)
    {
        var user = await _userRepository.GetByIdAsync(media.UserId);
        if (string.IsNullOrEmpty(user.WebhookUrl)) return;

        var payload = new
        {
            eventType = "media.upload.completed",
            timestamp = DateTime.UtcNow,
            data = new
            {
                mediaId = media.Id,
                fileName = media.FileName,
                mediaType = media.MediaType.ToString(),
                fileSize = media.FileSize,
                status = media.Status.ToString(),
                thumbnailUrl = GeneratePublicUrl(media.ThumbnailPath),
                downloadUrl = await _mediaUploadService.GetDownloadUrlAsync(media.Id),
                metadata = media.Metadata
            }
        };

        try
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("X-Webhook-Source", "Publimatik-Media");
            
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            
            var response = await httpClient.PostAsync(user.WebhookUrl, content);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Webhook envoyé avec succès pour {MediaId}", media.Id);
            }
            else
            {
                _logger.LogWarning("Échec envoi webhook pour {MediaId}: {StatusCode}", 
                    media.Id, response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS envoi webhook pour {MediaId}", media.Id);
        }
    }
}
```

---

## ?? Support

Pour toute question sur l'API Upload de Médias :

- **Documentation Interactive** : `/swagger` ? Section Media
- **Logs Détaillés** : Vérifiez les logs Serilog pour le débogage
- **Métriques** : Consultez Grafana pour les performances
- **Tests** : Collection Postman disponible dans `/postman/`

---

**Développé avec ?? par l'équipe Publimatik**