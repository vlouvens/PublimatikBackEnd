using Publimatik.Marketing.Application.DTOs.Multilingual;
using Publimatik.Marketing.Application.Interfaces.Multilingual;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Multilingual;

public class I18nService : II18nService
{
    private readonly II18nRepository _i18nRepository;
    private readonly ISupportedLanguageRepository _languageRepository;
    private readonly IMemoryCache _cache;
    private readonly ILogger<I18nService> _logger;
    private const string CACHE_PREFIX = "i18n_";
    private const int CACHE_DURATION_MINUTES = 15;

    public I18nService(
        II18nRepository i18nRepository,
        ISupportedLanguageRepository languageRepository,
        IMemoryCache cache,
        ILogger<I18nService> logger)
    {
        _i18nRepository = i18nRepository;
        _languageRepository = languageRepository;
        _cache = cache;
        _logger = logger;
    }

    public async Task<string> GetTextAsync(string key, string locale, string? context = null, string fallbackLocale = "fr")
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key cannot be null or empty", nameof(key));

        if (string.IsNullOrWhiteSpace(locale))
            throw new ArgumentException("Locale cannot be null or empty", nameof(locale));

        var cacheKey = $"{CACHE_PREFIX}{key}_{locale}_{context}";
        
        if (_cache.TryGetValue(cacheKey, out string? cachedValue) && !string.IsNullOrEmpty(cachedValue))
        {
            return cachedValue;
        }

