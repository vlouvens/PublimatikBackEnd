using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des notifications
/// </summary>
public interface INotificationRepository : IGenericRepository<Notification>
{
    /// <summary>
    /// Récupère les notifications par utilisatUS
    /// </summary>
    Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId, bool unreadOnly = false);
    
    /// <summary>
    /// Récupère les notifications par type et utilisatUS
    /// </summary>
    Task<IEnumerable<Notification>> GetByUserAndTypeAsync(Guid userId, string type);
    
    /// <summary>
    /// Marque une notification comme lue
    /// </summary>
    Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId);
    
    /// <summary>
    /// Marque toutes les notifications d'un utilisatUS comme lues
    /// </summary>
    Task<int> MarkAllAsReadAsync(Guid userId);
    
    /// <summary>
    /// Supprime les notifications expirées
    /// </summary>
    Task<int> DeleteExpiredNotificationsAsync();
    
    /// <summary>
    /// Compte les notifications non lues pour un utilisatUS
    /// </summary>
    Task<int> GetUnreadCountAsync(Guid userId);
    
    /// <summary>
    /// Récupère les notifications importantes non lues
    /// </summary>
    Task<IEnumerable<Notification>> GetImportantUnreadAsync(Guid userId);
    
    /// <summary>
    /// Supprime les notifications plus anciennes qu'une date
    /// </summary>
    Task<int> DeleteOlderThanAsync(DateTime cutoffDate);
}