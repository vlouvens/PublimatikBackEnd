using System.ComponentModel.DataAnnotations;
using Publimatik.Marketing.Application.DTOs.Common;

namespace Publimatik.Marketing.Application.DTOs.Reports
{
    /// <summary>
    /// DTO pour le dashboard principal
    /// </summary>
    public class MainDashboardDto
    {
        public int TotalPosts { get; set; }
        public int PublishedPosts { get; set; }
        public int ScheduledPosts { get; set; }
        public int DraftPosts { get; set; }
        public int TotalViews { get; set; }
        public int TotalLikes { get; set; }
        public int TotalShares { get; set; }
        public int TotalComments { get; set; }
        public double EngagementRate { get; set; }
        public List<ChartDataPoint> ViewsChart { get; set; } = new();
        public List<ChartDataPoint> EngagementChart { get; set; } = new();
        public List<TopPerformingPost> TopPosts { get; set; } = new();
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// DTO pour les performances des posts
    /// </summary>
    public class PostsPerformanceReportDto
    {
        public int TotalPosts { get; set; }
        public double AverageEngagement { get; set; }
        public int TotalReach { get; set; }
        public int TotalImpressions { get; set; }
        public List<PostPerformanceData> PostsData { get; set; } = new();
        public List<ChartDataPoint> PerformanceChart { get; set; } = new();
        public Dictionary<string, int> PlatformBreakdown { get; set; } = new();
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// DTO pour les données de performance d'un post
    /// </summary>
    public class PostPerformanceData
    {
        public required Guid PostId { get; set; }
        public required string Title { get; set; }
        public required string Platform { get; set; }
        public DateTime PublishedAt { get; set; }
        public int Views { get; set; }
        public int Likes { get; set; }
        public int Shares { get; set; }
        public int Comments { get; set; }
        public double EngagementRate { get; set; }
        public int Reach { get; set; }
        public int Impressions { get; set; }
    }

    /// <summary>
    /// DTO pour le rapport d'engagement et d'audience
    /// </summary>
    public class EngagementAudienceReportDto
    {
        public double OverallEngagementRate { get; set; }
        public int TotalFollowers { get; set; }
        public int NewFollowers { get; set; }
        public int LostFollowers { get; set; }
        public double FollowerGrowthRate { get; set; }
        public List<EngagementData> DailyEngagement { get; set; } = new();
        public List<AudienceSegment> AudienceBreakdown { get; set; } = new();
        public List<ChartDataPoint> EngagementTrends { get; set; } = new();
        public Dictionary<string, double> PlatformEngagement { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les données d'engagement
    /// </summary>
    public class EngagementData
    {
        public DateTime Date { get; set; }
        public int Likes { get; set; }
        public int Comments { get; set; }
        public int Shares { get; set; }
        public int Clicks { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// Point de données pour les graphiques
    /// </summary>
    public class ChartDataPoint
    {
        public required string Label { get; set; }
        public double Value { get; set; }
        public DateTime? Date { get; set; }
        public Dictionary<string, object>? AdditionalData { get; set; }
    }

    /// <summary>
    /// DTO pour les segments d'audience
    /// </summary>
    public class AudienceSegment
    {
        public required string Name { get; set; }
        public int Count { get; set; }
        public double Percentage { get; set; }
        public string? Demographics { get; set; }
    }

    /// <summary>
    /// DTO pour les posts les plus performants
    /// </summary>
    public class TopPerformingPost
    {
        public required Guid PostId { get; set; }
        public required string Title { get; set; }
        public required string Content { get; set; }
        public required string Platform { get; set; }
        public DateTime PublishedAt { get; set; }
        public int TotalEngagement { get; set; }
        public double EngagementRate { get; set; }
        public int Reach { get; set; }
        public string? MediaUrl { get; set; }
    }

    /// <summary>
    /// DTO de base pour tous les rapports
    /// </summary>
    public class ReportDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Type { get; set; }
        public Dictionary<string, object> Data { get; set; } = new();
        public DateTime CreatedAt { get; set; }
        public DateTime? GeneratedAt { get; set; }
        public required Guid UserId { get; set; }
        public string Status { get; set; } = "Draft";
        public object StartDate { get; internal set; }
    }

    /// <summary>
    /// DTO pour les filtres de rapport
    /// </summary>
    public class ReportFilterDto
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public List<string>? Platforms { get; set; }
        public List<string>? ContentTypes { get; set; }
        public string? MetricType { get; set; }
        public Dictionary<string, object>? CustomFilters { get; set; }
    }

    /// <summary>
    /// DTO pour créer un rapport
    /// </summary>
    public class CreateReportDto
    {
        [Required, StringLength(200)]
        public required string Name { get; set; }
    
        public string? Description { get; set; }
    
        [Required]
        public required string Type { get; set; }
    
        public ReportFilterDto? Filters { get; set; }
        public Dictionary<string, object>? Parameters { get; set; }
    }

    /// <summary>
    /// DTO pour mettre à jour un rapport
    /// </summary>
    public class UpdateReportDto
    {
        [StringLength(200)]
        public string? Name { get; set; }
    
        public string? Description { get; set; }
        public ReportFilterDto? Filters { get; set; }
        public Dictionary<string, object>? Parameters { get; set; }
        public string? Status { get; set; }
    }

    /// <summary>
    /// DTO pour les types de rapport
    /// </summary>
    public class ReportTypeDto
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public List<string> SupportedMetrics { get; set; } = [];
        public bool IsCustomizable { get; set; }
    }

