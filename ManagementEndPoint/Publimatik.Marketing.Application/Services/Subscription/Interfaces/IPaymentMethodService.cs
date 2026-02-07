using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour la gestion des moyens de paiement
/// </summary>
public interface IPaymentMethodService
{
    // Gestion des méthodes de paiement
    Task<List<PaymentMethodDto>> GetPaymentMethodsAsync(Guid userId);
    Task<PaymentMethodOperationResponse> AddPaymentMethodAsync(Guid userId, AddPaymentMethodRequest request);
    Task<PaymentMethodOperationResponse> RemovePaymentMethodAsync(Guid userId, string paymentMethodId);
    Task<PaymentMethodOperationResponse> SetDefaultPaymentMethodAsync(Guid userId, string paymentMethodId);
    Task<PaymentMethodDto?> GetDefaultPaymentMethodAsync(Guid userId);
    
    // Setup Intents et validation
    Task<SetupIntentResponse> CreateSetupIntentAsync(Guid userId);
    Task<PaymentMethodValidationResponse> ValidatePaymentMethodAsync(Guid userId, string paymentMethodId);
}
