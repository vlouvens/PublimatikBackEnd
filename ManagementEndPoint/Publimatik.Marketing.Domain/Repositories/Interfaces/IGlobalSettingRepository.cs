using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des paramètres globaux
/// </summary>
public interface IGlobalSettingRepository : IGenericRepository<GlobalSetting>
{
    /// <summary>
    /// Récupère un paramètre par sa clé
    /// </summary>
    Task<GlobalSetting?> GetByKeyAsync(string key);
    
    /// <summary>
    /// Récupère tous les paramètres d'un type donné
    /// </summary>
    Task<IEnumerable<GlobalSetting>> GetByTypeAsync(string type);
    
    /// <summary>
    /// Met à jour la valUS d'un paramètre
    /// </summary>
    Task<bool> UpdateSettingAsync(string key, string value);
    
    /// <summary>
    /// Crée ou met à jour un paramètre
    /// </summary>
    Task<GlobalSetting> UpsertSettingAsync(string key, string value, string description, string type = "String");
    
    /// <summary>
    /// Récupère tous les paramètres sous forme de dictionnaire
    /// </summary>
    Task<Dictionary<string, string>> GetAllAsKeyValueAsync();
    
    /// <summary>
    /// Supprime un paramètre par sa clé
    /// </summary>
    Task<bool> DeleteByKeyAsync(string key);
    
    /// <summary>
    /// Vérifie si un paramètre existe
    /// </summary>
    Task<bool> ExistsByKeyAsync(string key);
}