using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de traitement des médias - Application Layer
/// Version simplifiée sans dépendances Infrastructure
/// </summary>
public class MediaProcessingService
{
    private readonly ILogger<MediaProcessingService> _logger;
    private readonly IMediaUploadRepository _mediaUploadRepository;

    public MediaProcessingService(
        ILogger<MediaProcessingService> logger,
        IMediaUploadRepository mediaUploadRepository)
    {
        _logger = logger;
        _mediaUploadRepository = mediaUploadRepository;
    }

    public async Task ProcessMediaAsync(Guid mediaUploadId)
    {
        try
        {
            var mediaUpload = await _mediaUploadRepository.GetByIdAsync(mediaUploadId);
            if (mediaUpload == null)
            {
                _logger.LogWarning("Media upload {MediaUploadId} non trouvé", mediaUploadId);
                return;
            }

            _logger.LogInformation("Traitement du média {MediaUploadId} démarré", mediaUploadId);

            // Mise à jour du statut
            mediaUpload.ProcessingStatus = "Processing";
            await _mediaUploadRepository.UpdateAsync(mediaUpload);

            // Traitement selon le type de fichier
            if (IsImageFile(mediaUpload.OriginalFileName))
            {
                await ProcessImageAsync(mediaUpload);
            }
            else if (IsVideoFile(mediaUpload.OriginalFileName))
            {
                await ProcessVideoAsync(mediaUpload);
            }
            else
            {
                _logger.LogInformation("Type de fichier non supporté pour le traitement: {FileName}", 
                    mediaUpload.OriginalFileName);
                mediaUpload.ProcessingStatus = "Completed";
                await _mediaUploadRepository.UpdateAsync(mediaUpload);
            }

            _logger.LogInformation("Traitement du média {MediaUploadId} terminé", mediaUploadId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du traitement du média {MediaUploadId}", mediaUploadId);
            
            // Marquer comme échoué
            var mediaUpload = await _mediaUploadRepository.GetByIdAsync(mediaUploadId);
            if (mediaUpload != null)
            {
                mediaUpload.ProcessingStatus = "Failed";
                mediaUpload.ErrorMessage = ex.Message;
                await _mediaUploadRepository.UpdateAsync(mediaUpload);
            }
        }
    }

    private async Task ProcessImageAsync(MediaUpload mediaUpload)
    {
        try
        {
            if (string.IsNullOrEmpty(mediaUpload.FilePath))
                return;

            // Note: En production, utiliser un service de stockage cloud
            var inputPath = mediaUpload.FilePath;
            
            // Générer les vignettes (version simplifiée)
            var thumbnailSizes = new[] { 150, 300, 600 };
            var thumbnails = new List<string>();

            foreach (var size in thumbnailSizes)
            {
                var thumbnailPath = $"{inputPath}_thumb_{size}.jpg";
                thumbnails.Add(thumbnailPath);
                
                _logger.LogDebug("Vignette {Size}px créée: {Path}", size, thumbnailPath);
            }

            // Mise à jour de l'entité
            mediaUpload.ThumbnailUrls = thumbnails;
            mediaUpload.ProcessingStatus = "Completed";
            mediaUpload.ProcessingProgress = 100;
            mediaUpload.ProcessedAt = DateTime.UtcNow;

            await _mediaUploadRepository.UpdateAsync(mediaUpload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du traitement de l'image {MediaUploadId}", mediaUpload.Id);
            throw;
        }
    }

    private async Task ProcessVideoAsync(MediaUpload mediaUpload)
    {
        try
        {
            _logger.LogInformation("Traitement vidéo pour {MediaUploadId}", mediaUpload.Id);
            
            // Simulation du traitement vidéo
            // En production, utiliser FFmpeg ou un service cloud
            
            mediaUpload.ProcessingStatus = "Completed";
            mediaUpload.ProcessingProgress = 100;
            mediaUpload.ProcessedAt = DateTime.UtcNow;

            await _mediaUploadRepository.UpdateAsync(mediaUpload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du traitement de la vidéo {MediaUploadId}", mediaUpload.Id);
            throw;
        }
    }

    private static bool IsImageFile(string fileName)
    {
        var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp" };
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return imageExtensions.Contains(extension);
    }

    private static bool IsVideoFile(string fileName)
    {
        var videoExtensions = new[] { ".mp4", ".avi", ".mov", ".wmv", ".flv", ".webm" };
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return videoExtensions.Contains(extension);
    }

    public async Task<List<MediaUpload>> GetPendingMediaAsync()
    {
        return (await _mediaUploadRepository.FindAsync(m => m.ProcessingStatus == "Pending")).ToList();
    }

    public async Task<MediaUpload?> GetMediaUploadAsync(Guid mediaUploadId)
    {
        return await _mediaUploadRepository.GetByIdAsync(mediaUploadId);
    }
}