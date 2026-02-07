using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.Processing;
using Stripe.Entitlements;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de traitement asynchrone des uploads de médias, spécialement optimisé pour les vidéos
/// </summary>
public class AsyncMediaUploadService : BackgroundService, IAsyncMediaUploadService
{
    private readonly ILogger<AsyncMediaUploadService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IFeatureAccessService _featureAccessService;
    private readonly IMediaUploadRepository _mediaUploadRepository;
    private readonly string _storagePath;
    private readonly string _tempPath;
    private readonly string _baseUrl;
    private readonly ConcurrentDictionary<string, UploadSession> _activeSessions;

    // Configuration des tailles de fichiers maximum
    private readonly Dictionary<string, long> _maxFileSizes = new()
    {
        { "image", 50 * 1024 * 1024 },  // 50MB
        { "video", 500 * 1024 * 1024 }, // 500MB
        { "audio", 100 * 1024 * 1024 }, // 100MB
        { "default", 10 * 1024 * 1024 }  // 10MB
    };

    // Types de fichiers acceptés
    private readonly HashSet<string> _allowedContentTypes = new()
    {
        "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp",
        "video/mp4", "video/avi", "video/mov", "video/wmv",
        "audio/mp3", "audio/wav", "audio/ogg", "audio/m4a"
    };

    // Configuration des tailles de vignettes
    private readonly Dictionary<string, Size> _thumbnailSizes = new()
    {
        { "small", new Size(150, 150) },
        { "medium", new Size(300, 300) },
        { "large", new Size(600, 600) }
    };

    public AsyncMediaUploadService(
        ILogger<AsyncMediaUploadService> logger,
        IServiceProvider serviceProvider,
        IFeatureAccessService featureAccessService,
        IMediaUploadRepository mediaUploadRepository,
        IConfiguration configuration)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _featureAccessService = featureAccessService;
        _mediaUploadRepository = mediaUploadRepository;
        _storagePath = configuration.GetValue<string>("MediaUpload:StoragePath", "media");
        _tempPath = configuration.GetValue<string>("MediaUpload:TempPath", "temp/uploads");
        _baseUrl = configuration.GetValue<string>("App:BaseUrl", "https://localhost:5001");
        _activeSessions = new ConcurrentDictionary<string, UploadSession>();

        // Créer les dossiers nécessaires
        Directory.CreateDirectory(_storagePath);
        Directory.CreateDirectory(_tempPath);
        Directory.CreateDirectory(Path.Combine(_storagePath, "thumbnails"));
        Directory.CreateDirectory(Path.Combine(_storagePath, "optimized"));

