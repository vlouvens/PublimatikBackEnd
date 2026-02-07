using Publimatik.Marketing.Application.DTOs.Multilingual;
using Publimatik.Marketing.Application.Interfaces.Multilingual;
using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Multilingual;

public class SupportedLanguageService : ISupportedLanguageService
{
    private readonly ISupportedLanguageRepository _languageRepository;
    private readonly ILogger<SupportedLanguageService> _logger;

    public SupportedLanguageService(
        ISupportedLanguageRepository languageRepository,
        ILogger<SupportedLanguageService> logger)
    {
        _languageRepository = languageRepository;
        _logger = logger;
    }

    public async Task<List<SupportedLanguageDto>> GetAllAsync()
    {
        try
        {
            var languages = await _languageRepository.GetAllAsync();
            return languages.Select(MapToDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all supported languages");
            throw;
        }
    }

    public async Task<List<SupportedLanguageDto>> GetActiveAsync()
    {
        try
        {
            var languages = await _languageRepository.GetActiveAsync();
            return languages.Select(MapToDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active supported languages");
            throw;
        }
    }

    public async Task<SupportedLanguageDto?> GetByCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be null or empty", nameof(code));

        try
        {
            var language = await _languageRepository.GetByCodeAsync(code.ToLowerInvariant());
            return language != null ? MapToDto(language) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving language by code {Code}", code);
            throw;
        }
    }

    public async Task<SupportedLanguageDto> CreateAsync(CreateSupportedLanguageDto dto)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        // Validation
        ValidateLanguageCode(dto.Code);
        ValidateLanguageData(dto.Label, dto.NativeName);

        try
        {
            // V�rifier que le code n'existe pas d�j�
            var existing = await _languageRepository.GetByCodeAsync(dto.Code.ToLowerInvariant());
            if (existing != null)
                throw new InvalidOperationException($"Language with code '{dto.Code}' already exists");

            var language = new Domain.Entities.SupportedLanguage
            {
                Code = dto.Code.ToLowerInvariant(),
                Label = dto.Label.Trim(),
                NativeName = dto.NativeName.Trim(),
                IsActive = dto.IsActive ?? true,
                IsDefault = false, // Ne peut pas �tre d�faut � la cr�ation
                Direction = dto.Direction?.ToLowerInvariant() ?? "ltr",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var created = await _languageRepository.CreateAsync(language);
            
            _logger.LogInformation("Language created: {Code} - {Label}", created.Code, created.Label);
            
            return MapToDto(created);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating language {Code}", dto.Code);
            throw;
        }
    }

    public async Task<SupportedLanguageDto> UpdateAsync(string code, UpdateSupportedLanguageDto dto)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be null or empty", nameof(code));
        
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        try
        {
            var existing = await _languageRepository.GetByCodeAsync(code.ToLowerInvariant());
            if (existing == null)
                throw new ArgumentException($"Language with code '{code}' not found");

            // Validation des donn�es si elles sont fournies
            if (dto.Label != null)
            {
                ValidateLanguageData(dto.Label, existing.NativeName);
                existing.Label = dto.Label.Trim();
            }

            if (dto.NativeName != null)
            {
                ValidateLanguageData(existing.Label, dto.NativeName);
                existing.NativeName = dto.NativeName.Trim();
            }

            if (dto.IsActive.HasValue)
            {
                // Si on d�sactive la langue par d�faut, emp�cher l'op�ration
                if (!dto.IsActive.Value && existing.IsDefault)
                    throw new InvalidOperationException("Cannot deactivate the default language");

                existing.IsActive = dto.IsActive.Value;
            }

            if (dto.Direction != null)
            {
                var direction = dto.Direction.ToLowerInvariant();
                if (direction != "ltr" && direction != "rtl")
                    throw new ArgumentException("Direction must be 'ltr' or 'rtl'");                
                existing.Direction = direction;
            }

            existing.UpdatedAt = DateTime.UtcNow;

            var updated = await _languageRepository.UpdateAsync(existing);
            
            _logger.LogInformation("Language updated: {Code}", code);
            
            return MapToDto(updated);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating language {Code}", code);
            throw;
        }
    }

    public async Task DeleteAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be null or empty", nameof(code));

        try
        {
            var existing = await _languageRepository.GetByCodeAsync(code.ToLowerInvariant());
            if (existing == null)
                throw new ArgumentException($"Language with code '{code}' not found");

            // Emp�cher la suppression de la langue par d�faut
            if (existing.IsDefault)
                throw new InvalidOperationException("Cannot delete the default language");

            // V�rifier s'il y a des traductions existantes
            var hasTranslations = await _languageRepository.HasTranslationsAsync(code);
            if (hasTranslations)
                throw new InvalidOperationException($"Cannot delete language '{code}' because it has existing translations");

            await _languageRepository.DeleteAsync(code.ToLowerInvariant());
            
            _logger.LogInformation("Language deleted: {Code}", code);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting language {Code}", code);
            throw;
        }
    }

    public async Task<SupportedLanguageDto> SetDefaultAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be null or empty", nameof(code));

        try
        {
            var language = await _languageRepository.GetByCodeAsync(code.ToLowerInvariant());
            if (language == null)
                throw new ArgumentException($"Language with code '{code}' not found");

            if (!language.IsActive)
                throw new InvalidOperationException($"Cannot set inactive language '{code}' as default");

            if (language.IsDefault)
                return MapToDto(language); // D�j� par d�faut

            // Commencer une transaction pour changer la langue par d�faut
            await _languageRepository.SetDefaultAsync(code.ToLowerInvariant());
            
            // R�cup�rer la langue mise � jour
            var updated = await _languageRepository.GetByCodeAsync(code.ToLowerInvariant());
            
            _logger.LogInformation("Default language changed to: {Code}", code);
            
            return MapToDto(updated!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting default language {Code}", code);
            throw;
        }
    }

    private static void ValidateLanguageCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Language code cannot be null or empty");

        if (code.Length < 2 || code.Length > 5)
            throw new ArgumentException("Language code must be between 2 and 5 characters");

        if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[a-zA-Z]{2}(-[a-zA-Z]{2})?$"))
            throw new ArgumentException("Language code format is invalid. Use format like 'en', 'fr', 'en-US', etc.");
    }

    private static void ValidateLanguageData(string label, string nativeName)
    {
        if (string.IsNullOrWhiteSpace(label))
            throw new ArgumentException("Language label cannot be null or empty");

        if (string.IsNullOrWhiteSpace(nativeName))
            throw new ArgumentException("Native name cannot be null or empty");

        if (label.Length > 100)
            throw new ArgumentException("Language label is too long (max 100 characters)");

        if (nativeName.Length > 100)
            throw new ArgumentException("Native name is too long (max 100 characters)");
    }

    private static SupportedLanguageDto MapToDto(Domain.Entities.SupportedLanguage language)
    {
        return new SupportedLanguageDto(
            language.Code,
            language.Label,
            language.NativeName,
            language.IsActive,
            language.IsDefault,
            language.Direction,
            language.CreatedAt,
            language.UpdatedAt ?? language.CreatedAt
        );
    }
}