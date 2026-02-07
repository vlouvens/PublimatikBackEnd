using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

public class SupportedLanguageRepository : GenericRepository<SupportedLanguage>, ISupportedLanguageRepository
{
    public SupportedLanguageRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<SupportedLanguage?> GetByCodeAsync(string code)
    {
        return await _context.SupportedLanguages
            .FirstOrDefaultAsync(l => l.Code == code);
    }

    public async Task<IEnumerable<SupportedLanguage>> GetActiveLanguagesAsync()
    {
        return await _context.SupportedLanguages
            .Where(l => l.IsActive)
            .OrderBy(l => l.DisplayOrder)
            .ToListAsync();
    }

    // Alias pour compatibilité avec service (GetActiveAsync)
    public Task<IEnumerable<SupportedLanguage>> GetActiveAsync()
        => GetActiveLanguagesAsync();

    public async Task<SupportedLanguage?> GetDefaultLanguageAsync()
    {
        return await _context.SupportedLanguages
            .FirstOrDefaultAsync(l => l.IsDefault);
    }

    public async Task<bool> ExistsByCodeAsync(string code)
    {
        return await _context.SupportedLanguages
            .AnyAsync(l => l.Code == code);
    }

    public async Task<IEnumerable<SupportedLanguage>> GetOrderedByPriorityAsync()
    {
        return await _context.SupportedLanguages
            .OrderBy(l => l.DisplayOrder)
            .ThenBy(l => l.Code)
            .ToListAsync();
    }

    public async Task<bool> SetDefaultLanguageAsync(string code)
    {
        var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Désactiver l'ancien défaut
            await _context.SupportedLanguages
                .Where(l => l.IsDefault)
                .ExecuteUpdateAsync(l => l.SetProperty(x => x.IsDefault, false));

            // Activer le nouveau défaut
            var updated = await _context.SupportedLanguages
                .Where(l => l.Code == code)
                .ExecuteUpdateAsync(l => l.SetProperty(x => x.IsDefault, true));

            await transaction.CommitAsync();
            return updated > 0;
        }
        catch
        {
            await transaction.RollbackAsync();
            return false;
        }
    }

    // Alias pour compatibilité avec service
    public Task<bool> SetDefaultAsync(string code) => SetDefaultLanguageAsync(code);

    public async Task<int> GetActiveLanguagesCountAsync()
    {
        return await _context.SupportedLanguages
            .CountAsync(l => l.IsActive);
    }

    // Implementation des méthodes IGenericRepository
    public async Task<IEnumerable<SupportedLanguage>> GetAllAsync()
    {
        return await _context.SupportedLanguages.ToListAsync();
    }

    public async Task<SupportedLanguage?> GetByIdAsync(Guid id)
    {
        return await _context.SupportedLanguages
            .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<SupportedLanguage> CreateAsync(SupportedLanguage entity)
    {
        entity.Id = Guid.NewGuid();
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        
        _context.SupportedLanguages.Add(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<SupportedLanguage> UpdateAsync(SupportedLanguage entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _context.SupportedLanguages.Update(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await GetByIdAsync(id);
        if (entity == null) return false;

        _context.SupportedLanguages.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }

    // Surcharge suppression via code (utilisée par le service)
    public async Task<bool> DeleteAsync(string code)
    {
        var entity = await _context.SupportedLanguages.FirstOrDefaultAsync(l => l.Code == code.ToLower());
        if (entity == null) return false;
        _context.SupportedLanguages.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        return await _context.SupportedLanguages
            .AnyAsync(l => l.Id == id);
    }

    // Méthodes additionnelles IGenericRepository
    public async Task<IEnumerable<SupportedLanguage>> FindAsync(System.Linq.Expressions.Expression<Func<SupportedLanguage, bool>> predicate)
    {
        return await _context.SupportedLanguages
            .Where(predicate)
            .ToListAsync();
    }

    public async Task<SupportedLanguage?> FirstOrDefaultAsync(System.Linq.Expressions.Expression<Func<SupportedLanguage, bool>> predicate)
    {
        return await _context.SupportedLanguages
            .FirstOrDefaultAsync(predicate);
    }

    public async Task<SupportedLanguage> AddAsync(SupportedLanguage entity)
    {
        return await CreateAsync(entity);
    }

    public async Task<bool> ExistsAsync(System.Linq.Expressions.Expression<Func<SupportedLanguage, bool>> predicate)
    {
        return await _context.SupportedLanguages
            .AnyAsync(predicate);
    }

    public async Task<int> CountAsync(System.Linq.Expressions.Expression<Func<SupportedLanguage, bool>>? predicate = null)
    {
        var query = _context.SupportedLanguages.AsQueryable();
        
        if (predicate != null)
        {
            query = query.Where(predicate);
        }
        
        return await query.CountAsync();
    }

    // Méthode utilitaire pour savoir si des traductions existent (simplifiée)
    public async Task<bool> HasTranslationsAsync(string code)
    {
        // On vérifie l'existence de traductions dans les tables de traduction qui possèdent un code langue
        var hasI18n = await _context.I18nTexts.AnyAsync(t => t.Locale == code);
        return hasI18n;
    }
}