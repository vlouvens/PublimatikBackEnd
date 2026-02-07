using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

public class I18nRepository : II18nRepository
{
    private readonly PublimatikDbContext _context;
    private readonly ILogger<I18nRepository> _logger;

    public I18nRepository(PublimatikDbContext context, ILogger<I18nRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<string?> GetTextAsync(string key, string locale, string? context = null)
    {
        try
        {
            var query = _context.I18nTexts
                .Where(t => t.Key == key && t.Locale == locale);

            if (context != null)
                query = query.Where(t => t.Context == context);
            else
                query = query.Where(t => t.Context == null || t.Context == "");

            var text = await query.FirstOrDefaultAsync();
            return text?.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving text for key {Key}, locale {Locale}", key, locale);
            throw;
        }
    }

    public async Task<Dictionary<string, string>> GetTextsAsync(List<string> keys, string locale, string? context = null)
    {
        try
        {
            var query = _context.I18nTexts
                .Where(t => keys.Contains(t.Key) && t.Locale == locale);

            if (context != null)
                query = query.Where(t => t.Context == context);
            else
                query = query.Where(t => t.Context == null || t.Context == "");

            var texts = await query.ToListAsync();
            return texts.ToDictionary(t => t.Key, t => t.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving texts for {KeyCount} keys, locale {Locale}", keys.Count, locale);
            throw;
        }
    }

    public async Task<Dictionary<string, string>> GetAllTextsAsync(string locale, string? context = null)
    {
        try
        {
            var query = _context.I18nTexts.Where(t => t.Locale == locale);

            if (context != null)
                query = query.Where(t => t.Context == context);

            var texts = await query.ToListAsync();
            return texts.ToDictionary(t => t.Key, t => t.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all texts for locale {Locale}, context {Context}", locale, context);
            throw;
        }
    }

    public async Task<I18nText?> GetByIdAsync(Guid id)
    {
        try
        {
            return await _context.I18nTexts.FindAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving text by id {Id}", id);
            throw;
        }
    }

    public async Task<Guid> CreateTextAsync(string key, string locale, string value, string? context = null, string? category = null, bool isHtml = false)
    {
        try
        {
            // Vérifier si le texte existe déjà
            var existing = await _context.I18nTexts
                .Where(t => t.Key == key && t.Locale == locale)
                .Where(t => (context == null && (t.Context == null || t.Context == "")) || t.Context == context)
                .FirstOrDefaultAsync();

            if (existing != null)
                throw new InvalidOperationException($"Translation already exists for key '{key}', locale '{locale}'");

            var text = new I18nText
            {
                Id = Guid.NewGuid(),
                Key = key,
                Locale = locale,
                Value = value,
                Context = context,
                Category = category,
                IsHtml = isHtml,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.I18nTexts.Add(text);
            await _context.SaveChangesAsync();

            return text.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating text for key {Key}, locale {Locale}", key, locale);
            throw;
        }
    }

    public async Task CreateTextsAsync(string key, Dictionary<string, string> translations, string? context = null, string? category = null, bool isHtml = false)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        
        try
        {
            // Vérifier si des traductions existent déjà
            var existingQuery = _context.I18nTexts.Where(t => t.Key == key);
            if (context != null)
                existingQuery = existingQuery.Where(t => t.Context == context);
            else
                existingQuery = existingQuery.Where(t => t.Context == null || t.Context == "");

            var existing = await existingQuery.ToListAsync();
            var existingLocales = existing.Select(t => t.Locale).ToHashSet();

            var conflictingLocales = translations.Keys.Where(locale => existingLocales.Contains(locale)).ToList();
            if (conflictingLocales.Any())
                throw new InvalidOperationException($"Translations already exist for key '{key}' in locales: {string.Join(", ", conflictingLocales)}");

            var now = DateTime.UtcNow;
            var textsToAdd = translations.Select(kvp => new I18nText
            {
                Id = Guid.NewGuid(),
                Key = key,
                Locale = kvp.Key,
                Value = kvp.Value,
                Context = context,
                Category = category,
                IsHtml = isHtml,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList();

            _context.I18nTexts.AddRange(textsToAdd);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error creating bulk texts for key {Key}", key);
            throw;
        }
    }

    public async Task UpdateTextAsync(Guid id, string? value = null, string? context = null, string? category = null, bool? isHtml = null)
    {
        try
        {
            var text = await _context.I18nTexts.FindAsync(id);
            if (text == null)
                throw new ArgumentException($"Text with id '{id}' not found");

            if (value != null) text.Value = value;
            if (context != null) text.Context = context;
            if (category != null) text.Category = category;
            if (isHtml.HasValue) text.IsHtml = isHtml.Value;
            
            text.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating text {Id}", id);
            throw;
        }
    }

    public async Task DeleteTextAsync(Guid id)
    {
        try
        {
            var text = await _context.I18nTexts.FindAsync(id);
            if (text == null)
                throw new ArgumentException($"Text with id '{id}' not found");

            _context.I18nTexts.Remove(text);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting text {Id}", id);
            throw;
        }
    }

    public async Task<(int TotalKeys, int TotalTranslations, Dictionary<string, int> ByLocale, Dictionary<string, int> ByCategory, Dictionary<string, int> ByContext)> GetStatsAsync()
    {
        try
        {
            var totalKeys = await _context.I18nTexts
                .Select(t => t.Key)
                .Distinct()
                .CountAsync();

            var totalTranslations = await _context.I18nTexts.CountAsync();

            var languageCounts = await _context.I18nTexts
                .GroupBy(t => t.Locale)
                .Select(g => new { Locale = g.Key, Count = g.Count() })
                .ToListAsync();

            var categoryCounts = await _context.I18nTexts
                .Where(t => !string.IsNullOrEmpty(t.Category))
                .GroupBy(t => t.Category!)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .ToListAsync();

            var contextCounts = await _context.I18nTexts
                .Where(t => !string.IsNullOrEmpty(t.Context))
                .GroupBy(t => t.Context!)
                .Select(g => new { Context = g.Key, Count = g.Count() })
                .ToListAsync();

            return (
                totalKeys,
                totalTranslations,
                languageCounts.ToDictionary(x => x.Locale, x => x.Count),
                categoryCounts.ToDictionary(x => x.Category, x => x.Count),
                contextCounts.ToDictionary(x => x.Context, x => x.Count)
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving translation statistics");
            throw;
        }
    }

    public async Task<Dictionary<string, double>> GetCompletionPercentageAsync()
    {
        try
        {
            var totalKeys = await _context.I18nTexts
                .Select(t => t.Key)
                .Distinct()
                .CountAsync();

            if (totalKeys == 0)
                return new Dictionary<string, double>();

            var languageCounts = await _context.I18nTexts
                .GroupBy(t => t.Locale)
                .Select(g => new { Locale = g.Key, Count = g.Count() })
                .ToListAsync();

            return languageCounts.ToDictionary(
                x => x.Locale,
                x => Math.Round((double)x.Count / totalKeys * 100, 2)
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating completion percentages");
            throw;
        }
    }

    public async Task<Dictionary<string, Dictionary<string, string>>> ExportTranslationsAsync(string? context = null)
    {
        try
        {
            var query = _context.I18nTexts.AsQueryable();

            if (context != null)
                query = query.Where(t => t.Context == context);

            var translations = await query.ToListAsync();

            var result = new Dictionary<string, Dictionary<string, string>>();

            foreach (var group in translations.GroupBy(t => t.Key))
            {
                result[group.Key] = group.ToDictionary(t => t.Locale, t => t.Value);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting translations for context {Context}", context);
            throw;
        }
    }

    public async Task ImportTranslationsAsync(Dictionary<string, Dictionary<string, string>> translations, bool overwriteExisting = false)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var now = DateTime.UtcNow;
            var imported = 0;
            var skipped = 0;
            var updated = 0;

            foreach (var keyGroup in translations)
            {
                foreach (var translation in keyGroup.Value)
                {
                    var existing = await _context.I18nTexts
                        .Where(t => t.Key == keyGroup.Key && t.Locale == translation.Key)
                        .FirstOrDefaultAsync();

                    if (existing != null)
                    {
                        if (overwriteExisting)
                        {
                            existing.Value = translation.Value;
                            existing.UpdatedAt = now;
                            updated++;
                        }
                        else
                        {
                            skipped++;
                        }
                    }
                    else
                    {
                        var newText = new I18nText
                        {
                            Id = Guid.NewGuid(),
                            Key = keyGroup.Key,
                            Locale = translation.Key,
                            Value = translation.Value,
                            Context = null,
                            Category = "imported",
                            IsHtml = false,
                            CreatedAt = now,
                            UpdatedAt = now
                        };

                        _context.I18nTexts.Add(newText);
                        imported++;
                    }
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Import completed: {Imported} imported, {Updated} updated, {Skipped} skipped", imported, updated, skipped);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error importing translations");
            throw;
        }
    }

    public async Task<List<I18nText>> SearchAsync(string query, string? locale = null, string? context = null, int page = 1, int pageSize = 50)
    {
        try
        {
            var queryable = _context.I18nTexts.AsQueryable();

            if (!string.IsNullOrWhiteSpace(query))
            {
                queryable = queryable.Where(t => 
                    EF.Functions.ILike(t.Key, $"%{query}%") || 
                    EF.Functions.ILike(t.Value, $"%{query}%"));
            }

            if (!string.IsNullOrWhiteSpace(locale))
                queryable = queryable.Where(t => t.Locale == locale);

            if (context != null)
                queryable = queryable.Where(t => t.Context == context);

            return await queryable
                .OrderBy(t => t.Key)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching translations with query {Query}", query);
            throw;
        }
    }

    public async Task<List<string>> GetMissingKeysAsync(string locale, string? context = null)
    {
        try
        {
            var allKeysQuery = _context.I18nTexts.Select(t => t.Key).Distinct();
            
            var existingKeysQuery = _context.I18nTexts
                .Where(t => t.Locale == locale);

            if (context != null)
                existingKeysQuery = existingKeysQuery.Where(t => t.Context == context);

            var existingKeys = existingKeysQuery.Select(t => t.Key).Distinct();

            return await allKeysQuery
                .Where(key => !existingKeys.Contains(key))
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving missing keys for locale {Locale}", locale);
            throw;
        }
    }
}