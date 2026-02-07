using Publimatik.Marketing.Application.Interfaces;

namespace Publimatik.Marketing.Application.Services.EmailService
{
    /// <summary>
    /// Service Email - Envoi et gestion des emails
    /// </summary>
    public class EmailService : IEmailService
    {
        // Implementation of email sending methods would go here
        public Task SendEmailAsync(string to, string subject, string body)
        {
            // Logic to send a single email
            throw new NotImplementedException();
        }

        public Task SendBulkEmailAsync(IEnumerable<string> to, string subject, string body)
        {
            // Logic to send bulk emails
            throw new NotImplementedException();
        }

        public Task SendTrialLastDayReminderAsync(string email, string? name, string planId)
        {
            // Logic to send trial last day reminder email
            throw new NotImplementedException();
        }

        public Task SendTrialExpirationReminderAsync(string email, string? name, int daysRemaining, string planId)
        {
            // Logic to send trial expiration reminder email
            throw new NotImplementedException();
        }

        public Task SendTrialExpiredNotificationAsync(string email, string? name, string planId)
        {
            // Logic to send trial expired notification email
            throw new NotImplementedException();
        }
    }
}