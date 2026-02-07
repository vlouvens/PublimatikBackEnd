using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation du repository pour les paramètres globaux
/// </summary>
public class GlobalSettingRepository : GenericRepository<GlobalSetting>, IGlobalSettingRepository
{
    public GlobalSettingRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<GlobalSetting?> GetByKeyAsync(string key)
    {
        return await _context.GlobalSettings
            .FirstOrDefaultAsync(gs => gs.Key == key);
    }

    public async Task<IEnumerable<GlobalSetting>> GetByTypeAsync(string type)
    {
        return await _context.GlobalSettings
            .Where(gs => gs.Type == type)
            .OrderBy(gs => gs.Key)
            .ToListAsync();
    }

    public async Task<bool> UpdateSettingAsync(string key, string value)
    {
        var setting = await GetByKeyAsync(key);
        if (setting == null)
            return false;

        setting.Value = value;
        setting.UpdatedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<GlobalSetting> UpsertSettingAsync(string key, string value, string description, string type = "String")
    {
        var existing = await GetByKeyAsync(key);
        
        if (existing != null)
        {
            existing.Value = value;
            existing.Description = description;
            existing.Type = type;
            existing.UpdatedAt = DateTime.UtcNow;
            return existing;
        }

        var newSetting = new GlobalSetting
        {
            Id = Guid.NewGuid(),
            Key = key,
            Value = value,
            Description = description,
            Type = type,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _context.GlobalSettings.AddAsync(newSetting);
        await _context.SaveChangesAsync();
        
        return newSetting;
    }

    public async Task<Dictionary<string, string>> GetAllAsKeyValueAsync()
    {
        return await _context.GlobalSettings
            .ToDictionaryAsync(gs => gs.Key, gs => gs.Value);
    }

    public async Task<bool> DeleteByKeyAsync(string key)
    {
        var setting = await GetByKeyAsync(key);
        if (setting == null)
            return false;

        _context.GlobalSettings.Remove(setting);
        await _context.SaveChangesAsync();
        
        return true;
    }

    public async Task<bool> ExistsByKeyAsync(string key)
    {
        return await _context.GlobalSettings
            .AnyAsync(gs => gs.Key == key);
    }
}