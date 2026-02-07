using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation du repository pour les codes promo
/// </summary>
public class PromoCodeRepository : GenericRepository<PromoCode>, IPromoCodeRepository
{
    public PromoCodeRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<PromoCode?> GetByCodeAsync(string code)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(pc => pc.Code == code.ToUpperInvariant());
    }

    public async Task<IEnumerable<PromoCode>> GetActiveCodesAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Where(pc => pc.IsActive && 
                        (!pc.ExpiresAt.HasValue || pc.ExpiresAt.Value > DateTime.UtcNow))
            .OrderBy(pc => pc.Code)
            .ToListAsync();
    }

    public async Task<IEnumerable<PromoCode>> GetValidCodesForUserAsync(Guid userId)
    {
        var currentDate = DateTime.UtcNow;
        
        return await _dbSet
            .AsNoTracking()
            .Where(pc => pc.IsActive &&
                        (!pc.ExpiresAt.HasValue || pc.ExpiresAt.Value > currentDate) &&
                        (!pc.UsageLimit.HasValue || pc.UsageCount < pc.UsageLimit.Value))
            .OrderBy(pc => pc.Code)
            .ToListAsync();
    }

    public async Task<bool> CodeExistsAsync(string code)
    {
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(pc => pc.Code == code.ToUpperInvariant());
    }

    public async Task<PromoCodeUsageStats> GetUsageStatsAsync(string code)
    {
        var promoCode = await GetByCodeAsync(code);
        if (promoCode == null)
        {
            return new PromoCodeUsageStats { Code = code };
        }

        // Récupérer les statistiques depuis les abonnements
        var subscriptionsWithCode = await _context.Subscriptions
            .AsNoTracking()
            .Where(s => s.PromoCode == code)
            .ToListAsync();

        var totalDiscountApplied = subscriptionsWithCode
            .Where(s => s.DiscountAmount.HasValue)
            .Sum(s => s.DiscountAmount!.Value);

        return new PromoCodeUsageStats
        {
            Code = code,
            TotalUsages = promoCode.UsageCount,
            UniqueUsers = subscriptionsWithCode.Select(s => s.UserId).Distinct().Count(),
            TotalDiscountApplied = totalDiscountApplied,
            FirstUsedAt = subscriptionsWithCode.Any() ? subscriptionsWithCode.Min(s => s.CreatedAt) : null,
            LastUsedAt = subscriptionsWithCode.Any() ? subscriptionsWithCode.Max(s => s.CreatedAt) : null
        };
    }
}