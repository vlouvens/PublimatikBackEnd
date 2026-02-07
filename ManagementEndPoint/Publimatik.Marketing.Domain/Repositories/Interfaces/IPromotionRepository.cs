using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Interface pour le repository des promotions
/// </summary>
public interface IPromotionRepository : IGenericRepository<Promotion>
{
    /// <summary>
    /// Récupère une promotion par son code
    /// </summary>
    Task<Promotion?> GetByCodeAsync(string code);
    
    /// <summary>
    /// Récupère les promotions actives
    /// </summary>
    Task<IEnumerable<Promotion>> GetActivePromotionsAsync();
    
    /// <summary>
    /// Récupère les promotions disponibles pour un utilisateur
    /// </summary>
    Task<IEnumerable<Promotion>> GetAvailableForUserAsync(Guid userId, bool isNewCustomer = false);
    
    /// <summary>
    /// Incrémente le compteur d'utilisation d'une promotion
    /// </summary>
    Task IncrementUsageAsync(Guid promotionId);
    
    /// <summary>
    /// Vérifie si une promotion peut être utilisée
    /// </summary>
    Task<bool> CanUsePromotionAsync(string code, Guid userId, string planId);
}