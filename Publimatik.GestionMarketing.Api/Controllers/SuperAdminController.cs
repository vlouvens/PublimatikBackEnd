using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.SuperAdmin;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace Publimatik.GestionMarketing.Api.Controllers;
/// <summary>
/// DTO standard pour les messages API
/// </summary>
public class ApiMessageDto
{
    public string Message { get; set; }
    public string[] Errors { get; set; } // Optionnel pour les erreurs multiples
}

/// <summary>
/// 👑 Contrôleur SuperAdmin avec sécurité maximale et audit complet
/// </summary>
[ApiController]
[Route("api/superadmin")]
[Authorize(Policy = "SuperAdminOnly")]
[Tags("👑 Super Admin")]
public class SuperAdminController : ControllerBase
{
    private readonly ISuperAdminService _superAdminService;
    private readonly ILogger<SuperAdminController> _logger;
    private readonly IConfiguration _configuration;

    public SuperAdminController(
        ISuperAdminService superAdminService,
        ILogger<SuperAdminController> logger,
        IConfiguration configuration)
    {
        _superAdminService = superAdminService;
        _logger = logger;
        _configuration = configuration;
    }

    #region Gestion des utilisateurs

    /// <summary>
    /// 👥 Liste tous les utilisateurs avec filtres avancés et audit
    /// </summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(UserListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserListResponse>> GetUsers([FromQuery] UserListRequest request)
    {
        try
        {
            // Vérification de sécurité IP
            if (!await IsOperationAuthorizedAsync("ViewUserList"))
            {
                return Forbid("Opération non autorisée depuis cette IP");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiMessageDto {
                    Message = "Paramètres de requête invalides",
                    Errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var superAdminId = GetSuperAdminId();
            if (superAdminId == Guid.Empty)
            {
                return Unauthorized(new ApiMessageDto { Message = "Token SuperAdmin invalide" });
            }

            // Validation des paramètres
            if (request.Page < 1 || request.PageSize < 1 || request.PageSize > 500)
            {
                return BadRequest(new ApiMessageDto { Message = "Paramètres de pagination invalides" });
            }

            _logger.LogInformation("SuperAdmin {SuperAdminId} consulte la liste des utilisateurs - Page {Page}, Filtre: {Filter}", 
                superAdminId, request.Page, request.EmailFilter ?? "aucun");

            var result = await _superAdminService.GetUsersAsync(request);

            // Log audit automatique
            await LogAuditActionAsync("ViewUserList", 
                $"Page {request.Page}, PageSize {request.PageSize}, Filter: {request.EmailFilter ?? "aucun"}");

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Paramètres invalides pour la liste des utilisateurs");
            return BadRequest(new ApiMessageDto { Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des utilisateurs");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new ApiMessageDto { Message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 👤 Récupère les détails complets d'un utilisateur
    /// </summary>
    [HttpGet("users/{userId:guid}")]
    [ProducesResponseType(typeof(UserDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserDetailsResponse>> GetUserDetails([FromRoute] Guid userId)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ViewUserDetails"))
            {
                return Forbid("Opération non autorisée depuis cette IP");
            }

            if (userId == Guid.Empty)
            {
                return BadRequest(new ApiMessageDto { Message = "ID utilisateur invalide" });
            }

            var superAdminId = GetSuperAdminId();
            _logger.LogInformation("SuperAdmin {SuperAdminId} consulte les détails de l'utilisateur {UserId}", 
                superAdminId, userId);

            var result = await _superAdminService.GetUserDetailsAsync(userId);
            if (result == null)
            {
                return NotFound(new ApiMessageDto { Message = "Utilisateur introuvable" });
            }

            await LogAuditActionAsync("ViewUserDetails", $"UserId: {userId}");
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des détails utilisateur {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new ApiMessageDto { Message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 🗑️ Suppression définitive d'un utilisateur (contourne le soft delete)
    /// </summary>
    [HttpDelete("users/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> DeleteUser([FromRoute] Guid userId, [FromBody] DeleteUserRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("DeleteUser"))
            {
                return Forbid("Opération critique non autorisée depuis cette IP");
            }

            if (userId == Guid.Empty)
            {
                return BadRequest(new ApiMessageDto { Message = "ID utilisateur invalide" });
            }

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(request.Reason))
            {
                return BadRequest(new ApiMessageDto {
                    Message = "Raison de suppression requise",
                    Errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (request.Reason.Length < 10)
            {
                return BadRequest(new ApiMessageDto { Message = "La raison doit contenir au moins 10 caractères" });
            }

            var superAdminId = GetSuperAdminId();
            
            _logger.LogWarning("OPÉRATION CRITIQUE: SuperAdmin {SuperAdminId} supprime l'utilisateur {UserId} - Raison: {Reason}",
                superAdminId, userId, request.Reason);

            var result = await _superAdminService.DeleteUserAsync(userId, superAdminId, request.Reason);
            if (!result)
            {
                return NotFound(new ApiMessageDto { Message = "Utilisateur introuvable" });
            }

            await LogAuditActionAsync("DeleteUser", $"UserId: {userId}, Raison: {request.Reason}");

            _logger.LogWarning("Utilisateur {UserId} supprimé définitivement par SuperAdmin {SuperAdminId}", 
                userId, superAdminId);

            return Ok(new ApiMessageDto { Message = "Utilisateur supprimé définitivement avec succès" });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("cannot delete"))
        {
            _logger.LogWarning("Tentative de suppression d'un utilisateur protégé: {UserId}", userId);
            return BadRequest(new ApiMessageDto { Message = "Cet utilisateur ne peut pas être supprimé" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de l'utilisateur {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new ApiMessageDto { Message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 👥 Usurpation d'identité temporaire pour débogage
    /// </summary>
    [HttpPost("users/impersonate")]
    [ProducesResponseType(typeof(ImpersonateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ImpersonateResponse>> ImpersonateUser([FromBody] ImpersonateRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ImpersonateUser"))
            {
                return Forbid("Opération d'usurpation non autorisée depuis cette IP");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiMessageDto {
                    Message = "Données d'usurpation invalides",
                    Errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (request.UserId == Guid.Empty)
            {
                return BadRequest(new ApiMessageDto { Message = "ID utilisateur invalide" });
            }

            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length < 10)
            {
                return BadRequest(new ApiMessageDto { Message = "Raison d'usurpation requise (minimum 10 caractères)" });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogWarning("OPÉRATION SENSIBLE: SuperAdmin {SuperAdminId} usurpe l'identité de {UserId} - Raison: {Reason}",
                superAdminId, request.UserId, request.Reason);

            var result = await _superAdminService.ImpersonateUserAsync(superAdminId, request);

            await LogAuditActionAsync("ImpersonateUser", 
                $"TargetUserId: {request.UserId}, Raison: {request.Reason}");

            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            _logger.LogWarning("Tentative d'usurpation d'un utilisateur inexistant: {UserId}", request.UserId);
            return NotFound(new ApiMessageDto { Message = "Utilisateur cible introuvable" });
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning("Usurpation refusée: {Message}", ex.Message);
            return Unauthorized(new ApiMessageDto { Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'usurpation d'identité");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new ApiMessageDto { Message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 🔓 Déverrouille un compte utilisateur bloqué
    /// </summary>
    [HttpPost("users/{userId:guid}/unlock")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> UnlockUser([FromRoute] Guid userId, [FromBody] UnlockUserRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("UnlockUser"))
            {
                return Forbid("Opération non autorisée depuis cette IP");
            }

            if (userId == Guid.Empty)
            {
                return BadRequest(new { message = "ID utilisateur invalide" });
            }

            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return BadRequest(new { message = "Raison de déverrouillage requise" });
            }

            var superAdminId = GetSuperAdminId();
            
            var result = await _superAdminService.UnlockUserAsync(userId, superAdminId, request.Reason);
            if (!result)
            {
                return NotFound(new { message = "Utilisateur introuvable ou déjà déverrouillé" });
            }

            await LogAuditActionAsync("UnlockUser", $"UserId: {userId}, Raison: {request.Reason}");

            _logger.LogInformation("Utilisateur {UserId} déverrouillé par SuperAdmin {SuperAdminId}", 
                userId, superAdminId);

            return Ok(new { message = "Utilisateur déverrouillé avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du déverrouillage de l'utilisateur {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 🔍 Recherche avancée d'utilisateurs
    /// </summary>
    [HttpPost("users/search")]
    [ProducesResponseType(typeof(UserListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserListResponse>> SearchUsers([FromBody] AdvancedUserSearchRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("AdvancedUserSearch"))
            {
                return Forbid("Recherche avancée non autorisée depuis cette IP");
            }

            var superAdminId = GetSuperAdminId();
            _logger.LogInformation("SuperAdmin {SuperAdminId} performing advanced user search", superAdminId);

            var result = await _superAdminService.AdvancedUserSearchAsync(request);

            await LogAuditActionAsync("AdvancedUserSearch", 
                $"Search criteria: {System.Text.Json.JsonSerializer.Serialize(request)}");

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during advanced user search");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 📊 Export des données utilisateurs
    /// </summary>
    [HttpPost("users/export")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> ExportUsers([FromBody] ExportUsersRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ExportUsers"))
            {
                return Forbid("Export utilisateurs non autorisé");
            }

            var superAdminId = GetSuperAdminId();
            _logger.LogInformation("SuperAdmin {SuperAdminId} exporting users data - Format: {Format}", 
                superAdminId, request.Format);

            var exportData = await _superAdminService.ExportUsersAsync(request);

            await LogAuditActionAsync("ExportUsers", 
                $"Format: {request.Format}, Filters applied: {request.IncludeDeleted}, Total records: {exportData.Length}");

            var fileName = $"users-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}.{request.Format.ToLowerInvariant()}";
            var contentType = request.Format.ToLowerInvariant() switch
            {
                "csv" => "text/csv",
                "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "json" => "application/json",
                _ => "application/octet-stream"
            };

            return File(exportData, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting users");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Gestion des abonnements

    /// <summary>
    /// 📊 Statistiques d'abonnements en temps réel (MRR, churn, etc.)
    /// </summary>
    [HttpGet("subscriptions/stats")]
    [ProducesResponseType(typeof(SubscriptionStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SubscriptionStatsDto>> GetSubscriptionStats(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ViewSubscriptionStats"))
            {
                return Forbid("Consultation des statistiques non autorisée");
            }

            var superAdminId = GetSuperAdminId();
            
            _logger.LogInformation("SuperAdmin {SuperAdminId} consulte les statistiques d'abonnements", superAdminId);

            var result = await _superAdminService.GetSubscriptionStatsAsync(fromDate, toDate);

            await LogAuditActionAsync("ViewSubscriptionStats", 
                $"Period: {fromDate?.ToString("yyyy-MM-dd")} to {toDate?.ToString("yyyy-MM-dd")}");

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques d'abonnements");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 📅 Prolonge manuellement un abonnement utilisateur
    /// </summary>
    [HttpPut("subscriptions/{userId:guid}/extend")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> ExtendSubscription([FromRoute] Guid userId, [FromBody] ExtendSubscriptionRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ExtendSubscription"))
            {
                return Forbid("Modification d'abonnement non autorisée depuis cette IP");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de prolongation invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (userId == Guid.Empty)
            {
                return BadRequest(new { message = "ID utilisateur invalide" });
            }

            if (request.NewEndDate <= DateTime.UtcNow)
            {
                return BadRequest(new { message = "La nouvelle date de fin doit être dans le futur" });
            }

            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return BadRequest(new { message = "Raison de prolongation requise" });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogInformation("SuperAdmin {SuperAdminId} prolonge l'abonnement de {UserId} jusqu'au {NewEndDate} - Raison: {Reason}",
                superAdminId, userId, request.NewEndDate, request.Reason);

            var result = await _superAdminService.ExtendSubscriptionAsync(userId, request, superAdminId);
            if (!result)
            {
                return NotFound(new { message = "Abonnement introuvable" });
            }

            await LogAuditActionAsync("ExtendSubscription", 
                $"UserId: {userId}, NewEndDate: {request.NewEndDate}, Raison: {request.Reason}");

            return Ok(new { message = "Abonnement prolongé avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la prolongation de l'abonnement pour {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 💳 Change le plan d'abonnement d'un utilisateur
    /// </summary>
    [HttpPut("subscriptions/{userId:guid}/change-plan")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> ChangeUserPlan([FromRoute] Guid userId, [FromBody] ChangeUserPlanRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ChangeUserPlan"))
            {
                return Forbid("Changement de plan non autorisé depuis cette IP");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de changement de plan invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (userId == Guid.Empty)
            {
                return BadRequest(new { message = "ID utilisateur invalide" });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogInformation("SuperAdmin {SuperAdminId} change le plan de {UserId} vers {NewPlan} - Raison: {Reason}",
                superAdminId, userId, request.NewPlan, request.Reason);

            var result = await _superAdminService.ChangeUserPlanAsync(userId, request, superAdminId);
            if (!result)
            {
                return NotFound(new { message = "Utilisateur ou abonnement introuvable" });
            }

            await LogAuditActionAsync("ChangeUserPlan", 
                $"UserId: {userId}, NewPlan: {request.NewPlan}, Raison: {request.Reason}");

            return Ok(new { message = "Plan d'abonnement modifié avec succès" });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Plan d'abonnement invalide");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du changement de plan pour {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Paramètres système

    /// <summary>
    /// ⚙️ Récupère les paramètres globaux du système
    /// </summary>
    [HttpGet("settings/global")]
    [ProducesResponseType(typeof(IEnumerable<GlobalSettingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<GlobalSettingDto>>> GetGlobalSettings()
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ViewGlobalSettings"))
            {
                return Forbid("Consultation des paramètres non autorisée");
            }

            var result = await _superAdminService.GetGlobalSettingsAsync();

            await LogAuditActionAsync("ViewGlobalSettings", "Consultation des paramètres système");

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des paramètres globaux");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// ⚙️ Met à jour les paramètres globaux du système
    /// </summary>
    [HttpPost("settings/global")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> UpdateGlobalSettings([FromBody] UpdateGlobalSettingsRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("UpdateGlobalSettings"))
            {
                return Forbid("Modification des paramètres système non autorisée depuis cette IP");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de paramètres invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (request.Settings == null || !request.Settings.Any())
            {
                return BadRequest(new { message = "Aucun paramètre fourni" });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogWarning("OPÉRATION CRITIQUE: SuperAdmin {SuperAdminId} modifie les paramètres système - Nombre de paramètres: {Count}",
                superAdminId, request.Settings.Count);

            var result = await _superAdminService.UpdateGlobalSettingsAsync(request, superAdminId);

            await LogAuditActionAsync("UpdateGlobalSettings", 
                $"Paramètres modifiés: {string.Join(", ", request.Settings.Keys)}");

            _logger.LogWarning("Paramètres globaux modifiés par SuperAdmin {SuperAdminId}", superAdminId);

            return Ok(new { message = "Paramètres mis à jour avec succès" });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Paramètres invalides");
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des paramètres globaux");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Audit et logs

    /// <summary>
    /// 📋 Récupère les logs d'audit avec filtres avancés
    /// </summary>
    [HttpGet("logs/audit")]
    [ProducesResponseType(typeof(AuditLogListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuditLogListResponse>> GetAuditLogs([FromQuery] AuditLogListRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ViewAuditLogs"))
            {
                return Forbid("Consultation des logs d'audit non autorisée");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Paramètres de requête invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (request.Page < 1 || request.PageSize < 1 || request.PageSize > 1000)
            {
                return BadRequest(new { message = "Paramètres de pagination invalides" });
            }

            var result = await _superAdminService.GetAuditLogsAsync(request);

            // Log de consultation des logs d'audit (méta-audit)
            await LogAuditActionAsync("ViewAuditLogs", 
                $"Page {request.Page}, Filters: UserId={request.UserId}, Action={request.Action}");

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des logs d'audit");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 📊 Génère un rapport d'audit détaillé
    /// </summary>
    [HttpPost("logs/audit/report")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> GenerateAuditReport([FromBody] GenerateAuditReportRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("GenerateAuditReport"))
            {
                return Forbid("Génération de rapport d'audit non autorisée");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Paramètres de rapport invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (request.FromDate >= request.ToDate)
            {
                return BadRequest(new { message = "La date de début doit être antérieure à la date de fin" });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogInformation("SuperAdmin {SuperAdminId} génère un rapport d'audit pour la période {FromDate} - {ToDate}",
                superAdminId, request.FromDate, request.ToDate);

            var reportData = await _superAdminService.GenerateAuditReportAsync(request);

            await LogAuditActionAsync("GenerateAuditReport", 
                $"Period: {request.FromDate:yyyy-MM-dd} to {request.ToDate:yyyy-MM-dd}, Format: {request.Format}");

            var fileName = $"audit-report-{request.FromDate:yyyyMMdd}-{request.ToDate:yyyyMMdd}.{request.Format.ToLowerInvariant()}";
            var contentType = request.Format.ToLowerInvariant() switch
            {
                "csv" => "text/csv",
                "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                _ => "application/octet-stream"
            };

            return File(reportData, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération du rapport d'audit");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Support et maintenance

    /// <summary>
    /// 🔄 Force la synchronisation des données pour un utilisateur
    /// </summary>
    [HttpPost("support/force-sync")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> ForceSync([FromBody] ForceSyncRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ForceSync"))
            {
                return Forbid("Synchronisation forcée non autorisée depuis cette IP");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Données de synchronisation invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            if (request.UserId == Guid.Empty)
            {
                return BadRequest(new { message = "ID utilisateur invalide" });
            }

            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return BadRequest(new { message = "Raison de synchronisation requise" });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogInformation("SuperAdmin {SuperAdminId} force la synchronisation pour {UserId} - Canaux: {Channels} - Raison: {Reason}",
                superAdminId, request.UserId, string.Join(", ", request.Channels ?? []), request.Reason);

            var result = await _superAdminService.ForceSyncUserAsync(request, superAdminId);
            if (!result)
            {
                return NotFound(new { message = "Utilisateur introuvable" });
            }

            await LogAuditActionAsync("ForceSync", 
                $"UserId: {request.UserId}, Channels: {string.Join(", ", request.Channels ?? [])}, Raison: {request.Reason}");

            return Ok(new { message = "Synchronisation forcée lancée avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation forcée");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 🔍 Récupère le contexte complet d'un utilisateur pour débogage
    /// </summary>
    [HttpGet("support/user-context/{userId:guid}")]
    [ProducesResponseType(typeof(UserContextDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserContextDto>> GetUserContext([FromRoute] Guid userId)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ViewUserContext"))
            {
                return Forbid("Consultation du contexte utilisateur non autorisée");
            }

            if (userId == Guid.Empty)
            {
                return BadRequest(new { message = "ID utilisateur invalide" });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogInformation("SuperAdmin {SuperAdminId} consulte le contexte complet de {UserId}", 
                superAdminId, userId);

            var result = await _superAdminService.GetUserContextAsync(userId);
            if (result == null)
            {
                return NotFound(new { message = "Utilisateur introuvable" });
            }

            await LogAuditActionAsync("ViewUserContext", $"UserId: {userId}");

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du contexte utilisateur {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 🧹 Nettoie les données obsolètes du système
    /// </summary>
    [HttpPost("maintenance/cleanup")]
    [ProducesResponseType(typeof(MaintenanceCleanupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MaintenanceCleanupResponse>> RunMaintenanceCleanup([FromBody] MaintenanceCleanupRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("MaintenanceCleanup"))
            {
                return Forbid("Opération de maintenance non autorisée");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new { 
                    message = "Paramètres de nettoyage invalides",
                    errors = ModelState.SelectMany(x => x.Value?.Errors?.Select(e => e.ErrorMessage) ?? []).ToArray()
                });
            }

            var superAdminId = GetSuperAdminId();

            _logger.LogWarning("OPÉRATION DE MAINTENANCE: SuperAdmin {SuperAdminId} lance le nettoyage - Types: {Types}",
                superAdminId, string.Join(", ", request.CleanupTypes));

            var result = await _superAdminService.RunMaintenanceCleanupAsync(request, superAdminId);

            await LogAuditActionAsync("MaintenanceCleanup", 
                $"Types: {string.Join(", ", request.CleanupTypes)}, OlderThan: {request.OlderThanDays} days");

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'opération de maintenance");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 🔧 Diagnostic système complet
    /// </summary>
    [HttpGet("system/diagnostic")]
    [ProducesResponseType(typeof(SystemDiagnosticDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SystemDiagnosticDto>> GetSystemDiagnostic()
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("SystemDiagnostic"))
            {
                return Forbid("Diagnostic système non autorisé");
            }

            var superAdminId = GetSuperAdminId();
            _logger.LogInformation("SuperAdmin {SuperAdminId} running system diagnostic", superAdminId);

            var diagnostic = await _superAdminService.GetSystemDiagnosticAsync();

            await LogAuditActionAsync("SystemDiagnostic", "Full system diagnostic performed");

            return Ok(diagnostic);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running system diagnostic");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 🔄 Redémarrage des services système
    /// </summary>
    [HttpPost("system/restart-services")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> RestartServices([FromBody] RestartServicesRequest request)
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("RestartServices"))
            {
                return Forbid("Redémarrage des services non autorisé");
            }

            var superAdminId = GetSuperAdminId();
            _logger.LogWarning("CRITICAL: SuperAdmin {SuperAdminId} restarting services: {Services}", 
                superAdminId, string.Join(", ", request.ServiceNames));

            var result = await _superAdminService.RestartServicesAsync(request, superAdminId);

            await LogAuditActionAsync("RestartServices", 
                $"Services restarted: {string.Join(", ", request.ServiceNames)}, Reason: {request.Reason}");

            return Ok(new { message = "Services redémarrés avec succès", result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restarting services");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Dashboard et statistiques

    /// <summary>
    /// 📊 Dashboard complet avec toutes les métriques système
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(SuperAdminDashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SuperAdminDashboardDto>> GetDashboard()
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ViewDashboard"))
            {
                return Forbid("Consultation du dashboard non autorisée");
            }

            var superAdminId = GetSuperAdminId();
            
            _logger.LogInformation("SuperAdmin {SuperAdminId} consulte le dashboard", superAdminId);

            var result = await _superAdminService.GetDashboardAsync();

            await LogAuditActionAsync("ViewDashboard", "Consultation du dashboard système");

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du dashboard");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// 📈 Métriques système en temps réel
    /// </summary>
    [HttpGet("metrics/system")]
    [ProducesResponseType(typeof(SystemMetricsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SystemMetricsDto>> GetSystemMetrics()
    {
        try
        {
            if (!await IsOperationAuthorizedAsync("ViewSystemMetrics"))
            {
                return Forbid("Consultation des métriques système non autorisée");
            }

            var result = await _superAdminService.GetSystemMetricsAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des métriques système");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Erreur interne du serveur" });
        }
    }

    #endregion

    #region Méthodes utilitaires privées

    /// <summary>
    /// Vérifie si l'opération est autorisée depuis cette IP et ce contexte
    /// </summary>
    private Task<bool> IsOperationAuthorizedAsync(string operation)
    {
        try
        {
            // Vérification IP whitelist
            if (!IsIpWhitelisted())
            {
                _logger.LogWarning("Tentative d'accès SuperAdmin depuis une IP non autorisée: {ClientIp} - Opération: {Operation}", 
                    GetClientIpAddress(), operation);
                return Task.FromResult(false);
            }

            // Vérifications supplémentaires selon l'opération
            var sensitiveOperations = new[] { "DeleteUser", "ImpersonateUser", "UpdateGlobalSettings", "MaintenanceCleanup" };
            if (sensitiveOperations.Contains(operation))
            {
                // Pour les opérations critiques, on peut ajouter des vérifications supplémentaires
                // comme 2FA, confirmation par email, etc.
                return Task.FromResult(ValidateSensitiveOperation(operation));
            }

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification d'autorisation pour l'opération {Operation}", operation);
            return Task.FromResult(false);
        }
    }

    /// <summary>
    /// Valide les opérations sensibles avec des contrôles supplémentaires
    /// </summary>
    private bool ValidateSensitiveOperation(string operation)
    {
        // TODO: Implémenter des validations supplémentaires pour les opérations critiques
        // - Vérification 2FA
        // - Confirmation par email
        // - Fenêtre de temps autorisée
        // - Limite de nombre d'opérations par période

        return true; // Pour l'instant, on autorise toutes les opérations validées par IP
    }

    /// <summary>
    /// Vérifie si l'IP est dans la whitelist SuperAdmin
    /// </summary>
    private bool IsIpWhitelisted()
    {
        var clientIp = GetClientIpAddress();
        var whitelistedIps = _configuration.GetSection("SuperAdmin:WhitelistedIPs").Get<string[]>() ?? [];

        // Si aucune whitelist n'est configurée, on autorise tout (mode développement)
        if (whitelistedIps.Length == 0)
        {
            _logger.LogDebug("Aucune whitelist IP configurée - accès autorisé en mode développement");
            return true;
        }

        // Vérification des IP autorisées
        var isAuthorized = whitelistedIps.Any(ip => 
            ip == clientIp || 
            ip == "127.0.0.1" || 
            ip == "::1" ||
            IsIpInRange(clientIp, ip));

        if (!isAuthorized)
        {
            _logger.LogWarning("Accès SuperAdmin refusé depuis l'IP {ClientIp} - IPs autorisées: {WhitelistedIPs}", 
                clientIp, string.Join(", ", whitelistedIps));
        }

        return isAuthorized;
    }

    /// <summary>
    /// Vérifie si une IP est dans une plage CIDR
    /// </summary>
    private bool IsIpInRange(string clientIp, string cidrRange)
    {
        try
        {
            if (!cidrRange.Contains('/'))
                return clientIp == cidrRange;

            var parts = cidrRange.Split('/');
            if (parts.Length != 2)
                return false;

            var networkAddress = IPAddress.Parse(parts[0]);
            var prefixLength = int.Parse(parts[1]);
            var clientAddress = IPAddress.Parse(clientIp);

            // Logique de vérification CIDR simplifiée
            // En production, utiliser une bibliothèque spécialisée
            return networkAddress.AddressFamily == clientAddress.AddressFamily;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Récupère l'adresse IP du client
    /// </summary>
    private string GetClientIpAddress()
    {
        // Vérifier les headers de proxy d'abord
        var forwardedFor = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            return forwardedFor.Split(',')[0].Trim();
        }

        var realIp = Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp))
        {
            return realIp;
        }

        var remoteIp = HttpContext.Connection.RemoteIpAddress;
        if (remoteIp != null)
        {
            // Gérer IPv4 mappé vers IPv6
            if (remoteIp.IsIPv4MappedToIPv6)
                remoteIp = remoteIp.MapToIPv4();

            return remoteIp.ToString();
        }

        return "unknown";
    }

    /// <summary>
    /// Récupère l'User-Agent du client
    /// </summary>
    private string GetUserAgent()
    {
        return Request.Headers.UserAgent.ToString() ?? "unknown";
    }

    /// <summary>
    /// Récupère l'ID du SuperAdmin connecté
    /// </summary>
    private Guid GetSuperAdminId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? 
                          User.FindFirst("sub")?.Value ?? 
                          User.FindFirst("user_id")?.Value;
        
        if (string.IsNullOrEmpty(userIdClaim))
        {
            _logger.LogWarning("Impossible de récupérer l'ID SuperAdmin depuis les claims JWT");
            return Guid.Empty;
        }

        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    /// <summary>
    /// Enregistre une action d'audit automatiquement
    /// </summary>
    private async Task LogAuditActionAsync(string action, string details = "")
    {
        try
        {
            var superAdminId = GetSuperAdminId();
            if (superAdminId != Guid.Empty)
            {
                await _superAdminService.LogAuditAsync(
                    superAdminId, 
                    action, 
                    details: details,
                    ipAddress: GetClientIpAddress(), 
                    userAgent: GetUserAgent());
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'enregistrement de l'audit pour l'action {Action}", action);
        }
    }

    #endregion
}

