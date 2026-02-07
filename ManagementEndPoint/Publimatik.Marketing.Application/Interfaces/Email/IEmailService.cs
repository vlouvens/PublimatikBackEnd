namespace Publimatik.Marketing.Application.Interfaces
{
    /// <summary>
    /// Interface du service Email - Envoi et gestion des emails
    /// </summary>
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body);
        Task SendBulkEmailAsync(IEnumerable<string> to, string subject, string body);
        Task SendTrialLastDayReminderAsync(string email, string? name, string planId);
        Task SendTrialExpiredNotificationAsync(string email, string? name, string planId);
        Task SendTrialExpirationReminderAsync(string email, string? name, int daysRemaining, string planId);
    }
}