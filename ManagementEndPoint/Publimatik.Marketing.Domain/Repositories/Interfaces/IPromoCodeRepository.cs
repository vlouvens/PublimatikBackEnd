using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour les codes promo
/// </summary>
public interface IPromoCodeRepository : IGenericRepository<PromoCode>
{
    /// <summary>
    /// Récupérer un code promo par son code
    /// </summary>
    Task<PromoCode?> GetByCodeAsync(string code);

    /// <summary>
    /// Récupérer tous les codes promo actifs
    /// </summary>
    Task<IEnumerable<PromoCode>> GetActiveCodesAsync();

    /// <summary>
    /// Récupérer les codes promo valides pour un utilisateur
    /// </summary>
    Task<IEnumerable<PromoCode>> GetValidCodesForUserAsync(Guid userId);

    /// <summary>
    /// Vérifier si un code promo existe déjà
    /// </summary>
    Task<bool> CodeExistsAsync(string code);

    /// <summary>
    /// Récupérer les statistiques d'utilisation d'un code promo
    /// </summary>
    Task<PromoCodeUsageStats> GetUsageStatsAsync(string code);
}

/// <summary>
/// Statistiques d'utilisation d'un code promo
/// </summary>
public class PromoCodeUsageStats
{
    public string Code { get; set; } = string.Empty;
    public int TotalUsages { get; set; }
    public int UniqueUsers { get; set; }
    public decimal TotalDiscountApplied { get; set; }
    public DateTime? FirstUsedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}