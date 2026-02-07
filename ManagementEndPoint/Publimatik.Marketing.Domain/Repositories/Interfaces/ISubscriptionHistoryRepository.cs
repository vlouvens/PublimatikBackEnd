using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Interface pour le repository de l'historique des abonnements
/// </summary>
public interface ISubscriptionHistoryRepository : IGenericRepository<SubscriptionHistory>
{
    /// <summary>
    /// Récupère l'historique d'un abonnement spécifique
    /// </summary>
    Task<IEnumerable<SubscriptionHistory>> GetBySubscriptionIdAsync(Guid subscriptionId);
    
    /// <summary>
    /// Récupère l'historique d'un utilisateur (tous ses abonnements)
    /// </summary>
    Task<IEnumerable<SubscriptionHistory>> GetByUserIdAsync(Guid userId);
    
    /// <summary>
    /// Récupère l'historique par type d'action
    /// </summary>
    Task<IEnumerable<SubscriptionHistory>> GetByActionAsync(string action, DateTime? fromDate = null, DateTime? toDate = null);
    
    /// <summary>
    /// Récupère les dernières modifications d'historique
    /// </summary>
    Task<IEnumerable<SubscriptionHistory>> GetRecentHistoryAsync(int count = 50);
    
    /// <summary>
    /// Ajoute une entrée dans l'historique
    /// </summary>
    Task LogSubscriptionChangeAsync(
        Guid subscriptionId, 
        string action, 
        string? oldValue, 
        string? newValue, 
        string reason, 
        string? changedBy = null,
        decimal? amountChanged = null,
        string? details = null,
        string? ipAddress = null,
        string? userAgent = null);
}