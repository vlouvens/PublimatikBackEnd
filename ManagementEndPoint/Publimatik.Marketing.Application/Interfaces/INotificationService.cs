using Publimatik.Marketing.Application.DTOs.Notifications;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// 🔔 Interface du service de notifications
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// 📋 Récupérer les notifications d'un utilisatUS
    /// </summary>
    Task<PagedResult<NotificationDto>> GetNotificationsAsync(Guid userId, int page = 1, int pageSize = 20, bool unreadOnly = false, string? type = null, NotificationFilterDto? filter = null, string? categorie = null);

    /// <summary>
    /// 🔔 Créer une notification
    /// </summary>
    Task<NotificationDto> CreateNotificationAsync(CreateNotificationDto createDto);

    /// <summary>
    /// 📢 Diffuser une notification à plusiUSs utilisatUSs
    /// </summary>
    Task<BroadcastResultDto> BroadcastNotificationAsync(CreateBroadcastNotificationDto broadcastDto, Guid senderId);

    /// <summary>
    /// 📖 Marquer une notification comme lue
    /// </summary>
    Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId);

    /// <summary>
    /// 📚 Marquer toutes les notifications comme lues
    /// </summary>
    Task<BulkOperationResultDto> MarkAllAsReadAsync(Guid userId, string? type, string? category);

    /// <summary>
    /// 🗑️ Supprimer une notification
    /// </summary>
    Task<bool> DeleteNotificationAsync(Guid notificationId, Guid userId);

    /// <summary>
    /// 🧹 Supprimer les notifications en lot
    /// </summary>
    Task<BulkOperationResultDto> DeleteNotificationsAsync(List<Guid> notificationIds, Guid userId);

    /// <summary>
    /// 📊 Statistiques des notifications
    /// </summary>
    Task<NotificationStatsDto> GetStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ⚙️ Récupérer les préférences de notification
    /// </summary>
    Task<NotificationPreferencesDto> GetPreferencesAsync(Guid userId);

    /// <summary>
    /// ⚙️ Mettre à jour les préférences de notification
    /// </summary>
    Task<NotificationPreferencesDto> UpdatePreferencesAsync(Guid userId, UpdateNotificationPreferencesDto updateDto);

    /// <summary>
    /// 📢 Récupérer le statut d'une diffusion
    /// </summary>
    Task<BroadcastStatusDto> GetBroadcastStatusAsync(Guid broadcastId);

    /// <summary>
    /// 📢 Récupérer l'historique des diffusions
    /// </summary>
    Task<PagedResult<BroadcastStatusDto>> GetBroadcastHistoryAsync(int page = 1, int pageSize = 20);

    /// <summary>
    /// 🧪 Tester l'envoi de notifications
    /// </summary>
    Task<TestNotificationResultDto> TestNotificationAsync(Guid userId, TestNotificationDto testDto);

    /// <summary>
    /// 📱 Enregistrer un token de notification push
    /// </summary>
    Task<bool> RegisterPushTokenAsync(Guid userId, RegisterPushTokenDto tokenDto);

    /// <summary>
    /// 📱 Supprimer un token de notification push
    /// </summary>
    Task<bool> UnregisterPushTokenAsync(Guid userId, string token);

    /// <summary>
    /// 🔄 S'abonner aux notifications temps réel
    /// </summary>
    Task<RealtimeSubscriptionDto> SubscribeToRealtimeAsync(Guid userId);

    /// <summary>
    /// 🔄 Se désabonner des notifications temps réel
    /// </summary>
    Task<bool> UnsubscribeFromRealtimeAsync(string subscriptionToken);

    /// <summary>
    /// 🔔 Récupérer les templates de notifications
    /// </summary>
    Task<PagedResult<NotificationTemplateDto>> GetTemplatesAsync(int page = 1, int pageSize = 20);

    /// <summary>
    /// 📊 Analytics des notifications
    /// </summary>
    Task<NotificationAnalyticsDto> GetAnalyticsAsync(DateTime? startDate = null, DateTime? endDate = null, string? category = null);

    /// <summary>
    /// 🎨 Récupérer les paramètres de personnalisation
    /// </summary>
    Task<NotificationCustomizationDto> GetCustomizationAsync(Guid userId);

    /// <summary>
    /// 🎨 Mettre à jour la personnalisation
    /// </summary>
    Task<NotificationCustomizationDto> UpdateCustomizationAsync(Guid userId, NotificationCustomizationDto customizationDto);

    /// <summary>
    /// 📜 Récupérer l'historique d'une notification
    /// </summary>
    Task<List<NotificationHistoryDto>> GetNotificationHistoryAsync(Guid notificationId);

    /// <summary>
    /// 🔔 Récupérer une notification enrichie avec contexte
    /// </summary>
    Task<EnrichedNotificationDto?> GetEnrichedNotificationAsync(Guid notificationId, Guid userId);

    /// <summary>
    /// 🎛️ Récupérer la configuration avancée
    /// </summary>
    Task<AdvancedNotificationConfigDto> GetAdvancedConfigAsync(Guid userId);

    /// <summary>
    /// 🎛️ Mettre à jour la configuration avancée
    /// </summary>
    Task<AdvancedNotificationConfigDto> UpdateAdvancedConfigAsync(Guid userId, AdvancedNotificationConfigDto configDto);

    /// <summary>
    /// 🧹 Nettoyer les anciennes notifications
    /// </summary>
    Task<BulkOperationResultDto> CleanupOldNotificationsAsync(int daysToKeep = 30);

    /// <summary>
    /// 🔄 Relancer une notification échouée
    /// </summary>
    Task<bool> RetryFailedNotificationAsync(Guid notificationId);
    Task<NotificationDto> SendNotificationAsync(CreateNotificationDto notification, Guid senderId);
    Task<BulkOperationResultDto> ClearReadNotificationsAsync(Guid userId);
    Task<NotificationStatsDto> GetNotificationStatsAsync(Guid userId);
    Task<NotificationDto> GetNotificationAsync(Guid id, Guid userId);
    Task<NotificationDto> GetNotificationsAsync(Guid userId, int page, int pageSize, bool unreadOnly, string? type, string? category);
    Task<IEnumerable<object>> GetUserNotificationsByCategoriesAsync(Guid userId, string[] categories, int limit);
}