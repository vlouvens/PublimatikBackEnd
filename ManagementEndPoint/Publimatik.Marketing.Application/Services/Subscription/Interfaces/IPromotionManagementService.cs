using Publimatik.Marketing.Application.DTOs.Subscriptions;
using static Publimatik.Marketing.Application.DTOs.Subscriptions.SubscriptionStatusDto;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour la gestion des promotions
/// </summary>
public interface IPromotionManagementService
{
    // Validation et application des codes promo
    Task<PromoCodeValidationResponse> ValidatePromoCodeAsync(string code, Guid userId);
    Task<PromoCodeOperationResponse> ApplyPromoCodeAsync(Guid userId, string code);
    Task<decimal> CalculateDiscountAsync(string code, decimal amount, string currency = "EUR");
    
    // Gestion des codes promo
    Task<List<PromoCodeDto>> GetAvailablePromoCodesAsync(Guid userId);
    Task<PromoCodeOperationResponse> CreatePromoCodeAsync(CreatePromoCodeRequest request);
    Task<PromoCodeOperationResponse> DeactivatePromoCodeAsync(string code);
    Task<PromoCodeStatsDto> GetPromoCodeStatsAsync(string code);
    
    // Legacy methods pour compatibilité
    Task<PromotionDto?> ApplyPromotionCodeAsync(Guid userId, string promoCode);
    Task<List<PromotionDto>> GetAvailablePromotionsAsync(Guid userId);
    Task<PromotionDto> CreatePromotionAsync(PromotionDto promotion);
}
