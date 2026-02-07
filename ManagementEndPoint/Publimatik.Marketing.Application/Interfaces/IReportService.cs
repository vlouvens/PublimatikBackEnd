using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Reports;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// ?? Interface du service de generation de rapports
/// </summary>
public interface IReportService
{
    /// <summary>
    /// ?? Recuperer tous les rapports d'un utilisatUS
    /// </summary>
    Task<List<ReportDto>> GetReportsAsync(Guid userId, ReportFilterDto? filter = null);

    /// <summary>
    /// ?? Recuperer un rapport par ID
    /// </summary>
    Task<ReportDto?> GetReportAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ? Creer un nouveau rapport
    /// </summary>
    Task<ReportDto> CreateReportAsync(Guid userId, CreateReportDto createDto);

    /// <summary>
    /// ?? Mettre e jour un rapport
    /// </summary>
    Task<ReportDto> UpdateReportAsync(Guid reportId, Guid userId, UpdateReportDto updateDto);

    /// <summary>
    /// ??? Supprimer un rapport
    /// </summary>
    Task<bool> DeleteReportAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ?? Recuperer les types de rapports disponibles
    /// </summary>
    Task<List<ReportTypeDto>> GetAvailableReportTypesAsync();

    /// <summary>
    /// ?? Recuperer un type de rapport specifique
    /// </summary>
    Task<ReportTypeDto?> GetReportTypeAsync(string reportType);

    /// <summary>
    /// ?? Generer un rapport
    /// </summary>
    Task<ReportDto> GenerateReportAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ?? Telecharger un rapport genere
    /// </summary>
    Task<(byte[] data, string fileName, string contentType)?> DownloadReportAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ?? Rapport de performance
    /// </summary>
    Task<PerformanceReportDto> GeneratePerformanceReportAsync(Guid userId, DateTime startDate, DateTime endDate, Dictionary<string, object>? parameters = null);

    /// <summary>
    /// ?? Rapport ROI et conversion
    /// </summary>
    Task<ROIReportDto> GenerateROIReportAsync(Guid userId, DateTime startDate, DateTime endDate, Dictionary<string, object>? parameters = null);

    /// <summary>
    /// ?? Rapport d'audience
    /// </summary>
    Task<AudienceReportDto> GenerateAudienceReportAsync(Guid userId, DateTime startDate, DateTime endDate, Dictionary<string, object>? parameters = null);

    /// <summary>
    /// ?? Statistiques des rapports
    /// </summary>
    Task<ReportStatsDto> GetReportStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Recuperer les modeles de rapports
    /// </summary>
    Task<List<ReportTemplateDto>> GetReportTemplatesAsync(Guid userId = default, bool includePublic = true);

    /// <summary>
    /// ? Creer un modele de rapport
    /// </summary>
    Task<ReportTemplateDto> CreateReportTemplateAsync(Guid userId, ReportTemplateDto templateDto);

    /// <summary>
    /// ?? Creer un rapport e partir d'un modele
    /// </summary>
    Task<ReportDto> CreateReportFromTemplateAsync(Guid userId, Guid templateId, string name, DateTime startDate, DateTime endDate, Dictionary<string, object>? parameters = null);

    /// <summary>
    /// ? Planifier un rapport
    /// </summary>
    Task<ReportScheduleDto> ScheduleReportAsync(Guid reportId, Guid userId, ReportScheduleDto scheduleDto);

    /// <summary>
    /// ? Recuperer les planifications de rapports
    /// </summary>
    Task<List<ReportScheduleDto>> GetScheduledReportsAsync(Guid userId);

    /// <summary>
    /// ? Mettre e jour une planification
    /// </summary>
    Task<ReportScheduleDto> UpdateReportScheduleAsync(Guid reportId, Guid userId, ReportScheduleDto scheduleDto);

    /// <summary>
    /// ? Supprimer une planification
    /// </summary>
    Task<bool> DeleteReportScheduleAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ?? Export personnalise
    /// </summary>
    Task<(byte[] data, string fileName, string contentType)> ExportCustomReportAsync(Guid userId, CustomReportExportDto exportDto);

    /// <summary>
    /// ??? Apereu d'un rapport avant generation
    /// </summary>
    Task<ReportPreviewDto> PreviewReportAsync(Guid userId, string reportType, DateTime startDate, DateTime endDate, Dictionary<string, object>? parameters = null);

    /// <summary>
    /// ?? Traitement en lot des rapports
    /// </summary>
    Task<BulkReportOperationResultDto> BulkOperationAsync(Guid userId, BulkReportOperationDto operationDto);

    /// <summary>
    /// ?? Regenerer un rapport echoue
    /// </summary>
    Task<ReportDto> RegenerateReportAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ?? Envoyer un rapport par email
    /// </summary>
    Task<bool> EmailReportAsync(Guid reportId, Guid userId, List<string> recipients, string? subject = null, string? message = null);

    /// <summary>
    /// ?? Statistiques globales des rapports (admin)
    /// </summary>
    Task<Dictionary<string, object>> GetGlobalReportStatsAsync();

    /// <summary>
    /// ?? Nettoyer les anciens rapports
    /// </summary>
    Task<Dictionary<string, int>> CleanupOldReportsAsync(int daysToKeep = 90, bool dryRun = false);

    /// <summary>
    /// ?? Rechercher dans les rapports
    /// </summary>
    Task<List<ReportDto>> SearchReportsAsync(Guid userId, string searchTerm, ReportFilterDto? filter = null);

    /// <summary>
    /// ?? Dupliquer un rapport
    /// </summary>
    Task<ReportDto> DuplicateReportAsync(Guid reportId, Guid userId, string newName);

