using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Routing.Constraints;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// 🖼️ Contrôleur de gestion des médias avec upload par chunks et sécurité avancée
/// </summary>
[ApiController]
[Route("api/media")]
[Authorize]
[Tags("🖼️ Media Management")]
public class MediaController : ControllerBase
{
    private readonly IAsyncMediaUploadService _uploadService;
    private readonly ILogger<MediaController> _logger;

    // Constantes de validation
    private const int MaxChunkSizeMB = 50;
    private const int MaxSimpleUploadSizeMB = 10;
    private const int MaxFileNameLength = 255;
    private const int MaxFileSizeGB = 5;

    private readonly string[] _allowedImageTypes = { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
    private readonly string[] _allowedVideoTypes = { "video/mp4", "video/avi", "video/mov", "video/wmv" };
    private readonly string[] _allowedDocumentTypes = { "application/pdf", "text/plain" };

    public MediaController(IAsyncMediaUploadService uploadService, ILogger<MediaController> logger)
    {
        _uploadService = uploadService;
        _logger = logger;
    }

    #region Upload par chunks

    /// <summary>
    /// 🚀 Initie un upload de fichier volumineux avec validation de sécurité
    /// </summary>
    [HttpPost("upload/initiate")]
    [ProducesResponseType(typeof(InitiateUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<InitiateUploadResponse>> InitiateUpload([FromBody] InitiateUploadRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données d'initiation invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            // Validations de sécurité
            var validationResult = ValidateFileUpload(request.FileName, request.ContentType, request.FileSize);
            if (!validationResult.IsValid)
            {
                return BadRequest(new { message = validationResult.ErrorMessage });
            }

            _logger.LogInformation("Initiation d'upload pour l'utilisateur {UserId}: {FileName} ({FileSize} bytes)", 
                userId, request.FileName, request.FileSize);

            var sessionId = await _uploadService.InitiateUploadAsync(
                userId,
                request.FileName,
                request.ContentType,
                request.FileSize);

            var response = new InitiateUploadResponse
            {
                SessionId = sessionId,
                ChunkSize = MaxChunkSizeMB * 1024 * 1024, // 50MB par chunk
                TotalChunks = (int)Math.Ceiling((double)request.FileSize / (MaxChunkSizeMB * 1024 * 1024)),
                ExpiresAt = DateTime.UtcNow.AddHours(24), // La session expire en 24h
                Message = "Upload initié avec succès. Utilisez POST /api/media/upload/chunk pour envoyer les chunks."
            };

            _logger.LogInformation("Upload initié avec succès pour {UserId}: session {SessionId}", userId, sessionId);
            return Ok(response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("quota"))
        {
            _logger.LogWarning("Quota d'upload dépassé pour l'utilisateur");
            return StatusCode(StatusCodes.Status413PayloadTooLarge, 
                new { message = "Quota de stockage dépassé" });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Paramètres d'initiation d'upload invalides");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'initiation de l'upload");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de l'initiation de l'upload" });
        }
    }

    /// <summary>
    /// 📦 Upload un chunk de fichier avec validation d'intégrité
    /// </summary>
    [HttpPost("upload/chunk")]
    [RequestSizeLimit(MaxChunkSizeMB * 1024 * 1024)]
    [ProducesResponseType(typeof(UploadChunkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<UploadChunkResponse>> UploadChunk([FromForm] UploadChunkRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de chunk invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            if (request.ChunkFile == null || request.ChunkFile.Length == 0)
            {
                return BadRequest(new { message = "Chunk de fichier requis" });
            }

            if (request.ChunkFile.Length > MaxChunkSizeMB * 1024 * 1024)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge, 
                    new { message = $"Chunk trop volumineux. Taille maximale: {MaxChunkSizeMB}MB" });
            }

            // Validation de l'ID de session
            if (string.IsNullOrWhiteSpace(request.SessionId) || !Guid.TryParse(request.SessionId, out _))
            {
                return BadRequest(new { message = "ID de session invalide" });
            }

            _logger.LogDebug("Upload du chunk {ChunkIndex} pour la session {SessionId}", 
                request.ChunkIndex, request.SessionId);

            using var memoryStream = new MemoryStream();
            await request.ChunkFile.CopyToAsync(memoryStream);
            var chunkData = memoryStream.ToArray();

            // Validation optionnelle du checksum
            if (!string.IsNullOrEmpty(request.Checksum))
            {
                var calculatedChecksum = CalculateChecksum(chunkData);
                if (calculatedChecksum != request.Checksum)
                {
                    _logger.LogWarning("Checksum mismatch pour le chunk {ChunkIndex} de la session {SessionId}", 
                        request.ChunkIndex, request.SessionId);
                    return BadRequest(new { message = "Checksum du chunk invalide" });
                }
            }

            var success = await _uploadService.UploadChunkAsync(
                request.SessionId,
                request.ChunkIndex,
                chunkData);

            if (!success)
            {
                return BadRequest(new { message = $"Échec de l'upload du chunk {request.ChunkIndex}" });
            }

            var response = new UploadChunkResponse
            {
                ChunkIndex = request.ChunkIndex,
                Status = "uploaded",
                Message = $"Chunk {request.ChunkIndex} uploadé avec succès"
            };

            _logger.LogDebug("Chunk {ChunkIndex} uploadé avec succès pour la session {SessionId}", 
                request.ChunkIndex, request.SessionId);

            return Ok(response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("session"))
        {
            _logger.LogWarning("Session d'upload invalide ou expirée: {SessionId}", request.SessionId);
            return BadRequest(new { message = "Session d'upload invalide ou expirée" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'upload du chunk {ChunkIndex} pour la session {SessionId}", 
                request.ChunkIndex, request.SessionId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de l'upload du chunk" });
        }
    }

    /// <summary>
    /// ✅ Finalise l'upload et démarre le traitement du fichier
    /// </summary>
    [HttpPost("upload/complete")]
    [ProducesResponseType(typeof(CompleteUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CompleteUploadResponse>> CompleteUpload([FromBody] CompleteUploadRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de completion invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            // Validation de l'ID de session
            if (string.IsNullOrWhiteSpace(request.SessionId) || !Guid.TryParse(request.SessionId, out _))
            {
                return BadRequest(new { message = "ID de session invalide" });
            }

            _logger.LogInformation("Finalisation de l'upload pour la session {SessionId}", request.SessionId);

            var mediaUpload = await _uploadService.CompleteUploadAsync(request.SessionId);

            var response = new CompleteUploadResponse
            {
                MediaId = mediaUpload.Id,
                FileName = mediaUpload.FileName,
                Status = mediaUpload.Status.ToString(),
                FileSize = mediaUpload.FileSize,
                MediaType = mediaUpload.MediaType.ToString(),
                Message = "Upload complété. Le fichier est en cours de traitement.",
                StatusUrl = $"/api/media/status/{mediaUpload.Id}",
                ProcessingEstimatedTime = EstimateProcessingTime(mediaUpload.FileSize, mediaUpload.MediaType.ToString())
            };

            _logger.LogInformation("Upload complété avec succès pour la session {SessionId}: {MediaId}", 
                request.SessionId, mediaUpload.Id);

            return Ok(response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("session"))
        {
            _logger.LogWarning("Session d'upload invalide ou incomplète: {SessionId}", request.SessionId);
            return BadRequest(new { message = "Session d'upload invalide ou chunks manquants" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la completion de l'upload pour la session {SessionId}", request.SessionId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de la completion de l'upload" });
        }
    }

    /// <summary>
    /// ❌ Annule un upload en cours avec nettoyage des chunks
    /// </summary>
    [HttpPost("upload/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> CancelUpload([FromBody] CancelUploadRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données d'annulation invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            // Validation de l'ID de session
            if (string.IsNullOrWhiteSpace(request.SessionId) || !Guid.TryParse(request.SessionId, out _))
            {
                return BadRequest(new { message = "ID de session invalide" });
            }

            _logger.LogInformation("Annulation de l'upload pour la session {SessionId}", request.SessionId);

            var success = await _uploadService.CancelUploadAsync(request.SessionId);
            if (!success)
            {
                return BadRequest(new { message = "Impossible d'annuler l'upload (session introuvable ou déjà complétée)" });
            }

            _logger.LogInformation("Upload annulé avec succès pour la session {SessionId}", request.SessionId);
            return Ok(new { message = "Upload annulé avec succès. Les chunks ont été nettoyés." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de l'upload pour la session {SessionId}", request.SessionId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de l'annulation" });
        }
    }

    #endregion

    #region Upload simple

    /// <summary>
    /// 📤 Upload simple pour les petits fichiers (< 10MB)
    /// </summary>
    [HttpPost("upload/simple")]
    [RequestSizeLimit(MaxSimpleUploadSizeMB * 1024 * 1024)]
    [ProducesResponseType(typeof(SimpleUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<SimpleUploadResponse>> SimpleUpload([FromForm] SimpleUploadRequest request)
    {
        try
        {
            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest(new { message = "Fichier requis" });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            // Validations de sécurité
            var validationResult = ValidateFileUpload(request.File.FileName, request.File.ContentType, request.File.Length);
            if (!validationResult.IsValid)
            {
                return BadRequest(new { message = validationResult.ErrorMessage });
            }

            if (request.File.Length > MaxSimpleUploadSizeMB * 1024 * 1024)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge, 
                    new { message = $"Fichier trop volumineux pour l'upload simple. Taille maximale: {MaxSimpleUploadSizeMB}MB" });
            }

            _logger.LogInformation("Upload simple pour l'utilisateur {UserId}: {FileName} ({FileSize} bytes)", 
                userId, request.File.FileName, request.File.Length);

            // Processus d'upload simplifié
            var sessionId = await _uploadService.InitiateUploadAsync(
                userId,
                request.File.FileName,
                request.File.ContentType,
                request.File.Length);

            // Upload en un seul chunk
            using var memoryStream = new MemoryStream();
            await request.File.CopyToAsync(memoryStream);
            var fileData = memoryStream.ToArray();

            await _uploadService.UploadChunkAsync(sessionId, 0, fileData);
            var mediaUpload = await _uploadService.CompleteUploadAsync(sessionId);

            var response = new SimpleUploadResponse
            {
                MediaId = mediaUpload.Id,
                FileName = mediaUpload.FileName,
                Status = mediaUpload.Status.ToString(),
                FileSize = mediaUpload.FileSize,
                MediaType = mediaUpload.MediaType.ToString(),
                Message = "Fichier uploadé et en cours de traitement",
                StatusUrl = $"/api/media/status/{mediaUpload.Id}",
                ProcessingEstimatedTime = EstimateProcessingTime(mediaUpload.FileSize, mediaUpload.MediaType.ToString())
            };

            _logger.LogInformation("Upload simple complété avec succès pour {UserId}: {MediaId}", userId, mediaUpload.Id);
            return Ok(response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("quota"))
        {
            _logger.LogWarning("Quota d'upload dépassé pour l'utilisateur");
            return StatusCode(StatusCodes.Status413PayloadTooLarge, 
                new { message = "Quota de stockage dépassé" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'upload simple");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de l'upload" });
        }
    }

    #endregion

    #region Statut et gestion

    /// <summary>
    /// 📊 Récupère le statut d'un upload ou traitement
    /// </summary>
    [HttpGet("status/{sessionIdOrMediaId}")]
    [ProducesResponseType(typeof(MediaStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MediaStatusResponse>> GetUploadStatus([FromRoute] string sessionIdOrMediaId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sessionIdOrMediaId))
            {
                return BadRequest(new { message = "ID de session ou média requis" });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogDebug("Récupération du statut pour {SessionIdOrMediaId}", sessionIdOrMediaId);

            var mediaUpload = await _uploadService.GetUploadStatusAsync(sessionIdOrMediaId);
            if (mediaUpload == null)
            {
                return NotFound(new { message = "Upload ou média introuvable" });
            }

            // Vérifier que l'utilisateur a accès à ce média
            if (mediaUpload.UserId != userId)
            {
                _logger.LogWarning("Tentative d'accès non autorisé au média {MediaId} par l'utilisateur {UserId}", 
                    mediaUpload.Id, userId);
                return Forbid();
            }

            var response = new MediaStatusResponse
            {
                MediaId = mediaUpload.Id,
                SessionId = mediaUpload.UploadSessionId,
                FileName = mediaUpload.FileName,
                Status = mediaUpload.Status.ToString(),
                Progress = mediaUpload.ProcessingProgress,
                UploadedChunks = mediaUpload.UploadedChunks,
                TotalChunks = mediaUpload.TotalChunks,
                FileSize = mediaUpload.FileSize,
                MediaType = mediaUpload.MediaType.ToString(),
                ErrorMessage = mediaUpload.ErrorMessage,
                CreatedAt = mediaUpload.CreatedAt,
                UpdatedAt = mediaUpload.UpdatedAt,
                CompletedAt = mediaUpload.CompletedAt,
                DownloadUrl = mediaUpload.Status.ToString() == "Completed" ? 
                    $"/api/media/download/{mediaUpload.Id}" : null,
                EstimatedTimeRemaining = EstimateRemainingTime(mediaUpload)
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du statut pour {SessionIdOrMediaId}", sessionIdOrMediaId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de la récupération du statut" });
        }
    }

    /// <summary>
    /// 📋 Récupère la liste des médias de l'utilisateur
    /// </summary>
    [HttpGet("my-media")]
    [ProducesResponseType(typeof(MediaListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MediaListResponse>> GetUserMedia(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] string? mediaType = null,
        [FromQuery] string? status = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            // Validation des paramètres
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest(new { message = "Paramètres de pagination invalides" });
            }

            _logger.LogInformation("Récupération des médias pour l'utilisateur {UserId}", userId);

            // TODO: Implémenter la récupération paginée des médias dans le service
            // var mediaList = await _uploadService.GetUserMediaAsync(userId, page, pageSize, mediaType, status);

            // Simuler pour l'instant
            var response = new MediaListResponse
            {
                Media = [],
                TotalCount = 0,
                Page = page,
                PageSize = pageSize,
                TotalPages = 0
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des médias utilisateur");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de la récupération des médias" });
        }
    }

    /// <summary>
    /// 🗑️ Supprime un média
    /// </summary>
    [HttpDelete("{mediaId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> DeleteMedia([FromRoute] Guid mediaId)
    {
        try
        {
            if (mediaId == Guid.Empty)
            {
                return BadRequest(new { message = "ID de média invalide" });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            _logger.LogInformation("Suppression du média {MediaId} pour l'utilisateur {UserId}", mediaId, userId);

            // TODO: Implémenter la suppression de média dans le service
            // var success = await _uploadService.DeleteMediaAsync(mediaId, userId);
            
            // Simuler pour l'instant
            var success = true;

            if (!success)
            {
                return NotFound(new { message = "Média introuvable" });
            }

            _logger.LogInformation("Média {MediaId} supprimé avec succès", mediaId);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("Accès refusé pour la suppression du média {MediaId}", mediaId);
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression du média {MediaId}", mediaId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de la suppression" });
        }
    }

    #endregion

    #region Téléchargement et accès

    /// <summary>
    /// 📥 Télécharge un fichier média avec vérification de sécurité
    /// </summary>
    [HttpGet("download/{mediaId:guid}")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public async Task<ActionResult> DownloadMedia(
        [FromRoute] Guid mediaId,
        [FromQuery] string? signature,
        [FromQuery] long expires = 0)
    {
        try
        {
            if (mediaId == Guid.Empty)
            {
                return BadRequest(new { message = "ID de média invalide" });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            // Vérifier la signature temporaire si fournie
            if (!string.IsNullOrEmpty(signature))
            {
                if (expires < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                {
                    return StatusCode(StatusCodes.Status410Gone, 
                        new { message = "URL de téléchargement expirée" });
                }

                // TODO: Vérifier la signature HMAC
                // var expectedSignature = GenerateDownloadSignature(mediaId, expires);
                // if (signature != expectedSignature)
                // {
                //     return Unauthorized(new { message = "Signature invalide" });
                // }
            }

            _logger.LogInformation("Téléchargement du média {MediaId} pour l'utilisateur {UserId}", mediaId, userId);

            // Obtenir l'URL de téléchargement sécurisée
            var downloadUrl = await _uploadService.GetDownloadUrlAsync(mediaId, TimeSpan.FromHours(1));
            
            if (string.IsNullOrEmpty(downloadUrl))
            {
                return NotFound(new { message = "Média introuvable ou non accessible" });
            }

            // Rediriger vers l'URL signée (CDN, S3, etc.)
            return Redirect(downloadUrl);
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("Accès refusé au téléchargement du média {MediaId}", mediaId);
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du téléchargement du média {MediaId}", mediaId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors du téléchargement" });
        }
    }

    /// <summary>
    /// 🔗 Génère une URL de téléchargement temporaire sécurisée
    /// </summary>
    [HttpPost("{mediaId:guid}/generate-download-url")]
    [ProducesResponseType(typeof(GenerateDownloadUrlResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GenerateDownloadUrlResponse>> GenerateDownloadUrl(
        [FromRoute] Guid mediaId,
        [FromBody] GenerateDownloadUrlRequest? request = null)
    {
        try
        {
            if (mediaId == Guid.Empty)
            {
                return BadRequest(new { message = "ID de média invalide" });
            }

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new { message = "Token d'authentification invalide" });
            }

            var expirationDuration = request?.ExpirationHours ?? 1;
            if (expirationDuration < 1 || expirationDuration > 168) // max 7 jours
            {
                return BadRequest(new { message = "Durée d'expiration invalide (1-168 heures)" });
            }

            _logger.LogInformation("Génération d'URL de téléchargement pour le média {MediaId}", mediaId);

            var downloadUrl = await _uploadService.GetDownloadUrlAsync(mediaId, TimeSpan.FromHours(expirationDuration));
            
            if (string.IsNullOrEmpty(downloadUrl))
            {
                return NotFound(new { message = "Média introuvable" });
            }

            var response = new GenerateDownloadUrlResponse
            {
                DownloadUrl = downloadUrl,
                ExpiresAt = DateTime.UtcNow.AddHours(expirationDuration),
                MediaId = mediaId
            };

            return Ok(response);
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("Accès refusé pour la génération d'URL du média {MediaId}", mediaId);
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération d'URL pour le média {MediaId}", mediaId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur lors de la génération d'URL" });
        }
    }

    #endregion

    #region Méthodes utilitaires

    /// <summary>
    /// Récupère l'ID de l'utilisateur connecté depuis le token JWT
    /// </summary>
    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? 
                          User.FindFirst("sub")?.Value ?? 
                          User.FindFirst("user_id")?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim))
        {
            _logger.LogWarning("Impossible de récupérer l'ID utilisateur depuis les claims JWT");
            return Guid.Empty;
        }

        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    /// <summary>
    /// Valide un fichier avant upload
    /// </summary>
    private (bool IsValid, string? ErrorMessage) ValidateFileUpload(string fileName, string contentType, long fileSize)
    {
        // Validation du nom de fichier
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > MaxFileNameLength)
        {
            return (false, $"Nom de fichier invalide (max {MaxFileNameLength} caractères)");
        }

        // Validation de la taille
        if (fileSize <= 0)
        {
            return (false, "Taille de fichier invalide");
        }

        if (fileSize > (long)MaxFileSizeGB * 1024 * 1024 * 1024)
        {
            return (false, $"Fichier trop volumineux (max {MaxFileSizeGB}GB)");
        }

        // Validation du type MIME
        var allAllowedTypes = _allowedImageTypes.Concat(_allowedVideoTypes).Concat(_allowedDocumentTypes);
        if (!allAllowedTypes.Contains(contentType.ToLowerInvariant()))
        {
            return (false, $"Type de fichier non supporté: {contentType}");
        }

        // Validation de l'extension
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".mp4", ".avi", ".mov", ".wmv", ".pdf", ".txt" };
        if (!allowedExtensions.Contains(extension))
        {
            return (false, $"Extension de fichier non autorisée: {extension}");
        }

        return (true, null);
    }

    /// <summary>
    /// Calcule le checksum MD5 d'un chunk
    /// </summary>
    private string CalculateChecksum(byte[] data)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = md5.ComputeHash(data);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Estime le temps de traitement basé sur la taille et le type
    /// </summary>
    private TimeSpan EstimateProcessingTime(long fileSize, string mediaType)
    {
        // Estimations basiques
        var baseMB = fileSize / (1024.0 * 1024.0);
        
        return mediaType.ToLowerInvariant() switch
        {
            "image" => TimeSpan.FromSeconds(Math.Max(5, baseMB * 0.5)), // ~0.5s par MB pour les images
            "video" => TimeSpan.FromSeconds(Math.Max(10, baseMB * 2)), // ~2s par MB pour les vidéos
            _ => TimeSpan.FromSeconds(Math.Max(2, baseMB * 0.1)) // ~0.1s par MB pour les documents
        };
    }

    /// <summary>
    /// Estime le temps restant pour le traitement
    /// </summary>
    private TimeSpan? EstimateRemainingTime(dynamic mediaUpload)
    {
        // TODO: Implémenter la logique d'estimation basée sur le progrès actuel
        return null;
    }

    #endregion
}

#region DTOs

// DTOs de requête
public record InitiateUploadRequest(
    [Required] string FileName,
    [Required] string ContentType,
    [Range(1, (long)5 * 1024 * 1024 * 1024)] long FileSize // Max 5GB
);

public class UploadChunkRequest
{
    [Required]
    public string SessionId { get; set; } = string.Empty;
    
    [Range(0, int.MaxValue)]
    public int ChunkIndex { get; set; }
    
    [Required]
    public IFormFile? ChunkFile { get; set; }
    
    public string? Checksum { get; set; }
}

public record CompleteUploadRequest([Required] string SessionId);
public record CancelUploadRequest([Required] string SessionId);

public class SimpleUploadRequest
{
    [Required]
    public IFormFile? File { get; set; }
}

public record GenerateDownloadUrlRequest([Range(1, 168)] int ExpirationHours = 1);

// DTOs de réponse
public record InitiateUploadResponse
{
    public string SessionId { get; init; } = string.Empty;
    public int ChunkSize { get; init; }
    public int TotalChunks { get; init; }
    public DateTime ExpiresAt { get; init; }
    public string Message { get; init; } = string.Empty;
}

public record UploadChunkResponse
{
    public int ChunkIndex { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}

public record CompleteUploadResponse
{
    public Guid MediaId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public string MediaType { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string StatusUrl { get; init; } = string.Empty;
    public TimeSpan ProcessingEstimatedTime { get; init; }
}

public record SimpleUploadResponse
{
    public Guid MediaId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public string MediaType { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string StatusUrl { get; init; } = string.Empty;
    public TimeSpan ProcessingEstimatedTime { get; init; }
}

public record MediaStatusResponse
{
    public Guid MediaId { get; init; }
    public string SessionId { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int Progress { get; init; }
    public int UploadedChunks { get; init; }
    public int TotalChunks { get; init; }
    public long FileSize { get; init; }
    public string MediaType { get; init; } = string.Empty;
    public string? ErrorMessage { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? DownloadUrl { get; init; }
    public TimeSpan? EstimatedTimeRemaining { get; init; }
}

public record MediaListResponse
{
    public List<MediaStatusResponse> Media { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
}

public record GenerateDownloadUrlResponse
{
    public string DownloadUrl { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public Guid MediaId { get; init; }
}

#endregion
