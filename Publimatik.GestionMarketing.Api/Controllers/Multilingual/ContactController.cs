using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.Interfaces.Multilingual;
using Publimatik.Marketing.Application.DTOs.Multilingual;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers.Multilingual;

[ApiController]
[Route("api/multilingual/contact")]
[Authorize]
public class ContactController : ControllerBase
{
    private readonly IContactService _contactService;
    private readonly ILogger<ContactController> _logger;

    public ContactController(
        IContactService contactService,
        ILogger<ContactController> logger)
    {
        _contactService = contactService;
        _logger = logger;
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? throw new UnauthorizedAccessException());

    // ================================
    // DEMANDES DE CONTACT
    // ================================

    /// <summary>
    /// R�cup�re toutes les demandes de contact avec pagination
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactRequestDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var requests = await _contactService.GetAllAsync(page, pageSize);
            return Ok(new
            {
                requests,
                page,
                pageSize,
                total = requests.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des demandes de contact");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re une demande de contact par ID
    /// </summary>
    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactRequestDto>> GetById(Guid id)
    {
        try
        {
            var request = await _contactService.GetByIdAsync(id);
            if (request == null)
                return NotFound(new { message = "Demande de contact introuvable" });

            return Ok(request);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les demandes par statut
    /// </summary>
    [HttpGet("status/{status}")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactRequestDto>>> GetByStatus(
        string status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var requests = await _contactService.GetByStatusAsync(status, page, pageSize);
            return Ok(new
            {
                status,
                requests,
                page,
                pageSize,
                total = requests.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration par statut {Status}", status);
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les demandes par priorit�
    /// </summary>
    [HttpGet("priority/{priority}")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactRequestDto>>> GetByPriority(
        string priority,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var requests = await _contactService.GetByPriorityAsync(priority, page, pageSize);
            return Ok(new
            {
                priority,
                requests,
                page,
                pageSize,
                total = requests.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration par priorit� {Priority}", priority);
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les demandes assign�es � un utilisatUS
    /// </summary>
    [HttpGet("assigned/{userId}")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactRequestDto>>> GetAssignedTo(
        Guid userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var requests = await _contactService.GetAssignedToAsync(userId, page, pageSize);
            return Ok(new
            {
                userId,
                requests,
                page,
                pageSize,
                total = requests.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des demandes assign�es � {UserId}", userId);
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re mes demandes assign�es
    /// </summary>
    [HttpGet("my-assignments")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactRequestDto>>> GetMyAssignments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var userId = GetUserId();
            var requests = await _contactService.GetAssignedToAsync(userId, page, pageSize);
            return Ok(new
            {
                requests,
                page,
                pageSize,
                total = requests.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration de mes assignations");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les demandes non assign�es
    /// </summary>
    [HttpGet("unassigned")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactRequestDto>>> GetUnassigned(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var requests = await _contactService.GetUnassignedAsync(page, pageSize);
            return Ok(new
            {
                requests,
                page,
                pageSize,
                total = requests.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des demandes non assign�es");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Recherche dans les demandes de contact
    /// </summary>
    [HttpGet("search")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactRequestDto>>> Search(
        [FromQuery] string query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var requests = await _contactService.SearchAsync(query, page, pageSize);
            return Ok(new
            {
                query,
                requests,
                page,
                pageSize,
                total = requests.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche de demandes");
            return BadRequest(new { message = "Erreur lors de la recherche", error = ex.Message });
        }
    }

    /// <summary>
    /// Cr�e une nouvelle demande de contact (endpoint public)
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<ActionResult<ContactRequestDto>> Create([FromBody] CreateContactRequestDto dto)
    {
        try
        {
            // V�rification anti-spam
            var spamCheck = await _contactService.CheckSpamAsync(new SpamCheckDto(
                dto.Email,
                dto.Message,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                HttpContext.Request.Headers.UserAgent.ToString()
            ));

            if (spamCheck.IsSpam)
            {
                _logger.LogWarning("Tentative de spam d�tect�e: {Email}", dto.Email);
                return BadRequest(new { message = "Votre message a �t� identifi� comme spam" });
            }

            var contactRequest = await _contactService.CreateAsync(dto);

            _logger.LogInformation("Nouvelle demande de contact cr��e: {Id} de {Email}", contactRequest.Id, dto.Email);

            return CreatedAtAction(
                nameof(GetById),
                new { id = contactRequest.Id },
                contactRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la cr�ation de la demande de contact");
            return BadRequest(new { message = "Erreur lors de la cr�ation", error = ex.Message });
        }
    }

    /// <summary>
    /// Met � jour une demande de contact
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactRequestDto>> Update(Guid id, [FromBody] UpdateContactRequestDto dto)
    {
        try
        {
            var contactRequest = await _contactService.UpdateAsync(id, dto);

            _logger.LogInformation("Demande de contact modifi�e par {UserId}: {Id}", GetUserId(), id);

            return Ok(contactRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise � jour de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors de la mise � jour", error = ex.Message });
        }
    }

    /// <summary>
    /// Assigne une demande � un utilisatUS
    /// </summary>
    [HttpPost("{id}/assign/{userId}")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactRequestDto>> Assign(Guid id, Guid userId)
    {
        try
        {
            var contactRequest = await _contactService.AssignAsync(id, userId);

            _logger.LogInformation("Demande {Id} assign�e � {UserId} par {AssignedBy}", id, userId, GetUserId());

            return Ok(contactRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'assignation de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors de l'assignation", error = ex.Message });
        }
    }

    /// <summary>
    /// M'assigne une demande
    /// </summary>
    [HttpPost("{id}/assign-to-me")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactRequestDto>> AssignToMe(Guid id)
    {
        try
        {
            var userId = GetUserId();
            var contactRequest = await _contactService.AssignAsync(id, userId);

            _logger.LogInformation("Demande {Id} auto-assign�e � {UserId}", id, userId);

            return Ok(contactRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'auto-assignation de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors de l'assignation", error = ex.Message });
        }
    }

    /// <summary>
    /// Change le statut d'une demande
    /// </summary>
    [HttpPost("{id}/status")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactRequestDto>> ChangeStatus(Guid id, [FromBody] ChangeStatusRequest request)
    {
        try
        {
            var contactRequest = await _contactService.ChangeStatusAsync(id, request.Status);

            _logger.LogInformation("Statut de la demande {Id} chang� vers {Status} par {UserId}", id, request.Status, GetUserId());

            return Ok(contactRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du changement de statut de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors du changement de statut", error = ex.Message });
        }
    }

    /// <summary>
    /// Change la priorit� d'une demande
    /// </summary>
    [HttpPost("{id}/priority")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactRequestDto>> ChangePriority(Guid id, [FromBody] ChangePriorityRequest request)
    {
        try
        {
            var contactRequest = await _contactService.ChangePriorityAsync(id, request.Priority);

            _logger.LogInformation("Priorit� de la demande {Id} chang�e vers {Priority} par {UserId}", id, request.Priority, GetUserId());

            return Ok(contactRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du changement de priorit� de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors du changement de priorit�", error = ex.Message });
        }
    }

    /// <summary>
    /// R�sout une demande
    /// </summary>
    [HttpPost("{id}/resolve")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactRequestDto>> Resolve(Guid id)
    {
        try
        {
            var contactRequest = await _contactService.ResolveAsync(id);

            _logger.LogInformation("Demande {Id} r�solue par {UserId}", id, GetUserId());

            return Ok(contactRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�solution de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors de la r�solution", error = ex.Message });
        }
    }

    /// <summary>
    /// Archive une demande
    /// </summary>
    [HttpPost("{id}/archive")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult> Archive(Guid id)
    {
        try
        {
            await _contactService.ArchiveAsync(id);

            _logger.LogInformation("Demande {Id} archiv�e par {UserId}", id, GetUserId());

            return Ok(new { message = "Demande archiv�e avec succ�s" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'archivage de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors de l'archivage", error = ex.Message });
        }
    }

    /// <summary>
    /// Supprime une demande
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult> Delete(Guid id)
    {
        try
        {
            await _contactService.DeleteAsync(id);

            _logger.LogInformation("Demande {Id} supprim�e par {UserId}", id, GetUserId());

            return Ok(new { message = "Demande supprim�e avec succ�s" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors de la suppression", error = ex.Message });
        }
    }

    // ================================
    // R�PONSES
    // ================================

    /// <summary>
    /// R�cup�re les r�ponses d'une demande
    /// </summary>
    [HttpGet("{id}/responses")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactResponseDto>>> GetResponses(Guid id)
    {
        try
        {
            var responses = await _contactService.GetResponsesAsync(id);
            return Ok(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des r�ponses");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Ajoute une r�ponse � une demande
    /// </summary>
    [HttpPost("{id}/responses")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactResponseDto>> AddResponse(Guid id, [FromBody] CreateContactResponseDto dto)
    {
        try
        {
            var userId = GetUserId();
            var response = await _contactService.AddResponseAsync(id, userId, dto);

            _logger.LogInformation("R�ponse ajout�e par {UserId} � la demande {RequestId}", userId, id);

            return CreatedAtAction(
                nameof(GetResponses),
                new { id },
                response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'ajout de la r�ponse");
            return BadRequest(new { message = "Erreur lors de l'ajout", error = ex.Message });
        }
    }

    /// <summary>
    /// Supprime une r�ponse
    /// </summary>
    [HttpDelete("responses/{responseId}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult> DeleteResponse(Guid responseId)
    {
        try
        {
            await _contactService.DeleteResponseAsync(responseId);

            _logger.LogInformation("R�ponse {ResponseId} supprim�e par {UserId}", responseId, GetUserId());

            return Ok(new { message = "R�ponse supprim�e" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la r�ponse {ResponseId}", responseId);
            return BadRequest(new { message = "Erreur lors de la suppression", error = ex.Message });
        }
    }

    // ================================
    // ANTI-SPAM
    // ================================

    /// <summary>
    /// V�rifie si un message est du spam
    /// </summary>
    [HttpPost("spam-check")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<SpamCheckResultDto>> CheckSpam([FromBody] SpamCheckDto dto)
    {
        try
        {
            var result = await _contactService.CheckSpamAsync(dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la v�rification spam");
            return BadRequest(new { message = "Erreur lors de la v�rification", error = ex.Message });
        }
    }

    /// <summary>
    /// Marque une demande comme spam
    /// </summary>
    [HttpPost("{id}/mark-spam")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult> MarkAsSpam(Guid id)
    {
        try
        {
            await _contactService.MarkAsSpamAsync(id);

            _logger.LogInformation("Demande {Id} marqu�e comme spam par {UserId}", id, GetUserId());

            return Ok(new { message = "Demande marqu�e comme spam" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage spam de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors du marquage", error = ex.Message });
        }
    }

    /// <summary>
    /// Marque une demande comme non-spam
    /// </summary>
    [HttpPost("{id}/mark-not-spam")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult> MarkAsNotSpam(Guid id)
    {
        try
        {
            await _contactService.MarkAsNotSpamAsync(id);

            _logger.LogInformation("Demande {Id} marqu�e comme non-spam par {UserId}", id, GetUserId());

            return Ok(new { message = "Demande marqu�e comme non-spam" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage non-spam de la demande {Id}", id);
            return BadRequest(new { message = "Erreur lors du marquage", error = ex.Message });
        }
    }

    // ================================
    // NOTIFICATIONS
    // ================================

    /// <summary>
    /// R�cup�re les notifications de contact
    /// </summary>
    [HttpGet("notifications")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<List<ContactNotificationDto>>> GetNotifications(
        [FromQuery] bool unreadOnly = false)
    {
        try
        {
            var userId = GetUserId();
            var notifications = await _contactService.GetNotificationsAsync(userId, unreadOnly);
            return Ok(notifications);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des notifications");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Marque une notification comme lue
    /// </summary>
    [HttpPost("notifications/{notificationId}/read")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult> MarkNotificationAsRead(Guid notificationId)
    {
        try
        {
            var userId = GetUserId();
            await _contactService.MarkNotificationAsReadAsync(notificationId, userId);

            return Ok(new { message = "Notification marqu�e comme lue" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage de la notification {NotificationId}", notificationId);
            return BadRequest(new { message = "Erreur lors du marquage", error = ex.Message });
        }
    }

    /// <summary>
    /// Marque toutes les notifications comme lues
    /// </summary>
    [HttpPost("notifications/read-all")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult> MarkAllNotificationsAsRead()
    {
        try
        {
            var userId = GetUserId();
            await _contactService.MarkAllNotificationsAsReadAsync(userId);

            return Ok(new { message = "Toutes les notifications marqu�es comme lues" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage de toutes les notifications");
            return BadRequest(new { message = "Erreur lors du marquage", error = ex.Message });
        }
    }

    // ================================
    // DASHBOARD ET STATISTIQUES
    // ================================

    /// <summary>
    /// R�cup�re le dashboard de contact
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize(Roles = "Admin,SuperAdmin,Support")]
    public async Task<ActionResult<ContactDashboardDto>> GetDashboard()
    {
        try
        {
            var dashboard = await _contactService.GetDashboardAsync();
            return Ok(dashboard);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration du dashboard");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les statistiques de contact
    /// </summary>
    [HttpGet("stats")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ContactStatsDto>> GetStats()
    {
        try
        {
            var stats = await _contactService.GetStatsAsync();
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des statistiques");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    // ================================
    // CONFIGURATION
    // ================================

    /// <summary>
    /// R�cup�re les param�tres de contact
    /// </summary>
    [HttpGet("settings")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<List<ContactSettingDto>>> GetSettings()
    {
        try
        {
            var settings = await _contactService.GetSettingsAsync();
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des param�tres");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Met � jour un param�tre
    /// </summary>
    [HttpPut("settings/{key}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ContactSettingDto>> UpdateSetting(string key, [FromBody] UpdateContactSettingRequest request)
    {
        try
        {
            var setting = await _contactService.UpdateSettingAsync(key, request.Value);

            _logger.LogInformation("Param�tre de contact {Key} modifi� par {UserId}", key, GetUserId());

            return Ok(setting);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise � jour du param�tre {Key}", key);
            return BadRequest(new { message = "Erreur lors de la mise � jour", error = ex.Message });
        }
    }

    // ================================
    // TEMPLATES D'EMAIL
    // ================================

    /// <summary>
    /// R�cup�re les templates d'email
    /// </summary>
    [HttpGet("email-templates")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<List<ContactEmailTemplateDto>>> GetEmailTemplates()
    {
        try
        {
            var templates = await _contactService.GetEmailTemplatesAsync();
            return Ok(templates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des templates");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Cr�e un template d'email
    /// </summary>
    [HttpPost("email-templates")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ContactEmailTemplateDto>> CreateEmailTemplate([FromBody] CreateContactEmailTemplateDto dto)
    {
        try
        {
            var template = await _contactService.CreateEmailTemplateAsync(dto);

            _logger.LogInformation("Template email cr�� par {UserId}: {Id}", GetUserId(), template.Id);

            return Ok(template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la cr�ation du template");
            return BadRequest(new { message = "Erreur lors de la cr�ation", error = ex.Message });
        }
    }

    /// <summary>
    /// Met � jour un template d'email
    /// </summary>
    [HttpPut("email-templates/{id}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ContactEmailTemplateDto>> UpdateEmailTemplate(Guid id, [FromBody] UpdateContactEmailTemplateDto dto)
    {
        try
        {
            var template = await _contactService.UpdateEmailTemplateAsync(id, dto);

            _logger.LogInformation("Template email {Id} modifi� par {UserId}", id, GetUserId());

            return Ok(template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise � jour du template {Id}", id);
            return BadRequest(new { message = "Erreur lors de la mise � jour", error = ex.Message });
        }
    }

    /// <summary>
    /// Supprime un template d'email
    /// </summary>
    [HttpDelete("email-templates/{id}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult> DeleteEmailTemplate(Guid id)
    {
        try
        {
            await _contactService.DeleteEmailTemplateAsync(id);

            _logger.LogInformation("Template email {Id} supprim� par {UserId}", id, GetUserId());

            return Ok(new { message = "Template supprim� avec succ�s" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression du template {Id}", id);
            return BadRequest(new { message = "Erreur lors de la suppression", error = ex.Message });
        }
    }
}

// DTOs pour les requ�tes
public record ChangeStatusRequest(string Status);
public record ChangePriorityRequest(string Priority);
public record UpdateContactSettingRequest(string Value);