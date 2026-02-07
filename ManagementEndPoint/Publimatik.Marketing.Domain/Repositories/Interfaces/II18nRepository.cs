using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface II18nRepository
{
    // Recuperation de traductions
    Task<string?> GetTextAsync(string key, string locale, string? context = null);
    Task<Dictionary<string, string>> GetTextsAsync(List<string> keys, string locale, string? context = null);
    Task<Dictionary<string, string>> GetAllTextsAsync(string locale, string? context = null);
    Task<I18nText?> GetByIdAsync(Guid id);
    
    // Gestion des traductions
    Task<Guid> CreateTextAsync(string key, string locale, string value, string? context = null, string? category = null, bool isHtml = false);
    Task CreateTextsAsync(string key, Dictionary<string, string> translations, string? context = null, string? category = null, bool isHtml = false);
    Task UpdateTextAsync(Guid id, string? value = null, string? context = null, string? category = null, bool? isHtml = null);
    Task DeleteTextAsync(Guid id);
    
    // Statistiques - utiliser types primitifs au lieu de DTOs 
    Task<(int TotalKeys, int TotalTranslations, Dictionary<string, int> ByLocale, Dictionary<string, int> ByCategory, Dictionary<string, int> ByContext)> GetStatsAsync();
    Task<Dictionary<string, double>> GetCompletionPercentageAsync();
    
    // Import/Export
    Task<Dictionary<string, Dictionary<string, string>>> ExportTranslationsAsync(string? context = null);
    Task ImportTranslationsAsync(Dictionary<string, Dictionary<string, string>> translations, bool overwriteExisting = false);
    
    // Recherche et filtrage
    Task<List<I18nText>> SearchAsync(string query, string? locale = null, string? context = null, int page = 1, int pageSize = 50);
    Task<List<string>> GetMissingKeysAsync(string locale, string? context = null);
}