        // Configuration SixLabors.ImageSharp
        _logger.LogInformation("🔧 Configuration SixLabors.ImageSharp pour le traitement d'images avancé");
    }

    #region Interface Implementation

    /// <summary>
    /// Initie une session d'upload pour un fichier
    /// </summary>
    public async Task<string> InitiateUploadAsync(Guid userId, string fileName, string contentType, long fileSize)
    {
        try
        {
            _logger.LogInformation("🚀 Initiation upload: {FileName} ({FileSize} bytes) pour utilisateur {UserId}", 
                fileName, fileSize, userId);

            // Validation du type de fichier
            if (!_allowedContentTypes.Contains(contentType.ToLower()))
            {
                throw new ArgumentException($"Type de fichier non supporté: {contentType}");
            }

            // Validation de la taille
            var mediaTypeGroup = GetMediaTypeGroup(contentType);
            var maxSize = _maxFileSizes.GetValueOrDefault(mediaTypeGroup, _maxFileSizes["default"]);
            
            if (fileSize > maxSize)
            {
                throw new ArgumentException($"Fichier trop volumineux. Maximum autorisé: {maxSize / (1024 * 1024)}MB");
            }

            // Vérifier les quotas utilisateur avec le service provider
            var hasAccess = await _featureAccessService.HasAccessAsync(userId, "media_uploads");
            if (!hasAccess)
            {
                throw new UnauthorizedAccessException("Quota d'upload de médias atteint");
            }

            // Générer un ID de session unique
            var sessionId = $"upload_{Guid.NewGuid():N}_{DateTime.UtcNow:yyyyMMddHHmmss}";

            // Calculer le nombre de chunks (1MB par chunk)
            const int chunkSize = 1024 * 1024;
            var totalChunks = (int)Math.Ceiling((double)fileSize / chunkSize);

            // Créer l'enregistrement MediaUpload
            
            var mediaUpload = new MediaUpload
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                FileName = Path.GetFileName(fileName),
                OriginalFileName = fileName,
                ContentType = contentType,
                FileSize = fileSize,
                MediaType = DetermineMediaType(contentType),
                Status = (UploadStatus)0, // Pending
                TotalChunks = totalChunks,
                UploadedChunks = 0,
                UploadSessionId = sessionId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Metadata = new Dictionary<string, object>
                {
                    ["originalFileName"] = fileName,
                    ["contentType"] = contentType,
                    ["expectedChunks"] = totalChunks,
                    ["chunkSize"] = chunkSize
                }
            };

            await _mediaUploadRepository.AddAsync(mediaUpload);

            // Créer la session d'upload
            var uploadSession = new UploadSession
            {
                SessionId = sessionId,
                MediaId = mediaUpload.Id,
                UserId = userId,
                FileName = fileName,
                ContentType = contentType,
                FileSize = fileSize,
                TotalChunks = totalChunks,
                UploadedChunks = new ConcurrentDictionary<int, bool>(),
                TempFilePath = Path.Combine(_tempPath, $"{sessionId}.tmp"),
                CreatedAt = DateTime.UtcNow,
                LastActivity = DateTime.UtcNow
            };

            _activeSessions.TryAdd(sessionId, uploadSession);

            _logger.LogInformation("✅ Session d'upload créée: {SessionId} pour {MediaId}", sessionId, mediaUpload.Id);

            return sessionId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de l'initiation d'upload pour {UserId}", userId);
            throw;
        }
    }

    /// <summary>
    /// Upload un chunk de données
    /// </summary>
    public async Task<bool> UploadChunkAsync(string sessionId, int chunkIndex, byte[] chunkData)
    {
        try
        {
            if (!_activeSessions.TryGetValue(sessionId, out var session))
            {
                _logger.LogWarning("⚠️ Session d'upload non trouvée: {SessionId}", sessionId);
                return false;
            }

            _logger.LogDebug("📦 Upload chunk {ChunkIndex}/{TotalChunks} pour session {SessionId}", 
                chunkIndex + 1, session.TotalChunks, sessionId);

            // Vérifier que le chunk n'a pas déjà été uploadé
            if (session.UploadedChunks.ContainsKey(chunkIndex))
            {
                _logger.LogDebug("⏭️ Chunk {ChunkIndex} déjà uploadé pour session {SessionId}", chunkIndex, sessionId);
                return true;
            }

            // Écrire le chunk dans le fichier temporaire
            using var fileStream = new FileStream(session.TempFilePath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read);
            fileStream.Seek(chunkIndex * 1024 * 1024, SeekOrigin.Begin); // 1MB par chunk
            await fileStream.WriteAsync(chunkData, 0, chunkData.Length);

            // Marquer le chunk comme uploadé
            session.UploadedChunks.TryAdd(chunkIndex, true);
            session.LastActivity = DateTime.UtcNow;

            // Mettre à jour le statut dans la base de données
            var mediaUpload = await _mediaUploadRepository.GetByUploadSessionIdAsync(sessionId);
            
            if (mediaUpload != null)
            {
                mediaUpload.UploadedChunks = session.UploadedChunks.Count;
                mediaUpload.Status = (UploadStatus)1; // Uploading
                mediaUpload.UpdatedAt = DateTime.UtcNow;
                await _mediaUploadRepository.UpdateAsync(mediaUpload);
            }

            _logger.LogDebug("✅ Chunk {ChunkIndex} uploadé avec succès pour session {SessionId}", chunkIndex, sessionId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de l'upload du chunk {ChunkIndex} pour session {SessionId}", chunkIndex, sessionId);
            return false;
        }
    }

    /// <summary>
    /// Complète l'upload et démarre le traitement
    /// </summary>
    public async Task<MediaUpload?> CompleteUploadAsync(string sessionId)
    {
        try
        {
            if (!_activeSessions.TryGetValue(sessionId, out var session))
            {
                _logger.LogWarning("⚠️ Session d'upload non trouvée pour complétion: {SessionId}", sessionId);
                return null;
            }

            _logger.LogInformation("🏁 Complétion de l'upload pour session {SessionId}", sessionId);

            using var scope = _serviceProvider.CreateScope();
            var mediaRepository = scope.ServiceProvider.GetRequiredService<IMediaUploadRepository>();
            var mediaUpload = await mediaRepository.GetByUploadSessionIdAsync(sessionId);
            
            if (mediaUpload == null)
            {
                _logger.LogError("❌ MediaUpload non trouvé pour session {SessionId}", sessionId);
                return null;
            }

            // Vérifier que tous les chunks ont été reçus
            var missingChunks = new List<int>();
            for (int i = 0; i < session.TotalChunks; i++)
            {
                if (!session.UploadedChunks.ContainsKey(i))
                {
                    missingChunks.Add(i);
                }
            }

            if (missingChunks.Any())
            {
                _logger.LogWarning("⚠️ Chunks manquants pour session {SessionId}: {MissingChunks}", 
                    sessionId, string.Join(", ", missingChunks));
                return null;
            }

            // Déplacer le fichier temporaire vers le stockage final
            var finalFileName = $"{mediaUpload.Id}_{Path.GetFileName(session.FileName)}";
            var finalPath = Path.Combine(_storagePath, finalFileName);
            
            if (File.Exists(session.TempFilePath))
            {
                File.Move(session.TempFilePath, finalPath);
            }
            else
            {
                _logger.LogError("❌ Fichier temporaire non trouvé: {TempPath}", session.TempFilePath);
                return null;
            }

            // Mettre à jour le MediaUpload
            mediaUpload.StoragePath = finalFileName;
            mediaUpload.Status = (UploadStatus)2; // Processing
            mediaUpload.ProcessingProgress = 0;
            mediaUpload.UpdatedAt = DateTime.UtcNow;
            
            await mediaRepository.UpdateAsync(mediaUpload);

            // Nettoyer la session
            _activeSessions.TryRemove(sessionId, out _);

            _logger.LogInformation("✅ Upload complété avec succès: {MediaId} pour session {SessionId}", 
                mediaUpload.Id, sessionId);

            return mediaUpload;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la complétion d'upload pour session {SessionId}", sessionId);
            return null;
        }
    }

    /// <summary>
    /// Récupère le statut d'un upload
    /// </summary>
    public async Task<MediaUpload?> GetUploadStatusAsync(string sessionIdOrMediaId)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var mediaRepository = scope.ServiceProvider.GetRequiredService<IMediaUploadRepository>();

            // Essayer d'abord comme MediaId (GUID)
            if (Guid.TryParse(sessionIdOrMediaId, out var mediaId))
            {
                return await mediaRepository.GetByIdAsync(mediaId);
            }

            // Sinon, chercher par SessionId
            return await mediaRepository.GetByUploadSessionIdAsync(sessionIdOrMediaId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la récupération du statut pour {SessionIdOrMediaId}", sessionIdOrMediaId);
            return null;
        }
    }

    /// <summary>
    /// Annule un upload en cours
    /// </summary>
    public async Task<bool> CancelUploadAsync(string sessionId)
    {
        try
        {
            _logger.LogInformation("🚫 Annulation de l'upload pour session {SessionId}", sessionId);

            // Supprimer la session active
            if (_activeSessions.TryRemove(sessionId, out var session))
            {
                // Supprimer le fichier temporaire
                if (File.Exists(session.TempFilePath))
                {
                    File.Delete(session.TempFilePath);
                }
            }

            // Mettre à jour la base de données
            using var scope = _serviceProvider.CreateScope();
            var mediaRepository = scope.ServiceProvider.GetRequiredService<IMediaUploadRepository>();
            var mediaUpload = await mediaRepository.GetByUploadSessionIdAsync(sessionId);
            
            if (mediaUpload != null)
            {
                mediaUpload.Status = (UploadStatus)5; // Cancelled
                mediaUpload.UpdatedAt = DateTime.UtcNow;
                await mediaRepository.UpdateAsync(mediaUpload);
            }

            _logger.LogInformation("✅ Upload annulé avec succès pour session {SessionId}", sessionId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de l'annulation d'upload pour session {SessionId}", sessionId);
            return false;
        }
    }

    /// <summary>
    /// Génère une URL de téléchargement signée
    /// </summary>
    public async Task<string> GetDownloadUrlAsync(Guid mediaId, TimeSpan validFor)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var mediaRepository = scope.ServiceProvider.GetRequiredService<IMediaUploadRepository>();
            var mediaUpload = await mediaRepository.GetByIdAsync(mediaId);
            
            if (mediaUpload == null || string.IsNullOrEmpty(mediaUpload.StoragePath))
            {
                throw new FileNotFoundException($"Média non trouvé: {mediaId}");
            }

            // Générer une signature temporaire
            var expiresAt = DateTimeOffset.UtcNow.Add(validFor);
            var signature = GenerateDownloadSignature(mediaId, expiresAt);
            
            var downloadUrl = $"{_baseUrl}/api/media/download/{mediaId}?signature={signature}&expires={expiresAt.ToUnixTimeSeconds()}";
            
            _logger.LogDebug("🔗 URL de téléchargement générée pour {MediaId}, expire le {ExpiresAt}", 
                mediaId, expiresAt);
            
            return downloadUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors de la génération d'URL de téléchargement pour {MediaId}", mediaId);
            throw;
        }
    }

    #endregion

    #region Background Service Implementation

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🚀 Service de traitement asynchrone des médias démarré avec SixLabors.ImageSharp");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingUploadsAsync();
                await CleanupExpiredSessionsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors du traitement des médias en attente");
            }

            // Attendre 30 secondes avant la prochaine vérification
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    /// <summary>
    /// Traite les uploads en attente
    /// </summary>
    private async Task ProcessPendingUploadsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var mediaRepository = scope.ServiceProvider.GetRequiredService<IMediaUploadRepository>();

        // Récupérer les uploads en attente de traitement
        var pendingUploads = await mediaRepository.GetPendingProcessingAsync();

        foreach (var media in pendingUploads)
        {
            try
            {
                _logger.LogInformation("🔄 Traitement du média {MediaId} ({FileName}, {FileSize} octets)",
                    media.Id, media.FileName, media.FileSize);

                var startTime = DateTime.UtcNow;

                // Mettre à jour le statut
                media.Status = (UploadStatus)2; // Processing
                media.ProcessingProgress = 10;
                await mediaRepository.UpdateAsync(media);

                // Traiter en fonction du type
                switch (media.MediaType.ToString().ToLower())
                {
                    case "image":
                        await ProcessImageAsync(media);
                        break;
                    case "video":
                        await ProcessVideoAsync(media);
                        break;
                    case "audio":
                        await ProcessAudioAsync(media);
                        break;
                    default:
                        // Pour les autres types, simplement marquer comme traité
                        media.Status = (UploadStatus)3; // Completed
                        media.ProcessingProgress = 100;
                        break;
                }

                // Finaliser le traitement
                media.CompletedAt = DateTime.UtcNow;
                await mediaRepository.UpdateAsync(media);

                var duration = DateTime.UtcNow - startTime;
                _logger.LogInformation("✅ Média {MediaId} traité en {Duration}ms",
                    media.Id, duration.TotalMilliseconds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors du traitement du média {MediaId}", media.Id);

                // Mettre à jour le statut
                media.Status = (UploadStatus)4; // Failed
                media.ErrorMessage = ex.Message;
                await mediaRepository.UpdateAsync(media);
            }
        }
    }

    /// <summary>
    /// Nettoie les sessions expirées
    /// </summary>
    private async Task CleanupExpiredSessionsAsync()
    {
        var expiredSessions = _activeSessions
            .Where(kvp => DateTime.UtcNow - kvp.Value.LastActivity > TimeSpan.FromHours(24))
            .ToList();

        foreach (var (sessionId, session) in expiredSessions)
        {
            try
            {
                _logger.LogInformation("🧹 Nettoyage session expirée: {SessionId}", sessionId);

                // Supprimer le fichier temporaire
                if (File.Exists(session.TempFilePath))
                {
                    File.Delete(session.TempFilePath);
                }

                // Supprimer de la mémoire
                _activeSessions.TryRemove(sessionId, out _);

                // Marquer comme expiré dans la base de données
                using var scope = _serviceProvider.CreateScope();
                var mediaRepository = scope.ServiceProvider.GetRequiredService<IMediaUploadRepository>();
                var mediaUpload = await mediaRepository.GetByUploadSessionIdAsync(sessionId);
                
                if (mediaUpload != null && (int)mediaUpload.Status == 1) // Uploading
                {
                    mediaUpload.Status = (UploadStatus)4; // Failed
                    mediaUpload.ErrorMessage = "Session expirée";
                    await mediaRepository.UpdateAsync(mediaUpload);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors du nettoyage de session {SessionId}", sessionId);
            }
        }

        if (expiredSessions.Any())
        {
            _logger.LogInformation("🧹 {Count} sessions expirées nettoyées", expiredSessions.Count);
        }
    }

    #endregion

    #region Media Processing Methods

    /// <summary>
    /// Traite une image (génération de vignettes, optimisation)
    /// </summary>
    private async Task ProcessImageAsync(MediaUpload media)
    {
        var sourcePath = Path.Combine(_storagePath, media?.StoragePath);
        var fileInfo = new FileInfo(sourcePath);

        // Vérifier que le fichier existe
        if (!fileInfo.Exists)
        {
            throw new FileNotFoundException($"Fichier non trouvé: {sourcePath}");
        }

        _logger.LogInformation("🎨 Démarrage du traitement d'image avec SixLabors.ImageSharp pour {MediaId}", media.Id);

        // Mettre à jour le statut
        media.ProcessingProgress = 10;
        await UpdateMediaAsync(media);

        try
        {
            using var image = await Image.LoadAsync(sourcePath);
            
            // Extraire les métadonnées EXIF
            await ExtractAdvancedImageMetadataAsync(media, image);
            
            // Mettre à jour le statut
            media.ProcessingProgress = 30;
            await UpdateMediaAsync(media);

            // Générer les vignettes avec SixLabors
            await GenerateAdvancedThumbnailsAsync(media, image);

            // Mettre à jour le statut
            media.ProcessingProgress = 60;
            await UpdateMediaAsync(media);

            // Optimiser l'image si nécessaire
            await OptimizeImageAsync(media, image);

            // Mettre à jour le statut
            media.ProcessingProgress = 90;
            await UpdateMediaAsync(media);

            // Générer des versions adaptives
            await GenerateResponsiveVersionsAsync(media, image);

            // Finaliser
            media.Status = (UploadStatus)3; // Completed
            media.ProcessingProgress = 100;

            _logger.LogInformation("✅ Traitement d'image terminé avec SixLabors.ImageSharp pour {MediaId}", media.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Erreur lors du traitement d'image avec SixLabors pour {MediaId}", media.Id);
            throw;
        }
    }

    /// <summary>
    /// Traite une vidéo (génération de vignettes, extraction de métadonnées)
    /// </summary>
    private async Task ProcessVideoAsync(MediaUpload media)
    {
        var sourcePath = Path.Combine(_storagePath, media.StoragePath);
        var fileInfo = new FileInfo(sourcePath);

        // Vérifier que le fichier existe
        if (!fileInfo.Exists)
        {
            throw new FileNotFoundException($"Fichier non trouvé: {sourcePath}");
        }

        // Mettre à jour le statut
        media.ProcessingProgress = 20;
        await UpdateMediaAsync(media);

        // Générer une vignette à partir de la première image
        await GenerateVideoThumbnailAsync(media);

        // Mettre à jour le statut
        media.ProcessingProgress = 40;
        await UpdateMediaAsync(media);

        // Extraire les métadonnées (durée, résolution, etc.)
        await ExtractVideoMetadataAsync(media);

        // Mettre à jour le statut
        media.ProcessingProgress = 60;
        await UpdateMediaAsync(media);

        // Finaliser
        media.Status = (UploadStatus)3; // Completed
        media.ProcessingProgress = 100;
    }

    /// <summary>
    /// Traite un fichier audio (génération de forme d'onde, extraction de métadonnées)
    /// </summary>
    private async Task ProcessAudioAsync(MediaUpload media)
    {
        var sourcePath = Path.Combine(_storagePath, media.StoragePath);
        var fileInfo = new FileInfo(sourcePath);

        // Vérifier que le fichier existe
        if (!fileInfo.Exists)
        {
            throw new FileNotFoundException($"Fichier non trouvé: {sourcePath}");
        }

        // Mettre à jour le statut
        media.ProcessingProgress = 30;
        await UpdateMediaAsync(media);

        // Extraire les métadonnées (durée, bitrate, etc.)
        await ExtractAudioMetadataAsync(media);

        // Mettre à jour le statut
        media.ProcessingProgress = 60;
        await UpdateMediaAsync(media);

        // Générer une forme d'onde pour la vignette
        await GenerateWaveformImageAsync(media);

        // Finaliser
        media.Status = (UploadStatus)3; // Completed
        media.ProcessingProgress = 100;
    }

    #endregion

    #region Video Processing

    /// <summary>
    /// Génère une vignette pour une vidéo
    /// </summary>
    private async Task GenerateVideoThumbnailAsync(MediaUpload media)
    {
        var sourcePath = Path.Combine(_storagePath, media.StoragePath);
        var thumbnailFileName = $"video_thumb_{Path.GetFileNameWithoutExtension(media.StoragePath)}.jpg";
        var thumbnailPath = Path.Combine(_storagePath, "thumbnails", thumbnailFileName);

        // Utiliser FFmpeg pour extraire une image à 2 secondes du début
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = $"-i \"{sourcePath}\" -ss 00:00:02 -frames:v 1 \"{thumbnailPath}\" -y",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(processStartInfo);
            if (process == null)
            {
                _logger.LogWarning("⚠️ Impossible de démarrer FFmpeg pour {MediaId}", media.Id);
                return;
            }

            await process.WaitForExitAsync();

            if (process.ExitCode == 0)
            {
                // Optimiser la vignette vidéo avec SixLabors.ImageSharp
                await OptimizeVideoThumbnailWithImageSharpAsync(thumbnailPath, media);
                
                media.ThumbnailPath = $"thumbnails/{thumbnailFileName}";
                _logger.LogInformation("📸 Vignette vidéo créée et optimisée avec ImageSharp pour {MediaId}", media.Id);
            }
            else
            {
                var error = await process.StandardError.ReadToEndAsync();
                _logger.LogWarning("⚠️ Erreur FFmpeg lors de la génération de vignette: {Error}", error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de la génération de vignette vidéo pour {MediaId}", media.Id);
        }
    }

    /// <summary>
    /// Optimise une vignette vidéo générée par FFmpeg avec SixLabors.ImageSharp
    /// </summary>
    private async Task OptimizeVideoThumbnailWithImageSharpAsync(string thumbnailPath, MediaUpload media)
    {
        try
        {
            if (!File.Exists(thumbnailPath))
                return;

            using var image = await Image.LoadAsync(thumbnailPath);
            
            // Générer plusieurs tailles de vignettes vidéo
            var videoThumbnailSizes = new Dictionary<string, Size>
            {
                { "small", new Size(160, 90) },   // 16:9 ratio
                { "medium", new Size(320, 180) }, // 16:9 ratio
                { "large", new Size(640, 360) }   // 16:9 ratio
            };

            var videoThumbnails = new List<string>();

            foreach (var (sizeName, size) in videoThumbnailSizes)
            {
                var resizedFileName = $"video_thumb_{sizeName}_{size.Width}x{size.Height}_{Path.GetFileNameWithoutExtension(media.StoragePath)}.jpg";
                var resizedPath = Path.Combine(_storagePath, "thumbnails", resizedFileName);

                using var resizedImage = image.Clone(ctx => ctx
                    .Resize(new ResizeOptions
                    {
                        Size = size,
                        Mode = ResizeMode.Crop,
                        Position = AnchorPositionMode.Center,
                        Sampler = KnownResamplers.Lanczos3
                    }));

                var encoder = new JpegEncoder
                {
                    Quality = 85
                };

                await resizedImage.SaveAsync(resizedPath, encoder);
                videoThumbnails.Add($"thumbnails/{resizedFileName}");
            }

            // Mettre à jour les métadonnées
            media.Metadata ??= new Dictionary<string, object>();
            media.Metadata["videoThumbnails"] = videoThumbnails.ToArray();

            _logger.LogDebug("📸 {Count} vignettes vidéo optimisées avec ImageSharp pour {MediaId}", videoThumbnails.Count, media.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de l'optimisation de vignette vidéo avec ImageSharp pour {MediaId}", media.Id);
        }
    }

    /// <summary>
    /// Extrait les métadonnées d'une vidéo
    /// </summary>
    private async Task ExtractVideoMetadataAsync(MediaUpload media)
    {
        var sourcePath = Path.Combine(_storagePath, media.StoragePath);

        // Utiliser FFprobe pour extraire les métadonnées
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "ffprobe",
            Arguments = $"-v quiet -print_format json -show_format -show_streams \"{sourcePath}\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(processStartInfo);
            if (process == null)
            {
                _logger.LogWarning("⚠️ Impossible de démarrer FFprobe pour {MediaId}", media.Id);
                return;
            }

            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                _logger.LogWarning("⚠️ Erreur FFprobe lors de l'extraction des métadonnées pour {MediaId}", media.Id);
                return;
            }

            // Parser le JSON des métadonnées
            var ffprobeData = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(output);
            if (ffprobeData == null)
            {
                return;
            }

            // Extraire les informations principales
            var metadata = new Dictionary<string, object>();

            if (ffprobeData.TryGetValue("format", out var formatElement))
            {
                if (formatElement.TryGetProperty("duration", out var durationElement) && durationElement.TryGetDouble(out var duration))
                {
                    metadata["duration"] = duration;
                    metadata["durationFormatted"] = TimeSpan.FromSeconds(duration).ToString(@"hh\:mm\:ss");
                }

                if (formatElement.TryGetProperty("bit_rate", out var bitrateElement) && bitrateElement.TryGetInt64(out var bitrate))
                {
                    metadata["bitrate"] = bitrate;
                    metadata["bitrateFormatted"] = $"{bitrate / 1000} kbps";
                }
            }

            if (ffprobeData.TryGetValue("streams", out var streamsElement) && streamsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var stream in streamsElement.EnumerateArray())
                {
                    if (stream.TryGetProperty("codec_type", out var codecTypeElement) && codecTypeElement.GetString() == "video")
                    {
                        if (stream.TryGetProperty("width", out var widthElement) && stream.TryGetProperty("height", out var heightElement) && widthElement.TryGetInt32(out var width) && heightElement.TryGetInt32(out var height))
                        {
                            metadata["width"] = width;
                            metadata["height"] = height;
                            metadata["resolution"] = $"{width}x{height}";
                            metadata["aspectRatio"] = (double)width / height;
                        }

                        if (stream.TryGetProperty("codec_name", out var codecElement))
                        {
                            metadata["videoCodec"] = codecElement.GetString();
                        }

                        if (stream.TryGetProperty("r_frame_rate", out var frameRateElement))
                        {
                            var frameRateParts = frameRateElement.GetString()?.Split('/');
                            if (frameRateParts?.Length == 2 &&
                                int.TryParse(frameRateParts[0], out var num) &&
                                int.TryParse(frameRateParts[1], out var den) &&
                                den > 0)
                            {
                                var frameRate = (double)num / den;
                                metadata["frameRate"] = frameRate;
                                metadata["frameRateFormatted"] = $"{frameRate:F2} fps";
                            }
                        }

                        break; // On ne traite que le premier flux vidéo
                    }
                }
            }

            // Fusionner avec les métadonnées existantes
            media.Metadata ??= new Dictionary<string, object>();
            foreach (var item in metadata)
            {
                media.Metadata[item.Key] = item.Value;
            }

            _logger.LogInformation("📊 Métadonnées vidéo extraites pour {MediaId}", media.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de l'extraction des métadonnées vidéo pour {MediaId}", media.Id);
        }
    }

    #endregion

    #region Audio Processing

    /// <summary>
    /// Extrait les métadonnées d'un fichier audio
    /// </summary>
    private async Task ExtractAudioMetadataAsync(MediaUpload media)
    {
        var sourcePath = Path.Combine(_storagePath, media.StoragePath);

        // Utiliser FFprobe pour extraire les métadonnées
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "ffprobe",
            Arguments = $"-v quiet -print_format json -show_format -show_streams \"{sourcePath}\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(processStartInfo);
            if (process == null)
            {
                _logger.LogWarning("⚠️ Impossible de démarrer FFprobe pour {MediaId}", media.Id);
                return;
            }

            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                _logger.LogWarning("⚠️ Erreur FFprobe lors de l'extraction des métadonnées audio pour {MediaId}", media.Id);
                return;
            }

            // Parser le JSON des métadonnées
            var ffprobeData = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(output);
            if (ffprobeData == null)
            {
                return;
            }

            // Extraire les informations principales
            var metadata = new Dictionary<string, object>();

            if (ffprobeData.TryGetValue("format", out var formatElement))
            {
                if (formatElement.TryGetProperty("duration", out var durationElement) && durationElement.TryGetDouble(out var duration))
                {
                    metadata["duration"] = duration;
                    metadata["durationFormatted"] = TimeSpan.FromSeconds(duration).ToString(@"hh\:mm\:ss");
                }

                if (formatElement.TryGetProperty("bit_rate", out var bitrateElement) && bitrateElement.TryGetInt64(out var bitrate))
                {
                    metadata["bitrate"] = bitrate;
                    metadata["bitrateFormatted"] = $"{bitrate / 1000} kbps";
                }

                if (formatElement.TryGetProperty("tags", out var tagsElement) && tagsElement.ValueKind == JsonValueKind.Object)
                {
                    var tags = new Dictionary<string, string>();
                    foreach (var tag in tagsElement.EnumerateObject())
                    {
                        tags[tag.Name.ToLower()] = tag.Value.GetString() ?? string.Empty;
                    }

                    if (tags.TryGetValue("title", out var title))
                    {
                        metadata["title"] = title;
                    }

                    if (tags.TryGetValue("artist", out var artist))
                    {
                        metadata["artist"] = artist;
                    }

                    if (tags.TryGetValue("album", out var album))
                    {
                        metadata["album"] = album;
                    }

                    if (tags.TryGetValue("genre", out var genre))
                    {
                        metadata["genre"] = genre;
                    }

                    if (tags.TryGetValue("date", out var date))
                    {
                        metadata["releaseDate"] = date;
                    }
                }
            }

            if (ffprobeData.TryGetValue("streams", out var streamsElement) && streamsElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var stream in streamsElement.EnumerateArray())
                {
                    if (stream.TryGetProperty("codec_type", out var codecTypeElement) && codecTypeElement.GetString() == "audio")
                    {
                        if (stream.TryGetProperty("codec_name", out var codecElement))
                        {
                            metadata["audioCodec"] = codecElement.GetString();
                        }

                        if (stream.TryGetProperty("sample_rate", out var sampleRateElement) && sampleRateElement.TryGetInt32(out var sampleRate))
                        {
                            metadata["sampleRate"] = sampleRate;
                            metadata["sampleRateFormatted"] = $"{sampleRate / 1000.0:F1} kHz";
                        }

                        if (stream.TryGetProperty("channels", out var channelsElement) && channelsElement.TryGetInt32(out var channels))
                        {
                            metadata["channels"] = channels;
                        }

                        break; // On ne traite que le premier flux audio
                    }
                }
            }

            // Fusionner avec les métadonnées existantes
            media.Metadata ??= new Dictionary<string, object>();
            foreach (var item in metadata)
            {
                media.Metadata[item.Key] = item.Value;
            }

            _logger.LogInformation("📊 Métadonnées audio extraites pour {MediaId}", media.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de l'extraction des métadonnées audio pour {MediaId}", media.Id);
        }
    }

    /// <summary>
    /// Génère une image de forme d'onde pour un fichier audio
    /// </summary>
    private async Task GenerateWaveformImageAsync(MediaUpload media)
    {
        var sourcePath = Path.Combine(_storagePath, media.StoragePath);
        var waveformFileName = $"waveform_{Path.GetFileNameWithoutExtension(media.StoragePath)}.png";
        var waveformPath = Path.Combine(_storagePath, "thumbnails", waveformFileName);

        // Utiliser FFmpeg pour générer une forme d'onde
        var processStartInfo = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = $"-i \"{sourcePath}\" -filter_complex \"showwavespic=s=800x200:colors=#336699\" \"{waveformPath}\" -y",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(processStartInfo);
            if (process == null)
            {
                _logger.LogWarning("⚠️ Impossible de démarrer FFmpeg pour la forme d'onde {MediaId}", media.Id);
                return;
            }

            await process.WaitForExitAsync();

            if (process.ExitCode == 0)
            {
                // Optimiser la forme d'onde avec SixLabors.ImageSharp
                await OptimizeWaveformWithImageSharpAsync(waveformPath, media);
                
                media.ThumbnailPath = $"thumbnails/{waveformFileName}";
                _logger.LogInformation("🌊 Forme d'onde créée et optimisée avec ImageSharp pour {MediaId}", media.Id);
            }
            else
            {
                var error = await process.StandardError.ReadToEndAsync();
                _logger.LogWarning("⚠️ Erreur FFmpeg lors de la génération de forme d'onde: {Error}", error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de la génération de forme d'onde pour {MediaId}", media.Id);
        }
    }

    /// <summary>
    /// Optimise une forme d'onde générée par FFmpeg avec SixLabors.ImageSharp
    /// </summary>
    private async Task OptimizeWaveformWithImageSharpAsync(string waveformPath, MediaUpload media)
    {
        try
        {
            if (!File.Exists(waveformPath))
                return;

            using var image = await Image.LoadAsync(waveformPath);
            
            // Générer plusieurs tailles de formes d'onde
            var waveformSizes = new Dictionary<string, Size>
            {
                { "small", new Size(400, 100) },
                { "medium", new Size(800, 200) },
                { "large", new Size(1200, 300) }
            };

            var waveformVersions = new List<string>();

            foreach (var (sizeName, size) in waveformSizes)
            {
                var resizedFileName = $"waveform_{sizeName}_{size.Width}x{size.Height}_{Path.GetFileNameWithoutExtension(media.StoragePath)}.png";
                var resizedPath = Path.Combine(_storagePath, "thumbnails", resizedFileName);

                using var resizedImage = image.Clone(ctx => ctx
                    .Resize(new ResizeOptions
                    {
                        Size = size,
                        Mode = ResizeMode.Stretch,
                        Sampler = KnownResamplers.Lanczos3
                    }));

                var encoder = new PngEncoder
                {
                    CompressionLevel = PngCompressionLevel.BestCompression
                };

                await resizedImage.SaveAsync(resizedPath, encoder);
                waveformVersions.Add($"thumbnails/{resizedFileName}");
            }

            // Mettre à jour les métadonnées
            media.Metadata ??= new Dictionary<string, object>();
            media.Metadata["waveformVersions"] = waveformVersions.ToArray();

            _logger.LogDebug("🌊 {Count} versions de forme d'onde optimisées avec ImageSharp pour {MediaId}", waveformVersions.Count, media.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de l'optimisation de forme d'onde avec ImageSharp pour {MediaId}", media.Id);
        }
    }

    #endregion

    #region Advanced Image Processing with SixLabors.ImageSharp

    /// <summary>
    /// Génère des vignettes avancées avec SixLabors.ImageSharp
    /// </summary>
    private async Task GenerateAdvancedThumbnailsAsync(MediaUpload media, Image sourceImage)
    {
        var thumbnailPaths = new List<string>();

        foreach (var (sizeName, size) in _thumbnailSizes)
        {
            try
            {
                var thumbnailFileName = $"thumb_{sizeName}_{size.Width}x{size.Height}_{Path.GetFileNameWithoutExtension(media.StoragePath)}.jpg";
                var thumbnailPath = Path.Combine(_storagePath, "thumbnails", thumbnailFileName);

                using var thumbnail = sourceImage.Clone(ctx => ctx
                    .Resize(new ResizeOptions
                    {
                        Size = size,
                        Mode = ResizeMode.Crop,
                        Position = AnchorPositionMode.Center,
                        Sampler = KnownResamplers.Lanczos3
                    }));

                // Encoder avec qualité optimisée
                var encoder = new JpegEncoder
                {
                    Quality = 85
                };

                await thumbnail.SaveAsync(thumbnailPath, encoder);
                thumbnailPaths.Add($"thumbnails/{thumbnailFileName}");

                _logger.LogDebug("📸 Vignette {SizeName} créée: {ThumbnailPath}", sizeName, thumbnailPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ Erreur lors de la génération de vignette {SizeName} pour {MediaId}", sizeName, media.Id);
            }
        }

        // Mettre à jour les métadonnées
        media.Metadata ??= new Dictionary<string, object>();
        media.Metadata["thumbnails"] = thumbnailPaths.ToArray();
        media.ThumbnailPath = thumbnailPaths.FirstOrDefault();

        _logger.LogInformation("📸 {Count} vignettes générées pour {MediaId}", thumbnailPaths.Count, media.Id);
    }

    /// <summary>
    /// Extrait les métadonnées avancées d'une image avec EXIF
    /// </summary>
    private async Task ExtractAdvancedImageMetadataAsync(MediaUpload media, Image image)
    {
        var metadata = new Dictionary<string, object>
        {
            ["width"] = image.Width,
            ["height"] = image.Height,
            ["resolution"] = $"{image.Width}x{image.Height}",
            ["aspectRatio"] = (double)image.Width / image.Height,
            ["pixelType"] = image.PixelType.ToString(),
            ["format"] = image.Metadata.DecodedImageFormat?.Name ?? "Unknown"
        };

        // Extraire les données EXIF si disponibles
        if (image.Metadata.ExifProfile != null)
        {
            var exifData = new Dictionary<string, object>();

            try
            {
                // Informations sur l'appareil photo
                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.Make, out var make))
                    exifData["cameraMake"] = make.Value?.ToString() ?? "";

                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.Model, out var model))
                    exifData["cameraModel"] = model.Value?.ToString() ?? "";

                // Paramètres de prise de vue
                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.ExposureTime, out var exposureTime))
                    exifData["exposureTime"] = exposureTime.Value.ToString() ?? "";

                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.FNumber, out var fNumber))
                    exifData["aperture"] = fNumber.Value.ToString() ?? "";

                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.ISOSpeedRatings, out var iso))
                    exifData["iso"] = iso.Value?.ToString() ?? "";

                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.FocalLength, out var focalLength))
                    exifData["focalLength"] = focalLength.Value.ToString() ?? "";

                // Date de prise de vue
                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.DateTimeOriginal, out var dateTime))
                    exifData["dateTimeOriginal"] = dateTime.Value?.ToString() ?? "";

                // Géolocalisation
                if (image.Metadata.ExifProfile.TryGetValue(ExifTag.GPSLatitude, out var latitude) &&
                    image.Metadata.ExifProfile.TryGetValue(ExifTag.GPSLongitude, out var longitude))
                {
                    exifData["hasGPS"] = true;
                    exifData["gpsLatitude"] = latitude.Value?.ToString() ?? "";
                    exifData["gpsLongitude"] = longitude.Value?.ToString() ?? "";
                }

                metadata["exif"] = exifData;
                _logger.LogDebug("📊 Données EXIF extraites pour {MediaId}", media.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ Erreur lors de l'extraction EXIF pour {MediaId}", media.Id);
            }
        }

        // Analyser les couleurs dominantes
        try
        {
            var dominantColors = await ExtractDominantColorsAsync(image);
            metadata["dominantColors"] = dominantColors;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de l'extraction des couleurs pour {MediaId}", media.Id);
        }

        // Fusionner avec les métadonnées existantes
        media.Metadata ??= new Dictionary<string, object>();
        foreach (var item in metadata)
        {
            media.Metadata[item.Key] = item.Value;
        }

        _logger.LogInformation("📊 Métadonnées avancées extraites pour {MediaId}", media.Id);
        await Task.CompletedTask;
    }

    /// <summary>
    /// Optimise une image si elle est trop volumineuse
    /// </summary>
    private async Task OptimizeImageAsync(MediaUpload media, Image sourceImage)
    {
        const long maxOptimizedSize = 2 * 1024 * 1024; // 2MB
        
        if (media.FileSize <= maxOptimizedSize)
        {
            _logger.LogDebug("⏭️ Image {MediaId} déjà optimisée (taille: {FileSize} bytes)", media.Id, media.FileSize);
            return;
        }

        try
        {
            var optimizedFileName = $"optimized_{Path.GetFileNameWithoutExtension(media.StoragePath)}.webp";
            var optimizedPath = Path.Combine(_storagePath, "optimized", optimizedFileName);

            using var optimizedImage = sourceImage.Clone(ctx => ctx
                .Resize(new ResizeOptions
                {
                    Size = new Size(1920, 1080), // Max 1080p
                    Mode = ResizeMode.Max,
                    Sampler = KnownResamplers.Lanczos3
                }));

            // Encoder en WebP pour une meilleure compression
            var encoder = new WebpEncoder
            {
                Quality = 80
            };

            await optimizedImage.SaveAsync(optimizedPath, encoder);

            // Vérifier la taille du fichier optimisé
            var optimizedInfo = new FileInfo(optimizedPath);
            
            media.Metadata ??= new Dictionary<string, object>();
            media.Metadata["optimizedPath"] = $"optimized/{optimizedFileName}";
            media.Metadata["optimizedSize"] = optimizedInfo.Length;
            media.Metadata["compressionRatio"] = (double)optimizedInfo.Length / media.FileSize;

            _logger.LogInformation("🗜️ Image optimisée: {OriginalSize} → {OptimizedSize} bytes (ratio: {Ratio:P1}) pour {MediaId}", 
                media.FileSize, optimizedInfo.Length, (double)optimizedInfo.Length / media.FileSize, media.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Erreur lors de l'optimisation pour {MediaId}", media.Id);
        }
    }

    /// <summary>
    /// Génère des versions responsives pour différentes tailles d'écran
    /// </summary>
    private async Task GenerateResponsiveVersionsAsync(MediaUpload media, Image sourceImage)
    {
        var responsiveSizes = new Dictionary<string, Size>
        {
            { "mobile", new Size(480, 320) },
            { "tablet", new Size(768, 512) },
            { "desktop", new Size(1200, 800) }
        };

        var responsiveVersions = new List<object>();

        foreach (var (deviceType, size) in responsiveSizes)
        {
            try
            {
                var responsiveFileName = $"responsive_{deviceType}_{size.Width}x{size.Height}_{Path.GetFileNameWithoutExtension(media.StoragePath)}.webp";
                var responsivePath = Path.Combine(_storagePath, "optimized", responsiveFileName);

                using var responsiveImage = sourceImage.Clone(ctx => ctx
                    .Resize(new ResizeOptions
                    {
                        Size = size,
                        Mode = ResizeMode.Max,
                        Sampler = KnownResamplers.Lanczos3
                    }));

                var encoder = new WebpEncoder
                {
                    Quality = deviceType == "mobile" ? 75 : 80
                };

                await responsiveImage.SaveAsync(responsivePath, encoder);

                var fileInfo = new FileInfo(responsivePath);
                responsiveVersions.Add(new
                {
                    device = deviceType,
                    width = size.Width,
                    height = size.Height,
                    path = $"optimized/{responsiveFileName}",
                    size = fileInfo.Length
                });

                _logger.LogDebug("📱 Version responsive {DeviceType} créée pour {MediaId}", deviceType, media.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "⚠️ Erreur lors de la génération responsive {DeviceType} pour {MediaId}", deviceType, media.Id);
            }
        }

        media.Metadata ??= new Dictionary<string, object>();
        media.Metadata["responsiveVersions"] = responsiveVersions.ToArray();

        _logger.LogInformation("📱 {Count} versions responsives générées pour {MediaId}", responsiveVersions.Count, media.Id);
    }

    /// <summary>
    /// Extrait les couleurs dominantes d'une image
    /// </summary>
    private async Task<object[]> ExtractDominantColorsAsync(Image image)
    {
        const int maxColors = 5;
        const int sampleSize = 100; // Réduire la taille pour l'analyse des couleurs

        using var smallImage = image.Clone(ctx => ctx.Resize(sampleSize, sampleSize, KnownResamplers.Box));
        
        var colorCounts = new Dictionary<string, int>();

        // Parcourir les pixels de l'image réduite
        //smallImage.ProcessPixelRows(accessor =>
        //{
        //    for (int y = 0; y < smallImage.Height; y++)
        //    {
        //        var row = accessor.GetRowSpan(y);
        //        for (int x = 0; x < row.Length; x++)
        //        {
        //            var pixel = row[x];
                    
        //            // Quantifier la couleur (réduire la précision)
        //            var r = (pixel.R / 32) * 32;
        //            var g = (pixel.G / 32) * 32;
        //            var b = (pixel.B / 32) * 32;
                    
        //            var colorKey = $"#{r:X2}{g:X2}{b:X2}";
        //            colorCounts[colorKey] = colorCounts.GetValueOrDefault(colorKey, 0) + 1;
        //        }
        //    }
        //});

        // Retourner les couleurs les plus fréquentes
        var dominantColors = colorCounts
            .OrderByDescending(kvp => kvp.Value)
            .Take(maxColors)
            .Select(kvp => new
            {
                color = kvp.Key,
                frequency = (double)kvp.Value / (sampleSize * sampleSize)
            })
            .ToArray();

        await Task.CompletedTask;
        return dominantColors;
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Met à jour un média dans la base de données
    /// </summary>
    private async Task UpdateMediaAsync(MediaUpload media)
    {
        await _mediaUploadRepository.UpdateAsync(media);
    }

    /// <summary>
    /// Détermine le type de média basé sur le content type
    /// </summary>
    private MediaType DetermineMediaType(string contentType)
    {
        var typeGroup = GetMediaTypeGroup(contentType);
        return typeGroup switch
        {
            "image" => (MediaType)1, // Image
            "video" => (MediaType)2, // Video
            "audio" => (MediaType)3, // Audio
            _ => (MediaType)0 // Document
        };
    }

    /// <summary>
    /// Obtient le groupe de type de média
    /// </summary>
    private string GetMediaTypeGroup(string contentType)
    {
        return contentType.Split('/')[0].ToLower();
    }

    /// <summary>
    /// Génère une signature pour le téléchargement sécurisé
    /// </summary>
    private string GenerateDownloadSignature(Guid mediaId, DateTimeOffset expiresAt)
    {
        var secretKey = "publimatik_download_secret_key"; // À déplacer dans la configuration
        var message = $"{mediaId}:{expiresAt.ToUnixTimeSeconds()}";
        
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
        return Convert.ToBase64String(hash);
    }

    #endregion

    #region Upload Session Class

    /// <summary>
    /// Représente une session d'upload active
    /// </summary>
    private class UploadSession
    {
        public string SessionId { get; set; } = string.Empty;
        public Guid MediaId { get; set; }
        public Guid UserId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public int TotalChunks { get; set; }
        public ConcurrentDictionary<int, bool> UploadedChunks { get; set; } = new();
        public string TempFilePath { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime LastActivity { get; set; }
    }

    #endregion
}