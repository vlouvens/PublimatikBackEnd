using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Repository pour la gestion des rapports
/// </summary>
public interface IReportRepository : IGenericRepository<Report>
{
    /// <summary>
    /// Récupère les rapports par utilisateur
    /// </summary>
    Task<IEnumerable<Report>> GetByUserIdAsync(Guid userId);
    
    /// <summary>
    /// Récupère les rapports par type
    /// </summary>
    Task<IEnumerable<Report>> GetByTypeAsync(string type, Guid? userId = null);
    
    /// <summary>
    /// Récupère les rapports par statut
    /// </summary>
    Task<IEnumerable<Report>> GetByStatusAsync(string status);
    
    /// <summary>
    /// Met à jour le statut d'un rapport
    /// </summary>
    Task<bool> UpdateReportStatusAsync(Guid reportId, string status, string? errorMessage = null);
    
    /// <summary>
    /// Marque un rapport comme terminé
    /// </summary>
    Task<bool> CompleteReportAsync(Guid reportId, string? reportData, string? filePath, long? fileSizeBytes);
    
    /// <summary>
    /// Supprime les rapports expirés
    /// </summary>
    Task<int> DeleteExpiredReportsAsync();
    
    /// <summary>
    /// Récupère les statistiques de génération de rapports
    /// </summary>
    Task<Dictionary<string, object>> GetReportStatisticsAsync(Guid? userId = null);
    
    /// <summary>
    /// Supprime les anciens rapports et leurs fichiers
    /// </summary>
    Task<int> DeleteOldReportsAsync(DateTime cutoffDate);
}