    /// <summary>
    /// ?? Obtenir les rapports favoris
    /// </summary>
    Task<List<ReportDto>> GetFavoriteReportsAsync(Guid userId);

    /// <summary>
    /// ? Marquer/Demarquer un rapport comme favori
    /// </summary>
    Task<bool> ToggleFavoriteReportAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ?? Obtenir l'usage des rapports
    /// </summary>
    Task<Dictionary<string, object>> GetReportUsageStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);

    /// <summary>
    /// ?? Obtenir les tendances de generation de rapports
    /// </summary>
    Task<List<ReportTrendDto>> GetReportTrendsAsync(Guid userId, DateTime startDate, DateTime endDate, string granularity = "daily");

    /// <summary>
    /// ?? Verifier le statut de generation
    /// </summary>
    Task<Dictionary<string, object>> GetGenerationStatusAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ? Annuler la generation d'un rapport
    /// </summary>
    Task<bool> CancelReportGenerationAsync(Guid reportId, Guid userId);

    /// <summary>
    /// ?? Obtenir l'etat de sante du service de rapports
    /// </summary>
    Task<Dictionary<string, object>> GetServiceHealthAsync();
    
    /// <summary>
    /// Dashboard principal avec metriques cles
    /// </summary>
    Task<MainDashboardDto> GetMainDashboardAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string? period = "month");
    
    /// <summary>
    /// Rapport de performance des publications
    /// </summary>
    Task<PostsPerformanceReportDto> GetPostsPerformanceReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string[]? platforms = null, string[]? postTypes = null);
    
    /// <summary>
    /// Rapport d'engagement et d'audience
    /// </summary>
    Task<EngagementAudienceReportDto> GetEngagementAudienceReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string[]? platforms = null);
    
    /// <summary>
    /// Rapport de conversion et ROI
    /// </summary>
    Task<ConversionROIReportDto> GetConversionROIReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string[]? campaigns = null);
    
    /// <summary>
    /// Rapport de planification et horaires optimaux
    /// </summary>
    Task<SchedulingOptimizationReportDto> GetSchedulingOptimizationReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string[]? platforms = null);
    
    /// <summary>
    /// Rapport de contenu top performant
    /// </summary>
    Task<TopContentReportDto> GetTopContentReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string metric = "engagement", int limit = 50, string[]? platforms = null);
    
    /// <summary>
    /// Rapport par plateforme sociale
    /// </summary>
    Task<PlatformAnalysisReportDto> GetPlatformAnalysisReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string[]? platforms = null);
    
    /// <summary>
    /// Rapport geographique et demographique
    /// </summary>
    Task<GeographicDemographicReportDto> GetGeographicDemographicReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Rapport de comparaison concurrentielle
    /// </summary>
    Task<CompetitiveAnalysisReportDto> GetCompetitiveAnalysisReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string[]? competitors = null);
    
    /// <summary>
    /// Rapport de tendances temporelles
    /// </summary>
    Task<TimeTrendsReportDto> GetTimeTrendsReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string period = "day", string[]? metrics = null);
    
    /// <summary>
    /// Rapport financier et coets marketing
    /// </summary>
    Task<FinancialReportDto> GetFinancialReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, string[]? categories = null);
    
    /// <summary>
    /// Rapport d'analyse de contenu (IA)
    /// </summary>
    Task<ContentInsightsReportDto> GetContentInsightsReportAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, bool includeAiAnalysis = true);
    
    /// <summary>
    /// Rapport personnalise
    /// </summary>
    Task<CustomReportDto> GenerateCustomReportAsync(Guid userId, CustomReportRequestDto request);
    
    /// <summary>
    /// Sauvegarde un rapport personnalise
    /// </summary>
    Task<SavedReportDto> SaveCustomReportAsync(Guid userId, SaveCustomReportDto request);
    
    /// <summary>
    /// Recupere les rapports sauvegardes
    /// </summary>
    Task<PagedResult<SavedReportDto>> GetSavedReportsAsync(Guid userId, int page = 1, int pageSize = 20);
    
    /// <summary>
    /// Genere un rapport sauvegarde
    /// </summary>
    Task<GeneratedReportDto> GenerateSavedReportAsync(Guid id, Guid userId);
    
    /// <summary>
    /// Supprime un rapport sauvegarde
    /// </summary>
    Task<bool> DeleteSavedReportAsync(Guid id, Guid userId);
    
    /// <summary>
    /// Export d'un rapport en differents formats
    /// </summary>
    Task<(byte[] data, string fileName, string contentType)> ExportReportAsync(Guid userId, string reportType, string format = "pdf", DateTime? startDate = null, DateTime? endDate = null, string[]? filters = null);
    
    /// <summary>
    /// Planifie l'envoi automatique d'un rapport
    /// </summary>
    Task<ScheduledReportDto> ScheduleReportAsync(Guid userId, ScheduleReportDto request);
    
    /// <summary>
    /// Recupere les rapports planifies
    /// </summary>
    Task<PagedResult<ScheduledReportDto>> GetScheduledReportsAsync(Guid userId, int page = 1, int pageSize = 20);
    
    /// <summary>
    /// Details d'un rapport planifie
    /// </summary>
    Task<ScheduledReportDetailsDto> GetScheduledReportAsync(Guid id, Guid userId);
    
    /// <summary>
    /// Met e jour un rapport planifie
    /// </summary>
    Task<ScheduledReportDto> UpdateScheduledReportAsync(Guid id, Guid userId, UpdateScheduledReportDto request);
    
    /// <summary>
    /// Supprime un rapport planifie
    /// </summary>
    Task<bool> DeleteScheduledReportAsync(Guid id, Guid userId);
}

