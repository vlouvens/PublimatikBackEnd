using Publimatik.Marketing.Application.DTOs.Multilingual;

namespace Publimatik.Marketing.Application.Interfaces.Multilingual;

public interface IContactService
{
    // Gestion des demandes de contact
    Task<ContactRequestDto?> GetByIdAsync(Guid id);
    Task<List<ContactRequestDto>> GetAllAsync(int page = 1, int pageSize = 10);
    Task<List<ContactRequestDto>> GetByStatusAsync(string status, int page = 1, int pageSize = 10);
    Task<List<ContactRequestDto>> GetByPriorityAsync(string priority, int page = 1, int pageSize = 10);
    Task<List<ContactRequestDto>> GetAssignedToAsync(Guid userId, int page = 1, int pageSize = 10);
    Task<List<ContactRequestDto>> GetUnassignedAsync(int page = 1, int pageSize = 10);
    Task<List<ContactRequestDto>> SearchAsync(string query, int page = 1, int pageSize = 10);
    
    Task<ContactRequestDto> CreateAsync(CreateContactRequestDto dto);
    Task<ContactRequestDto> UpdateAsync(Guid id, UpdateContactRequestDto dto);
    Task<ContactRequestDto> AssignAsync(Guid id, Guid userId);
    Task<ContactRequestDto> ChangeStatusAsync(Guid id, string status);
    Task<ContactRequestDto> ChangePriorityAsync(Guid id, string priority);
    Task<ContactRequestDto> ResolveAsync(Guid id);
    Task ArchiveAsync(Guid id);
    Task DeleteAsync(Guid id);
    
    // Réponses
    Task<ContactResponseDto> AddResponseAsync(Guid contactRequestId, Guid responderId, CreateContactResponseDto dto);
    Task<List<ContactResponseDto>> GetResponsesAsync(Guid contactRequestId);
    Task DeleteResponseAsync(Guid responseId);
    
    // Anti-spam
    Task<SpamCheckResultDto> CheckSpamAsync(SpamCheckDto dto);
    Task MarkAsSpamAsync(Guid id);
    Task MarkAsNotSpamAsync(Guid id);
    
    // Notifications
    Task<List<ContactNotificationDto>> GetNotificationsAsync(Guid? userId = null, bool unreadOnly = false);
    Task MarkNotificationAsReadAsync(Guid notificationId, Guid userId);
    Task MarkAllNotificationsAsReadAsync(Guid userId);
    
    // Dashboard et statistiques
    Task<ContactDashboardDto> GetDashboardAsync();
    Task<ContactStatsDto> GetStatsAsync();
    
    // Configuration
    Task<List<ContactSettingDto>> GetSettingsAsync();
    Task<ContactSettingDto> UpdateSettingAsync(string key, string value);
    
    // Templates d'email
    Task<List<ContactEmailTemplateDto>> GetEmailTemplatesAsync();
    Task<ContactEmailTemplateDto> CreateEmailTemplateAsync(CreateContactEmailTemplateDto dto);
    Task<ContactEmailTemplateDto> UpdateEmailTemplateAsync(Guid id, UpdateContactEmailTemplateDto dto);
    Task DeleteEmailTemplateAsync(Guid id);
}

