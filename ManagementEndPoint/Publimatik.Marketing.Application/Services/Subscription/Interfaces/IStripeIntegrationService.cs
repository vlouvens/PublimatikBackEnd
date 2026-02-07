using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Stripe;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour l'intégration avec Stripe
/// </summary>
public interface IStripeIntegrationService
{
    // Gestion des clients Stripe
    Task<string> CreateStripeCustomerAsync(Guid userId, string email, string? name = null);
    Task<Customer> GetOrCreateStripeCustomerAsync(Domain.Entities.User user);
    Task<List<StripeCustomerDto>> ListStripeCustomersAsync(int limit = 100, string? startingAfter = null);
    
    // Gestion des abonnements Stripe
    Task<string> CreateStripeSubscriptionAsync(Guid userId, CreateStripeSubscriptionDto request);
    Task<StripeSubscriptionDto?> GetStripeSubscriptionAsync(string stripeSubscriptionId);
    Task<bool> CancelStripeSubscriptionAsync(string stripeSubscriptionId, bool immediate = false);
    Task<string> UpdateStripeSubscriptionAsync(string stripeSubscriptionId, UpdateStripeSubscriptionDto request);
    
    // Gestion des webhooks
    Task<bool> ProcessStripeWebhookAsync(string eventId, string eventType, Dictionary<string, object> eventData);
    
    // Handlers spécialisés pour les événements
    Task HandleInvoicePaymentSucceededAsync(string customerId, string invoiceId, decimal amount);
    Task HandleInvoicePaymentFailedAsync(string customerId, string invoiceId, string failureReason);
    Task HandleSubscriptionUpdatedAsync(string subscriptionId, Dictionary<string, object> changes);
    Task HandleSubscriptionDeletedAsync(string subscriptionId, string cancellationReason);
    Task HandleTrialEndedAsync(string customerId, string subscriptionId);
    
    // Synchronisation et diagnostics
    Task<bool> SyncSubscriptionWithStripeAsync(Guid userId);
    Task<Dictionary<string, object>> GetSubscriptionHealthCheckAsync();
}
