using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Infrastructure.Converters;
using Publimatik.Marketing.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Publimatik.Marketing.Infrastructure.Data;

public class PublimatikDbContext : DbContext
{
    // Singleton pour les options JSON par défaut afin d'éviter de recréer à chaque fois
    private static readonly System.Text.Json.JsonSerializerOptions DefaultJsonOptions = new();

    public PublimatikDbContext(DbContextOptions<PublimatikDbContext> options) : base(options)
    {
    }
    //Trial
    public DbSet<Trial> Trials { get; set; }

    // Entités existantes
    public DbSet<User> Users { get; set; }
    public DbSet<Post> Posts { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<ContentIdea> ContentIdeas { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<GlobalSetting> GlobalSettings { get; set; }

    // Entités pour les réseaux sociaux
    public DbSet<SocialMediaAccount> SocialMediaAccounts { get; set; }

    // Nouvelles entités pour la publication automatique
    public DbSet<PublishingJobQueue> PublishingJobQueues { get; set; }
    public DbSet<SocialMediaPublishLog> SocialMediaPublishLogs { get; set; }

    // Nouvelles entités pour l'upload de médias
    public DbSet<MediaUpload> MediaUploads { get; set; }
    public DbSet<MediaProcessingJob> MediaProcessingJobs { get; set; }

    // Entités pour les posts avancés
    public DbSet<PostMedia> PostMedias { get; set; }
    public DbSet<PostPlatformStatus> PostPlatformStatuses { get; set; }
    public DbSet<Platform> Platforms { get; set; }

    // Nouvelles entités pour la gestion des fonctionnalités par plan
    public DbSet<PlanFeature> PlanFeatures { get; set; }
    public DbSet<FeatureUsage> FeatureUsages { get; set; }

    // === NOUVELLES ENTITÉS MULTILINGUES ===
    
    // Système de langues et internationalisation
    public DbSet<SupportedLanguage> SupportedLanguages { get; set; }
    public DbSet<I18nText> I18nTexts { get; set; }

    // Système de r?les et permissions
    public DbSet<Role> Roles { get; set; }
    public DbSet<Permission> Permissions { get; set; }
    public DbSet<RolePermission> RolePermissions { get; set; }

    // Entreprises et organisations
    public DbSet<Company> Companies { get; set; }
    public DbSet<CompanyActivity> CompanyActivities { get; set; }
    public DbSet<MarketingPreferences> MarketingPreferences { get; set; }

    // Articles de blog
    public DbSet<Article> Articles { get; set; }
    public DbSet<ArticleTranslation> ArticleTranslations { get; set; }
    public DbSet<ArticleCategory> ArticleCategories { get; set; }
    public DbSet<ArticleCategoryTranslation> ArticleCategoryTranslations { get; set; }
    public DbSet<ArticleTag> ArticleTags { get; set; }
    public DbSet<ArticleTagTranslation> ArticleTagTranslations { get; set; }
    public DbSet<ArticleTagAssociation> ArticleTagAssociations { get; set; }

    // Interactions articles
    public DbSet<ArticleLike> ArticleLikes { get; set; }
    public DbSet<ArticleShare> ArticleShares { get; set; }
    public DbSet<ArticleView> ArticleViews { get; set; }
    public DbSet<ArticleComment> ArticleComments { get; set; }
    public DbSet<ArticleCollection> ArticleCollections { get; set; }
    public DbSet<ArticleCollectionTranslation> ArticleCollectionTranslations { get; set; }
    public DbSet<ArticleCollectionItem> ArticleCollectionItems { get; set; }

    // Système de contact
    public DbSet<ContactRequest> ContactRequests { get; set; }
    public DbSet<ContactResponse> ContactResponses { get; set; }
    public DbSet<ContactNotification> ContactNotifications { get; set; }
    public DbSet<ContactSetting> ContactSettings { get; set; }
    public DbSet<ContactEmailTemplate> ContactEmailTemplates { get; set; }

    // Abonnements multilingues
    public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
    public DbSet<SubscriptionPlanTranslation> SubscriptionPlanTranslations { get; set; }
    public DbSet<SubscriptionMultilingual> SubscriptionsMultilingual { get; set; }

    // Médias et notifications multilingues
    public DbSet<MediaUploadMultilingual> MediaUploadsMultilingual { get; set; }
    public DbSet<MediaTranslation> MediaTranslations { get; set; }
    public DbSet<NotificationPreference> NotificationPreferences { get; set; }

    // Paramètres et système
    public DbSet<AppSetting> AppSettings { get; set; }
    public DbSet<AppSettingTranslation> AppSettingTranslations { get; set; }
    public DbSet<SettingsAudit> SettingsAudits { get; set; }
    public DbSet<AnalyticsEvent> AnalyticsEvents { get; set; }
    public DbSet<Theme> Themes { get; set; }
    public DbSet<WebhookMultilingual> WebhooksMultilingual { get; set; }
    // Nouvelles entités alignées sur schéma PostgreSQL
    public DbSet<Publimatik.Marketing.Domain.Entities.Collaboration.Conversation> Conversations { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Collaboration.ConversationParticipant> ConversationParticipants { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Collaboration.Message> Messages { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Collaboration.MessageTranslation> MessageTranslations { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Content.Page> Pages { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Content.PageTranslation> PageTranslations { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Localization.SessionLanguagePreference> SessionLanguagePreferences { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Localization.UserLanguagePreference> UserLanguagePreferences { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Localization.UserLanguageDetection> UserLanguageDetections { get; set; }
    public DbSet<Publimatik.Marketing.Domain.Entities.Webhooks.WebhookLog> WebhookLogs { get; set; }

    // === NOUVELLES ENTITÉS POUR LES REPOSITORIES ===
    
    // Nouvelles entités pour les repositories manquants
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<Webhook> Webhooks { get; set; }
    public DbSet<WebhookCallLog> WebhookCallLogs { get; set; }
    public DbSet<Template> Templates { get; set; }
    public DbSet<Report> Reports { get; set; }
    public DbSet<Integration> Integrations { get; set; }
    public DbSet<IntegrationLog> IntegrationLogs { get; set; }
    public DbSet<Backup> Backups { get; set; }
    public DbSet<BackupSchedule> BackupSchedules { get; set; }
    public DbSet<AnalyticsData> AnalyticsData { get; set; }
    public DbSet<AnalyticsAggregation> AnalyticsAggregations { get; set; }
    public DbSet<AnalyticsMetricConfig> AnalyticsMetricConfigs { get; set; }
    // Table de révocation des tokens
    public DbSet<Publimatik.Marketing.Domain.Entities.Security.TokenRevocationEntry> TokenRevocationEntries { get; set; }
    
    // === ENTITÉS POUR SUBSCRIPTION SERVICE ===
    
    // Entités pour l'historique des abonnements et promotions
    public DbSet<SubscriptionHistory> SubscriptionHistories { get; set; }
    public DbSet<Promotion> Promotions { get; set; }
    public DbSet<PromoCode> PromoCodes { get; set; } // Ajout de l'entité PromoCode

    /// <summary>
    /// ? CORRECTION POSTGRESQL UTC: Override SaveChanges pour conversion UTC automatique
    /// </summary>
    public override int SaveChanges()
    {
        this.EnsureUtcDateTimes();
        return base.SaveChanges();
    }

    /// <summary>
    /// ? CORRECTION POSTGRESQL UTC: Override SaveChangesAsync pour conversion UTC automatique
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        this.EnsureUtcDateTimes();
        return await base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// ? CORRECTION POSTGRESQL UTC: Configure EF Core pour convertir automatiquement tous les DateTime en UTC
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Configuration automatique pour tous les DateTime et DateTime? en UTC pour PostgreSQL
        configurationBuilder.Properties<DateTime>()
            .HaveConversion<DateTimeUtcConverter>();
            
        configurationBuilder.Properties<DateTime?>()
            .HaveConversion<NullableDateTimeUtcConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuration existante...
        ConfigureExistingEntities(modelBuilder);
        
        // Configuration TokenRevocationEntry
        modelBuilder.Entity<Publimatik.Marketing.Domain.Entities.Security.TokenRevocationEntry>(e =>
        {
            e.ToTable("Tokenrevocationentry");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.TokenHash);
            e.HasIndex(x => x.Jti);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.ExpiresAtUtc);
            e.Property(x => x.TokenHash).IsRequired().HasMaxLength(256);
            e.Property(x => x.RevokedAtUtc).IsRequired();
        });

        // Configuration nouvelles entités multilingues
        ConfigureMultilingualEntities(modelBuilder);

        // Configuration nouvelles entités repositories
        ConfigureRepositoryEntities(modelBuilder);

        // Configuration des entités Trial
        ConfigureTrialEntities(modelBuilder);

        // Configuration AppSettings & audits
        ConfigureAppSettings(modelBuilder);

        // Configuration Collaboration / Conversations
        ConfigureCollaboration(modelBuilder);
        
        // Configuration des entités Post avancées
        ConfigurePostEntities(modelBuilder);
    }
    private void ConfigureTrialEntities(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Trial>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.PlanId).IsRequired();
            entity.Property(e => e.StartDate).IsRequired();
            entity.Property(e => e.EndDate).IsRequired();
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Active");
            entity.Property(e => e.DurationDays).IsRequired().HasDefaultValue(7);
            entity.Property(e => e.ConvertedAt).IsRequired(false);
            entity.Property(e => e.CancellationReason).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired(false);
        });
    }
   
    private void ConfigurePostEntities(ModelBuilder modelBuilder)
    {
        // Configuration Platform
        modelBuilder.Entity<Platform>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        // Configuration PostMedia
        modelBuilder.Entity<PostMedia>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Url).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.ThumbnailUrl).HasMaxLength(1000);
            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.MimeType).HasMaxLength(100);
            entity.Property(e => e.AltText).HasMaxLength(500);
            entity.Property(e => e.IsProcessed).HasDefaultValue(false);
            
            entity.HasOne(e => e.Post)
                .WithMany(p => p.MediaFiles)
                .HasForeignKey(e => e.PostId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.PostId);
            entity.HasIndex(e => new { e.PostId, e.Order });
        });