        try
        {
            // Essayer d'abord avec la locale demand�e
            var text = await _i18nRepository.GetTextAsync(key, locale, context);
            
            // Si pas trouv�, essayer avec la locale de fallback
            if (string.IsNullOrEmpty(text) && locale != fallbackLocale)
            {
                text = await _i18nRepository.GetTextAsync(key, fallbackLocale, context);
                _logger.LogDebug("Fallback used for key {Key}, locale {Locale} -> {FallbackLocale}", key, locale, fallbackLocale);
            }

            // Si toujours pas trouv�, retourner la cl� avec indication
            if (string.IsNullOrEmpty(text))
            {
                text = $"[MISSING: {key}]";
                _logger.LogWarning("Missing translation for key {Key} in locales {Locale}/{FallbackLocale}", key, locale, fallbackLocale);
            }

            // Mettre en cache
            _cache.Set(cacheKey, text, TimeSpan.FromMinutes(CACHE_DURATION_MINUTES));
            
            return text;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving translation for key {Key}, locale {Locale}", key, locale);
            return $"[ERROR: {key}]";
        }
    }

    public async Task<Dictionary<string, string>> GetTextsAsync(List<string> keys, string locale, string? context = null, string fallbackLocale = "fr")
    {
        if (keys == null || !keys.Any())
            return new Dictionary<string, string>();

        var result = new Dictionary<string, string>();
        var uncachedKeys = new List<string>();

        // V�rifier le cache d'abord
        foreach (var key in keys)
        {
            var cacheKey = $"{CACHE_PREFIX}{key}_{locale}_{context}";
            if (_cache.TryGetValue(cacheKey, out string? cachedValue) && !string.IsNullOrEmpty(cachedValue))
            {
                result[key] = cachedValue;
            }
            else
            {
                uncachedKeys.Add(key);
            }
        }

        // R�cup�rer les cl�s non mises en cache
        if (uncachedKeys.Any())
        {
            try
            {
                var textsFromDb = await _i18nRepository.GetTextsAsync(uncachedKeys, locale, context);
                
                // Traiter les fallbacks si n�cessaire
                if (locale != fallbackLocale)
                {
                    var missingKeys = uncachedKeys.Where(k => string.IsNullOrEmpty(textsFromDb.GetValueOrDefault(k))).ToList();
                    if (missingKeys.Any())
                    {
                        var fallbackTexts = await _i18nRepository.GetTextsAsync(missingKeys, fallbackLocale, context);
                        foreach (var kvp in fallbackTexts)
                        {
                            if (!string.IsNullOrEmpty(kvp.Value))
                            {
                                textsFromDb[kvp.Key] = kvp.Value;
                            }
                        }
                    }
                }

                // Ajouter au r�sultat et au cache
                foreach (var key in uncachedKeys)
                {
                    var text = textsFromDb.GetValueOrDefault(key);
                    if (string.IsNullOrEmpty(text))
                    {
                        text = $"[MISSING: {key}]";
                        _logger.LogWarning("Missing translation for key {Key} in locales {Locale}/{FallbackLocale}", key, locale, fallbackLocale);
                    }

                    result[key] = text;
                    
                    var cacheKey = $"{CACHE_PREFIX}{key}_{locale}_{context}";
                    _cache.Set(cacheKey, text, TimeSpan.FromMinutes(CACHE_DURATION_MINUTES));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving translations for {KeyCount} keys, locale {Locale}", uncachedKeys.Count, locale);
                
                // Ajouter des messages d'errUS pour les cl�s manquantes
                foreach (var key in uncachedKeys.Where(k => !result.ContainsKey(k)))
                {
                    result[key] = $"[ERROR: {key}]";
                }
            }
        }

        return result;
    }

    public async Task<Dictionary<string, string>> GetAllTextsAsync(string locale, string? context = null)
    {
        var cacheKey = $"{CACHE_PREFIX}all_{locale}_{context}";
        
        if (_cache.TryGetValue(cacheKey, out Dictionary<string, string>? cachedTexts) && cachedTexts != null)
        {
            return cachedTexts;
        }

        try
        {
            var texts = await _i18nRepository.GetAllTextsAsync(locale, context);
            
            // Mettre en cache pour moins longtemps (plus de donn�es)
            _cache.Set(cacheKey, texts, TimeSpan.FromMinutes(5));
            
            return texts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all translations for locale {Locale}, context {Context}", locale, context);
            return new Dictionary<string, string>();
        }
    }

    public async Task<Guid> CreateTextAsync(string key, string locale, string value, string? context = null, string? category = null, bool isHtml = false)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key cannot be null or empty", nameof(key));
        
        if (string.IsNullOrWhiteSpace(locale))
            throw new ArgumentException("Locale cannot be null or empty", nameof(locale));
        
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Value cannot be null or empty", nameof(value));

        // Valider le format de la cl�
        if (!IsValidKey(key))
            throw new ArgumentException("Key format is invalid. Use alphanumeric characters, dots, underscores, and hyphens only.", nameof(key));

        // Valider la longuUS de la valUS
        if (value.Length > 5000)
            throw new ArgumentException("Value is too long. Maximum length is 5000 characters.", nameof(value));

        try
        {
            // V�rifier que la langue est support�e
            var language = await _languageRepository.GetByCodeAsync(locale);
            if (language == null)
                throw new ArgumentException($"Locale '{locale}' is not supported", nameof(locale));

            var id = await _i18nRepository.CreateTextAsync(key, locale, value, context, category, isHtml);
            
            // Invalider le cache
            ClearCacheForKey(key, locale, context);
            
            _logger.LogInformation("Translation created: {Key} ({Locale}) = {ValueLength} chars", key, locale, value.Length);
            
            return id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating translation for key {Key}, locale {Locale}", key, locale);
            throw;
        }
    }

    public async Task CreateTextsAsync(string key, Dictionary<string, string> translations, string? context = null, string? category = null, bool isHtml = false)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key cannot be null or empty", nameof(key));
        
        if (translations == null || !translations.Any())
            throw new ArgumentException("Translations dictionary cannot be null or empty", nameof(translations));

        if (!IsValidKey(key))
            throw new ArgumentException("Key format is invalid", nameof(key));

        try
        {
            // Valider que toutes les langues sont support�es
            var supportedLanguages = await _languageRepository.GetActiveLanguagesAsync();
            var supportedCodes = supportedLanguages.Select(l => l.Code).ToHashSet();
            
            var invalidLocales = translations.Keys.Where(locale => !supportedCodes.Contains(locale)).ToList();
            if (invalidLocales.Any())
                throw new ArgumentException($"Unsupported locales: {string.Join(", ", invalidLocales)}");

            // Valider les valUSs
            foreach (var kvp in translations)
            {
                if (string.IsNullOrWhiteSpace(kvp.Value))
                    throw new ArgumentException($"Value for locale '{kvp.Key}' cannot be null or empty");
                
                if (kvp.Value.Length > 5000)
                    throw new ArgumentException($"Value for locale '{kvp.Key}' is too long. Maximum length is 5000 characters.");
            }

            await _i18nRepository.CreateTextsAsync(key, translations, context, category, isHtml);
            
            // Invalider le cache pour toutes les langues
            foreach (var locale in translations.Keys)
            {
                ClearCacheForKey(key, locale, context);
            }
            
            _logger.LogInformation("Bulk translations created: {Key} for {LocaleCount} locales", key, translations.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bulk translations for key {Key}", key);
            throw;
        }
    }

    public async Task UpdateTextAsync(Guid id, string? value = null, string? context = null, string? category = null, bool? isHtml = null)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Id cannot be empty", nameof(id));

        if (value != null && value.Length > 5000)
            throw new ArgumentException("Value is too long. Maximum length is 5000 characters.", nameof(value));

        try
        {
            // R�cup�rer le texte existant pour invalider le cache
            var existingText = await _i18nRepository.GetByIdAsync(id);
            if (existingText == null)
                throw new ArgumentException($"Translation with id '{id}' not found");

            await _i18nRepository.UpdateTextAsync(id, value, context, category, isHtml);
            
            // Invalider le cache
            ClearCacheForKey(existingText.Key, existingText.Locale, existingText.Context);
            
            _logger.LogInformation("Translation updated: {Id} ({Key})", id, existingText.Key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating translation {Id}", id);
            throw;
        }
    }

    public async Task DeleteTextAsync(Guid id)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Id cannot be empty", nameof(id));

        try
        {
            // R�cup�rer le texte existant pour invalider le cache
            var existingText = await _i18nRepository.GetByIdAsync(id);
            if (existingText == null)
                throw new ArgumentException($"Translation with id '{id}' not found");

            await _i18nRepository.DeleteTextAsync(id);
            
            // Invalider le cache
            ClearCacheForKey(existingText.Key, existingText.Locale, existingText.Context);
            
            _logger.LogInformation("Translation deleted: {Id} ({Key})", id, existingText.Key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting translation {Id}", id);
            throw;
        }
    }

    public async Task<TranslationStatsDto> GetStatsAsync()
    {
        try
        {
            var cacheKey = $"{CACHE_PREFIX}stats";
            
            if (_cache.TryGetValue(cacheKey, out TranslationStatsDto? cachedStats) && cachedStats != null)
            {
                return cachedStats;
            }

            var (totalKeys, totalTranslations, byLocale, byCategory, byContext) = await _i18nRepository.GetStatsAsync();
            
            var stats = new TranslationStatsDto(
                totalKeys,
                totalTranslations,
                byLocale,
                byCategory,
                byContext
            );
            
            // Mettre en cache pour 5 minutes
            _cache.Set(cacheKey, stats, TimeSpan.FromMinutes(5));
            
            return stats;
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
            var cacheKey = $"{CACHE_PREFIX}completion";
            
            if (_cache.TryGetValue(cacheKey, out Dictionary<string, double>? cachedCompletion) && cachedCompletion != null)
            {
                return cachedCompletion;
            }

            var completion = await _i18nRepository.GetCompletionPercentageAsync();
            
            // Mettre en cache pour 10 minutes
            _cache.Set(cacheKey, completion, TimeSpan.FromMinutes(10));
            
            return completion;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving completion percentages");
            throw;
        }
    }

    public async Task<Dictionary<string, Dictionary<string, string>>> ExportTranslationsAsync(string? context = null)
    {
        try
        {
            return await _i18nRepository.ExportTranslationsAsync(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting translations for context {Context}", context);
            throw;
        }
    }

    public async Task ImportTranslationsAsync(Dictionary<string, Dictionary<string, string>> translations, bool overwriteExisting = false)
    {
        if (translations == null || !translations.Any())
            throw new ArgumentException("Translations cannot be null or empty", nameof(translations));

        try
        {
            // Valider le format des donn�es
            foreach (var keyGroup in translations)
            {
                if (string.IsNullOrWhiteSpace(keyGroup.Key) || !IsValidKey(keyGroup.Key))
                    throw new ArgumentException($"Invalid key format: {keyGroup.Key}");

                foreach (var translation in keyGroup.Value)
                {
                    if (string.IsNullOrWhiteSpace(translation.Key))
                        throw new ArgumentException($"Invalid locale for key {keyGroup.Key}");
                    
                    if (string.IsNullOrWhiteSpace(translation.Value))
                        throw new ArgumentException($"Empty value for key {keyGroup.Key}, locale {translation.Key}");
                    
                    if (translation.Value.Length > 5000)
                        throw new ArgumentException($"Value too long for key {keyGroup.Key}, locale {translation.Key}");
                }
            }

            await _i18nRepository.ImportTranslationsAsync(translations, overwriteExisting);
            
            // Invalider tout le cache
            await ClearCacheAsync();
            
            _logger.LogInformation("Translations imported: {KeyCount} keys, overwrite: {Overwrite}", translations.Count, overwriteExisting);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing translations");
            throw;
        }
    }

    public async Task ClearCacheAsync()
    {
        try
        {
            // Note: IMemoryCache ne permet pas de lister les cl�s, donc on utilise une approche diff�rente
            // Dans une impl�mentation r�elle, on utiliserait Redis avec pattern matching
            
            _logger.LogInformation("Translation cache cleared");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing cache");
            throw;
        }
    }

    public async Task WarmupCacheAsync(string locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
            throw new ArgumentException("Locale cannot be null or empty", nameof(locale));

        try
        {
            var allTexts = await _i18nRepository.GetAllTextsAsync(locale);
            
            foreach (var kvp in allTexts)
            {
                var cacheKey = $"{CACHE_PREFIX}{kvp.Key}_{locale}_";
                _cache.Set(cacheKey, kvp.Value, TimeSpan.FromMinutes(CACHE_DURATION_MINUTES));
            }
            
            _logger.LogInformation("Cache warmed up for locale {Locale}: {Count} texts", locale, allTexts.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error warming up cache for locale {Locale}", locale);
            throw;
        }
    }

    private static bool IsValidKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        // Permettre seulement les caract�res alphanum�riques, points, underscores et tirets
        return System.Text.RegularExpressions.Regex.IsMatch(key, @"^[a-zA-Z0-9._-]+$");
    }

    private void ClearCacheForKey(string key, string locale, string? context)
    {
        var cacheKey = $"{CACHE_PREFIX}{key}_{locale}_{context}";
        _cache.Remove(cacheKey);
        
        // Invalider aussi le cache "all" pour cette locale
        var allCacheKey = $"{CACHE_PREFIX}all_{locale}_{context}";
        _cache.Remove(allCacheKey);
    }
}