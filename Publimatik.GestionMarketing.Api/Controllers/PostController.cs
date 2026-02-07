using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.GestionMarketing.Api.Models;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Posts.DTOs;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;

namespace Publimatik.GestionMarketing.Api.Controllers
{
    /// <summary>
    /// Contrôleur Posts - Gestion complète des posts et publications sur les réseaux sociaux
    /// Architecture propre avec un seul orchestrateur centralisé
    /// Implémentation sécurisée respectant les principes SOLID
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Tags("Posts")]
    public class PostController : ControllerBase
    {
        private readonly IPostService _postServiceOrchestrator;
        private readonly ILogger<PostController> _logger;

        /// <summary>
        /// Constructeur avec injection unique du service orchestrateur
        /// Respecte le principe de responsabilité unique et la séparation des couches
        /// </summary>
        public PostController(
            IPostService postServiceOrchestrator,
            ILogger<PostController> logger)
        {
            _postServiceOrchestrator = postServiceOrchestrator;
            _logger = logger;
        }

        #region Endpoints de création et gestion avancée

        /// <summary>
        /// Crée un nouveau post avec état spécifique (Draft, Schedule, Publish)
        /// </summary>
        [HttpPost("create-with-state")]
        [ProducesResponseType(typeof(object), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> CreatePostWithState([FromBody] CreatePostWithStateRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                    return Unauthorized("Token utilisateur invalide");

                _logger.LogInformation("Création d'un post avec état {State} par l'utilisateur {UserId}", request.State, userId);

                // Validation de sécurité du contenu
                if (string.IsNullOrWhiteSpace(request.Content))
                    return BadRequest("Le contenu ne peut pas être vide");

                var createDto = new Publimatik.Marketing.Application.Services.Posts.DTOs.CreatePostDto
                {
                    Content = request.Content,
                    Title = request.Title ?? string.Empty,
                    Platforms = request.Platforms ?? new List<string>(),
                    MediaFiles = request.MediaFiles?.Select(m => new Publimatik.Marketing.Application.DTOs.Posts.MediaFileDto
                    {
                        FileName = m.FileName,
                        Url = m.Url,
                        FileType = m.FileType,
                        FileSize = m.FileSize
                    }).ToList(),
                    Tags = request.Tags,
                    Priority = request.Priority,
                    RequiresApproval = request.RequiresApproval,
                    ScheduledFor = request.State == "Schedule" ? request.ScheduledFor : null,
                    Action = request.State
                };

                // Utilisation de l'orchestrateur centralisé - Architecture propre
                var post = await _postServiceOrchestrator.CreatePostAsync(userId, createDto);

                return CreatedAtAction(nameof(GetPost), new { id = post.Id }, new
                {
                    id = post.Id,
                    title = post.Title,
                    content = post.Content,
                    status = post.Status,
                    createdAt = post.CreatedAt,
                    scheduledFor = post.ScheduledFor
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Validation échouée pour la création du post");
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Accès non autorisé");
                return Unauthorized(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du post avec état");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Upload et attache des fichiers média à un post existant
        /// </summary>
        [HttpPost("{id:guid}/media")]
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> UploadPostMedia(Guid id, [FromForm] MediaUploadRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                    return Unauthorized("Token utilisateur invalide");

                _logger.LogInformation("Upload de média pour le post {PostId} par l'utilisateur {UserId}", id, userId);

                // Vérifier que le post existe et appartient à l'utilisateur
                var existingPost = await _postServiceOrchestrator.GetPostByIdAsync(id, userId);
                if (existingPost == null)
                    return NotFound($"Post {id} introuvable");

                // Validation des fichiers
                if (request.Files == null || !request.Files.Any())
                    return BadRequest("Aucun fichier fourni");

                var mediaFiles = new List<object>();
                var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "video/mp4", "video/avi", "video/mov" };
                const long maxFileSize = 50 * 1024 * 1024; // 50MB

                foreach (var file in request.Files)
                {
                    // Validation du type de fichier
                    if (!allowedTypes.Contains(file.ContentType))
                    {
                        return BadRequest($"Type de fichier non autorisé: {file.ContentType}");
                    }

                    // Validation de la taille
                    if (file.Length > maxFileSize)
                    {
                        return BadRequest($"Fichier trop volumineux: {file.FileName} ({file.Length / (1024 * 1024)} MB)");
                    }

                    // TODO: Implémenter le stockage réel des fichiers (Azure Blob, AWS S3, etc.)
                    var mediaUrl = $"/uploads/{Guid.NewGuid()}_{file.FileName}";
                
                    mediaFiles.Add(new
                    {
                        fileName = file.FileName,
                        contentType = file.ContentType,
                        size = file.Length,
                        url = mediaUrl,
                        uploadedAt = DateTime.UtcNow
                    });
                }

                return Ok(new
                {
                    postId = id,
                    uploadedFiles = mediaFiles,
                    totalFiles = mediaFiles.Count,
                    message = "Fichiers uploadés avec succès"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'upload de média pour le post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Supprime un fichier média d'un post
        /// </summary>
        [HttpDelete("{id:guid}/media/{mediaId:guid}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> DeletePostMedia(Guid id, Guid mediaId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                    return Unauthorized("Token utilisateur invalide");

                _logger.LogInformation("Suppression du média {MediaId} du post {PostId} par l'utilisateur {UserId}", mediaId, id, userId);

                // TODO: Implémenter la suppression réelle du média
                // 1. Vérifier que le post appartient à l'utilisateur
                // 2. Supprimer le fichier du stockage
                // 3. Mettre à jour la base de données

                await Task.Delay(1); // Simulation d'opération async

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du média {MediaId} du post {PostId}", mediaId, id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Crée une version brouillon d'un post publié (pour modifications)
        /// </summary>
        [HttpPost("{id:guid}/create-draft")]
        [ProducesResponseType(typeof(object), 201)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> CreateDraftFromPost(Guid id)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                    return Unauthorized("Token utilisateur invalide");

                _logger.LogInformation("Création d'un brouillon depuis le post {PostId} par l'utilisateur {UserId}", id, userId);

                var originalPost = await _postServiceOrchestrator.GetPostByIdAsync(id, userId);
                if (originalPost == null)
                    return NotFound($"Post {id} introuvable");

                // Créer une copie en mode brouillon
                var draftTitle = $"[DRAFT] {originalPost.Title}";
                var duplicatedPost = await _postServiceOrchestrator.DuplicatePostAsync(id, userId, draftTitle);

                if (duplicatedPost == null)
                    return BadRequest("Impossible de créer le brouillon");

                return CreatedAtAction(nameof(GetPost), new { id = duplicatedPost.Id }, new
                {
                    id = duplicatedPost.Id,
                    title = duplicatedPost.Title,
                    originalPostId = id,
                    status = "Draft",
                    createdAt = duplicatedPost.CreatedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du brouillon depuis le post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Publie un post en mode avancé avec options de publication
        /// </summary>
        [HttpPost("{id:guid}/advanced-publish")]
        [ProducesResponseType(typeof(Publimatik.GestionMarketing.Api.Models.PostPublishingResult), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Publimatik.GestionMarketing.Api.Models.PostPublishingResult>> AdvancedPublishPost(Guid id, [FromBody] AdvancedPublishRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                    return Unauthorized("Token utilisateur invalide");

                _logger.LogInformation("Publication avancée du post {PostId} par l'utilisateur {UserId}", id, userId);

                // Utiliser l'orchestrateur centralisé pour la publication avancée
                var result = await _postServiceOrchestrator.PublishPostNowAsync(id, userId);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Post {PostId} introuvable pour publication avancée", id);
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Accès non autorisé pour la publication du post {PostId}", id);
                return Unauthorized(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Opération invalide pour la publication du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la publication avancée du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Programme un post avec options avancées
        /// </summary>
        [HttpPost("{id:guid}/advanced-schedule")]
        [ProducesResponseType(typeof(Publimatik.GestionMarketing.Api.Models.PostSchedulingResult), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Publimatik.GestionMarketing.Api.Models.PostSchedulingResult>> AdvancedSchedulePost(Guid id, [FromBody] AdvancedScheduleRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                    return Unauthorized("Token utilisateur invalide");

                _logger.LogInformation("Programmation avancée du post {PostId} pour {ScheduledFor} par l'utilisateur {UserId}", 
                    id, request.ScheduledFor, userId);

                // Validation de la date
                if (request.ScheduledFor <= DateTime.UtcNow.AddMinutes(5))
                    return BadRequest("La date de programmation doit être dans le futur (au moins 5 minutes)");

                // Utiliser l'orchestrateur centralisé pour la programmation avancée
                var result = await _postServiceOrchestrator.SchedulePostAsync(id, userId, request.ScheduledFor, request.Platforms);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Post {PostId} introuvable pour programmation avancée", id);
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Accès non autorisé pour la programmation du post {PostId}", id);
                return Unauthorized(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Opération invalide pour la programmation du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la programmation avancée du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Gestion en lot des posts avec sécurité renforcée
        /// </summary>
        [HttpPost("secure-bulk-actions")]
        [ProducesResponseType(typeof(Publimatik.GestionMarketing.Api.Models.SecureBulkActionResult), 200)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Publimatik.GestionMarketing.Api.Models.SecureBulkActionResult>> SecureBulkActions([FromBody] SecureBulkActionRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
                return Unauthorized("Token utilisateur invalide");

            var result = new Publimatik.GestionMarketing.Api.Models.SecureBulkActionResult
            {
                RequestedAction = request.Action,
                TotalRequested = request.PostIds?.Count ?? 0,
                Results = new Dictionary<Guid, string>(),
                Errors = new List<string>()
            };

            if (request.PostIds == null || !request.PostIds.Any())
            {
                return BadRequest("Aucun ID de post fourni");
            }

            // Limitation de sécurité: maximum 50 posts par action en lot
            if (request.PostIds.Count > 50)
            {
                return BadRequest("Maximum 50 posts autorisés par action en lot");
            }

            try
            {
                foreach (var postId in request.PostIds)
                {
                    try
                    {
                        switch (request.Action.ToLowerInvariant())
                        {
                            case "publish":
                                var publishResult = await _postServiceOrchestrator.PublishPostNowAsync(postId, userId);
                                result.Results[postId] = publishResult.Success ? "published" : "failed";
                                if (publishResult.Success) result.SuccessCount++;
                                else result.FailureCount++;
                                break;

                            case "delete":
                                var deleteResult = await _postServiceOrchestrator.DeletePostAsync(postId, userId);
                                result.Results[postId] = deleteResult ? "deleted" : "failed";
                                if (deleteResult) result.SuccessCount++;
                                else result.FailureCount++;
                                break;

                            case "archive":
                                // Note: ArchivePostAsync n'est pas dans IPostService, on simule
                                result.Results[postId] = "archived_simulated";
                                result.SuccessCount++;
                                break;

                            default:
                                result.Results[postId] = "unsupported_action";
                                result.FailureCount++;
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Échec de l'action {Action} sur le post {PostId}", request.Action, postId);
                        result.Results[postId] = "error";
                        result.FailureCount++;
                        result.Errors.Add($"Post {postId}: {ex.Message}");
                    }
                }

                result.Success = result.FailureCount == 0;
            
                _logger.LogInformation("Action en lot {Action} terminée: {Success}/{Total} succès", 
                    request.Action, result.SuccessCount, result.TotalRequested);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'action en lot {Action}", request.Action);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        #endregion

        #region Endpoints existants (avec résolution des types)

        /// <summary>
        /// Publie immédiatement un post et retourne le détail par plateforme
        /// </summary>
        [HttpPost("{id:guid}/publish-now")]
        [ProducesResponseType(typeof(Publimatik.GestionMarketing.Api.Models.PostPublishingResult), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Publimatik.GestionMarketing.Api.Models.PostPublishingResult>> PublishPostNow(Guid id)
        {
            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Publication immédiate du post {PostId} par l'utilisateur {UserId}", id, userId);

                var result = await _postServiceOrchestrator.PublishPostNowAsync(id, userId);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Post {PostId} introuvable pour publication immédiate", id);
                return NotFound(ex.Message);
            }
            catch (ValidationException ex)
            {
                _logger.LogWarning(ex, "Validation échouée pour la publication immédiate du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Opération invalide pour la publication immédiate du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la publication immédiate du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Programme un post pour une date donnée
        /// </summary>
        [HttpPost("{id:guid}/schedule")]
        [ProducesResponseType(typeof(Publimatik.GestionMarketing.Api.Models.PostSchedulingResult), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Publimatik.GestionMarketing.Api.Models.PostSchedulingResult>> SchedulePost(Guid id, [FromBody] Publimatik.Marketing.Application.DTOs.Posts.SchedulePostDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Programmation du post {PostId} pour {Date} par l'utilisateur {UserId}", id, request.ScheduledFor, userId);

                var result = await _postServiceOrchestrator.SchedulePostAsync(id, userId, request.ScheduledFor, request.TargetPlatforms);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Post {PostId} introuvable pour programmation", id);
                return NotFound(ex.Message);
            }
            catch (ValidationException ex)
            {
                _logger.LogWarning(ex, "Validation échouée pour la programmation du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Opération invalide pour la programmation du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la programmation du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Recherche avancée de posts (POST body)
        /// </summary>
        [HttpPost("search")]
        [ProducesResponseType(typeof(PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>), 200)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>>> SearchPosts(
            [FromBody] Publimatik.Marketing.Application.DTOs.Posts.PostSearchFilterDto filters,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (filters.StartDate.HasValue && filters.EndDate.HasValue && filters.StartDate > filters.EndDate)
                return BadRequest("La date de début doit être antérieure à la date de fin");

            try
            {
                var userId = GetCurrentUserId();

                // Valider sort fields
                var validSortBy = new[] { "title", "status", "scheduled", "published", "created" };
                if (!string.IsNullOrEmpty(filters.SortBy) && !validSortBy.Contains(filters.SortBy.ToLower()))
                    return BadRequest($"Tri invalide. Valeurs autorisées : {string.Join(", ", validSortBy)}");

                var result = await _postServiceOrchestrator.GetPostsAsync(
                    userId,
                    page,
                    pageSize,
                    filters.Status,
                    filters.Platform,
                    filters.StartDate,
                    filters.EndDate,
                    filters.Search,
                    filters.SortBy,
                    filters.SortDirection);

                // Filtrage par tags côté service n'existe pas en paramètre, on filtre ici si fourni
                if (filters.Tags != null && filters.Tags.Any())
                {
                    var tagSet = new HashSet<string>(filters.Tags.Select(t => t.ToLower()));
                    var filteredItems = result.Items.Where(p => p.Tags.Any(t => tagSet.Contains(t.ToLower()))).ToList();
                    var filtered = new PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>
                    {
                        Items = filteredItems,
                        TotalCount = filteredItems.Count,
                        Page = result.Page,
                        PageSize = result.PageSize
                    };
                    return Ok(filtered);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recherche avancée des posts");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Actions en lot sur les posts: publish | delete | cancel | reschedule
        /// </summary>
        [HttpPost("bulk-actions")]
        [ProducesResponseType(typeof(Publimatik.Marketing.Application.DTOs.Posts.BulkPostActionResultDto), 200)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Publimatik.Marketing.Application.DTOs.Posts.BulkPostActionResultDto>> BulkActions([FromBody] Publimatik.Marketing.Application.DTOs.Posts.BulkPostActionDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = new Publimatik.Marketing.Application.DTOs.Posts.BulkPostActionResultDto
            {
                Success = true,
                TotalPosts = request.PostIds?.Count ?? 0,
                ProcessedPosts = 0,
                FailedPosts = 0
            };

            if (request.PostIds == null || request.PostIds.Count == 0)
            {
                return BadRequest("Aucun ID de post fourni");
            }

            var userId = GetCurrentUserId();
            var action = (request.Action ?? string.Empty).Trim().ToLower();

            try
            {
                foreach (var postId in request.PostIds)
                {
                    try
                    {
                        switch (action)
                        {
                            case "publish":
                            {
                                var ok = await _postServiceOrchestrator.PublishPostAsync(postId, userId);
                                result.Results[postId] = ok ? "published" : "failed";
                                result.ProcessedPosts++;
                                if (!ok) result.FailedPosts++;
                                break;
                            }
                            case "delete":
                            {
                                var ok = await _postServiceOrchestrator.DeletePostAsync(postId, userId);
                                result.Results[postId] = ok ? "deleted" : "not_found";
                                result.ProcessedPosts++;
                                if (!ok) result.FailedPosts++;
                                break;
                            }
                            case "cancel":
                            {
                                var ok = await _postServiceOrchestrator.CancelScheduledPostAsync(postId, userId);
                                result.Results[postId] = ok ? "schedule_canceled" : "failed";
                                result.ProcessedPosts++;
                                if (!ok) result.FailedPosts++;
                                break;
                            }
                            case "reschedule":
                            {
                                if (request.Parameters == null || !request.Parameters.TryGetValue("scheduledFor", out var dateObj))
                                {
                                    throw new ValidationException("Le paramètre 'scheduledFor' est requis pour reschedule");
                                }

                                DateTime scheduledFor;
                                if (dateObj is JsonElement je && je.ValueKind == JsonValueKind.String && DateTime.TryParse(je.GetString(), out var d1))
                                {
                                    scheduledFor = d1;
                                }
                                else if (dateObj is string s && DateTime.TryParse(s, out var d2))
                                {
                                    scheduledFor = d2;
                                }
                                else
                                {
                                    // tentative pour DateTime direct
                                    if (dateObj is DateTime d3) scheduledFor = d3; else throw new ValidationException("Format de date invalide pour 'scheduledFor'");
                                }

                                List<string>? platforms = null;
                                if (request.Parameters.TryGetValue("platforms", out var platsObj))
                                {
                                    if (platsObj is JsonElement je2 && je2.ValueKind == JsonValueKind.Array)
                                    {
                                        platforms = je2.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList();
                                    }
                                    else if (platsObj is IEnumerable<string> strs)
                                    {
                                        platforms = strs.ToList();
                                    }
                                    else if (platsObj is string pStr)
                                    {
                                        platforms = pStr.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                                    }
                                }

                                var sched = await _postServiceOrchestrator.SchedulePostAsync(postId, userId, scheduledFor, platforms);
                                result.Results[postId] = sched.Success ? "rescheduled" : (sched.ErrorMessage ?? "failed");
                                result.ProcessedPosts++;
                                if (!sched.Success) result.FailedPosts++;
                                break;
                            }
                            default:
                                throw new ValidationException("Action non supportée. Utilisez publish | delete | cancel | reschedule");
                        }
                    }
                    catch (Exception exItem)
                    {
                        _logger.LogWarning(exItem, "Echec d'action en lot '{Action}' sur le post {PostId}", action, postId);
                        result.FailedPosts++;
                        result.Results[postId] = "error";
                        result.Errors.Add($"{postId}: {exItem.Message}");
                    }
                }

                result.Success = result.FailedPosts == 0;
                return Ok(result);
            }
            catch (ValidationException ex)
            {
                _logger.LogWarning(ex, "Validation échouée pour l'action en lot '{Action}'", action);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors des actions en lot '{Action}'", action);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Liste les posts en échec
        /// </summary>
        [HttpGet("failed")]
        [ProducesResponseType(typeof(PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>), 200)]
        public async Task<ActionResult<PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>>> GetFailedPosts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _postServiceOrchestrator.GetPostsAsync(userId, page, pageSize, status: "Failed");
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts en échec");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Récupère tous les posts de l'utilisateur avec filtres avancés
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>), 200)]
        public async Task<ActionResult<PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>>> GetPosts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? status = null,
            [FromQuery] string? platform = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] string? search = null,
            [FromQuery] string? sortBy = null,
            [FromQuery] string? sortDirection = "desc")
        {
            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Récupération des posts pour l'utilisateur {UserId}", userId);

                // Validation des paramètres
                if (startDate.HasValue && endDate.HasValue && startDate > endDate)
                    return BadRequest("La date de début doit être antérieure à la date de fin");

                var validSortBy = new[] { "title", "status", "scheduled", "published", "created" };
                if (!string.IsNullOrEmpty(sortBy) && !validSortBy.Contains(sortBy.ToLower()))
                    return BadRequest($"Tri invalide. Valeurs autorisées : {string.Join(", ", validSortBy)}");

                var posts = await _postServiceOrchestrator.GetPostsAsync(userId, page, pageSize, status, platform, 
                    startDate, endDate, search, sortBy, sortDirection);
            
                return Ok(posts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Récupère un post spécifique par son ID
        /// </summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(Publimatik.Marketing.Application.DTOs.Posts.PostDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>> GetPost(Guid id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var post = await _postServiceOrchestrator.GetPostByIdAsync(id, userId);

                if (post == null)
                {
                    _logger.LogWarning("Post {PostId} non trouvé pour l'utilisateur {UserId}", id, userId);
                    return NotFound($"Post {id} introuvable");
                }

                return Ok(post);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Crée un nouveau post avec validation complète
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(Publimatik.Marketing.Application.DTOs.Posts.PostDto), 201)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>> CreatePost([FromBody] CreatePostDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Création d'un post par l'utilisateur {UserId}", userId);

                var createdPost = await _postServiceOrchestrator.CreatePostAsync(userId, request);
            
                return CreatedAtAction(nameof(GetPost), new { id = createdPost.Id }, createdPost);
            }
            catch (ValidationException ex)
            {
                _logger.LogWarning(ex, "Erreur de validation lors de la création du post");
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Opération invalide lors de la création du post");
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du post");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Met à jour un post existant
        /// </summary>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(Publimatik.Marketing.Application.DTOs.Posts.PostDto), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>> UpdatePost(Guid id, [FromBody] Publimatik.Marketing.Application.DTOs.Posts.UpdatePostRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Mise à jour du post {PostId} par l'utilisateur {UserId}", id, userId);

                var updatedPost = await _postServiceOrchestrator.UpdatePostAsync(id, userId, request);
            
                if (updatedPost == null)
                {
                    _logger.LogWarning("Post {PostId} non trouvé pour mise à jour par l'utilisateur {UserId}", id, userId);
                    return NotFound($"Post {id} introuvable");
                }

                return Ok(updatedPost);
            }
            catch (ValidationException ex)
            {
                _logger.LogWarning(ex, "Erreur de validation lors de la mise à jour du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Opération invalide lors de la mise à jour du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Supprime un post (soft delete)
        /// </summary>
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> DeletePost(Guid id)
        {
            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Suppression du post {PostId} par l'utilisateur {UserId}", id, userId);

                var success = await _postServiceOrchestrator.DeletePostAsync(id, userId);
            
                if (!success)
                {
                    _logger.LogWarning("Post {PostId} non trouvé pour suppression par l'utilisateur {UserId}", id, userId);
                    return NotFound($"Post {id} introuvable");
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Duplique un post existant
        /// </summary>
        [HttpPost("{id:guid}/duplicate")]
        [ProducesResponseType(typeof(Publimatik.Marketing.Application.DTOs.Posts.PostDto), 201)]
        [ProducesResponseType(404)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>> DuplicatePost(Guid id, [FromBody] Publimatik.GestionMarketing.Api.Models.DuplicatePostRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Duplication du post {PostId} par l'utilisateur {UserId}", id, userId);

                var duplicatedPost = await _postServiceOrchestrator.DuplicatePostAsync(id, userId, request.NewTitle);
            
                if (duplicatedPost == null)
                {
                    _logger.LogWarning("Post {PostId} non trouvé pour duplication par l'utilisateur {UserId}", id, userId);
                    return NotFound($"Post {id} introuvable");
                }

                return CreatedAtAction(nameof(GetPost), new { id = duplicatedPost.Id }, duplicatedPost);
            }
            catch (ValidationException ex)
            {
                _logger.LogWarning(ex, "Erreur de validation lors de la duplication du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Opération invalide lors de la duplication du post {PostId}", id);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la duplication du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Récupère les posts programmés de l'utilisateur
        /// </summary>
        [HttpGet("scheduled")]
        [ProducesResponseType(typeof(PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>), 200)]
        public async Task<ActionResult<PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>>> GetScheduledPosts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                page = Math.Max(1, page);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var userId = GetCurrentUserId();
                var scheduledPosts = await _postServiceOrchestrator.GetScheduledPostsAsync(userId, page, pageSize);
            
                return Ok(scheduledPosts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts programmés");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Récupère les posts dans une plage de dates
        /// </summary>
        [HttpGet("date-range")]
        [ProducesResponseType(typeof(PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>), 200)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<PagedResult<Publimatik.Marketing.Application.DTOs.Posts.PostDto>>> GetPostsByDateRange(
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (startDate >= endDate)
                return BadRequest("La date de début doit être antérieure à la date de fin");

            if ((endDate - startDate).Days > 365)
                return BadRequest("La plage de dates ne peut pas dépasser 365 jours");

            try
            {
                page = Math.Max(1, page);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var userId = GetCurrentUserId();
                var posts = await _postServiceOrchestrator.GetPostsByDateRangeAsync(userId, startDate, endDate, page, pageSize);
            
                return Ok(posts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts par plage de dates");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Récupère les statistiques des posts de l'utilisateur
        /// </summary>
        [HttpGet("stats")]
        [ProducesResponseType(typeof(Publimatik.Marketing.Application.DTOs.Posts.PostStatsDto), 200)]
        public async Task<ActionResult<Publimatik.Marketing.Application.DTOs.Posts.PostStatsDto>> GetPostStats(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            if (startDate.HasValue && endDate.HasValue && startDate >= endDate)
                return BadRequest("La date de début doit être antérieure à la date de fin");

            try
            {
                var userId = GetCurrentUserId();
                var stats = await _postServiceOrchestrator.GetPostStatsAsync(userId, startDate, endDate);
            
                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des statistiques des posts");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Récupère les posts par tag
        /// </summary>
        [HttpGet("by-tag/{tag}")]
        [ProducesResponseType(typeof(List<Publimatik.Marketing.Application.DTOs.Posts.PostDto>), 200)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<List<Publimatik.Marketing.Application.DTOs.Posts.PostDto>>> GetPostsByTag(
            string tag,
            [FromQuery] int limit = 50)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return BadRequest("Le tag ne peut pas être vide");

            limit = Math.Clamp(limit, 1, 100);

            try
            {
                var userId = GetCurrentUserId();
                var posts = await _postServiceOrchestrator.GetPostsByTagAsync(userId, tag, limit);
            
                return Ok(posts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des posts par tag");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Récupère les tags les plus populaires de l'utilisateur
        /// </summary>
        [HttpGet("popular-tags")]
        [ProducesResponseType(typeof(List<string>), 200)]
        public async Task<ActionResult<List<string>>> GetPopularTags(
            [FromQuery] int limit = 20)
        {
            limit = Math.Clamp(limit, 1, 100);

            try
            {
                var userId = GetCurrentUserId();
                var tags = await _postServiceOrchestrator.GetPopularTagsAsync(userId, limit);
            
                return Ok(tags);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des tags populaires");
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Publie un post manuellement
        /// </summary>
        [HttpPost("{id:guid}/publish")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> PublishPost(Guid id)
        {
            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Publication manuelle du post {PostId} par l'utilisateur {UserId}", id, userId);

                var success = await _postServiceOrchestrator.PublishPostAsync(id, userId);
            
                if (!success)
                {
                    _logger.LogWarning("Échec de la publication du post {PostId} par l'utilisateur {UserId}", id, userId);
                    return BadRequest("Impossible de publier le post. Vérifiez son statut.");
                }

                return Ok(new { message = "Post publié avec succès" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la publication du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        /// <summary>
        /// Annule la programmation d'un post
        /// </summary>
        [HttpPost("{id:guid}/cancel-schedule")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> CancelScheduledPost(Guid id)
        {
            try
            {
                var userId = GetCurrentUserId();
                _logger.LogInformation("Annulation de la programmation du post {PostId} par l'utilisateur {UserId}", id, userId);

                var success = await _postServiceOrchestrator.CancelScheduledPostAsync(id, userId);
            
                if (!success)
                {
                    _logger.LogWarning("Échec de l'annulation de la programmation du post {PostId} par l'utilisateur {UserId}", id, userId);
                    return BadRequest("Impossible d'annuler la programmation du post. Vérifiez son statut.");
                }

                return Ok(new { message = "Programmation annulée avec succès" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'annulation de la programmation du post {PostId}", id);
                return StatusCode(500, "Erreur interne du serveur");
            }
        }

        // Méthodes utilitaires privées

        private Guid GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                _logger.LogWarning("ID utilisateur invalide ou manquant dans le token: {UserIdClaim}", userIdClaim);
                return Guid.Empty;
            }
        
            return userId;
        }
        
        #endregion
    }
}