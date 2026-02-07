using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour la gestion des notifications d'abonnement
/// </summary>
public interface ISubscriptionNotificationService
{
    // Notifications de bienvenue et essais
    Task<bool> SendWelcomeNotificationAsync(Guid userId, string planName);
    Task<bool> SendTrialExpirationWarningAsync(Guid userId, int daysRemaining);
    
    // Notifications de paiement
    Task<bool> SendPaymentFailedNotificationAsync(Guid userId, string invoiceNumber, decimal amount);
    Task<bool> SendInvoiceAvailableNotificationAsync(Guid userId, string invoiceNumber, decimal amount);
    Task<bool> SendRenewalReminderAsync(Guid userId, DateTime renewalDate, decimal amount);
    Task<bool> SendPaymentMethodExpiringNotificationAsync(Guid userId, string last4Digits, DateTime expirationDate);
    
    // Notifications d'abonnement
    Task<bool> SendSubscriptionCancelledNotificationAsync(Guid userId, DateTime endDate);
    Task<bool> SendPlanChangedNotificationAsync(Guid userId, string oldPlan, string newPlan);
    
    // Gestion des notifications
    Task<List<Publimatik.Marketing.Application.DTOs.Notifications.NotificationDto>> GetSubscriptionNotificationsAsync(Guid userId, int limit = 20);
    Task<bool> MarkNotificationAsReadAsync(Guid userId, Guid notificationId);
    
    // Notifications système (legacy)
    Task SendSubscriptionNotificationAsync(Guid userId, SubscriptionNotificationDto notification);
    Task SendTrialExpirationRemindersAsync();
    Task SendPaymentFailureNotificationsAsync();
    Task SendSubscriptionChangeNotificationAsync(Guid userId, string changeType, string oldPlan, string newPlan);
    Task SendCancellationConfirmationAsync(Guid userId, string reason, DateTime effectiveDate);
}
