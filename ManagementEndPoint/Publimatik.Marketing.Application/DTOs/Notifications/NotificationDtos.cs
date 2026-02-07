using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Notifications
{
    /// <summary>
    /// ?? DTO pour les notifications utilisatUS
    /// </summary>
    public record NotificationDto
    {
        public required Guid Id { get; set; }
        public required Guid UserId { get; set; }
        public required string Type { get; set; }
        public required string Category { get; set; }
        public required string Title { get; set; }
        public required string Message { get; set; }
        public string? Data { get; set; }
        public string? ActionUrl { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public required string Priority { get; set; } // High, Medium, Low
        public string? Icon { get; set; }
        public string? Color { get; set; }
    }

    /// <summary>
    /// ?? R�sultat pagin� g�n�rique
    /// </summary>
    public record PagedResult<T>
    {
        public required List<T> Items { get; set; }
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }

    /// <summary>
    /// ?? Statistiques des notifications
    /// </summary>
    public record NotificationStatsDto
    {
        public int TotalNotifications { get; set; }
        public int UnreadNotifications { get; set; }
        public int ReadNotifications { get; set; }
        public double ReadRate { get; set; }
        public required List<NotificationStatsByCategoryDto> ByCategory { get; set; }
        public required List<NotificationStatsByTypeDto> ByType { get; set; }
        public required List<NotificationTrendDto> Trends { get; set; }
    }

    /// <summary>
    /// ?? Statistiques par cat�gorie
    /// </summary>
    public record NotificationStatsByCategoryDto
    {
        public required string Category { get; set; }
        public int Count { get; set; }
        public int UnreadCount { get; set; }
        public double ReadRate { get; set; }
    }

    /// <summary>
    /// ?? Statistiques par type
    /// </summary>
    public record NotificationStatsByTypeDto
    {
        public required string Type { get; set; }
        public int Count { get; set; }
        public int UnreadCount { get; set; }
        public double ReadRate { get; set; }
        public double ClickThroughRate { get; set; }
    }

    /// <summary>
    /// ?? Tendance des notifications
    /// </summary>
    public record NotificationTrendDto
    {
        public required DateTime Date { get; set; }
        public int TotalSent { get; set; }
        public int TotalRead { get; set; }
        public double ReadRate { get; set; }
        public double ClickRate { get; set; }
    }

    /// <summary>
    /// ?? Pr�f�rences de notification
    /// </summary>
    public record NotificationPreferencesDto
    {
        public required Guid UserId { get; set; }
        public bool EmailNotifications { get; set; }
        public bool PushNotifications { get; set; }
        public bool InAppNotifications { get; set; }
        public bool SmsNotifications { get; set; }
        public required List<NotificationCategoryPreferenceDto> Categories { get; set; }
        public required NotificationTimingDto Timing { get; set; }
        public string? Language { get; set; }
        public string? Timezone { get; set; }
        public Dictionary<string, bool>? NotificationTypes { get; internal set; }
    }

    /// <summary>
    /// ??? Pr�f�rence par cat�gorie
    /// </summary>
    public record NotificationCategoryPreferenceDto
    {
        public required string Category { get; set; }
        public bool EmailEnabled { get; set; }
        public bool PushEnabled { get; set; }
        public bool InAppEnabled { get; set; }
        public bool SmsEnabled { get; set; }
        public required string Frequency { get; set; } // Immediate, Hourly, Daily, Weekly, Never
    }

    /// <summary>
    /// ? Configuration temporelle des notifications
    /// </summary>
    public record NotificationTimingDto
    {
        public bool DoNotDisturb { get; set; }
        public TimeSpan DoNotDisturbStart { get; set; }
        public TimeSpan DoNotDisturbEnd { get; set; }
        public required List<string> AllowedDays { get; set; } // Monday, Tuesday, etc.
        public TimeSpan PreferredTimeStart { get; set; }
        public TimeSpan PreferredTimeEnd { get; set; }
        public int MaxNotificationsPerHour { get; set; }
    }

    /// <summary>
    /// ?? Mise � jour des pr�f�rences
    /// </summary>
    public record UpdateNotificationPreferencesDto
    {
        public bool? EmailNotifications { get; set; }
        public bool? PushNotifications { get; set; }
        public bool? InAppNotifications { get; set; }
        public bool? SmsNotifications { get; set; }
        public List<NotificationCategoryPreferenceDto>? Categories { get; set; }
        public NotificationTimingDto? Timing { get; set; }
        public string? Language { get; set; }
        public string? Timezone { get; set; }
        public Dictionary<string, bool>? NotificationTypes { get; internal set; }
    }

    /// <summary>
    /// ?? Cr�ation d'une notification
    /// </summary>
    public record CreateNotificationDto
    {
        [Required]
        public required Guid UserId { get; set; }

        [Required]
        [StringLength(50)]
        public required string Type { get; set; }

        [Required]
        [StringLength(50)]
        public required string Category { get; set; }

        [Required]
        [StringLength(200)]
        public required string Title { get; set; }

        [Required]
        [StringLength(1000)]
        public required string Message { get; set; }

        public Dictionary<string, object>? Data { get; set; }
        public string? ActionUrl { get; set; }
        public DateTime? ExpiresAt { get; set; }

        [StringLength(20)]
        public string Priority { get; set; } = "Medium";

        public string? Icon { get; set; }
        public string? Color { get; set; }
    }

    /// <summary>
    /// ?? Notification de diffusion
    /// </summary>
    public record CreateBroadcastNotificationDto
    {
        [Required]
        [StringLength(50)]
        public required string Type { get; set; }

        [Required]
        [StringLength(50)]
        public required string Category { get; set; }

        [Required]
        [StringLength(200)]
        public required string Title { get; set; }

        [Required]
        [StringLength(1000)]
        public required string Message { get; set; }

        public string? Data { get; set; }
        public string? ActionUrl { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string Priority { get; set; } = "Medium";
        public string? Icon { get; set; }
        public string? Color { get; set; }

        // Crit�res de diffusion
        public List<Guid>? TargetUserIds { get; set; }
        public List<string>? TargetRoles { get; set; }
        public List<string>? TargetTags { get; set; }
        public string? TargetSegment { get; set; }
        public bool IncludeAllUsers { get; set; }
    
        // Options de diffusion
        public DateTime? ScheduleAt { get; set; }
        public bool SendEmail { get; set; }
        public bool SendPush { get; set; }
        public bool SendInApp { get; set; } = true;
        public bool SendSms { get; set; }
    }

    /// <summary>
    /// ?? R�sultat de diffusion
    /// </summary>
    public record BroadcastResultDto
    {
        public required Guid BroadcastId { get; set; }
        public required string Status { get; set; } // Scheduled, Processing, Completed, Failed
        public int TargetCount { get; set; }
        public int SentCount { get; set; }
        public int FailedCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? Error { get; set; }
    }

    /// <summary>
    /// ?? Statut de diffusion d�taill�
    /// </summary>
    public record BroadcastStatusDto
    {
        public required Guid BroadcastId { get; set; }
        public required string Title { get; set; }
        public required string Status { get; set; }
        public int TargetCount { get; set; }
        public int SentCount { get; set; }
        public int DeliveredCount { get; set; }
        public int ReadCount { get; set; }
        public int ClickedCount { get; set; }
        public int FailedCount { get; set; }
        public double DeliveryRate { get; set; }
        public double ReadRate { get; set; }
        public double ClickRate { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public TimeSpan? Duration { get; set; }
        public List<BroadcastErrorDto>? Errors { get; set; }
        public required List<BroadcastChannelStatusDto> ChannelStatus { get; set; }
    }

    /// <summary>
    /// ?? ErrUS de diffusion
    /// </summary>
    public record BroadcastErrorDto
    {
        public required Guid UserId { get; set; }
        public required string Channel { get; set; }
        public required string Error { get; set; }
        public DateTime OccurredAt { get; set; }
    }

    /// <summary>
    /// ?? Statut par canal de diffusion
    /// </summary>
    public record BroadcastChannelStatusDto
    {
        public required string Channel { get; set; }
        public bool IsEnabled { get; set; }
        public int Sent { get; set; }
        public int Delivered { get; set; }
        public int Failed { get; set; }
        public double DeliveryRate { get; set; }
    }

    /// <summary>
    /// ?? Test de notification
    /// </summary>
    public record TestNotificationDto
    {
        [Required]
        [StringLength(50)]
        public required string Type { get; set; }

        [Required]
        [StringLength(200)]
        public required string Title { get; set; }

        [Required]
        [StringLength(1000)]
        public required string Message { get; set; }

        public string? Data { get; set; }
        public string? ActionUrl { get; set; }
        public bool SendEmail { get; set; }
        public bool SendPush { get; set; }
        public bool SendInApp { get; set; } = true;
        public bool SendSms { get; set; }
    }

    /// <summary>
    /// ?? R�sultat de test
    /// </summary>
    public record TestNotificationResultDto
    {
        public bool Success { get; set; }
        public required string Message { get; set; }
        public required List<TestChannelResultDto> ChannelResults { get; set; }
        public DateTime TestedAt { get; set; } = DateTime.UtcNow;
        public TimeSpan Duration { get; set; }
    }

    /// <summary>
    /// ?? R�sultat par canal de test
    /// </summary>
    public record TestChannelResultDto
    {
        public required string Channel { get; set; }
        public bool Success { get; set; }
        public string? Error { get; set; }
        public TimeSpan Duration { get; set; }
        public required Dictionary<string, object> Details { get; set; }
    }

    /// <summary>
    /// ?? Token de notification push
    /// </summary>
    public record RegisterPushTokenDto
    {
        [Required]
        public required string Token { get; set; }

        [Required]
        [StringLength(20)]
        public required string Platform { get; set; } // iOS, Android, Web

        public string? DeviceId { get; set; }
        public string? DeviceName { get; set; }
        public string? AppVersion { get; set; }
        public string? OsVersion { get; set; }
    }

    /// <summary>
    /// ?? Op�ration en lot
    /// </summary>
    public record BulkOperationResultDto
    {
        public int TotalCount { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
        public double SuccessRate { get; set; }
        public TimeSpan Duration { get; set; }
        public List<string>? Errors { get; set; }
        public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// ?? Abonnement temps r�el
    /// </summary>
    public record RealtimeSubscriptionDto
    {
        public required string SubscriptionToken { get; set; }
        public required string WebSocketUrl { get; set; }
        public required List<string> SupportedEvents { get; set; }
        public DateTime ExpiresAt { get; set; }
        public required Dictionary<string, string> ConnectionParams { get; set; }
    }

    /// <summary>
    /// ?? Template de notification
    /// </summary>
    public record NotificationTemplateDto
    {
        public required Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Type { get; set; }
        public required string Category { get; set; }
        public required string TitleTemplate { get; set; }
        public required string MessageTemplate { get; set; }
        public string? DataTemplate { get; set; }
        public string? ActionUrlTemplate { get; set; }
        public required List<string> Variables { get; set; }
        public string? Icon { get; set; }
        public string? Color { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// ?? Analytics des notifications
    /// </summary>
    public record NotificationAnalyticsDto
    {
        public required string Period { get; set; }
        public required DateTime StartDate { get; set; }
        public required DateTime EndDate { get; set; }
        public required NotificationMetricsDto Metrics { get; set; }
        public required List<NotificationChannelAnalyticsDto> ChannelAnalytics { get; set; }
        public required List<NotificationCategoryAnalyticsDto> CategoryAnalytics { get; set; }
        public required List<NotificationTrendAnalyticsDto> Trends { get; set; }
    }

    /// <summary>
    /// ?? M�triques globales des notifications
    /// </summary>
    public record NotificationMetricsDto
    {
        public int TotalSent { get; set; }
        public int TotalDelivered { get; set; }
        public int TotalRead { get; set; }
        public int TotalClicked { get; set; }
        public int TotalFailed { get; set; }
        public double DeliveryRate { get; set; }
        public double ReadRate { get; set; }
        public double ClickThroughRate { get; set; }
        public double FailureRate { get; set; }
        public TimeSpan AverageDeliveryTime { get; set; }
    }

    /// <summary>
    /// ?? Analytics par canal
    /// </summary>
    public record NotificationChannelAnalyticsDto
    {
        public required string Channel { get; set; }
        public int Sent { get; set; }
        public int Delivered { get; set; }
        public int Read { get; set; }
        public int Clicked { get; set; }
        public int Failed { get; set; }
        public double DeliveryRate { get; set; }
        public double ReadRate { get; set; }
        public double ClickRate { get; set; }
        public TimeSpan AverageDeliveryTime { get; set; }
    }

    /// <summary>
    /// ??? Analytics par cat�gorie
    /// </summary>
    public record NotificationCategoryAnalyticsDto
    {
        public required string Category { get; set; }
        public int Sent { get; set; }
        public int Read { get; set; }
        public int Clicked { get; set; }
        public double ReadRate { get; set; }
        public double ClickRate { get; set; }
        public double EngagementScore { get; set; }
    }

    /// <summary>
    /// ?? Tendances analytiques
    /// </summary>
    public record NotificationTrendAnalyticsDto
    {
        public required DateTime Date { get; set; }
        public int Sent { get; set; }
        public int Delivered { get; set; }
        public int Read { get; set; }
        public int Clicked { get; set; }
        public double DeliveryRate { get; set; }
        public double ReadRate { get; set; }
        public double ClickRate { get; set; }
    }

    /// <summary>
    /// ?? Personnalisation de notification
    /// </summary>
    public record NotificationCustomizationDto
    {
        public required Guid UserId { get; set; }
        public string? DefaultIcon { get; set; }
        public string? DefaultColor { get; set; }
        public string? DefaultSound { get; set; }
        public bool UseCustomBranding { get; set; }
        public string? BrandLogo { get; set; }
        public string? BrandColor { get; set; }
        public required Dictionary<string, NotificationStyleDto> CategoryStyles { get; set; }
    }

    /// <summary>
    /// ?? Style de notification
    /// </summary>
    public record NotificationStyleDto
    {
        public string? Icon { get; set; }
        public string? Color { get; set; }
        public string? Sound { get; set; }
        public string? BackgroundColor { get; set; }
        public string? TextColor { get; set; }
        public bool ShowBadge { get; set; }
    }

    /// <summary>
    /// ?? Historique des notifications
    /// </summary>
    public record NotificationHistoryDto
    {
        public required Guid NotificationId { get; set; }
        public required string Action { get; set; } // Created, Sent, Delivered, Read, Clicked, Failed
        public DateTime Timestamp { get; set; }
        public string? Channel { get; set; }
        public string? Details { get; set; }
        public string? Error { get; set; }
        public required Dictionary<string, object> Metadata { get; set; }
    }

    /// <summary>
    /// ?? Requ�te de filtrage des notifications
    /// </summary>
    public record NotificationFilterDto
    {
        public List<string>? Types { get; set; }
        public List<string>? Categories { get; set; }
        public List<string>? Priorities { get; set; }
        public bool? IsRead { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? SearchTerm { get; set; }
        public List<string>? Tags { get; set; }
    }

    /// <summary>
    /// ?? Notification enrichie avec contexte
    /// </summary>
    public record EnrichedNotificationDto : NotificationDto
    {
        public required List<NotificationHistoryDto> History { get; set; }
        public NotificationAnalyticsDto? Analytics { get; set; }
        public required List<string> Tags { get; set; }
        public string? TemplateName { get; set; }
        public required Dictionary<string, object> Context { get; set; }
    }

    /// <summary>
    /// ??? Configuration avanc�e des notifications
    /// </summary>
    public record AdvancedNotificationConfigDto
    {
        public required Guid UserId { get; set; }
        public bool EnableSmartFiltering { get; set; }
        public bool EnableAIOptimization { get; set; }
        public bool EnableAutoMarkAsRead { get; set; }
        public int AutoMarkAsReadDelayMinutes { get; set; }
        public bool EnableNotificationGrouping { get; set; }
        public string GroupingStrategy { get; set; } = "ByCategory"; // ByCategory, ByType, ByTime, Smart
        public bool EnablePriorityBoost { get; set; }
        public required List<string> BlockedSenders { get; set; }
        public required List<string> VipSenders { get; set; }
        public required Dictionary<string, object> CustomRules { get; set; }
    }

    /// <summary>
    /// ?? DTO pour envoyer une notification
    /// </summary>
    public record SendNotificationDto
    {
        public required List<Guid> RecipientIds { get; set; }
        public required string Title { get; set; }
        public required string Message { get; set; }
        public required string Type { get; set; } // Email, Push, SMS, InApp
        public Dictionary<string, object> Data { get; set; } = new();
        public DateTime? ScheduledFor { get; set; }
        public string? TemplateId { get; set; }
        public Dictionary<string, string> TemplateVariables { get; set; } = new();
        public int Priority { get; set; } = 1; // 1=Low, 2=Normal, 3=High, 4=Critical
        public string? Content { get; internal set; }
    }

    /// <summary>
    /// ?? DTO pour les notifications de diffusion
    /// </summary>
    public record BroadcastNotificationDto
    {
        public required string Title { get; set; }
        public required string Message { get; set; }
        public required List<string> Types { get; set; } // Email, Push, SMS, InApp
        public required Dictionary<string, object> TargetCriteria { get; set; }
        public DateTime? ScheduledFor { get; set; }
        public string? TemplateId { get; set; }
        public Dictionary<string, string> TemplateVariables { get; set; } = new();
        public bool RequireConfirmation { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public List<Guid> UserIds { get; internal set; } = new();
        public string? Type { get; internal set; }
    }

    /// <summary>
    /// ?? DTO pour le résultat de diffusion
    /// </summary>
    public record BroadcastNotificationResultDto
    {
        public Guid BroadcastId { get; set; }
        public bool Success { get; set; }
        public int TargetedUsers { get; set; }
        public int SentNotifications { get; set; }
        public int FailedNotifications { get; set; }
        public DateTime SentAt { get; set; }
        public List<string> Errors { get; set; } = new();
        public Dictionary<string, int> TypeBreakdown { get; set; } = new(); // Email: 100, Push: 50, etc.
    }

    /// <summary>
    /// ?? DTO pour cr�er un template de notification
    /// </summary>
    public record CreateNotificationTemplateDto
    {
        public required string Name { get; set; }
        public required string Type { get; set; } // Email, Push, SMS, InApp
        public required string Template { get; set; }
        public string? Subject { get; set; } // Pour les emails
        public required List<string> RequiredVariables { get; set; }
        public Dictionary<string, object> DefaultValues { get; set; } = new();
        public bool IsActive { get; set; } = true;
        public string? Description { get; set; }
    }
}