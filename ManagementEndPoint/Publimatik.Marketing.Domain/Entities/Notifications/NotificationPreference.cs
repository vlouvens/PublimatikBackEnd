namespace Publimatik.Marketing.Domain.Entities.Notifications;

public class NotificationPreference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Channel { get; set; } = string.Empty; // email, in_app, sms
    public string Type { get; set; } = string.Empty; // marketing, system, security
    public bool IsEnabled { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