    /// <summary>
    /// DTO pour les rapports de performance
    /// </summary>
    public class PerformanceReportDto
    {
        public required string Period { get; set; }
        public int TotalPosts { get; set; }
        public int TotalEngagement { get; set; }
        public double AverageEngagement { get; set; }
        public Dictionary<string, int> PlatformBreakdown { get; set; } = new();
        public List<ChartDataPoint> TrendData { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les rapports ROI
    /// </summary>
    public class ROIReportDto
    {
        public decimal TotalInvestment { get; set; }
        public decimal TotalReturn { get; set; }
        public double ROIPercentage { get; set; }
        public Dictionary<string, decimal> InvestmentByChannel { get; set; } = new();
        public List<ChartDataPoint> ROITrend { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les rapports d'audience
    /// </summary>
    public class AudienceReportDto
    {
        public int TotalFollowers { get; set; }
        public int NewFollowers { get; set; }
        public double GrowthRate { get; set; }
        public Dictionary<string, int> Demographics { get; set; } = new();
        public Dictionary<string, int> Geographic { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les statistiques de rapport
    /// </summary>
    public class ReportStatsDto
    {
        public int TotalReports { get; set; }
        public int GeneratedToday { get; set; }
        public int ScheduledReports { get; set; }
        public Dictionary<string, int> ReportsByType { get; set; } = new();
        public TimeSpan AverageGenerationTime { get; set; }
    }

    /// <summary>
    /// DTO pour les modèles de rapport
    /// </summary>
    public class ReportTemplateDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Type { get; set; }
        public Dictionary<string, object> DefaultParameters { get; set; } = new();
        public bool IsSystemTemplate { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<string> SupportedFormats { get; internal set; }
    }

    /// <summary>
    /// DTO pour programmer un rapport
    /// </summary>
    public class ReportScheduleDto
    {
        public required Guid Id { get; set; }
        public required Guid ReportId { get; set; }
        public required string CronExpression { get; set; }
        public List<string> Recipients { get; set; } = [];
        public string Format { get; set; } = "PDF";
        public bool IsActive { get; set; }
        public DateTime? NextRunAt { get; set; }
        public DateTime? LastRunAt { get; set; }
        public Guid UserId { get; internal set; }
    }

    /// <summary>
    /// DTO pour l'export de rapport personnalisé
    /// </summary>
    public class CustomReportExportDto
    {
        public required string Format { get; set; }
        public List<string> IncludedSections { get; set; } = [];
        public Dictionary<string, object> ExportOptions { get; set; } = new();
        public bool IncludeCharts { get; set; } = true;
    }

    /// <summary>
    /// DTO pour l'aperçu de rapport
    /// </summary>
    public class ReportPreviewDto
    {
        public required string Name { get; set; }
        public string? Description { get; set; }
        public Dictionary<string, object> PreviewData { get; set; } = new();
        public List<string> AvailableSections { get; set; } = [];
        public TimeSpan EstimatedGenerationTime { get; set; }
    }

    /// <summary>
    /// DTO pour les opérations en lot sur les rapports
    /// </summary>
    public class BulkReportOperationDto
    {
        public required List<Guid> ReportIds { get; set; }
        public required string Operation { get; set; }
        public Dictionary<string, object>? Parameters { get; set; }
    }

    /// <summary>
    /// DTO pour le résultat des opérations en lot
    /// </summary>
    public class BulkReportOperationResultDto
    {
        public int TotalProcessed { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public List<string> Errors { get; set; } = [];
        public TimeSpan Duration { get; set; }
    }

    /// <summary>
    /// DTO pour les tendances de rapport
    /// </summary>
    public class ReportTrendDto
    {
        public required string MetricName { get; set; }
        public List<ChartDataPoint> TrendData { get; set; } = [];
        public double ChangePercent { get; set; }
        public string TrendDirection { get; set; } = "stable";
        public string? Analysis { get; set; }
    }

    /// <summary>
    /// DTO pour les seuils de monitoring
    /// </summary>
    public class ThresholdDto
    {
        public required string MetricName { get; set; }
        public double MinValue { get; set; }
        public double MaxValue { get; set; }
        public string? AlertLevel { get; set; }
        public bool IsEnabled { get; set; }
    }

    // ===== DTOs ADDITIONNELS POUR CORRIGER TOUTES LES ERREURS =====

    /// <summary>
    /// DTO pour les rapports de conversion et ROI
    /// </summary>
    public class ConversionROIReportDto
    {
        public int TotalConversions { get; set; }
        public double ConversionRate { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalCost { get; set; }
        public double ROI { get; set; }
        public decimal CostPerConversion { get; set; }
        public List<ConversionData> ConversionHistory { get; set; } = [];
        public Dictionary<string, decimal> RevenueBySource { get; set; } = new();
        public List<ChartDataPoint> ROITrends { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les données de conversion
    /// </summary>
    public class ConversionData
    {
        public DateTime Date { get; set; }
        public int Conversions { get; set; }
        public decimal Revenue { get; set; }
        public decimal Cost { get; set; }
        public double ConversionRate { get; set; }
    }

    /// <summary>
    /// DTO pour les rapports d'optimisation de planification
    /// </summary>
    public class SchedulingOptimizationReportDto
    {
        public List<OptimalTimeSlot> BestTimes { get; set; } = [];
        public Dictionary<string, double> PlatformOptimalTimes { get; set; } = new();
        public List<EngagementByHour> HourlyEngagement { get; set; } = [];
        public List<EngagementByDay> DailyEngagement { get; set; } = [];
        public Dictionary<string, string> Recommendations { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les créneaux optimaux
    /// </summary>
    public class OptimalTimeSlot
    {
        public TimeSpan Time { get; set; }
        public DayOfWeek Day { get; set; }
        public double EngagementScore { get; set; }
        public required string Platform { get; set; }
    }

    /// <summary>
    /// DTO pour l'engagement par heure
    /// </summary>
    public class EngagementByHour
    {
        public int Hour { get; set; }
        public double AverageEngagement { get; set; }
        public int PostCount { get; set; }
    }

    /// <summary>
    /// DTO pour l'engagement par jour
    /// </summary>
    public class EngagementByDay
    {
        public DayOfWeek Day { get; set; }
        public double AverageEngagement { get; set; }
        public int PostCount { get; set; }
    }

    /// <summary>
    /// DTO pour les rapports de contenu populaire
    /// </summary>
    public class TopContentReportDto
    {
        public List<TopPerformingPost> TopPosts { get; set; } = [];
        public List<PopularHashtag> TopHashtags { get; set; } = [];
        public List<ContentTypePerformance> ContentTypes { get; set; } = [];
        public Dictionary<string, int> PopularKeywords { get; set; } = new();
        public List<TrendingTopic> TrendingTopics { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les hashtags populaires
    /// </summary>
    public class PopularHashtag
    {
        public required string Hashtag { get; set; }
        public int UsageCount { get; set; }
        public int TotalEngagement { get; set; }
        public double AverageEngagement { get; set; }
    }

    /// <summary>
    /// DTO pour les performances par type de contenu
    /// </summary>
    public class ContentTypePerformance
    {
        public required string ContentType { get; set; }
        public int PostCount { get; set; }
        public int TotalEngagement { get; set; }
        public double AverageEngagement { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// DTO pour les sujets tendance
    /// </summary>
    public class TrendingTopic
    {
        public required string Topic { get; set; }
        public int Mentions { get; set; }
        public double GrowthRate { get; set; }
        public string? Description { get; set; }
    }

    /// <summary>
    /// DTO pour les analyses par plateforme
    /// </summary>
    public class PlatformAnalysisReportDto
    {
        public List<PlatformMetrics> PlatformData { get; set; } = [];
        public Dictionary<string, double> MarketShare { get; set; } = new();
        public List<ChartDataPoint> PlatformTrends { get; set; } = [];
        public Dictionary<string, string> PlatformRecommendations { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les métriques par plateforme
    /// </summary>
    public class PlatformMetrics
    {
        public required string Platform { get; set; }
        public int TotalPosts { get; set; }
        public int TotalEngagement { get; set; }
        public double AverageEngagement { get; set; }
        public int Followers { get; set; }
        public int Reach { get; set; }
        public int Impressions { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// DTO pour les métriques détaillées par plateforme
    /// </summary>
    public class PlatformMetricsDto
    {
        public required string PlatformName { get; set; }
        public int TotalPosts { get; set; }
        public int TotalFollowers { get; set; }
        public int TotalEngagement { get; set; }
        public double AverageEngagementRate { get; set; }
        public int Reach { get; set; }
        public int Impressions { get; set; }
        public double GrowthRate { get; set; }
        public Dictionary<string, double> PerformanceMetrics { get; set; } = new();
        public List<TrendDataDto>? Trends { get; set; }
    }

    public class TrendDataDto
    {
        public required DateTime Date { get; set; }
        public double Engagement { get; set; }
        public double Reach { get; set; }
        public double Impressions { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// DTO pour les recommandations par plateforme
    /// </summary>
    public class PlatformRecommendationDto
    {
        public required string Platform { get; set; }
        public required string RecommendationType { get; set; }
        public required string Title { get; set; }
        public required string Description { get; set; }
        public string Priority { get; set; } = "Medium";
        public double ImpactScore { get; set; }
        public List<string> ActionItems { get; set; } = [];
        public Dictionary<string, object> SupportingData { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les analyses géographiques et démographiques
    /// </summary>
    public class GeographicDemographicReportDto
    {
        public List<GeographicData> GeographicBreakdown { get; set; } = [];
        public List<DemographicData> DemographicBreakdown { get; set; } = [];
        public Dictionary<string, int> TopCities { get; set; } = new();
        public Dictionary<string, int> TopCountries { get; set; } = new();
        public List<AgeGroupData> AgeGroups { get; set; } = [];
        public Dictionary<string, double> GenderBreakdown { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les données géographiques
    /// </summary>
    public class GeographicData
    {
        public required string Location { get; set; }
        public int UserCount { get; set; }
        public double Percentage { get; set; }
        public int Engagement { get; set; }
    }

    /// <summary>
    /// DTO pour les données démographiques
    /// </summary>
    public class DemographicData
    {
        public required string Category { get; set; }
        public required string Value { get; set; }
        public int Count { get; set; }
        public double Percentage { get; set; }
    }

    /// <summary>
    /// DTO pour les groupes d'âge
    /// </summary>
    public class AgeGroupData
    {
        public required string AgeRange { get; set; }
        public int Count { get; set; }
        public double Percentage { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// DTO pour les insights démographiques
    /// </summary>
    public class DemographicInsightDto
    {
        public required string Demographic { get; set; }
        public required string Insight { get; set; }
        public double Significance { get; set; }
        public Dictionary<string, double> Data { get; set; } = new();
        public List<string> Recommendations { get; set; } = [];
        public string? TrendDirection { get; set; }
    }

    /// <summary>
    /// DTO pour les analyses concurrentielles
    /// </summary>
    public class CompetitiveAnalysisReportDto
    {
        public List<CompetitorMetrics> Competitors { get; set; } = [];
        public Dictionary<string, double> MarketPosition { get; set; } = new();
        public List<BenchmarkData> Benchmarks { get; set; } = [];
        public Dictionary<string, string> CompetitiveAdvantages { get; set; } = new();
        public List<OpportunityArea> Opportunities { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les métriques des concurrents
    /// </summary>
    public class CompetitorMetrics
    {
        public required string Name { get; set; }
        public int Followers { get; set; }
        public double EngagementRate { get; set; }
        public int PostFrequency { get; set; }
        public List<string> TopContentTypes { get; set; } = [];
        public double MarketShare { get; set; }
    }

    /// <summary>
    /// DTO pour les données de benchmark
    /// </summary>
    public class BenchmarkData
    {
        public required string Metric { get; set; }
        public double YourValue { get; set; }
        public double IndustryAverage { get; set; }
        public double CompetitorAverage { get; set; }
        public string? PerformanceLevel { get; set; }
    }

    /// <summary>
    /// DTO pour les zones d'opportunité
    /// </summary>
    public class OpportunityArea
    {
        public required string Area { get; set; }
        public required string Description { get; set; }
        public string? Priority { get; set; }
        public List<string> RecommendedActions { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les insights concurrentiels
    /// </summary>
    public class CompetitiveInsightDto
    {
        public required string InsightType { get; set; }
        public required string Description { get; set; }
        public double ImpactLevel { get; set; }
        public List<string> AffectedCompetitors { get; set; } = [];
        public Dictionary<string, object> ComparisonData { get; set; } = new();
        public List<string> ActionRecommendations { get; set; } = [];
        public DateTime IdentifiedAt { get; set; }
    }

    /// <summary>
    /// DTO pour les tendances temporelles
    /// </summary>
    public class TimeTrendsReportDto
    {
        public List<ChartDataPoint> DailyTrends { get; set; } = [];
        public List<ChartDataPoint> WeeklyTrends { get; set; } = [];
        public List<ChartDataPoint> MonthlyTrends { get; set; } = [];
        public List<SeasonalTrend> SeasonalTrends { get; set; } = [];
        public Dictionary<string, double> TrendAnalysis { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les tendances saisonnières
    /// </summary>
    public class SeasonalTrend
    {
        public required string Season { get; set; }
        public double AverageEngagement { get; set; }
        public int PostCount { get; set; }
        public List<string> PopularTopics { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les rapports financiers
    /// </summary>
    public class FinancialReportDto
    {
        public decimal TotalRevenue { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetProfit { get; set; }
        public decimal MarketingROI { get; set; }
        public List<RevenueData> RevenueHistory { get; set; } = [];
        public Dictionary<string, decimal> RevenueByChannel { get; set; } = new();
        public List<CostBreakdown> CostBreakdown { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les données de revenus
    /// </summary>
    public class RevenueData
    {
        public DateTime Date { get; set; }
        public decimal Revenue { get; set; }
        public decimal Expenses { get; set; }
        public decimal Profit { get; set; }
    }

    /// <summary>
    /// DTO pour la répartition des coûts
    /// </summary>
    public class CostBreakdown
    {
        public required string Category { get; set; }
        public decimal Amount { get; set; }
        public double Percentage { get; set; }
    }

    /// <summary>
    /// DTO pour les sources de revenus
    /// </summary>
    public class RevenueSourceDto
    {
        public required string SourceName { get; set; }
        public required string Category { get; set; }
        public decimal Amount { get; set; }
        public double Percentage { get; set; }
        public decimal MonthlyGrowth { get; set; }
        public double Reliability { get; set; }
        public List<RevenueData> History { get; set; } = [];
    }

    /// <summary>
    /// DTO pour les dépenses détaillées
    /// </summary>
    public class ExpenseDto
    {
        public required Guid Id { get; set; }
        public required string Category { get; set; }
        public required string Description { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public required string Currency { get; set; }
        public bool IsRecurring { get; set; }
        public string? PaymentMethod { get; set; }
        public Dictionary<string, string> Tags { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les insights de contenu
    /// </summary>
    public class ContentInsightsReportDto
    {
        public List<ContentPerformanceInsight> Insights { get; set; } = [];
        public Dictionary<string, double> ContentCategories { get; set; } = new();
        public List<OptimalContentLength> OptimalLengths { get; set; } = [];
        public List<BestPostingTime> BestTimes { get; set; } = [];
        public Dictionary<string, string> ContentRecommendations { get; set; } = new();
    }

    /// <summary>
    /// DTO pour les insights de performance du contenu
    /// </summary>
    public class ContentPerformanceInsight
    {
        public required string Insight { get; set; }
        public required string Category { get; set; }
        public double Impact { get; set; }
        public string? ActionRecommendation { get; set; }
        public List<string> SupportingData { get; set; } = [];
    }

    /// <summary>
    /// DTO pour la longueur optimale du contenu
    /// </summary>
    public class OptimalContentLength
    {
        public required string Platform { get; set; }
        public required string ContentType { get; set; }
        public int OptimalLength { get; set; }
        public double EngagementScore { get; set; }
    }

    /// <summary>
    /// DTO pour les meilleurs moments de publication
    /// </summary>
    public class BestPostingTime
    {
        public required string Platform { get; set; }
        public TimeSpan Time { get; set; }
        public DayOfWeek Day { get; set; }
        public double PerformanceScore { get; set; }
    }

    /// <summary>
    /// DTO pour créer un rapport personnalisé
    /// </summary>
    public class CustomReportRequestDto
    {
        [Required]
        public required string Name { get; set; }
    
        public string? Description { get; set; }
        public Dictionary<string, object> Parameters { get; set; } = new();
        public List<string> IncludedMetrics { get; set; } = [];
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public List<string>? Platforms { get; set; }
    }

    /// <summary>
    /// DTO pour sauvegarder un rapport personnalisé
    /// </summary>
    public class SaveCustomReportDto
    {
        [Required]
        public required string Name { get; set; }
    
        public string? Description { get; set; }
        public Dictionary<string, object> Configuration { get; set; } = new();
        public bool IsTemplate { get; set; }
        public string? ScheduleExpression { get; set; }
    }

    /// <summary>
    /// DTO pour les rapports sauvegardés
    /// </summary>
    public class SavedReportDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public Dictionary<string, object> Configuration { get; set; } = new();
        public bool IsTemplate { get; set; }
        public string? ScheduleExpression { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastGeneratedAt { get; set; }
        public required Guid UserId { get; set; }
    }

    /// <summary>
    /// DTO pour les rapports générés
    /// </summary>
    public class GeneratedReportDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public byte[] Data { get; set; } = [];
        public DateTime GeneratedAt { get; set; }
        public required string Format { get; set; }
        public string? DownloadUrl { get; set; }
        public TimeSpan GenerationTime { get; set; }
    }

    /// <summary>
    /// DTO pour programmer un rapport
    /// </summary>
    public class ScheduleReportDto
    {
        [Required]
        public required Guid ReportId { get; set; }
    
        [Required]
        public required string CronExpression { get; set; }
    
        public List<string> Recipients { get; set; } = [];
        public string? Format { get; set; } = "pdf";
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// DTO pour les détails des rapports programmés
    /// </summary>
    public class ScheduledReportDetailsDto
    {
        public required Guid Id { get; set; }
        public required ScheduledReportDto Report { get; set; }
        public List<ReportExecution> RecentExecutions { get; set; } = [];
        public Dictionary<string, object> Statistics { get; set; } = new();
    }

    /// <summary>
    /// DTO pour l'exécution de rapport
    /// </summary>
    public class ReportExecution
    {
        public required Guid Id { get; set; }
        public DateTime ExecutedAt { get; set; }
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public TimeSpan Duration { get; set; }
        public int RecipientCount { get; set; }
    }

    /// <summary>
    /// DTO pour mettre à jour un rapport programmé
    /// </summary>
    public class UpdateScheduledReportDto
    {
        public string? CronExpression { get; set; }
        public List<string>? Recipients { get; set; }
        public string? Format { get; set; }
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// DTO pour les rapports programmés (version complète)
    /// </summary>
    public class ScheduledReportDto
    {
        public required Guid Id { get; set; }
        public required Guid ReportId { get; set; }
        public required string ReportName { get; set; }
        public required string CronExpression { get; set; }
        public List<string> Recipients { get; set; } = [];
        public required string Format { get; set; }
        public bool IsActive { get; set; }
        public DateTime? NextRunAt { get; set; }
        public DateTime? LastRunAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ActivitySummaryDto
    {
        public int TotalActivities { get; set; }
        public int CompletedActivities { get; set; }
        public int PendingActivities { get; set; }
        public int OverdueActivities { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// DTO pour les rapports personnalisés générés
    /// </summary>
    public class CustomReportDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public string? Description { get; set; }
        public Dictionary<string, object> Data { get; set; } = new();
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    }
}