        // Configuration PostPlatformStatus
        modelBuilder.Entity<PostPlatformStatus>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50).HasDefaultValue("Pending");
            entity.Property(e => e.PublishingError).HasMaxLength(2000);
            entity.Property(e => e.PublishingAttempts).HasDefaultValue(0);
            entity.Property(e => e.MaxRetryAttempts).HasDefaultValue(3);
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            
            entity.HasOne(e => e.Post)
                .WithMany(p => p.PlatformStatuses)
                .HasForeignKey(e => e.PostId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Platform)
                .WithMany()
                .HasForeignKey(e => e.PlatformId)
                .OnDelete(DeleteBehavior.Restrict);
                
            entity.HasIndex(e => e.PostId);
            entity.HasIndex(e => e.PlatformId);
            entity.HasIndex(e => new { e.PostId, e.PlatformId }).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.ScheduledFor);
        });
    }

    private void ConfigureCollaboration(ModelBuilder modelBuilder)
    {
        // Conversation
        modelBuilder.Entity<Publimatik.Marketing.Domain.Entities.Collaboration.Conversation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Type).HasMaxLength(50).HasDefaultValue("direct");
            entity.HasMany(e => e.Participants)
                .WithOne(p => p.Conversation)
                .HasForeignKey(p => p.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ConversationParticipant composite key
        modelBuilder.Entity<Publimatik.Marketing.Domain.Entities.Collaboration.ConversationParticipant>(entity =>
        {
            entity.HasKey(e => new { e.ConversationId, e.UserId });
            entity.Property(e => e.Role).HasMaxLength(50).HasDefaultValue("member");
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Conversation)
                .WithMany(c => c.Participants)
                .HasForeignKey(e => e.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Message
        modelBuilder.Entity<Publimatik.Marketing.Domain.Entities.Collaboration.Message>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Type).HasMaxLength(50).HasDefaultValue("text");
            entity.Property(e => e.Content).HasColumnType("text");
            entity.Property(e => e.Metadata).HasColumnType("jsonb");
            entity.HasOne(e => e.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(e => e.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Sender)
                .WithMany()
                .HasForeignKey(e => e.SenderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.ParentMessage)
                .WithMany()
                .HasForeignKey(e => e.ParentMessageId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // MessageTranslation
        modelBuilder.Entity<Publimatik.Marketing.Domain.Entities.Collaboration.MessageTranslation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Locale).HasMaxLength(10);
            entity.HasOne(e => e.Message)
                .WithMany(m => m.Translations)
                .HasForeignKey(e => e.MessageId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private void ConfigureAppSettings(ModelBuilder modelBuilder)
    {
        // AppSetting
        modelBuilder.Entity<AppSetting>(entity =>
        {
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(100);
            entity.Property(e => e.Type).HasMaxLength(30).HasDefaultValue("String");
            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.IsPublic).HasDefaultValue(false);
            entity.Property(e => e.IsSensitive).HasDefaultValue(false);
            entity.Property(e => e.IsEncrypted).HasDefaultValue(false);
            entity.HasIndex(e => new { e.Category, e.IsPublic });
        });

        // AppSettingTranslation – composite unique constraint
        modelBuilder.Entity<AppSettingTranslation>(entity =>
        {
            entity.HasIndex(e => new { e.SettingKey, e.Locale }).IsUnique();
            entity.Property(e => e.Locale).HasMaxLength(10);
            entity.Property(e => e.Label).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.HasOne(e => e.AppSetting)
                .WithMany(s => s.Translations)
                .HasForeignKey(e => e.SettingKey)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // SettingsAudit
        modelBuilder.Entity<SettingsAudit>(entity =>
        {
            entity.HasIndex(e => e.SettingKey);
            entity.Property(e => e.SettingKey).HasMaxLength(100);
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.Reason).HasMaxLength(500);
            entity.HasOne(e => e.AppSetting)
                .WithMany(s => s.Audits)
                .HasForeignKey(e => e.SettingKey)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.ChangedByUser)
                .WithMany() // pas de collection inverse nécessaire
                .HasForeignKey(e => e.ChangedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private void ConfigureExistingEntities(ModelBuilder modelBuilder)
    {
        // Configuration User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.Role).HasMaxLength(50).HasDefaultValue("User");
            entity.Property(e => e.IsDeleted).HasDefaultValue(false);
            entity.Property(e => e.EmailVerificationToken).HasMaxLength(200);
            entity.Property(e => e.PasswordResetToken).HasMaxLength(200);
            entity.Property(e => e.SecurityStamp).HasMaxLength(100);
            entity.Property(e => e.LockReason).HasMaxLength(255);
            entity.Property(e => e.AllowedIpRanges).HasColumnType("TEXT");
            entity.Property(e => e.PreferencesJson).HasColumnType("TEXT");
            entity.HasIndex(e => e.IsEmailVerified);
            entity.HasIndex(e => e.SecurityLevel);
            entity.HasIndex(e => e.CompanyId);
            
            // Ignorer explicitement toute navigation vers Role pour éviter les shadow properties
            entity.Ignore("RoleId");
        });

        // Configuration Post
        modelBuilder.Entity<Post>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Content).IsRequired();

            entity.Property(e => e.Tags).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions),
                v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, DefaultJsonOptions) ?? new List<string>()
            ).Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2) || (c1 == null && c2 == null),
                c => c == null ? 0 : c.Aggregate(0, (a, v) => HashCode.Combine(a, v != null ? v.GetHashCode() : 0)),
                c => c == null ? new List<string>() : c.ToList()));
            
            entity.HasOne(e => e.User)
                .WithMany(u => u.Posts)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration Subscription
        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Plan).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Currency).IsRequired().HasMaxLength(3).HasDefaultValue("USD"); // ? CORRECTION: US -> USD
            entity.Property(e => e.Amount).HasPrecision(10, 2);
            entity.HasOne(e => e.User)
                .WithMany(u => u.Subscriptions) // relation explicite pour éviter UserId1
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration ContentIdea
        modelBuilder.Entity<ContentIdea>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Description).IsRequired();
        });

        // Configuration AuditLog
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(255);
            entity.Property(e => e.TargetEntityType).HasMaxLength(255);
            entity.Property(e => e.TargetEntityId).HasMaxLength(255);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Details).HasColumnType("TEXT");
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.HasOne(e => e.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration GlobalSetting
        modelBuilder.Entity<GlobalSetting>(entity =>
        {
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(100);
            entity.Property(e => e.Value).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Type).HasMaxLength(20).HasDefaultValue("String");
        });

        // Configuration SocialMediaAccount
        modelBuilder.Entity<SocialMediaAccount>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Platform).IsRequired().HasMaxLength(50);
            entity.Property(e => e.AccountId).IsRequired().HasMaxLength(255);
            entity.Property(e => e.AccountName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.AccessToken).IsRequired();
            entity.Property(e => e.RefreshToken).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            
            // ? CORRECTION: Mapping correct pour éviter shadow properties
            entity.HasOne(e => e.User)
                .WithMany(u => u.SocialMediaAccounts)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => new { e.UserId, e.Platform, e.AccountId });
        });

        // Configuration PublishingJobQueue
        modelBuilder.Entity<PublishingJobQueue>(entity =>
        {
            entity.HasKey(e => e.Id);
            // ? SUPPRESSION: Colonnes redondantes supprimées de l'entité
            // entity.Property(e => e.Title).HasMaxLength(500);
            // entity.Property(e => e.Content).IsRequired();
            // entity.Property(e => e.ImageUrl).HasMaxLength(500);
            
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.PostId).IsRequired();
            entity.Property(e => e.Platform).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Pending");
            entity.Property(e => e.MaxRetryAttempts).HasDefaultValue(3);
            entity.Property(e => e.RetryCount).HasDefaultValue(0);
            entity.Property(e => e.NextRetryAt).IsRequired(false);
            entity.Property(e => e.LastError).HasColumnType("TEXT");
            entity.Property(e => e.ErrorMessage).HasColumnType("TEXT");
            entity.Property(e => e.ScheduledDate).IsRequired();
            entity.Property(e => e.ScheduledFor).IsRequired(false);
            entity.Property(e => e.ProcessedAt).IsRequired(false);
            
            // Relations avec chargement automatique pour les propriétés de commodité
            entity.HasOne(e => e.Post)
                .WithMany()
                .HasForeignKey(e => e.PostId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            // Index pour les performances
            entity.HasIndex(e => new { e.Status, e.ScheduledFor });
            entity.HasIndex(e => new { e.Platform, e.Status });
            entity.HasIndex(e => e.PostId);
            entity.HasIndex(e => e.UserId);
        });

        // Configuration SocialMediaPublishLog
        modelBuilder.Entity<SocialMediaPublishLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Platform).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Action).HasMaxLength(50);
            entity.Property(e => e.Response).HasColumnType("TEXT");
            entity.Property(e => e.ErrorMessage).HasColumnType("TEXT");
            entity.Property(e => e.PublishedAt).IsRequired(false);
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.PublishingJob)
                .WithMany()
                .HasForeignKey(e => e.PublishingJobId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Post)
                .WithMany()
                .HasForeignKey(e => e.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration MediaUpload
        modelBuilder.Entity<MediaUpload>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.OriginalFileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.ContentType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.StoragePath).HasMaxLength(500);
            entity.Property(e => e.ThumbnailPath).HasMaxLength(500);
            entity.Property(e => e.ProcessedPath).HasMaxLength(500);
            entity.Property(e => e.UploadSessionId).HasMaxLength(100);
            entity.Property(e => e.OptimizedPath).HasMaxLength(500);
            entity.Property(e => e.ProcessingStatus).HasMaxLength(50).HasDefaultValue("Pending");

            // ThumbnailUrls JSON array
            entity.Property(e => e.ThumbnailUrls).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions),
                v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, DefaultJsonOptions) ?? new List<string>()
            ).Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2) || (c1 == null && c2 == null),
                c => c == null ? 0 : c.Aggregate(0, (a, v) => HashCode.Combine(a, v != null ? v.GetHashCode() : 0)),
                c => c == null ? new List<string>() : c.ToList()));
            
            // ? CORRECTION: Ajout value comparer pour Metadata sans null propagation
            entity.Property(e => e.Metadata).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, DefaultJsonOptions) ?? new Dictionary<string, object>()
            ).Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<Dictionary<string, object>>(
                (c1, c2) => c1 != null && c2 != null && c1.Count == c2.Count && c1.All(kvp => c2.ContainsKey(kvp.Key) && Equals(kvp.Value, c2[kvp.Key])) || (c1 == null && c2 == null),
                c => c == null ? 0 : c.Aggregate(0, (a, v) => HashCode.Combine(a, v.Key.GetHashCode(), v.Value != null ? v.Value.GetHashCode() : 0)),
                c => c == null ? null : new Dictionary<string, object>(c)));
            
            // ? CORRECTION: Mapping correct pour éviter shadow properties
            entity.HasOne(e => e.User)
                .WithMany(u => u.MediaUploads)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration MediaProcessingJob
        modelBuilder.Entity<MediaProcessingJob>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.JobType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Parameters).HasMaxLength(1000);
            entity.Property(e => e.Result).HasMaxLength(500);
            entity.HasOne(e => e.MediaUpload)
                .WithMany(m => m.ProcessingJobs)
                .HasForeignKey(e => e.MediaUploadId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration PlanFeature
        modelBuilder.Entity<PlanFeature>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SubscriptionPlanId).IsRequired();
            entity.Property(e => e.FeatureCode).IsRequired().HasMaxLength(100);
            entity.Property(e => e.FeatureName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.Category).IsRequired().HasConversion<int>();
            entity.Property(e => e.IsEnabled).HasDefaultValue(true);
            entity.Property(e => e.Limit).HasDefaultValue(-1);
            
            // ? CORRECTION: Définir valeur sentinel pour éviter le warning
            entity.Property(e => e.LimitPeriod).IsRequired().HasConversion<int>()
                .HasDefaultValue(LimitPeriod.Monthly)
                .HasSentinel(LimitPeriod.Daily);
                
            entity.Property(e => e.Configuration).HasMaxLength(2000);
            entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
            entity.Property(e => e.Icon).HasMaxLength(100);
            entity.Property(e => e.IsHighlight).HasDefaultValue(false);
            entity.Property(e => e.CreatedByAdmin).HasMaxLength(255);

            entity.HasIndex(e => new { e.SubscriptionPlanId, e.FeatureCode }).IsUnique();

            entity.HasOne(e => e.SubscriptionPlan)
                .WithMany(p => p.PlanFeatures)
                .HasForeignKey(e => e.SubscriptionPlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration FeatureUsage
        modelBuilder.Entity<FeatureUsage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FeatureCode).IsRequired().HasMaxLength(100);
            entity.Property(e => e.UsageCount).HasDefaultValue(0);
            entity.Property(e => e.Period).IsRequired().HasConversion<int>();
            entity.Property(e => e.Metadata).HasColumnType("TEXT");
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.HasIndex(e => new { e.UserId, e.FeatureCode, e.Period });
            entity.HasIndex(e => e.LastUsed);

            // ? CORRECTION: Mapping correct pour éviter shadow properties
            entity.HasOne(e => e.User)
                .WithMany(u => u.FeatureUsages)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration AnalyticsEvent
        modelBuilder.Entity<AnalyticsEvent>(entity =>
        {
            entity.Property(e => e.EventType).HasMaxLength(100);
            entity.Property(e => e.Source).HasMaxLength(100);
            entity.Property(e => e.SessionId).HasMaxLength(100);
            entity.Property(e => e.EntityType).HasMaxLength(255);
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.Country).HasMaxLength(100);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.UserAgent).HasColumnType("TEXT");
            entity.Property(e => e.Properties).HasColumnType("TEXT");
            entity.HasIndex(e => new { e.EventType, e.Source });
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.CreatedAt);
        });

        // Configuration Notification
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.Type).HasMaxLength(50).HasDefaultValue("Info");
            entity.Property(e => e.Category).HasMaxLength(50).HasDefaultValue("General");
            entity.Property(e => e.ActionUrl).HasMaxLength(500);
            entity.Property(e => e.ActionText).HasMaxLength(100);
            entity.Property(e => e.MetadataJson).HasColumnType("TEXT");
            entity.Property(e => e.ContentJson).HasColumnType("TEXT");
            entity.HasIndex(e => new { e.UserId, e.IsRead });
            entity.HasIndex(e => e.CreatedAt);
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    // Configuration des nouvelles entités pour les repositories
    private void ConfigureRepositoryEntities(ModelBuilder modelBuilder)
    {
        // Configuration Notification
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.Type).HasMaxLength(50).HasDefaultValue("Info");
            entity.Property(e => e.Category).HasMaxLength(50).HasDefaultValue("General");
            entity.Property(e => e.IsRead).HasDefaultValue(false);
            entity.Property(e => e.IsImportant).HasDefaultValue(false);
            entity.Property(e => e.ActionUrl).HasMaxLength(500);
            entity.Property(e => e.ActionText).HasMaxLength(100);
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => new { e.UserId, e.IsRead });
            entity.HasIndex(e => e.CreatedAt);
        });

        // Configuration Webhook
        modelBuilder.Entity<Webhook>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Url).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.HttpMethod).HasMaxLength(10).HasDefaultValue("POST");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.SecretKey).HasMaxLength(500);
            entity.Property(e => e.TimeoutSeconds).HasDefaultValue(30);
            entity.Property(e => e.MaxRetries).HasDefaultValue(3);
            entity.Property(e => e.SuccessCount).HasDefaultValue(0);
            entity.Property(e => e.FailureCount).HasDefaultValue(0);
            
            entity.Property(e => e.Events)
                .HasDefaultValue("[]");
            
            entity.Property(e => e.Headers);
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.IsActive);
        });

        // Configuration Template
        modelBuilder.Entity<Template>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Category).HasMaxLength(100).HasDefaultValue("General");
            entity.Property(e => e.ContentTemplate).IsRequired();
            entity.Property(e => e.IsPublic).HasDefaultValue(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UsageCount).HasDefaultValue(0);
            
            entity.Property(e => e.SupportedPlatforms).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions),
                v => System.Text.Json.JsonSerializer.Deserialize<string[]>(v, DefaultJsonOptions) ?? Array.Empty<string>()
            ).Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<string[]>(
                (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
                a => a == null ? 0 : a.Aggregate(0, (h, s) => HashCode.Combine(h, s == null ? 0 : s.GetHashCode())),
                a => a == null ? Array.Empty<string>() : a.ToArray()
            ));
            
            entity.Property(e => e.Variables).HasConversion(
                v => v != null ? System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions) : null,
                v => v != null ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, DefaultJsonOptions) : null
            ).Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<Dictionary<string, object>?>(
                (d1, d2) => (d1 == null && d2 == null) || (d1 != null && d2 != null && d1.Count == d2.Count && d1.All(kv => d2.ContainsKey(kv.Key) && Equals(d2[kv.Key], kv.Value))),
                d => d == null ? 0 : d.Aggregate(0, (h, kv) => HashCode.Combine(h, kv.Key.GetHashCode(), kv.Value == null ? 0 : kv.Value.GetHashCode())),
                d => d == null ? null : new Dictionary<string, object>(d)
            ));
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.IsPublic);
        });

    // Configuration Report
        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Pending");
            entity.Property(e => e.FilePath).HasMaxLength(1000);
            entity.Property(e => e.FileFormat).HasMaxLength(10);
            entity.Property(e => e.ErrorMessage).HasColumnType("TEXT");
            
            entity.Property(e => e.Parameters).HasConversion(
                v => v != null ? System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions) : null,
                v => v != null ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, DefaultJsonOptions) : null
            ).Metadata.SetValueComparer(new ValueComparer<Dictionary<string, object>?>(
                (d1, d2) => (d1 == null && d2 == null) || (d1 != null && d2 != null && d1.Count == d2.Count && d1.All(kv => d2.ContainsKey(kv.Key) && Equals(d2[kv.Key], kv.Value))),
                d => d == null ? 0 : d.Aggregate(0, (a, v) => HashCode.Combine(a, v.Key.GetHashCode(), v.Value != null ? v.Value.GetHashCode() : 0)),
                d => d == null ? null : new Dictionary<string, object>(d))
            );
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Type);
        });

    // Configuration Integration
        modelBuilder.Entity<Integration>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Inactive");
            entity.Property(e => e.IsActive).HasDefaultValue(false);
            entity.Property(e => e.LastError).HasColumnType("TEXT");
            entity.Property(e => e.SyncCount).HasDefaultValue(0);
            entity.Property(e => e.ErrorCount).HasDefaultValue(0);
            
            entity.Property(e => e.Configuration).HasConversion(
                v => v != null ? System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions) : null,
                v => !string.IsNullOrEmpty(v) ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(v, DefaultJsonOptions) : null
            ).Metadata.SetValueComparer(new ValueComparer<Dictionary<string, string>?>(
                (d1, d2) => (d1 == null && d2 == null) || (d1 != null && d2 != null && d1.Count == d2.Count && d1.All(kv => d2.ContainsKey(kv.Key) && d2[kv.Key] == kv.Value)),
                d => d == null ? 0 : d.Aggregate(0, (a, v) => HashCode.Combine(a, v.Key.GetHashCode(), v.Value.GetHashCode())),
                d => d == null ? null : new Dictionary<string, string>(d)
            ));
            
            entity.Property(e => e.Credentials).HasConversion(
                v => v != null ? System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions) : null,
                v => !string.IsNullOrEmpty(v) ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(v, DefaultJsonOptions) : null
            ).Metadata.SetValueComparer(new ValueComparer<Dictionary<string, string>?>(
                (d1, d2) => (d1 == null && d2 == null) || (d1 != null && d2 != null && d1.Count == d2.Count && d1.All(kv => d2.ContainsKey(kv.Key) && d2[kv.Key] == kv.Value)),
                d => d == null ? 0 : d.Aggregate(0, (a, v) => HashCode.Combine(a, v.Key.GetHashCode(), v.Value.GetHashCode())),
                d => d == null ? null : new Dictionary<string, string>(d)
            ));
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.Status);
        });

        // Configuration IntegrationLog
        modelBuilder.Entity<IntegrationLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Details).HasColumnType("TEXT");
            entity.Property(e => e.ErrorMessage).HasColumnType("TEXT");
            entity.Property(e => e.ItemsProcessed).HasDefaultValue(0);
            
            entity.HasOne(e => e.Integration)
                .WithMany(i => i.IntegrationLogs)
                .HasForeignKey(e => e.IntegrationId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.IntegrationId);
            entity.HasIndex(e => e.CreatedAt);
        });

        // Configuration Backup
        modelBuilder.Entity<Backup>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Type).HasMaxLength(50).HasDefaultValue("Full");
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Pending");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.FilePath).HasMaxLength(1000);
            entity.Property(e => e.StorageLocation).HasMaxLength(255);
            entity.Property(e => e.Checksum).HasMaxLength(255);
            entity.Property(e => e.IsEncrypted).HasDefaultValue(false);
            entity.Property(e => e.EncryptionAlgorithm).HasMaxLength(50);
            entity.Property(e => e.RetentionDays).HasDefaultValue(30);
            entity.Property(e => e.ErrorMessage).HasColumnType("TEXT");
            
            entity.Property(e => e.Metadata).HasConversion(
                v => v != null ? System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions) : null,
                v => v != null ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, DefaultJsonOptions) : null
            );
            
            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
                
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.CreatedAt);
        });

        // Configuration BackupSchedule
        modelBuilder.Entity<BackupSchedule>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.CronExpression).IsRequired().HasMaxLength(100);
            entity.Property(e => e.BackupType).HasMaxLength(50).HasDefaultValue("Full");
            entity.Property(e => e.IsEnabled).HasDefaultValue(true);
            entity.Property(e => e.StorageLocation).HasMaxLength(255);
            entity.Property(e => e.RetentionDays).HasDefaultValue(30);
            entity.Property(e => e.MaxBackupsToKeep).HasDefaultValue(10);
            entity.Property(e => e.EncryptBackup).HasDefaultValue(true);
            entity.Property(e => e.LastStatus).HasMaxLength(50);
            
            entity.Property(e => e.Configuration).HasConversion(
                v => v != null ? System.Text.Json.JsonSerializer.Serialize(v, DefaultJsonOptions) : null,
                v => v != null ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, DefaultJsonOptions) : null
            ).Metadata.SetValueComparer(new ValueComparer<Dictionary<string, object>?>(
                (d1, d2) => (d1 == null && d2 == null) || (d1 != null && d2 != null && d1.Count == d2.Count && d1.All(kv => d2.ContainsKey(kv.Key) && Equals(d2[kv.Key], kv.Value))),
                d => d == null ? 0 : d.Aggregate(0, (h, kv) => HashCode.Combine(h, kv.Key.GetHashCode(), kv.Value == null ? 0 : kv.Value.GetHashCode())),
                d => d == null ? null : new Dictionary<string, object>(d)
            ));
            
            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.IsEnabled);
            entity.HasIndex(e => e.NextRunAt);
        });

        // Configuration AnalyticsData
        modelBuilder.Entity<AnalyticsData>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MetricType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Source).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(100);
            entity.Property(e => e.EntityType).HasMaxLength(100);
            entity.Property(e => e.Value).HasDefaultValue(0);
            entity.Property(e => e.Unit).HasMaxLength(50);
            entity.Property(e => e.SessionId).HasMaxLength(255);
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.Country).HasMaxLength(100);
            entity.Property(e => e.City).HasMaxLength(100);
            
            entity.Property(e => e.Properties);
            
            entity.Property(e => e.Tags);
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
                
            entity.HasIndex(e => e.MetricType);
            entity.HasIndex(e => e.Source);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => new { e.UserId, e.MetricType, e.Timestamp });
        });

        // Configuration AnalyticsAggregation
        modelBuilder.Entity<AnalyticsAggregation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MetricType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.AggregationType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.TimeGranularity).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Value).HasDefaultValue(0);
            entity.Property(e => e.SampleCount).HasDefaultValue(0);
            
            entity.Property(e => e.Dimensions);
            
            entity.HasIndex(e => new { e.MetricType, e.TimeGranularity, e.PeriodStart });
        });

        // Configuration AnalyticsMetricConfig
        modelBuilder.Entity<AnalyticsMetricConfig>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.MetricType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.RetentionDays).HasDefaultValue(90);
            entity.Property(e => e.EnableAggregation).HasDefaultValue(true);
            
            entity.Property(e => e.AggregationTypes);
            
            entity.Property(e => e.TimeGranularities);
            
            entity.Property(e => e.Configuration);
            
            entity.HasIndex(e => e.MetricType).IsUnique();
            entity.HasIndex(e => e.IsActive);
        });

        // Configuration WebhookCallLog
        modelBuilder.Entity<WebhookCallLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.RequestBody).IsRequired();
            entity.Property(e => e.ResponseBody).HasColumnType("TEXT");
            entity.Property(e => e.IsSuccess).HasDefaultValue(false);
            entity.Property(e => e.ErrorMessage).HasColumnType("TEXT");
            
            entity.HasOne(e => e.Webhook)
                .WithMany(w => w.WebhookCallLogs)
                .HasForeignKey(e => e.WebhookId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => e.WebhookId);
            entity.HasIndex(e => e.CreatedAt);
        });

        // Configuration SubscriptionHistory
        modelBuilder.Entity<SubscriptionHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(100);
            entity.Property(e => e.OldValue).HasMaxLength(500);
            entity.Property(e => e.NewValue).HasMaxLength(500);
            entity.Property(e => e.Reason).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.ChangedBy).HasMaxLength(50);
            entity.Property(e => e.Details).HasMaxLength(500);
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.AmountChanged).HasPrecision(10, 2);

            entity.HasOne(e => e.Subscription)
                .WithMany(s => s.History)
                .HasForeignKey(e => e.SubscriptionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.SubscriptionId);
            entity.HasIndex(e => e.Action);
            entity.HasIndex(e => e.Timestamp);
        });

        // Configuration Promotion
        modelBuilder.Entity<Promotion>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Value).HasPrecision(10, 2);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);
            entity.Property(e => e.TargetPlans).HasMaxLength(500);

            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.StartDate);
            entity.HasIndex(e => e.EndDate);
        });

        // Configuration PromoCode
        modelBuilder.Entity<PromoCode>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.DiscountType).IsRequired().HasMaxLength(20);
            entity.Property(e => e.DiscountValue).HasPrecision(10, 2);
            entity.Property(e => e.Currency).IsRequired().HasMaxLength(3).HasDefaultValue("USD");
            entity.Property(e => e.MinimumAmount).HasPrecision(10, 2);
            entity.Property(e => e.MaximumDiscount).HasPrecision(10, 2);
            entity.Property(e => e.MaxUsagePerUser).HasDefaultValue(1);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.UsageCount).HasDefaultValue(0);
            entity.Property(e => e.CreatedBy).HasMaxLength(100);

            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.ExpiresAt);
            entity.HasIndex(e => e.CreatedAt);
        });
    }

    /// <summary>
    /// Seed les fonctionnalités par défaut pour tous les plans
    /// </summary>
    private static void SeedPlanFeatures(ModelBuilder modelBuilder)
    {
        var features = new List<PlanFeature>();
        var featureId = 1;

        // Définitions des fonctionnalités de base
        var featureDefinitions = new[]
        {
            // Fonctionnalités de contenu
            new { Code = "basic_posts", Name = "Publication de posts", Category = FeatureCategory.Content, Icon = "??", Free = 5, Pro = 50, Enterprise = -1 },
            new { Code = "scheduled_posts", Name = "Posts programmés", Category = FeatureCategory.Content, Icon = "?", Free = 5, Pro = 100, Enterprise = -1 },
            new { Code = "post_templates", Name = "Modèles de posts", Category = FeatureCategory.Content, Icon = "??", Free = 3, Pro = 20, Enterprise = -1 },
            
            // Fonctionnalités réseaux sociaux
            new { Code = "social_accounts", Name = "Comptes sociaux", Category = FeatureCategory.SocialMedia, Icon = "??", Free = 2, Pro = 10, Enterprise = -1 },
            new { Code = "multi_platform_publish", Name = "Publication multi-plateforme", Category = FeatureCategory.SocialMedia, Icon = "??", Free = 0, Pro = 1, Enterprise = 1 },
            new { Code = "social_analytics", Name = "Analyses réseaux sociaux", Category = FeatureCategory.Analytics, Icon = "??", Free = 0, Pro = 1, Enterprise = 1 },
            
            // Fonctionnalités IA
            new { Code = "ai_content_generation", Name = "Génération contenu IA", Category = FeatureCategory.AI, Icon = "??", Free = 0, Pro = 20, Enterprise = 100 },
            new { Code = "ai_content_ideas", Name = "Idées de contenu IA", Category = FeatureCategory.AI, Icon = "??", Free = 0, Pro = 50, Enterprise = -1 },
            new { Code = "ai_hashtag_suggestions", Name = "Suggestions hashtags IA", Category = FeatureCategory.AI, Icon = "#??", Free = 0, Pro = 1, Enterprise = 1 },
            
            // Fonctionnalités stockage
            new { Code = "media_storage_gb", Name = "Stockage médias (GB)", Category = FeatureCategory.Storage, Icon = "??", Free = 1, Pro = 10, Enterprise = 100 },
            new { Code = "media_uploads", Name = "Uploads de médias", Category = FeatureCategory.Storage, Icon = "??", Free = 10, Pro = 100, Enterprise = -1 },
            
            // Fonctionnalités analytics
            new { Code = "analytics_reports", Name = "Rapports d'analyse", Category = FeatureCategory.Analytics, Icon = "??", Free = 0, Pro = 10, Enterprise = -1 },
            new { Code = "custom_dashboards", Name = "Tableaux de bord personnalisés", Category = FeatureCategory.Analytics, Icon = "??", Free = 0, Pro = 3, Enterprise = -1 },
            
            // Fonctionnalités API
            new { Code = "api_access", Name = "Accès API", Category = FeatureCategory.API, Icon = "??", Free = 0, Pro = 1000, Enterprise = -1 },
            new { Code = "webhook_integrations", Name = "Intégrations webhook", Category = FeatureCategory.API, Icon = "??", Free = 0, Pro = 5, Enterprise = -1 },
            
            // Fonctionnalités support
            new { Code = "email_support", Name = "Support email", Category = FeatureCategory.Support, Icon = "??", Free = 1, Pro = 1, Enterprise = 1 },
            new { Code = "priority_support", Name = "Support prioritaire", Category = FeatureCategory.Support, Icon = "??", Free = 0, Pro = 0, Enterprise = 1 },
            new { Code = "phone_support", Name = "Support téléphonique", Category = FeatureCategory.Support, Icon = "??", Free = 0, Pro = 0, Enterprise = 1 },
            
            // Fonctionnalités collaboration
            new { Code = "team_members", Name = "Membres d'équipe", Category = FeatureCategory.Collaboration, Icon = "??", Free = 1, Pro = 5, Enterprise = -1 },
            new { Code = "content_approval", Name = "Approbation de contenu", Category = FeatureCategory.Collaboration, Icon = "?", Free = 0, Pro = 0, Enterprise = 1 },
            new { Code = "role_management", Name = "Gestion des rôles", Category = FeatureCategory.Collaboration, Icon = "??", Free = 0, Pro = 0, Enterprise = 1 },
            
            // Fonctionnalités avancées
            new { Code = "custom_branding", Name = "Personnalisation marque", Category = FeatureCategory.Advanced, Icon = "??", Free = 0, Pro = 0, Enterprise = 1 },
            new { Code = "white_labeling", Name = "Marque blanche", Category = FeatureCategory.Advanced, Icon = "???", Free = 0, Pro = 0, Enterprise = 1 },
            new { Code = "advanced_automation", Name = "Automatisation avancée", Category = FeatureCategory.Advanced, Icon = "??", Free = 0, Pro = 10, Enterprise = -1 }
        };

        // GUID fixes pour plans seedés (doivent correspondre ou être alignés avec seeds SubscriptionPlan si existant)
        var freePlanId = Guid.Parse("00000000-0000-0000-0000-0000000000F1");
        var proPlanId = Guid.Parse("00000000-0000-0000-0000-0000000000F2");
        var enterprisePlanId = Guid.Parse("00000000-0000-0000-0000-0000000000F3");

        // (Optionnel) Seed minimal des SubscriptionPlan si pas déjà faits
        modelBuilder.Entity<SubscriptionPlan>().HasData(
            new SubscriptionPlan { Id = freePlanId, Code = "FREE", Name = "Free", Price = 0, Currency = "USD", BillingCycle = 1, IsActive = true, IsDefault = true, SortOrder = 1 },
            new SubscriptionPlan { Id = proPlanId, Code = "PRO", Name = "Pro", Price = 29.99m, Currency = "USD", BillingCycle = 1, IsActive = true, IsDefault = false, SortOrder = 2 },
            new SubscriptionPlan { Id = enterprisePlanId, Code = "ENT", Name = "Enterprise", Price = 99.99m, Currency = "USD", BillingCycle = 1, IsActive = true, IsDefault = false, SortOrder = 3 }
        );

        foreach (var def in featureDefinitions)
        {
            // Free plan
            features.Add(new PlanFeature
            {
                Id = Guid.NewGuid(),
                SubscriptionPlanId = freePlanId,
                FeatureCode = def.Code,
                FeatureName = def.Name,
                Description = $"Fonctionnalité {def.Name} disponible dans le plan Free",
                Category = def.Category,
                IsEnabled = def.Free != 0,
                Limit = def.Free,
                LimitPeriod = LimitPeriod.Monthly,
                DisplayOrder = featureId++,
                Icon = def.Icon,
                IsHighlight = def.Code.Contains("ai") || def.Code.Contains("analytics") || def.Code.Contains("automation"),
                CreatedByAdmin = "System",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });

            // Pro plan
            features.Add(new PlanFeature
            {
                Id = Guid.NewGuid(),
                SubscriptionPlanId = proPlanId,
                FeatureCode = def.Code,
                FeatureName = def.Name,
                Description = $"Fonctionnalité {def.Name} disponible dans le plan Pro",
                Category = def.Category,
                IsEnabled = def.Pro != 0,
                Limit = def.Pro,
                LimitPeriod = LimitPeriod.Monthly,
                DisplayOrder = featureId++,
                Icon = def.Icon,
                IsHighlight = def.Code.Contains("ai") || def.Code.Contains("analytics") || def.Code.Contains("automation"),
                CreatedByAdmin = "System",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });

            // Enterprise plan
            features.Add(new PlanFeature
            {
                Id = Guid.NewGuid(),
                SubscriptionPlanId = enterprisePlanId,
                FeatureCode = def.Code,
                FeatureName = def.Name,
                Description = $"Fonctionnalité {def.Name} disponible dans le plan Enterprise",
                Category = def.Category,
                IsEnabled = def.Enterprise != 0,
                Limit = def.Enterprise,
                LimitPeriod = LimitPeriod.Monthly,
                DisplayOrder = featureId++,
                Icon = def.Icon,
                IsHighlight = def.Code.Contains("ai") || def.Code.Contains("analytics") || def.Code.Contains("automation"),
                CreatedByAdmin = "System",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        }

        modelBuilder.Entity<PlanFeature>().HasData(features);

        // Seed data pour les fonctionnalités par défaut
        // SeedPlanFeatures(modelBuilder);
        
        // Seed data multilingue - Désactivé temporairement pour SQLite
        // SeedMultilingualData(modelBuilder);

        //additional configurations can be added here
        // SeedMultilingualData(modelBuilder);

        //add plan features seeding
        // SeedPlanFeatures(modelBuilder);
    }
    private void SeedMultilingualData(ModelBuilder modelBuilder)
    {
        // Seed des langues supportées
        modelBuilder.Entity<SupportedLanguage>().HasData(
            new SupportedLanguage { Code = "fr", Label = "Français", NativeName = "Français", IsActive = true, IsDefault = true, Direction = "ltr", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new SupportedLanguage { Code = "en", Label = "English", NativeName = "English", IsActive = true, IsDefault = false, Direction = "ltr", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new SupportedLanguage { Code = "es", Label = "Español", NativeName = "Español", IsActive = true, IsDefault = false, Direction = "ltr", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new SupportedLanguage { Code = "de", Label = "Deutsch", NativeName = "Deutsch", IsActive = true, IsDefault = false, Direction = "ltr", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        );

        // Seed des rôles de base
        var roleIds = new { 
            SuperAdmin = Guid.NewGuid(), 
            Admin = Guid.NewGuid(), 
            User = Guid.NewGuid() 
        };

        modelBuilder.Entity<Role>().HasData(
            new Role { Id = roleIds.SuperAdmin, Code = "superadmin", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Role { Id = roleIds.Admin, Code = "admin", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            new Role { Id = roleIds.User, Code = "user", IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow }
        );

        // Seed des permissions de base
        var permissionIds = new {
            ManageUsers = Guid.NewGuid(),
            CreatePost = Guid.NewGuid(),
            ViewAnalytics = Guid.NewGuid(),
            ManageSettings = Guid.NewGuid()
        };

        modelBuilder.Entity<Permission>().HasData(
            new Permission { Id = permissionIds.ManageUsers, Code = "manage_users", Module = "users", IsActive = true, CreatedAt = DateTime.UtcNow },
            new Permission { Id = permissionIds.CreatePost, Code = "create_post", Module = "posts", IsActive = true, CreatedAt = DateTime.UtcNow },
            new Permission { Id = permissionIds.ViewAnalytics, Code = "view_analytics", Module = "analytics", IsActive = true, CreatedAt = DateTime.UtcNow },
            new Permission { Id = permissionIds.ManageSettings, Code = "manage_settings", Module = "settings", IsActive = true, CreatedAt = DateTime.UtcNow }
        );

        // Seed des thèmes de base
        var themeId = Guid.NewGuid();
        modelBuilder.Entity<Theme>().HasData(
            new Theme 
            { 
                Id = themeId,
                Name = "Thème par défaut",
                Code = "default", 
                IsActive = true, 
                IsDefault = true, 
                CssVariables = """{"primaryColor": "#3B82F6", "secondaryColor": "#1E40AF"}""",
                CreatedAt = DateTime.UtcNow, 
                UpdatedAt = DateTime.UtcNow 
            }
        );

        // Seed des paramètres globaux multilingues
    // Seed AppSetting temporairement désactivé
    // modelBuilder.Entity<AppSetting>().HasData(...);
    }

    private void ConfigureMultilingualEntities(ModelBuilder modelBuilder)
    {
        // Configuration SupportedLanguage
        modelBuilder.Entity<SupportedLanguage>(entity =>
        {
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.Label).IsRequired().HasMaxLength(100);
            entity.Property(e => e.NativeName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Direction).HasMaxLength(3).HasDefaultValue("ltr");
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.IsDefault);
        });

        // Configuration I18nText
        modelBuilder.Entity<I18nText>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Key).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Locale).IsRequired().HasMaxLength(10);
            entity.Property(e => e.Value).IsRequired();
            entity.Property(e => e.Context).HasMaxLength(100);
            entity.Property(e => e.Category).HasMaxLength(50);
            
            entity.HasOne(e => e.Language)
                .WithMany(l => l.I18nTexts)
                .HasForeignKey(e => e.Locale)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => new { e.Key, e.Locale, e.Context }).IsUnique();
        });

        // Configuration des rôles et permissions
        ConfigureRolesAndPermissions(modelBuilder);
        
        // Configuration des entreprises
        ConfigureCompanies(modelBuilder);
        
        // Configuration des articles
        ConfigureArticles(modelBuilder);
        
        // Configuration du système de contact
        ConfigureContactSystem(modelBuilder);
        
        // Configuration des abonnements multilingues
        ConfigureMultilingualSubscriptions(modelBuilder);
        
        // Configuration des médias et notifications
        ConfigureMultilingualMedia(modelBuilder);
        
        // Configuration du système
        ConfigureSystemEntities(modelBuilder);

        //additional configurations can be added here
        // SeedMultilingualData(modelBuilder);

        //add plan features seeding
        // SeedPlanFeatures(modelBuilder); 
    }

    private void ConfigureRolesAndPermissions(ModelBuilder modelBuilder)
    {
        // Configuration Role
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Configuration Permission
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Module).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Configuration RolePermission
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(e => new { e.RoleId, e.PermissionId });
            
            entity.HasOne(e => e.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(e => e.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private void ConfigureCompanies(ModelBuilder modelBuilder)
    {
        // Configuration Company
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Size).HasMaxLength(50);
            entity.Property(e => e.Website).HasMaxLength(255);
            entity.HasIndex(e => e.Slug).IsUnique();
        });

        // Configuration CompanyActivity
        modelBuilder.Entity<CompanyActivity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(50);
            
            entity.HasOne(e => e.Company)
                .WithMany(c => c.Activities)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration MarketingPreferences
        modelBuilder.Entity<MarketingPreferences>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Goal).IsRequired().HasMaxLength(100);
            
            entity.HasOne(e => e.Company)
                .WithOne(c => c.MarketingPreferences)
                .HasForeignKey<MarketingPreferences>(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
    
    private void ConfigureArticles(ModelBuilder modelBuilder)
    {
        // Configuration Article
        modelBuilder.Entity<Article>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("draft");

            entity.HasOne(e => e.Author)
                .WithMany(u => u.Articles)
                .HasForeignKey(e => e.AuthorId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.Articles)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configuration ArticleTranslation
        modelBuilder.Entity<ArticleTranslation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Locale).IsRequired().HasMaxLength(10);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(255);

            entity.HasOne(e => e.Article)
                .WithMany(a => a.Translations)
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.ArticleId, e.Locale }).IsUnique();
            entity.HasIndex(e => new { e.Slug, e.Locale }).IsUnique();
        });

        // Configuration ArticleCategory
        modelBuilder.Entity<ArticleCategory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Configuration ArticleCategoryTranslation
        modelBuilder.Entity<ArticleCategoryTranslation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Locale).IsRequired().HasMaxLength(10);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(150);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.Translations)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.CategoryId, e.Locale }).IsUnique();
        });

        // Configuration ArticleTag
        modelBuilder.Entity<ArticleTag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Configuration ArticleTagTranslation
        modelBuilder.Entity<ArticleTagTranslation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Locale).IsRequired().HasMaxLength(10);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(150);

            entity.HasIndex(e => new { e.TagId, e.Locale }).IsUnique();
        });

        // Configuration ArticleTagAssociation
        modelBuilder.Entity<ArticleTagAssociation>(entity =>
        {
            entity.HasKey(e => new { e.ArticleId, e.TagId });

            entity.HasOne(e => e.Article)
                .WithMany(a => a.TagAssociations)
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Tag)
                .WithMany(t => t.ArticleAssociations)
                .HasForeignKey(e => e.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration des interactions d'articles
        ConfigureArticleInteractions(modelBuilder);
    }

    private void ConfigureArticleInteractions(ModelBuilder modelBuilder)
    {
        // Configuration ArticleLike
        modelBuilder.Entity<ArticleLike>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.Article)
                .WithMany(a => a.Likes)
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(e => new { e.ArticleId, e.UserId }).IsUnique();
        });

        // Configuration ArticleShare
        modelBuilder.Entity<ArticleShare>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Platform).IsRequired().HasMaxLength(50);
            
            entity.HasOne(e => e.Article)
                .WithMany(a => a.Shares)
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration ArticleView
        modelBuilder.Entity<ArticleView>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.Article)
                .WithMany(a => a.Views)
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration ArticleComment
        modelBuilder.Entity<ArticleComment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content).IsRequired();
            
            entity.HasOne(e => e.Article)
                .WithMany(a => a.Comments)
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.ParentComment)
                .WithMany(c => c.Replies)
                .HasForeignKey(e => e.ParentCommentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configuration ArticleCollection
        modelBuilder.Entity<ArticleCollection>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Configuration ArticleCollectionTranslation
        modelBuilder.Entity<ArticleCollectionTranslation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(255);
            
            entity.HasIndex(e => new { e.CollectionId, e.Locale }).IsUnique();
        });

        // Configuration ArticleCollectionItem
        modelBuilder.Entity<ArticleCollectionItem>(entity =>
        {
            entity.HasKey(e => new { e.CollectionId, e.ArticleId });
            
            entity.HasOne(e => e.Collection)
                .WithMany(c => c.Items)
                .HasForeignKey(e => e.CollectionId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Article)
                .WithMany()
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private void ConfigureContactSystem(ModelBuilder modelBuilder)
    {
        // Configuration ContactRequest
        modelBuilder.Entity<ContactRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(320);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("new");
            entity.Property(e => e.Priority).HasMaxLength(20).HasDefaultValue("normal");
            
            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Priority);
        });

        // Configuration ContactResponse
        modelBuilder.Entity<ContactResponse>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Message).IsRequired();
            entity.Property(e => e.MessageType).HasMaxLength(50).HasDefaultValue("response");
            
            entity.HasOne(e => e.ContactRequest)
                .WithMany(c => c.Responses)
                .HasForeignKey(e => e.ContactRequestId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuration ContactNotification
        modelBuilder.Entity<ContactNotification>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.NotificationType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Message).IsRequired();
            
            entity.HasOne(e => e.ContactRequest)
                .WithMany(c => c.Notifications)
                .HasForeignKey(e => e.ContactRequestId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configuration ContactSetting
        modelBuilder.Entity<ContactSetting>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Key).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Value).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(50).HasDefaultValue("general");
            
            entity.HasIndex(e => e.Key).IsUnique();
        });

        // Configuration ContactEmailTemplate
        modelBuilder.Entity<ContactEmailTemplate>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(500);
            entity.Property(e => e.BodyHtml).IsRequired();
            entity.Property(e => e.BodyText).IsRequired();
            
            entity.HasIndex(e => e.Code).IsUnique();
        });
    }

    private void ConfigureMultilingualSubscriptions(ModelBuilder modelBuilder)
    {
        // Configuration SubscriptionPlan
        modelBuilder.Entity<SubscriptionPlan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("USD");
            entity.Property(e => e.BillingInterval).HasMaxLength(20).HasDefaultValue("monthly");
            
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Configuration SubscriptionPlanTranslation
        modelBuilder.Entity<SubscriptionPlanTranslation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            
            entity.HasIndex(e => new { e.PlanId, e.Locale }).IsUnique();
        });

        // Configuration SubscriptionMultilingual
        modelBuilder.Entity<SubscriptionMultilingual>(entity =>
        {
            entity.HasKey(e => e.Id);
        });
    }

    private void ConfigureMultilingualMedia(ModelBuilder modelBuilder)
    {
        // Configuration MediaUploadMultilingual
        modelBuilder.Entity<MediaUploadMultilingual>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.ContentType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("uploading");
        });

        // Configuration NotificationPreference
        modelBuilder.Entity<NotificationPreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Channel).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(50);
            
            entity.HasIndex(e => new { e.UserId, e.Channel, e.Type }).IsUnique();
        });
    }

    private void ConfigureSystemEntities(ModelBuilder modelBuilder)
    {
        // Configuration Theme
        modelBuilder.Entity<Theme>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Configuration WebhookMultilingual
        modelBuilder.Entity<WebhookMultilingual>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Url).IsRequired().HasMaxLength(500);
        });

        // Configuration AnalyticsEvent
        modelBuilder.Entity<AnalyticsEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
            
            entity.HasIndex(e => e.EventType);
            entity.HasIndex(e => e.CreatedAt);
        });
    }
}