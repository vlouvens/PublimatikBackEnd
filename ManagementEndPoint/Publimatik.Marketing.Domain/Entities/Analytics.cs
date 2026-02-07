using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les événements analytics
/// </summary>
public class AnalyticsEvent : BaseEntity
{
    [StringLength(100)]
    public string EventType { get; set; } = string.Empty; // PageView, Click, Login, etc.
    
    [StringLength(100)]
    public string Source { get; set; } = string.Empty; // Web, Mobile, API, etc.
    
    public Guid? UserId { get; set; }
    
    [StringLength(100)]
    public string? SessionId { get; set; }
    
    [StringLength(255)]
    public string? EntityType { get; set; } // Post, User, Campaign, etc.
    
    public Guid? EntityId { get; set; }
    
    public string? Properties { get; set; } // JSON des propriétés de l'événement
    
    [StringLength(45)]
    public string? IpAddress { get; set; }
    
    public string? UserAgent { get; set; }
    
    [StringLength(100)]
    public string? Country { get; set; }
    
    [StringLength(100)]
    public string? City { get; set; }

    // Navigation property
    public virtual User? User { get; set; }
}

/// <summary>
/// Entité pour les données analytics
/// </summary>
public class AnalyticsData : BaseEntity
{
    public Guid? UserId { get; set; } // Null pour les métriques globales
    
    [StringLength(100)]
    public string MetricType { get; set; } = string.Empty; // Views, Clicks, Conversions, etc.
    
    [StringLength(100)]
    public string Source { get; set; } = string.Empty; // Web, API, SocialMedia, etc.
    
    [StringLength(100)]
    public string Category { get; set; } = string.Empty; // Posts, Users, Revenue, etc.
    
    [StringLength(100)]
    public string? EntityType { get; set; } // Post, User, Campaign, etc.
    
    public Guid? EntityId { get; set; } // ID de l'entité concernée
    
    public double Value { get; set; } = 0;
    
    [StringLength(50)]
    public string? Unit { get; set; } // count, percentage, currency, bytes, etc.
    
    public string? Properties { get; set; } // Propriétés additionnelles (JSON)
    
    public string? Tags { get; set; } // Tags pour filtrage (JSON)
    
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    public DateTime PeriodStart { get; set; } = DateTime.UtcNow;
    
    public DateTime PeriodEnd { get; set; } = DateTime.UtcNow;
    
    [StringLength(100)]
    public string? SessionId { get; set; }
    
    [StringLength(45)]
    public string? IpAddress { get; set; }
    
    public string? UserAgent { get; set; }
    
    [StringLength(100)]
    public string? Country { get; set; }
    
    [StringLength(100)]
    public string? City { get; set; }

    // Navigation properties
    public virtual User? User { get; set; }
}

/// <summary>
/// Données agrégées d'analytics pour les rapports
/// </summary>
public class AnalyticsAggregation : BaseEntity
{
    [StringLength(100)]
    public string MetricType { get; set; } = string.Empty;
    
    [StringLength(50)]
    public string AggregationType { get; set; } = string.Empty; // Sum, Count, Avg, Min, Max
    
    [StringLength(50)]
    public string TimeGranularity { get; set; } = string.Empty; // Hour, Day, Week, Month
    
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    
    public double Value { get; set; }
    
    public int SampleCount { get; set; } // Nombre d'échantillons agrégés
    
    public string? Dimensions { get; set; } // Dimensions d'agrégation (JSON)
}

/// <summary>
/// Configuration des métriques analytics
/// </summary>
public class AnalyticsMetricConfig : BaseEntity
{
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string MetricType { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;
    
    public bool IsActive { get; set; } = true;
    
    public int RetentionDays { get; set; } = 90;
    
    public bool EnableAggregation { get; set; } = true;
    
    public string? AggregationTypes { get; set; } // JSON array
    
    public string? TimeGranularities { get; set; } // JSON array
    
    public string? Configuration { get; set; } // JSON
}