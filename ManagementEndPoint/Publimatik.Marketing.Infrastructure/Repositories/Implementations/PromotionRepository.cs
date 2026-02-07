using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;
using System.Text.Json;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Repository pour la gestion des promotions
/// </summary>
public class PromotionRepository : GenericRepository<Promotion>, IPromotionRepository
{
    public PromotionRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<Promotion?> GetByCodeAsync(string code)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == code);
    }

    public async Task<IEnumerable<Promotion>> GetActivePromotionsAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Where(p => p.IsActive && 
                       (!p.EndDate.HasValue || p.EndDate.Value > DateTime.UtcNow) &&
                       (!p.MaxUses.HasValue || p.CurrentUses < p.MaxUses.Value))
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Promotion>> GetAvailableForUserAsync(Guid userId, bool isNewCustomer = false)
    {
        var query = _dbSet
            .AsNoTracking()
            .Where(p => p.IsActive && 
                       (!p.EndDate.HasValue || p.EndDate.Value > DateTime.UtcNow) &&
                       (!p.MaxUses.HasValue || p.CurrentUses < p.MaxUses.Value));

        if (isNewCustomer)
        {
            query = query.Where(p => !p.RequiresNewCustomers || p.RequiresNewCustomers);
        }
        else
        {
            query = query.Where(p => !p.RequiresNewCustomers);
        }

        return await query
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task IncrementUsageAsync(Guid promotionId)
    {
        var promotion = await _dbSet.FindAsync(promotionId);
        if (promotion != null)
        {
            promotion.CurrentUses++;
            promotion.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> CanUsePromotionAsync(string code, Guid userId, string planId)
    {
        var promotion = await GetByCodeAsync(code);
        if (promotion == null || !promotion.IsValid)
            return false;

        // Vérifier si le plan est éligible
        if (!string.IsNullOrEmpty(promotion.TargetPlans))
        {
            try
            {
                var targetPlans = JsonSerializer.Deserialize<string[]>(promotion.TargetPlans);
                if (targetPlans != null && !targetPlans.Contains(planId))
                    return false;
            }
            catch
            {
                // En cas d'erreur de désérialisation, autoriser l'utilisation
            }
        }

        // Vérifier si c'est pour les nouveaux clients uniquement
        if (promotion.RequiresNewCustomers)
        {
            // Vérifier si l'utilisateur a déjà eu un abonnement
            var hasExistingSubscription = await _context.Subscriptions
                .AnyAsync(s => s.UserId == userId);
            
            if (hasExistingSubscription)
                return false;
        }

        return true;
    }
}