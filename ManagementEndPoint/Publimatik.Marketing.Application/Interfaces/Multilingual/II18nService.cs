using Publimatik.Marketing.Application.DTOs.Multilingual;

namespace Publimatik.Marketing.Application.Interfaces.Multilingual;

public interface II18nService
{
    // Récupération de traductions
    Task<string> GetTextAsync(string key, string locale, string? context = null, string fallbackLocale = "fr");
    Task<Dictionary<string, string>> GetTextsAsync(List<string> keys, string locale, string? context = null, string fallbackLocale = "fr");
    Task<Dictionary<string, string>> GetAllTextsAsync(string locale, string? context = null);
    
    // Gestion des traductions
    Task<Guid> CreateTextAsync(string key, string locale, string value, string? context = null, string? category = null, bool isHtml = false);
    Task CreateTextsAsync(string key, Dictionary<string, string> translations, string? context = null, string? category = null, bool isHtml = false);
    Task UpdateTextAsync(Guid id, string? value = null, string? context = null, string? category = null, bool? isHtml = null);
    Task DeleteTextAsync(Guid id);
    
    // Statistiques
    Task<TranslationStatsDto> GetStatsAsync();
    Task<Dictionary<string, double>> GetCompletionPercentageAsync();
    
    // Import/Export
    Task<Dictionary<string, Dictionary<string, string>>> ExportTranslationsAsync(string? context = null);
    Task ImportTranslationsAsync(Dictionary<string, Dictionary<string, string>> translations, bool overwriteExisting = false);
    
    // Cache management
    Task ClearCacheAsync();
    Task WarmupCacheAsync(string locale);
}

public interface ISupportedLanguageService
{
    Task<List<SupportedLanguageDto>> GetAllAsync();
    Task<List<SupportedLanguageDto>> GetActiveAsync();
    Task<SupportedLanguageDto?> GetByCodeAsync(string code);
    Task<SupportedLanguageDto> CreateAsync(CreateSupportedLanguageDto dto);
    Task<SupportedLanguageDto> UpdateAsync(string code, UpdateSupportedLanguageDto dto);
    Task DeleteAsync(string code);
    Task<SupportedLanguageDto> SetDefaultAsync(string code);
}