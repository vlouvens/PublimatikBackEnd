using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour la gestion des essais gratuits
/// </summary>
public interface ITrialManagementService
{
    // Nouvelles méthodes avec types spécialisés
    Task<TrialOperationResponse> StartTrialAsync(Guid userId, Guid planId, int durationDays = 14);
    Task<TrialStatusDto?> GetTrialStatusAsync(Guid userId);
    Task<TrialOperationResponse> ExtendTrialAsync(Guid userId, int additionalDays);
    Task<TrialOperationResponse> CancelTrialAsync(Guid userId, string? reason = null);
    Task<TrialConversionResponse> ConvertTrialToSubscriptionAsync(Guid userId, string paymentMethodId);
    
    // Informations et éligibilité
    Task<bool> IsEligibleForTrialAsync(Guid userId, Guid planId);
    Task<List<TrialHistoryDto>> GetTrialHistoryAsync(Guid userId);
    Task<int> GetTrialDaysRemainingAsync(Guid userId);
    Task<List<TrialInfoDto>> GetExpiringTrialsAsync(int daysFromNow);
}
