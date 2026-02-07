using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entité pour les webhooks
/// </summary>
public class Webhook : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required, StringLength(255)]
    public string Name { get; set; } = string.Empty;
    
    [Required, StringLength(500)]
    public string Url { get; set; } = string.Empty;
    
    [StringLength(10)]
    public string HttpMethod { get; set; } = "POST";
    
    public string Events { get; set; } = "[]"; // Events to listen for (JSON array)
    
    public bool IsActive { get; set; } = true;
    
    [StringLength(255)]
    public string? SecretKey { get; set; } // For signature verification
    
    public string? Headers { get; set; } // Custom headers (JSON)
    
    public int TimeoutSeconds { get; set; } = 30;
    
    public int MaxRetries { get; set; } = 3;
    
    public DateTime? LastTriggeredAt { get; set; }
    
    public int SuccessCount { get; set; } = 0;
    
    public int FailureCount { get; set; } = 0;

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual ICollection<WebhookCallLog> WebhookCallLogs { get; set; } = new List<WebhookCallLog>();
}

/// <summary>
/// Entité pour les webhooks multilingues
/// </summary>
public class WebhookMultilingual : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required, StringLength(255)]
    public string Name { get; set; } = string.Empty;
    
    [Required, StringLength(500)]
    public string Url { get; set; } = string.Empty;
    
    [StringLength(10)]
    public string HttpMethod { get; set; } = "POST";
    
    public string Events { get; set; } = "[]"; // Events to listen for (JSON array)
    
    public bool IsActive { get; set; } = true;
    
    [StringLength(10)]
    public string Locale { get; set; } = "en"; // Langue du webhook
    
    [StringLength(255)]
    public string? SecretKey { get; set; }
    
    public string? Headers { get; set; } // Custom headers (JSON)
    
    public int TimeoutSeconds { get; set; } = 30;
    
    public int MaxRetries { get; set; } = 3;
    
    public DateTime? LastTriggeredAt { get; set; }
    
    public int SuccessCount { get; set; } = 0;
    
    public int FailureCount { get; set; } = 0;

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual SupportedLanguage Language { get; set; } = null!;
    public virtual ICollection<WebhookCallLog> WebhookCallLogs { get; set; } = new List<WebhookCallLog>();
}

/// <summary>
/// Log des appels webhook avec détails complets pour monitoring et debugging
/// </summary>
public class WebhookCallLog : BaseEntity
{
    [Required]
    public Guid WebhookId { get; set; }
    
    [StringLength(100)]
    public string EventType { get; set; } = string.Empty;
    
    public string RequestBody { get; set; } = string.Empty;
    
    public string? ResponseBody { get; set; }
    
    public int? HttpStatusCode { get; set; }
    
    public bool IsSuccess { get; set; }
    
    public string? ErrorMessage { get; set; }
    
    public TimeSpan? ResponseTime { get; set; }
    
    // Navigation properties
    public virtual Webhook Webhook { get; set; } = null!;
}