using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Multilingual
{
    // DTOs pour les textes traduits
    public record I18nTextDto(
        Guid Id,
        string Key,
        string Locale,
        string Value,
        string? Category,
        string? Context,
        bool IsHtml,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record CreateI18nTextDto(
        [Required] string Key,
        [Required] string Locale,
        [Required] string Value,
        string? Category = null,
        string? Context = null,
        bool IsHtml = false
    );

    public record UpdateI18nTextDto(
        string? Value = null,
        string? Category = null,
        string? Context = null,
        bool? IsHtml = null
    );

    public record BulkCreateI18nTextDto(
        Dictionary<string, Dictionary<string, string>> Translations,
        string? Category = null,
        string? Context = null
    );

    // DTOs pour les demandes de traduction
    public record TranslationRequestDto(
        string Key,
        string SourceLocale,
        string TargetLocale,
        string? Context = null
    );

    public record BulkTranslationRequestDto(
        List<string> Keys,
        string SourceLocale,
        List<string> TargetLocales,
        string? Category = null,
        string? Context = null
    );

    // DTOs pour les réponses de traduction
    public record TranslationResponseDto(
        string Key,
        string Locale,
        string Value,
        bool IsTranslated,
        string? FallbackValue = null
    );

    public record BulkTranslationResponseDto(
        Dictionary<string, Dictionary<string, TranslationResponseDto>> Translations,
        List<string> MissingKeys,
        List<string> FailedTranslations
    );

    // DTOs pour les statistiques de traduction
    public record TranslationStatsDto(
        int TotalKeys,
        int TotalTranslations,
        Dictionary<string, int> TranslationsByLocale,
        Dictionary<string, int> TranslationsByCategory,
        Dictionary<string, int> TranslationsByContext
    );

    // DTOs pour les langues supportées
    public record SupportedLanguageDto(
        string Code,
        string Label,
        string NativeName,
        bool IsActive,
        bool IsDefault,
        string Direction,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record CreateSupportedLanguageDto(
        [Required] string Code,
        [Required] string Label,
        [Required] string NativeName,
        string? Direction = "ltr",
        bool? IsActive = true
    );

    public record UpdateSupportedLanguageDto(
        string? Label = null,
        string? NativeName = null,
        string? Direction = null,
        bool? IsActive = null
    );

    // DTOs pour l'export/import de traductions
    public record TranslationExportDto(
        string Format,
        List<string>? Locales = null,
        List<string>? Categories = null,
        bool IncludeEmpty = false
    );

    public record TranslationImportDto(
        string Format,
        string Content,
        string? Locale = null,
        string? Category = null,
        bool OverwriteExisting = false
    );

    public record TranslationExportResultDto(
        string FileName,
        string Content,
        int TranslationsCount,
        DateTime ExportedAt
    );

    public record TranslationImportResultDto(
        int ImportedCount,
        int UpdatedCount,
        int SkippedCount,
        List<string> Errors,
        DateTime ImportedAt
    );

    // DTOs pour la recherche et le filtrage
    public record TranslationSearchDto(
        string? Query = null,
        string? Locale = null,
        string? Category = null,
        string? Context = null,
        bool? IsHtml = null,
        DateTime? CreatedAfter = null,
        DateTime? CreatedBefore = null,
        int Page = 1,
        int PageSize = 20
    );

    public record TranslationSearchResultDto(
        List<I18nTextDto> Items,
        int TotalCount,
        int Page,
        int PageSize,
        bool HasNext
    );

    // DTOs pour la validation et l'analyse
    public record TranslationValidationDto(
        string Key,
        Dictionary<string, string> Translations,
        List<string> ValidationErrors,
        List<string> Warnings
    );

    public record TranslationAnalysisDto(
        string Key,
        Dictionary<string, int> TranslationLengths,
        Dictionary<string, List<string>> Variables,
        List<string> Inconsistencies
    );

    // DTOs pour la synchronisation
    public record TranslationSyncDto(
        string SourceLocale,
        string TargetLocale,
        List<string> MissingKeys,
        List<string> OutdatedKeys,
        DateTime LastSyncAt
    );

    public record TranslationSyncResultDto(
        int SyncedCount,
        int SkippedCount,
        List<string> Errors,
        DateTime SyncedAt
    );
}