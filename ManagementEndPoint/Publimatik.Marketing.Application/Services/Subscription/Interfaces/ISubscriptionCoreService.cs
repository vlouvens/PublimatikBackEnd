using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour la gestion des opérations de base des abonnements
/// </summary>
public interface ISubscriptionCoreService
{
    Task<SubscriptionDto> CreateSubscriptionAsync(Guid userId, CreateSubscriptionRequest request);
    Task<SubscriptionStatusResponse> GetSubscriptionStatusAsync(Guid userId);
    Task<bool> CancelSubscriptionAsync(Guid userId);
    Task<StripeSubscriptionDetailsDto> ChangePlanAsync(Guid userId, ChangePlanDto request);
    Task<StripeSubscriptionDetailsDto> ChangeBillingFrequencyAsync(Guid userId, ChangeBillingFrequencyDto request);
    Task<SubscriptionOperationResponse> CancelSubscriptionAsync(Guid userId, CancelSubscriptionDto request);
    Task<StripeSubscriptionDetailsDto> ReactivateSubscriptionAsync(Guid userId, string? reason = null);
    Task<StripeSubscriptionDetailsDto?> GetStripeSubscriptionDetailsAsync(Guid userId);
    Task<List<SubscriptionHistoryDto>> GetSubscriptionHistoryAsync(Guid userId);
}
