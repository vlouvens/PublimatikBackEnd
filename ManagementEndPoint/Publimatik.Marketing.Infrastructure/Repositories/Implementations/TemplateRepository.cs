using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation complète du repository pour les templates
/// </summary>
public class TemplateRepository : GenericRepository<Template>, ITemplateRepository
{
    public TemplateRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Template>> GetByUserIdAsync(Guid userId, bool includePublic = true)
    {
        var query = _context.Templates.Where(t => t.UserId == userId);
        
        if (includePublic)
        {
            query = _context.Templates.Where(t => t.UserId == userId || t.IsPublic);
        }
        
        return await query
            .Where(t => t.IsActive)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Template>> GetByCategoryAsync(string category, Guid? userId = null)
    {
        var query = _context.Templates.Where(t => t.Category == category && t.IsActive);
        
        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value || t.IsPublic);
        }
        else
        {
            query = query.Where(t => t.IsPublic);
        }
        
        return await query
            .OrderByDescending(t => t.UsageCount)
            .ToListAsync();
    }

    public async Task<IEnumerable<Template>> GetPublicTemplatesAsync()
    {
        return await _context.Templates
            .Where(t => t.IsPublic && t.IsActive)
            .OrderByDescending(t => t.UsageCount)
            .ToListAsync();
    }

    public async Task<IEnumerable<Template>> SearchTemplatesAsync(string keywords, Guid? userId = null)
    {
        var searchTerms = keywords.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        var query = _context.Templates.Where(t => t.IsActive);
        
        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value || t.IsPublic);
        }
        else
        {
            query = query.Where(t => t.IsPublic);
        }
        
        query = query.Where(t => searchTerms.Any(term => 
            t.Name.ToLower().Contains(term) || 
            t.Description.ToLower().Contains(term) ||
            t.Category.ToLower().Contains(term)));
        
        return await query
            .OrderByDescending(t => t.UsageCount)
            .ToListAsync();
    }

    public async Task<IEnumerable<Template>> GetByPlatformAsync(string platform, Guid? userId = null)
    {
        var query = _context.Templates
            .Where(t => t.IsActive && t.SupportedPlatforms.Contains(platform));
        
        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value || t.IsPublic);
        }
        else
        {
            query = query.Where(t => t.IsPublic);
        }
        
        return await query
            .OrderByDescending(t => t.UsageCount)
            .ToListAsync();
    }

    public async Task IncrementUsageAsync(Guid templateId)
    {
        var template = await _context.Templates.FindAsync(templateId);
        if (template != null)
        {
            template.UsageCount++;
            template.LastUsedAt = DateTime.UtcNow;
            template.UpdatedAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<Template>> GetMostUsedAsync(int count = 10, Guid? userId = null)
    {
        var query = _context.Templates.Where(t => t.IsActive);
        
        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value || t.IsPublic);
        }
        else
        {
            query = query.Where(t => t.IsPublic);
        }
        
        return await query
            .OrderByDescending(t => t.UsageCount)
            .Take(count)
            .ToListAsync();
    }

    public async Task<Template> DuplicateTemplateAsync(Guid templateId, Guid newUserId)
    {
        var original = await _context.Templates.FindAsync(templateId);
        if (original == null)
            throw new ArgumentException("Template not found", nameof(templateId));

        var duplicate = new Template
        {
            Id = Guid.NewGuid(),
            UserId = newUserId,
            Name = $"{original.Name} (Copy)",
            Description = original.Description,
            Category = original.Category,
            ContentTemplate = original.ContentTemplate,
            SupportedPlatforms = original.SupportedPlatforms,
            Variables = original.Variables,
            IsPublic = false, // Copies are private by default
            IsActive = true,
            UsageCount = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _context.Templates.AddAsync(duplicate);
        await _context.SaveChangesAsync();
        
        return duplicate;
    }

    public async Task<IEnumerable<Template>> GetFavoriteTemplatesAsync(Guid userId)
    {
        // Dans une implémentation complète, on utiliserait une table de favoris
        // Ici, on retourne les templates les plus utilisés de l'utilisateur
        return await _context.Templates
            .Where(t => t.UserId == userId && t.IsActive)
            .OrderByDescending(t => t.UsageCount)
            .ToListAsync();
    }

    public async Task<(IEnumerable<Template> templates, int totalCount)> SearchTemplatesAdvancedAsync(
        string? query = null,
        IEnumerable<string>? categories = null,
        IEnumerable<string>? platforms = null,
        bool? isPublic = null,
        Guid? authorId = null,
        DateTime? createdAfter = null,
        DateTime? createdBefore = null,
        int? minUsage = null,
        string? sortBy = null,
        string? sortDirection = null,
        int page = 1,
        int pageSize = 20)
    {
        var queryable = _context.Templates.Where(t => t.IsActive);

        // Appliquer les filtres
        if (!string.IsNullOrWhiteSpace(query))
        {
            var searchTerms = query.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            queryable = queryable.Where(t => searchTerms.Any(term =>
                t.Name.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term) ||
                t.ContentTemplate.ToLower().Contains(term)));
        }

        if (categories?.Any() == true)
        {
            queryable = queryable.Where(t => categories.Contains(t.Category));
        }

        if (platforms?.Any() == true)
        {
            queryable = queryable.Where(t => t.SupportedPlatforms.Any(p => platforms.Contains(p)));
        }

        if (isPublic.HasValue)
        {
            queryable = queryable.Where(t => t.IsPublic == isPublic.Value);
        }

        if (authorId.HasValue)
        {
            queryable = queryable.Where(t => t.UserId == authorId.Value);
        }

        if (createdAfter.HasValue)
        {
            queryable = queryable.Where(t => t.CreatedAt >= createdAfter.Value);
        }

        if (createdBefore.HasValue)
        {
            queryable = queryable.Where(t => t.CreatedAt <= createdBefore.Value);
        }

        if (minUsage.HasValue)
        {
            queryable = queryable.Where(t => t.UsageCount >= minUsage.Value);
        }

        var totalCount = await queryable.CountAsync();

        // Appliquer le tri
        queryable = sortBy?.ToLower() switch
        {
            "name" => sortDirection?.ToLower() == "desc" 
                ? queryable.OrderByDescending(t => t.Name)
                : queryable.OrderBy(t => t.Name),
            "usage" => sortDirection?.ToLower() == "desc" 
                ? queryable.OrderByDescending(t => t.UsageCount)
                : queryable.OrderBy(t => t.UsageCount),
            "created" => sortDirection?.ToLower() == "desc" 
                ? queryable.OrderByDescending(t => t.CreatedAt)
                : queryable.OrderBy(t => t.CreatedAt),
            "updated" => sortDirection?.ToLower() == "desc" 
                ? queryable.OrderByDescending(t => t.UpdatedAt)
                : queryable.OrderBy(t => t.UpdatedAt),
            _ => queryable.OrderByDescending(t => t.UpdatedAt)
        };

        // Pagination
        var templates = await queryable
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (templates, totalCount);
    }

    public async Task<IEnumerable<Template>> GetByTagsAsync(IEnumerable<string> tags, Guid? userId = null)
    {
        var query = _context.Templates.Where(t => t.IsActive);

        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value || t.IsPublic);
        }
        else
        {
            query = query.Where(t => t.IsPublic);
        }

        // Dans une implémentation complète, on utiliserait une table de tags
        // Ici, on cherche dans les variables du template
        foreach (var tag in tags)
        {
            query = query.Where(t => t.Variables != null && 
                                    t.Variables.ContainsKey("tags") && 
                                    t.Variables["tags"].ToString()!.Contains(tag));
        }

        return await query
            .OrderByDescending(t => t.UsageCount)
            .ToListAsync();
    }

    public async Task<Dictionary<string, object>> GetGlobalStatsAsync()
    {
        var totalTemplates = await _context.Templates.CountAsync();
        var activeTemplates = await _context.Templates.CountAsync(t => t.IsActive);
        var publicTemplates = await _context.Templates.CountAsync(t => t.IsPublic);
        var totalUsage = await _context.Templates.SumAsync(t => t.UsageCount);
        
        var topCategories = await _context.Templates
            .GroupBy(t => t.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToDictionaryAsync(x => x.Category, x => (object)x.Count);

        return new Dictionary<string, object>
        {
            ["totalTemplates"] = totalTemplates,
            ["activeTemplates"] = activeTemplates,
            ["publicTemplates"] = publicTemplates,
            ["privateTemplates"] = totalTemplates - publicTemplates,
            ["totalUsage"] = totalUsage,
            ["averageUsage"] = totalTemplates > 0 ? (double)totalUsage / totalTemplates : 0,
            ["topCategories"] = topCategories
        };
    }

    public async Task<IEnumerable<Template>> GetRecentlyUpdatedAsync(int count = 10, Guid? userId = null)
    {
        var query = _context.Templates.Where(t => t.IsActive);

        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value || t.IsPublic);
        }
        else
        {
            query = query.Where(t => t.IsPublic);
        }

        return await query
            .OrderByDescending(t => t.UpdatedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<bool> TemplateBelongsToUserAsync(Guid templateId, Guid userId)
    {
        return await _context.Templates
            .AnyAsync(t => t.Id == templateId && t.UserId == userId);
    }

    public async Task<int> CountTemplatesByUserAsync(Guid userId)
    {
        return await _context.Templates
            .CountAsync(t => t.UserId == userId);
    }

    public async Task<IEnumerable<Template>> GetByStatusAsync(bool isActive, bool? isPublic = null)
    {
        var query = _context.Templates.Where(t => t.IsActive == isActive);

        if (isPublic.HasValue)
        {
            query = query.Where(t => t.IsPublic == isPublic.Value);
        }

        return await query
            .OrderByDescending(t => t.UpdatedAt)
            .ToListAsync();
    }

    public async Task<int> CleanupUnusedTemplatesAsync(DateTime cutoffDate, bool dryRun = true)
    {
        var unusedTemplates = await _context.Templates
            .Where(t => t.UsageCount == 0 && t.CreatedAt < cutoffDate)
            .ToListAsync();

        if (!dryRun)
        {
            _context.Templates.RemoveRange(unusedTemplates);
            await _context.SaveChangesAsync();
        }

        return unusedTemplates.Count;
    }

    public async Task<Dictionary<string, int>> GetUsageMetricsAsync(DateTime startDate, DateTime endDate, Guid? userId = null)
    {
        var query = _context.Templates.Where(t => 
            t.CreatedAt >= startDate && 
            t.CreatedAt <= endDate);

        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value);
        }

        var templates = await query.ToListAsync();

        return new Dictionary<string, int>
        {
            ["totalTemplates"] = templates.Count,
            ["totalUsage"] = templates.Sum(t => t.UsageCount),
            ["activeTemplates"] = templates.Count(t => t.IsActive),
            ["publicTemplates"] = templates.Count(t => t.IsPublic),
            ["avgUsagePerTemplate"] = templates.Count > 0 ? templates.Sum(t => t.UsageCount) / templates.Count : 0
        };
    }
}