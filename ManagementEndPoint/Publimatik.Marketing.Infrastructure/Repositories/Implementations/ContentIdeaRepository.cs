using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation du repository pour les idées de contenu
/// </summary>
public class ContentIdeaRepository : GenericRepository<ContentIdea>, IContentIdeaRepository
{
    public ContentIdeaRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<ContentIdea>> GetByUserIdAsync(Guid userId)
    {
        return await _context.ContentIdeas
            .Where(ci => ci.UserId == userId)
            .OrderByDescending(ci => ci.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<ContentIdea>> SearchAsync(string keywords)
    {
        var searchTerms = keywords.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        return await _context.ContentIdeas
            .Where(ci => searchTerms.Any(term => 
                ci.Title.ToLower().Contains(term) || 
                ci.Description.ToLower().Contains(term) ||
                ci.Category.ToLower().Contains(term)))
            .OrderByDescending(ci => ci.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<ContentIdea>> GetTrendingAsync(int take = 10)
    {
        return await _context.ContentIdeas
            .Where(ci => ci.IsActive)
            .OrderByDescending(ci => ci.CreatedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<IEnumerable<ContentIdea>> GetByCategoryAsync(string category)
    {
        return await _context.ContentIdeas
            .Where(ci => ci.Category.ToLower() == category.ToLower())
            .OrderByDescending(ci => ci.CreatedAt)
            .ToListAsync();
    }

    public async Task<Dictionary<string, int>> GetIdeasStatisticsAsync()
    {
        var stats = new Dictionary<string, int>();
        
        stats["Total"] = await _context.ContentIdeas.CountAsync();
        stats["Active"] = await _context.ContentIdeas.CountAsync(ci => ci.IsActive);
        stats["ThisMonth"] = await _context.ContentIdeas
            .CountAsync(ci => ci.CreatedAt >= DateTime.UtcNow.AddDays(-30));
        
        return stats;
    }

    public async Task MarkAsUsedAsync(Guid ideaId, Guid userId)
    {
        var idea = await _context.ContentIdeas.FindAsync(ideaId);
        if (idea != null)
        {
            // Marquer comme utilisée si nécessaire
            // Ici on pourrait ajouter une propriété LastUsedAt ou UsedCount
            idea.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
}