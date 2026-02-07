namespace Publimatik.Marketing.Domain.Entities.Webhooks;

public class WebhookLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WebhookId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty; // JSON
    public string? Response { get; set; } // JSON
    public int? StatusCode { get; set; }
    public bool Success { get; set; }
    public string? Error { get; set; }
    public DateTime TriggeredAt { get; set; } = DateTime.UtcNow;

    public Webhook Webhook { get; set; } = null!;
}
