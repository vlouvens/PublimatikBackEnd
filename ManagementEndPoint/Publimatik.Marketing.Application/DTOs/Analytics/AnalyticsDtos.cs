using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Analytics
{
    /// <summary>
    /// Dashboard analytics complet avec métriques clés
    /// </summary>
    public class AnalyticsDashboardDto
    {
        public required string Period { get; set; }
        public required DateTime StartDate { get; set; }
        public required DateTime EndDate { get; set; }
        public required OverviewMetricsDto Overview { get; set; }
        public required List<PlatformMetricDto> PlatformMetrics { get; set; }
        public required List<TrendDataPointDto> TrendData { get; set; }
        public required TopContentSummaryDto TopContent { get; set; }
        public required EngagementSummaryDto Engagement { get; set; }
        public required ConversionSummaryDto Conversions { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    
        // Anciennes propriétés pour compatibilité
        public int TotalPosts { get; set; }
        public int TotalViews { get; set; }
        public int TotalEngagements { get; set; }
        public int TotalClicks { get; set; }
        public double EngagementRate { get; set; }
        public Dictionary<string, int> TopPlatforms { get; set; } = new();
        public List<AnalyticsMetricDto> RecentMetrics { get; set; } = new();
        public PeriodComparisonDto? PeriodComparison { get; set; }
    }

    /// <summary>
    /// Métriques analytics de base
    /// </summary>
    public class AnalyticsMetricDto
    {
        public required string Name { get; set; }
        public double Value { get; set; }
        public string? Unit { get; set; }
        public DateTime Timestamp { get; set; }
        public double? ChangePercent { get; set; }
    }

    /// <summary>
    /// Comparaison de période
    /// </summary>
    public class PeriodComparisonDto
    {
        public required AnalyticsPeriodDto CurrentPeriod { get; set; }
        public required AnalyticsPeriodDto PreviousPeriod { get; set; }
        public double GrowthRate { get; set; }
    }

    /// <summary>
    /// Métriques pour une période
    /// </summary>
    public class AnalyticsPeriodDto
    {
        public int Posts { get; set; }
        public int Views { get; set; }
        public int Engagements { get; set; }
    }

    /// <summary>
    /// Performance d'un post
    /// </summary>
    public class PostPerformanceDto
    {
        public required Guid PostId { get; set; }
        public required string Title { get; set; }
        public required string Platform { get; set; }
        public DateTime PublishedAt { get; set; }
        public int Views { get; set; }
        public int Engagements { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// Tendance d'engagement
    /// </summary>
    public class EngagementTrendDto
    {
        public DateTime Date { get; set; }
        public double EngagementRate { get; set; }
        public int TotalEngagements { get; set; }
        public double ChangeFromPrevious { get; set; }
    }

    /// <summary>
    /// Métriques d'engagement par plateforme
    /// </summary>
    public class EngagementMetricsDto
    {
        public int TotalEngagements { get; set; }
        public double EngagementRate { get; set; }
        public int Likes { get; set; }
        public int Comments { get; set; }
        public int Shares { get; set; }
    }

    /// <summary>
    /// Étape du tunnel de conversion
    /// </summary>
    public class ConversionFunnelStepDto
    {
        public required string Step { get; set; }
        public int Count { get; set; }
        public double ConversionRate { get; set; }
        public double DropOffRate { get; set; }
    }

    /// <summary>
    /// Contenu convertissant
    /// </summary>
    public class ConversionContentDto
    {
        public required Guid ContentId { get; set; }
        public required string Title { get; set; }
        public required string Type { get; set; }
        public int Conversions { get; set; }
        public double ConversionRate { get; set; }
        public decimal Revenue { get; set; }
    }

    /// <summary>
    /// Performance géographique
    /// </summary>
    public class GeoPerformanceDto
    {
        public required string Location { get; set; }
        public required string Type { get; set; } // Country, City
        public int Views { get; set; }
        public int Engagements { get; set; }
        public double EngagementRate { get; set; }
        public int Conversions { get; set; }
    }

    /// <summary>
    /// Temps optimal pour publication
    /// </summary>
    public class OptimalTimeDto
    {
        public int Hour { get; set; }
        public int DayOfWeek { get; set; }
        public required string TimeLabel { get; set; }
        public double EngagementRate { get; set; }
        public int SampleSize { get; set; }
    }

    /// <summary>
    /// Modèle d'activité d'audience
    /// </summary>
    public class ActivityPatternDto
    {
        public required string Pattern { get; set; }
        public required string Description { get; set; }
        public required List<TimeSlotDto> TimeSlots { get; set; }
        public double Confidence { get; set; }
    }

    /// <summary>
    /// Créneaux horaires
    /// </summary>
    public class TimeSlotDto
    {
        public int StartHour { get; set; }
        public int EndHour { get; set; }
        public int DayOfWeek { get; set; }
        public double ActivityLevel { get; set; }
    }

    /// <summary>
    /// Métriques analytics générales
    /// </summary>
    public class AnalyticsMetricsDto
    {
        public int Views { get; set; }
        public int Engagements { get; set; }
        public int Clicks { get; set; }
        public int Conversions { get; set; }
        public double EngagementRate { get; set; }
        public double ClickThroughRate { get; set; }
        public double ConversionRate { get; set; }
    }

    /// <summary>
    /// Métriques générales d'aperçu
    /// </summary>
    public class OverviewMetricsDto
    {
        public int TotalPosts { get; set; }
        public int TotalViews { get; set; }
        public int TotalLikes { get; set; }
        public int TotalShares { get; set; }
        public int TotalComments { get; set; }
        public double EngagementRate { get; set; }
        public double ClickThroughRate { get; set; }
        public int NewFollowers { get; set; }
        public double ReachGrowth { get; set; }
        public double ConversionRate { get; set; }
    }

    /// <summary>
    /// Métriques par plateforme
    /// </summary>
    public class PlatformMetricDto
    {
        public required string Platform { get; set; }
        public int PostCount { get; set; }
        public int Views { get; set; }
        public int Likes { get; set; }
        public int Shares { get; set; }
        public int Comments { get; set; }
        public double EngagementRate { get; set; }
        public double ReachRate { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Point de données pour graphiques de tendances
    /// </summary>
    public class TrendDataPointDto
    {
        public required DateTime Date { get; set; }
        public required string Metric { get; set; }
        public double Value { get; set; }
        public double PreviousValue { get; set; }
        public double ChangePercent { get; set; }
    }

    /// <summary>
    /// Résumé du contenu top performant
    /// </summary>
    public class TopContentSummaryDto
    {
        public required List<TopContentItemDto> Items { get; set; }
        public required string TopMetric { get; set; }
        public double AverageEngagement { get; set; }
        public required string BestTime { get; set; }
        public required string BestPlatform { get; set; }
    }

    /// <summary>
    /// Item de contenu performant
    /// </summary>
    public class TopContentItemDto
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
        public string? ThumbnailUrl { get; set; }
    }

    /// <summary>
    /// Résumé d'engagement
    /// </summary>
    public class EngagementSummaryDto
    {
        public double AverageEngagementRate { get; set; }
        public int TotalEngagements { get; set; }
        public required List<EngagementByTypeDto> ByType { get; set; }
        public required List<EngagementByPlatformDto> ByPlatform { get; set; }
        public required List<EngagementTrendDto> Trends { get; set; }
    }

    /// <summary>
    /// Engagement par type d'interaction
    /// </summary>
    public class EngagementByTypeDto
    {
        public required string Type { get; set; } // Like, Share, Comment, View
        public int Count { get; set; }
        public double Percentage { get; set; }
    }

    /// <summary>
    /// Engagement par plateforme
    /// </summary>
    public class EngagementByPlatformDto
    {
        public required string Platform { get; set; }
        public int TotalEngagements { get; set; }
        public double EngagementRate { get; set; }
        public double Growth { get; set; }
    }

    /// <summary>
    /// Résumé des conversions
    /// </summary>
    public class ConversionSummaryDto
    {
        public int TotalConversions { get; set; }
        public double ConversionRate { get; set; }
        public decimal Revenue { get; set; }
        public double AverageOrderValue { get; set; }
        public required List<ConversionBySourceDto> BySources { get; set; }
        public required List<ConversionTrendDto> Trends { get; set; }
    }

    /// <summary>
    /// Conversion par source
    /// </summary>
    public class ConversionBySourceDto
    {
        public required string Source { get; set; }
        public int Conversions { get; set; }
        public decimal Revenue { get; set; }
        public double ConversionRate { get; set; }
    }

    /// <summary>
    /// Tendance de conversion
    /// </summary>
    public class ConversionTrendDto
    {
        public DateTime Date { get; set; }
        public int Conversions { get; set; }
        public decimal Revenue { get; set; }
        public double ConversionRate { get; set; }
    }

    // === DTOs pour les méthodes d'interface IAnalyticsService ===

    /// <summary>
    /// Analytics des publications
    /// </summary>
    public class PostAnalyticsDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalPosts { get; set; }
        public int TotalViews { get; set; }
        public int TotalLikes { get; set; }
        public int TotalShares { get; set; }
        public int TotalComments { get; set; }
        public double AverageEngagementRate { get; set; }
        public required List<PostMetricByPlatformDto> ByPlatform { get; set; }
        public required List<PostTrendDto> Trends { get; set; }
        public required List<TopPostDto> TopPosts { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public int PublishedPosts { get; set; }
        public int ScheduledPosts { get; set; }
        public int DraftPosts { get; set; }
        public double AverageEngagement { get; set; }
        public List<PostPerformanceDto> TopPerformingPosts { get; set; } = new();
        public Dictionary<string, int> PostsByPlatform { get; set; } = new();
        public Dictionary<string, int> PostsByType { get; set; } = new();
        public List<EngagementTrendDto> EngagementTrends { get; set; } = new();
    }

    /// <summary>
    /// Métriques de posts par plateforme
    /// </summary>
    public class PostMetricByPlatformDto
    {
        public required string Platform { get; set; }
        public int PostCount { get; set; }
        public int Views { get; set; }
        public int Likes { get; set; }
        public int Shares { get; set; }
        public int Comments { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// Tendance des posts
    /// </summary>
    public class PostTrendDto
    {
        public DateTime Date { get; set; }
        public int PostCount { get; set; }
        public int TotalEngagements { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// Post top performant
    /// </summary>
    public class TopPostDto
    {
        public required Guid Id { get; set; }
        public required string Title { get; set; }
        public required string Platform { get; set; }
        public DateTime PublishedAt { get; set; }
        public int Views { get; set; }
        public int Likes { get; set; }
        public int Shares { get; set; }
        public int Comments { get; set; }
        public double EngagementScore { get; set; }
    }

    /// <summary>
    /// Analytics d'engagement
    /// </summary>
    public class EngagementAnalyticsDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalEngagements { get; set; }
        public double AverageEngagementRate { get; set; }
        public double GrowthRate { get; set; }
        public required List<EngagementByTypeDto> ByType { get; set; }
        public required List<EngagementByPlatformDto> ByPlatform { get; set; }
        public required List<EngagementByTimeDto> ByTime { get; set; }
        public required List<EngagementTrendDto> Trends { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public int Likes { get; set; }
        public int Comments { get; set; }
        public int Shares { get; set; }
        public int Clicks { get; set; }
        public double EngagementRate { get; set; }
        public Dictionary<string, EngagementMetricsDto> EngagementByPlatform { get; set; } = new();
        public Dictionary<int, int> HourlyEngagement { get; set; } = new();
        public Dictionary<string, int> DailyEngagement { get; set; } = new();
    }

    /// <summary>
    /// Engagement par tranche horaire
    /// </summary>
    public class EngagementByTimeDto
    {
        public int Hour { get; set; }
        public int TotalEngagements { get; set; }
        public double EngagementRate { get; set; }
        public required string TimeLabel { get; set; }
    }

    /// <summary>
    /// Analytics de conversion
    /// </summary>
    public class ConversionAnalyticsDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalConversions { get; set; }
        public decimal TotalRevenue { get; set; }
        public double ConversionRate { get; set; }
        public double AverageOrderValue { get; set; }
        public double GrowthRate { get; set; }
        public required List<ConversionBySourceDto> BySources { get; set; }
        public required List<ConversionByCampaignDto> ByCampaigns { get; set; }
        public required List<ConversionTrendDto> Trends { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public decimal Revenue { get; set; }
        public Dictionary<string, int> ConversionsBySource { get; set; } = new();
        public List<ConversionFunnelStepDto> ConversionFunnel { get; set; } = new();
        public List<ConversionContentDto> TopConvertingContent { get; set; } = new();
    }

    /// <summary>
    /// Conversion par campagne
    /// </summary>
    public class ConversionByCampaignDto
    {
        public required string Campaign { get; set; }
        public int Conversions { get; set; }
        public decimal Revenue { get; set; }
        public double ConversionRate { get; set; }
        public decimal Cost { get; set; }
        public double ROI { get; set; }
    }

    /// <summary>
    /// Analytics de tendance
    /// </summary>
    public class TrendAnalyticsDto
    {
        public required string Period { get; set; }
        public required string Metric { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<TrendDataPointDto> DataPoints { get; set; }
        public double TotalGrowth { get; set; }
        public double AverageGrowth { get; set; }
        public TrendDataPointDto? BestPeriod { get; set; }
        public TrendDataPointDto? WorstPeriod { get; set; }
    }

    /// <summary>
    /// Analytics géographiques
    /// </summary>
    public class GeographicAnalyticsDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<GeographicDataDto> Countries { get; set; }
        public required List<GeographicDataDto> Cities { get; set; }
        public required List<GeographicDataDto> Regions { get; set; }
        public required string TopCountry { get; set; }
        public required string TopCity { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public Dictionary<string, int> CountryDistribution { get; set; } = new();
        public Dictionary<string, int> CityDistribution { get; set; } = new();
        public Dictionary<string, int> LanguageDistribution { get; set; } = new();
        public Dictionary<string, int> TimezoneDistribution { get; set; } = new();
        public List<GeoPerformanceDto> TopGeoPerformance { get; set; } = new();
    }

    /// <summary>
    /// Données géographiques
    /// </summary>
    public class GeographicDataDto
    {
        public required string Name { get; set; }
        public required string Code { get; set; }
        public int Views { get; set; }
        public int Engagements { get; set; }
        public int Conversions { get; set; }
        public double EngagementRate { get; set; }
        public double ConversionRate { get; set; }
        public double Percentage { get; set; }
    }

    /// <summary>
    /// Analytics temporelles
    /// </summary>
    public class TimeAnalyticsDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<HourlyDataDto> HourlyData { get; set; }
        public required List<DailyDataDto> DailyData { get; set; }
        public required List<WeeklyDataDto> WeeklyData { get; set; }
        public required string BestHour { get; set; }
        public required string BestDay { get; set; }
        public required string BestWeek { get; set; }
    
        // Propriétés supplémentaires pour compatibilité - utilisant TimeAnalysisDto
        public List<OptimalTimeDto> BestPostingTimes { get; set; } = new();
        public Dictionary<int, double> HourlyPerformance { get; set; } = new();
        public Dictionary<string, double> DayOfWeekPerformance { get; set; } = new();
        public Dictionary<string, double> SeasonalTrends { get; set; } = new();
        public List<ActivityPatternDto> AudienceActivityPatterns { get; set; } = new();
    }

    /// <summary>
    /// Données par heure
    /// </summary>
    public class HourlyDataDto
    {
        public int Hour { get; set; }
        public required string HourLabel { get; set; }
        public int Activities { get; set; }
        public int Engagements { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// Données par jour
    /// </summary>
    public class DailyDataDto
    {
        public int DayOfWeek { get; set; }
        public required string DayName { get; set; }
        public int Activities { get; set; }
        public int Engagements { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// Données par semaine
    /// </summary>
    public class WeeklyDataDto
    {
        public int WeekNumber { get; set; }
        public DateTime WeekStart { get; set; }
        public DateTime WeekEnd { get; set; }
        public int Activities { get; set; }
        public int Engagements { get; set; }
        public double EngagementRate { get; set; }
    }

    /// <summary>
    /// Contenu top performant
    /// </summary>
    public class TopContentDto
    {
        public required string Period { get; set; }
        public required string Metric { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<TopContentItemDto> Items { get; set; }
        public int TotalItems { get; set; }
        public double AverageScore { get; set; }
    }

    /// <summary>
    /// Analytics de comparaison
    /// </summary>
    public class ComparisonAnalyticsDto
    {
        public required ComparisonPeriodDto Period1 { get; set; }
        public required ComparisonPeriodDto Period2 { get; set; }
        public required ComparisonMetricsDto Comparison { get; set; }
        public required List<ComparisonTrendDto> TrendComparison { get; set; }
        public required string Summary { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public string ComparisonType { get; set; } = "Periods";
        public AnalyticsMetricsDto PrimaryMetrics { get; set; } = new();
        public AnalyticsMetricsDto SecondaryMetrics { get; set; } = new();
        public Dictionary<string, double> PerformanceDelta { get; set; } = new();
        public List<string> Insights { get; set; } = new();
    }

    /// <summary>
    /// Période de comparaison
    /// </summary>
    public class ComparisonPeriodDto
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required string Label { get; set; }
        public required OverviewMetricsDto Metrics { get; set; }
    }

    /// <summary>
    /// Métriques de comparaison
    /// </summary>
    public class ComparisonMetricsDto
    {
        public double PostsChange { get; set; }
        public double ViewsChange { get; set; }
        public double EngagementsChange { get; set; }
        public double ConversionsChange { get; set; }
        public double RevenueChange { get; set; }
        public required string Trend { get; set; }
    }

    /// <summary>
    /// Tendance de comparaison
    /// </summary>
    public class ComparisonTrendDto
    {
        public DateTime Date { get; set; }
        public double Period1Value { get; set; }
        public double Period2Value { get; set; }
        public double Difference { get; set; }
        public double PercentChange { get; set; }
    }

    /// <summary>
    /// Résultat d'export analytics
    /// </summary>
    public class ExportAnalyticsResultDto
    {
        public required string ExportId { get; set; }
        public required string Format { get; set; }
        public required string FileName { get; set; }
        public long FileSizeBytes { get; set; }
        public DateTime GeneratedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public required string DownloadUrl { get; set; }
        public required List<string> IncludedMetrics { get; set; }
        public required ExportStatusDto Status { get; set; }
    
        // Propriété pour compatibilité
        public byte[] Data { get; set; } = Array.Empty<byte>();
    }

    /// <summary>
    /// Statut d'export
    /// </summary>
    public class ExportStatusDto
    {
        public required string Status { get; set; } // Processing, Completed, Failed
        public int Progress { get; set; } // 0-100
        public string? ErrorMessage { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    /// <summary>
    /// Analytics par objectifs
    /// </summary>
    public class GoalAnalyticsDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<GoalProgressDto> Goals { get; set; }
        public double OverallProgress { get; set; }
        public int CompletedGoals { get; set; }
        public int TotalGoals { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public int PendingGoals { get; set; }
        public List<GoalTrendDto> GoalTrends { get; set; } = new();
    }

    /// <summary>
    /// Progrès d'objectif
    /// </summary>
    public class GoalProgressDto
    {
        public required Guid GoalId { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public double TargetValue { get; set; }
        public double CurrentValue { get; set; }
        public double Progress { get; set; } // 0-100
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public required string Status { get; set; }
    }

    /// <summary>
    /// Tendance d'objectif
    /// </summary>
    public class GoalTrendDto
    {
        public required Guid GoalId { get; set; }
        public DateTime Date { get; set; }
        public double Value { get; set; }
        public double Progress { get; set; }
        public required string Status { get; set; }
    }

    /// <summary>
    /// Analytics temps réel
    /// </summary>
    public class RealtimeAnalyticsDto
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public required RealtimeMetricsDto Current { get; set; }
        public required List<RecentActivityDto> RecentActivity { get; set; }
        public required List<RealtimeTrendDto> ShortTermTrends { get; set; }
        public required RealtimeAlertsDto Alerts { get; set; }
        public int RefreshIntervalSeconds { get; set; } = 30;
    
        // Propriétés supplémentaires pour compatibilité
        public int ActiveUsers { get; set; }
        public int CurrentViews { get; set; }
        public int LiveEngagements { get; set; }
        public Dictionary<string, int> PlatformActivity { get; set; } = new();
    }

    /// <summary>
    /// Métriques temps réel
    /// </summary>
    public class RealtimeMetricsDto
    {
        public int ActiveUsers { get; set; }
        public int ViewsLast24h { get; set; }
        public int EngagementsLast24h { get; set; }
        public int PostsToday { get; set; }
        public double CurrentEngagementRate { get; set; }
        public int PendingNotifications { get; set; }
    }

    /// <summary>
    /// Activité temps réel
    /// </summary>
    public class RealtimeActivityDto
    {
        public DateTime Timestamp { get; set; }
        public required string Type { get; set; } // View, Like, Share, Comment, Post
        public required string Platform { get; set; }
        public required string Content { get; set; }
        public string? UserId { get; set; }
        public required string Location { get; set; }
    }

    /// <summary>
    /// Activité récente pour compatibilité
    /// </summary>
    public class RecentActivityDto
    {
        public DateTime Timestamp { get; set; }
        public required string Type { get; set; }
        public required string Description { get; set; }
        public string? Platform { get; set; }
        public string? UserId { get; set; }
    }

    /// <summary>
    /// Tendance temps réel
    /// </summary>
    public class RealtimeTrendDto
    {
        public DateTime Time { get; set; }
        public required string Metric { get; set; }
        public double Value { get; set; }
        public double Change { get; set; }
    }

    /// <summary>
    /// Alertes temps réel
    /// </summary>
    public class RealtimeAlertsDto
    {
        public required List<RealtimeAlertDto> Active { get; set; }
        public int TotalAlerts { get; set; }
        public int CriticalAlerts { get; set; }
        public int WarningAlerts { get; set; }
    }

    /// <summary>
    /// Alerte temps réel
    /// </summary>
    public class RealtimeAlertDto
    {
        public required Guid Id { get; set; }
        public required string Type { get; set; } // Critical, Warning, Info
        public required string Title { get; set; }
        public required string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        public string? ActionUrl { get; set; }
    }

    // === DTOs MANQUANTS POUR L'INTERFACE IAnalyticsService ===

    /// <summary>
    /// DTO de tendance analytics pour l'interface
    /// </summary>
    public class AnalyticsTrendDto
    {
        public required string Period { get; set; }
        public required string Metric { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<TrendDataPointDto> DataPoints { get; set; }
        public double TotalGrowth { get; set; }
        public double AverageGrowth { get; set; }
        public TrendDataPointDto? BestPeriod { get; set; }
        public TrendDataPointDto? WorstPeriod { get; set; }
    }

    /// <summary>
    /// DTO d'analyse temporelle pour l'interface
    /// </summary>
    public class TimeAnalysisDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<HourlyDataDto> HourlyData { get; set; }
        public required List<DailyDataDto> DailyData { get; set; }
        public required List<WeeklyDataDto> WeeklyData { get; set; }
        public required string BestHour { get; set; }
        public required string BestDay { get; set; }
        public required string BestWeek { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public List<OptimalTimeDto> BestPostingTimes { get; set; } = new();
        public Dictionary<int, double> HourlyPerformance { get; set; } = new();
        public Dictionary<string, double> DayOfWeekPerformance { get; set; } = new();
        public Dictionary<string, double> SeasonalTrends { get; set; } = new();
        public List<ActivityPatternDto> AudienceActivityPatterns { get; set; } = new();
    }

    /// <summary>
    /// Requête de comparaison pour l'interface
    /// </summary>
    public class ComparisonRequest
    {
        public DateTime Period1Start { get; set; }
        public DateTime Period1End { get; set; }
        public DateTime Period2Start { get; set; }
        public DateTime Period2End { get; set; }
        public required List<string> Metrics { get; set; }
        public string? Platform { get; set; }
        public string? GroupBy { get; set; }
        public string ComparisonType { get; set; } = "Periods";
    }

    /// <summary>
    /// Requête d'export analytics
    /// </summary>
    public class AnalyticsExportRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required string Format { get; set; } // CSV, Excel, PDF, JSON
        public required List<string> IncludedMetrics { get; set; }
        public string? Platform { get; set; }
        public bool IncludeCharts { get; set; }
        public string? ReportName { get; set; }
    }

    /// <summary>
    /// Événement analytics pour tracking
    /// </summary>
    public class AnalyticsEventDto
    {
        public required Guid Id { get; set; }
        public required string EventType { get; set; }
        public required string Platform { get; set; }
        public Guid? PostId { get; set; }
        public Guid? UserId { get; set; }
        public required Dictionary<string, object> Properties { get; set; }
        public DateTime Timestamp { get; set; }
        public string? SessionId { get; set; }
        public string? UserAgent { get; set; }
        public string? IpAddress { get; set; }
    }

    /// <summary>
    /// Insights analytics générés automatiquement
    /// </summary>
    public class AnalyticsInsightDto
    {
        public required Guid Id { get; set; }
        public required string Type { get; set; } // Opportunity, Warning, Achievement, Recommendation
        public required string Title { get; set; }
        public required string Description { get; set; }
        public required string Category { get; set; } // Performance, Engagement, Conversion, Growth
        public double Impact { get; set; } // 0-10 scale
        public DateTime GeneratedAt { get; set; }
        public bool IsRead { get; set; }
        public string? ActionUrl { get; set; }
        public required Dictionary<string, object> Data { get; set; }
    
        // Propriété pour compatibilité
        public DateTime CreatedAt => GeneratedAt;
        public string Recommendation => Description;
    }

    /// <summary>
    /// Configuration analytics
    /// </summary>
    public class AnalyticsConfigDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public bool IsEnabled { get; set; }
        public required Dictionary<string, object> Settings { get; set; }
        public required List<string> TrackedMetrics { get; set; }
        public int RefreshIntervalMinutes { get; set; }
        public int DataRetentionDays { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public Guid UserId { get; set; }
        public bool TrackingEnabled { get; set; }
        public List<string>? EnabledMetrics { get; set; }
        public List<AnalyticsGoalDto> Goals { get; set; } = new();
        public List<AnalyticsAlertDto> Alerts { get; set; } = new();
        public Dictionary<string, string> CustomDimensions { get; set; } = new();
    }

    /// <summary>
    /// Objectif analytics
    /// </summary>
    public class AnalyticsGoalDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public double TargetValue { get; set; }
        public double CurrentValue { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Alerte analytics
    /// </summary>
    public class AnalyticsAlertDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Condition { get; set; }
        public double Threshold { get; set; }
        public bool IsActive { get; set; }
        public required string NotificationMethod { get; set; }
    }

    /// <summary>
    /// Mise à jour de configuration analytics
    /// </summary>
    public class UpdateAnalyticsConfigDto
    {
        public string? Name { get; set; }
        public bool? IsEnabled { get; set; }
        public Dictionary<string, object>? Settings { get; set; }
        public List<string>? TrackedMetrics { get; set; }
        public int? RefreshIntervalMinutes { get; set; }
        public int? DataRetentionDays { get; set; }
    
        // Propriétés supplémentaires pour compatibilité
        public bool? TrackingEnabled => IsEnabled;
        public List<string>? EnabledMetrics => TrackedMetrics;
        public Dictionary<string, string>? CustomDimensions { get; set; }
    }

    /// <summary>
    /// Rapport analytics personnalisé
    /// </summary>
    public class AnalyticsReportDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Description { get; set; }
        public required string ReportType { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required List<string> IncludedMetrics { get; set; }
        public required Dictionary<string, object> Data { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string? DownloadUrl { get; set; }
        public string Status { get; set; } = "Completed";
    
        // Propriétés supplémentaires pour compatibilité
        public Guid UserId { get; set; }
        public List<string>? Metrics { get; set; }
        public Dictionary<string, object> Filters { get; set; } = new();
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt => GeneratedAt;
    }

    /// <summary>
    /// Création de rapport analytics
    /// </summary>
    public class CreateAnalyticsReportDto
    {
        [Required]
        public required string Name { get; set; }
    
        public string? Description { get; set; }
    
        [Required]
        public required string ReportType { get; set; }
    
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    
        [Required]
        public required List<string> IncludedMetrics { get; set; }
    
        public Dictionary<string, object>? Parameters { get; set; }
        public string? Format { get; set; } = "JSON";
    
        // Propriétés supplémentaires pour compatibilité
        public List<string> Metrics => IncludedMetrics;
        public Dictionary<string, object> Filters => Parameters ?? new();
    }

    /// <summary>
    /// Résumé analytics global
    /// </summary>
    public class AnalyticsSummaryDto
    {
        public required string Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public required OverviewMetricsDto Metrics { get; set; }
        public required List<PlatformMetricDto> TopPlatforms { get; set; }
        public required List<TopContentItemDto> TopContent { get; set; }
        public required List<AnalyticsInsightDto> KeyInsights { get; set; }
        public required List<TrendDataPointDto> Trends { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    
        // Propriétés supplémentaires pour compatibilité
        public DateTime PeriodStart => StartDate;
        public DateTime PeriodEnd => EndDate;
        public Dictionary<string, double> KeyMetrics { get; set; } = new();
        public List<string> TopPerformers { get; set; } = new();
        public List<string> Insights { get; set; } = new();
    }

}
