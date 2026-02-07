using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Interface du repository pour les langues supportées
/// </summary>
public interface ISupportedLanguageRepository : IGenericRepository<SupportedLanguage>
{
    Task<SupportedLanguage?> GetByCodeAsync(string code);
    // Ancienne méthode utilisée par certains services (alias)
    Task<IEnumerable<SupportedLanguage>> GetActiveLanguagesAsync();
    // Alias attendu par le service (GetActiveAsync)
    Task<IEnumerable<SupportedLanguage>> GetActiveAsync();
    Task<SupportedLanguage?> GetDefaultLanguageAsync();
    Task<bool> ExistsByCodeAsync(string code);
    Task<IEnumerable<SupportedLanguage>> GetOrderedByPriorityAsync();
    Task<bool> SetDefaultLanguageAsync(string code);
    // Alias attendu par le service (SetDefaultAsync)
    Task<bool> SetDefaultAsync(string code);
    Task<int> GetActiveLanguagesCountAsync();
    // Méthodes supplémentaires nécessaires au service
    Task<bool> HasTranslationsAsync(string code);
    // Surcharge pour suppression via code (le service passe un string au lieu d'un Guid)
    Task<bool> DeleteAsync(string code);
    // Le service utilise CreateAsync (pas AddAsync)
    Task<SupportedLanguage> CreateAsync(SupportedLanguage entity);
}
