using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Multilingual
{
    // DTOs pour les demandes de contact
    public record ContactRequestDto(
        Guid Id,
        string FirstName,
        string LastName,
        string Email,
        string? Phone,
        string? Company,
        string Message,
        string Status,
        string Priority,
        Guid? AssignedTo,
        string? AssignedToName,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string Subject,
        Dictionary<string, object>? Metadata
    );

    public record CreateContactRequestDto(
        [Required] string FirstName,
        [Required] string LastName,
        [Required] [EmailAddress] string Email,
        string? Phone = null,
        string? Company = null,
        [Required] string Message = "",
        Dictionary<string, ContactTranslationData> Translations = null!,
        Dictionary<string, object>? Metadata = null
    );

    public record UpdateContactRequestDto(
        string? FirstName = null,
        string? LastName = null,
        string? Email = null,
        string? Phone = null,
        string? Company = null,
        string? Message = null,
        string? Status = null,
        string? Priority = null,
        Guid? AssignedTo = null,
        Dictionary<string, ContactTranslationData>? Translations = null,
        Dictionary<string, object>? Metadata = null
    );

    public record ContactTranslationData(
        string Subject,
        string? Message = null
    );

    // DTOs pour les réponses de contact
    public record ContactResponseDto(
        Guid Id,
        Guid ContactRequestId,
        Guid ResponderId,
        string ResponderName,
        string Content,
        bool IsPublic,
        DateTime CreatedAt
    );

    public record CreateContactResponseDto(
        [Required] string Content,
        bool IsPublic = false
    );

    // DTOs pour les notifications de contact
    public record ContactNotificationDto(
        Guid Id,
        Guid ContactRequestId,
        string Type,
        string Channel,
        bool IsSent,
        DateTime? SentAt,
        string? ErrorMessage,
        DateTime CreatedAt,
        // Données traduites
        string Title,
        string Content
    );

    // DTOs pour le tableau de bord des contacts
    public record ContactDashboardDto(
        int TotalRequests,
        int PendingRequests,
        int InProgressRequests,
        int ResolvedRequests,
        int HighPriorityRequests,
        Dictionary<string, int> RequestsByStatus,
        Dictionary<string, int> RequestsByPriority,
        List<ContactRequestDto> RecentRequests,
        List<ContactRequestDto> UnassignedRequests,
        Dictionary<string, int> RequestsByMonth
    );

    // DTOs pour les statistiques de contact
    public record ContactStatsDto(
        int TotalRequests,
        int ResolvedRequests,
        int AverageResponseTimeHours,
        double ResolutionRate,
        Dictionary<string, int> RequestsByChannel,
        Dictionary<string, int> RequestsByLanguage,
        List<ContactRequestDto> MostRecentRequests
    );

    // DTOs pour les paramètres de contact
    public record ContactSettingDto(
        string Key,
        string Value,
        string Type,
        string? Description,
        DateTime UpdatedAt
    );

    // DTOs pour les templates d'email de contact
    public record ContactEmailTemplateDto(
        Guid Id,
        string Code,
        string Type,
        bool IsActive,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        // Données traduites
        string Subject,
        string HtmlContent,
        string TextContent
    );

    public record CreateContactEmailTemplateDto(
        string Code,
        string Type,
        bool IsActive = true,
        Dictionary<string, EmailTemplateTranslationData> Translations = null!
    );

    public record UpdateContactEmailTemplateDto(
        bool? IsActive = null,
        Dictionary<string, EmailTemplateTranslationData>? Translations = null
    );

    public record EmailTemplateTranslationData(
        string Subject,
        string HtmlContent,
        string TextContent
    );

    // DTOs pour la vérification anti-spam
    public record SpamCheckDto(
        string Email,
        string Content,
        string? IpAddress = null,
        string? UserAgent = null
    );

    public record SpamCheckResultDto(
        bool IsSpam,
        double SpamScore,
        List<string> Reasons,
        bool IsBlocked
    );
}