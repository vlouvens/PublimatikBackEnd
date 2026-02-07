using Publimatik.Marketing.Application.Interfaces;

namespace Publimatik.GestionMarketing.Api.Services;

/// <summary>
/// 🔄 Service en arrière-plan pour les tâches d'abonnement Stripe
/// </summary>
public class StripeSubscriptionBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<StripeSubscriptionBackgroundService> _logger;
    private readonly IConfiguration _configuration;
    private const string ServiceName = "StripeSubscriptionBackgroundService";
    private Timer? _trialExpirationTimer;
    private Timer? _paymentRetryTimer;
    private Timer? _usageResetTimer;

    public StripeSubscriptionBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<StripeSubscriptionBackgroundService> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Service d'arrière-plan Stripe démarré");

        // Configuration des timers
        SetupTimers();

        // Boucle principale
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Service d'arrière-plan Stripe arrêté");
                break;
            }
        }
    }

    private void SetupTimers()
    {
        // Timer pour vérifier les essais qui expirent
        var trialCheckInterval = _configuration.GetValue<TimeSpan>("SystemTasks:SubscriptionTasks:TrialExpirationCheck", TimeSpan.FromHours(6));
        _trialExpirationTimer = new Timer(async _ => await CheckTrialExpirations(), null, TimeSpan.FromMinutes(2), trialCheckInterval); // Délai de 2 min au démarrage

        // Timer pour retry des paiements échoués
        var paymentRetryInterval = _configuration.GetValue<TimeSpan>("SystemTasks:SubscriptionTasks:PaymentRetryCheck", TimeSpan.FromHours(2));
        _paymentRetryTimer = new Timer(async _ => await CheckPaymentRetries(), null, TimeSpan.FromMinutes(3), paymentRetryInterval); // Délai de 3 min au démarrage

        // Timer pour réinitialiser les compteurs d'usage
        var usageResetInterval = _configuration.GetValue<TimeSpan>("SystemTasks:SubscriptionTasks:UsageResetInterval", TimeSpan.FromDays(1));
        _usageResetTimer = new Timer(async _ => await ResetUsageCounters(), null, TimeSpan.FromHours(1), usageResetInterval);

        _logger.LogInformation("Timers d'abonnement Stripe configurés");
    }

    private async Task CheckTrialExpirations()
    {
        try
        {
            _logger.LogDebug("Vérification des essais qui expirent...");

            // ✅ UTILISATION DE CREATESCOPE POUR ACCÉDER AUX SERVICES SCOPED
            using var scope = _serviceProvider.CreateScope();
            var subscriptionService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();

            // Vérifier les essais qui expirent dans les 7, 3, et 1 jours
            var expiringIn7Days = await subscriptionService.GetExpiringTrialsAsync(7);
            var expiringIn3Days = await subscriptionService.GetExpiringTrialsAsync(3);
            var expiringIn1Day = await subscriptionService.GetExpiringTrialsAsync(1);

            if (expiringIn7Days.Any() || expiringIn3Days.Any() || expiringIn1Day.Any())
            {
                _logger.LogInformation("Envoi des rappels d'expiration d'essai: {Count7Days} dans 7j, {Count3Days} dans 3j, {Count1Day} dans 1j",
                    expiringIn7Days.Count, expiringIn3Days.Count, expiringIn1Day.Count);

                await subscriptionService.SendTrialExpirationRemindersAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des essais qui expirent");
        }
    }

    private async Task CheckPaymentRetries()
    {
        try
        {
            _logger.LogDebug("Vérification des paiements échoués...");

            // ✅ UTILISATION DE CREATESCOPE POUR ACCÉDER AUX SERVICES SCOPED
            using var scope = _serviceProvider.CreateScope();
            var subscriptionService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();

            await subscriptionService.SendPaymentFailureNotificationsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des paiements échoués");
        }
    }

    private Task ResetUsageCounters()
    {
        try
        {
            _logger.LogDebug("Réinitialisation des compteurs d'usage...");

            // Logique pour réinitialiser les compteurs mensuels à chaque début de mois
            var now = DateTime.UtcNow;
            if (now.Day == 1 && now.Hour == 0)
            {
                _logger.LogInformation("Réinitialisation des compteurs d'usage mensuels");
                // Ici vous pourriez implémenter la logique de réinitialisation
                // avec le service provider si nécessaire
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la réinitialisation des compteurs d'usage");
        }

        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _trialExpirationTimer?.Dispose();
        _paymentRetryTimer?.Dispose();
        _usageResetTimer?.Dispose();
        base.Dispose();
    }
}

/// <summary>
/// 📧 Service de notifications d'abonnement par email
/// </summary>
public class SubscriptionEmailService
{
    private readonly ILogger<SubscriptionEmailService> _logger;
    private readonly IConfiguration _configuration;

    public SubscriptionEmailService(
        ILogger<SubscriptionEmailService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendTrialExpirationEmailAsync(string userEmail, string userName, int daysRemaining, string planName)
    {
        try
        {
            _logger.LogInformation("Envoi d'email d'expiration d'essai à {Email}: {Days} jours restants", userEmail, daysRemaining);

            var subject = daysRemaining switch
            {
                7 => "Votre essai gratuit se termine dans une semaine",
                3 => "Plus que 3 jours d'essai gratuit !",
                1 => "Dernier jour d'essai gratuit",
                _ => "Votre essai gratuit se termine bientôt"
            };

            var template = GetTrialExpirationTemplate(daysRemaining, userName, planName);

            // Ici vous implémenteriez l'envoi d'email réel
            // Exemple avec SendGrid, Mailgun, etc.
            await SendEmailAsync(userEmail, subject, template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi d'email d'expiration d'essai");
        }
    }

    public async Task SendPaymentSucceededEmailAsync(string userEmail, string userName, decimal amount, string currency, string planName)
    {
        try
        {
            _logger.LogInformation("Envoi d'email de confirmation de paiement à {Email}: {Amount} {Currency}", userEmail, amount, currency);

            var subject = "Paiement confirmé - Merci pour votre confiance !";
            var template = GetPaymentSucceededTemplate(userName, amount, currency, planName);

            await SendEmailAsync(userEmail, subject, template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi d'email de confirmation de paiement");
        }
    }

    public async Task SendPaymentFailedEmailAsync(string userEmail, string userName, string planName, string failureReason)
    {
        try
        {
            _logger.LogInformation("Envoi d'email d'échec de paiement à {Email}", userEmail);

            var subject = "Problème de paiement - Action requise";
            var template = GetPaymentFailedTemplate(userName, planName, failureReason);

            await SendEmailAsync(userEmail, subject, template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi d'email d'échec de paiement");
        }
    }

    public async Task SendSubscriptionCancelledEmailAsync(string userEmail, string userName, string planName, DateTime effectiveDate)
    {
        try
        {
            _logger.LogInformation("Envoi d'email d'annulation d'abonnement à {Email}", userEmail);

            var subject = "Confirmation d'annulation de votre abonnement";
            var template = GetCancellationTemplate(userName, planName, effectiveDate);

            await SendEmailAsync(userEmail, subject, template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi d'email d'annulation");
        }
    }

    public async Task SendPlanChangeEmailAsync(string userEmail, string userName, string oldPlan, string newPlan, DateTime effectiveDate)
    {
        try
        {
            _logger.LogInformation("Envoi d'email de changement de plan à {Email}: {OldPlan} -> {NewPlan}", userEmail, oldPlan, newPlan);

            var subject = "Changement de plan confirmé";
            var template = GetPlanChangeTemplate(userName, oldPlan, newPlan, effectiveDate);

            await SendEmailAsync(userEmail, subject, template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi d'email de changement de plan");
        }
    }

    private async Task SendEmailAsync(string to, string subject, string htmlContent)
    {
        // Implémentation factice - remplacez par votre service d'email réel
        _logger.LogInformation("📧 Email envoyé à {To}: {Subject}", to, subject);
        await Task.CompletedTask;
    }

    private string GetTrialExpirationTemplate(int daysRemaining, string userName, string planName)
    {
        return $@"
        <html>
        <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
            <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                <h1 style='color: #2563eb;'>Bonjour {userName} !</h1>
                
                <p>Votre essai gratuit de <strong>{planName}</strong> se termine dans <strong>{daysRemaining} jour{(daysRemaining > 1 ? "s" : "")}</strong>.</p>
                
                <div style='background-color: #f3f4f6; padding: 20px; border-radius: 8px; margin: 20px 0;'>
                    <h3 style='margin-top: 0; color: #1f2937;'>Ne perdez pas vos fonctionnalités !</h3>
                    <ul>
                        <li>Publication sur tous vos réseaux sociaux</li>
                        <li>Planification avancée de contenu</li>
                        <li>Analytics détaillées</li>
                        <li>Support prioritaire</li>
                    </ul>
                </div>
                
                <div style='text-align: center; margin: 30px 0;'>
                    <a href='https://app.publimatik.com/billing/upgrade' 
                       style='background-color: #2563eb; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block;'>
                        Continuer avec {planName}
                    </a>
                </div>
                
                <p style='font-size: 14px; color: #6b7280;'>
                    Vous pouvez annuler à tout moment. Aucun engagement.
                </p>
                
                <hr style='border: none; border-top: 1px solid #e5e7eb; margin: 30px 0;'>
                <p style='font-size: 12px; color: #9ca3af;'>
                    L'équipe Publimatik<br>
                    <a href='https://publimatik.com' style='color: #2563eb;'>publimatik.com</a>
                </p>
            </div>
        </body>
        </html>";
    }

    private string GetPaymentSucceededTemplate(string userName, decimal amount, string currency, string planName)
    {
        return $@"
        <html>
        <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
            <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                <h1 style='color: #059669;'>Paiement confirmé !</h1>
                
                <p>Bonjour {userName},</p>
                
                <p>Nous avons bien reçu votre paiement de <strong>{amount:F2} {currency.ToUpper()}</strong> pour votre abonnement <strong>{planName}</strong>.</p>
                
                <div style='background-color: #ecfdf5; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #059669;'>
                    <h3 style='margin-top: 0; color: #047857;'>✅ Votre abonnement est maintenant actif</h3>
                    <p>Profitez de toutes les fonctionnalités premium de Publimatik !</p>
                </div>
                
                <div style='text-align: center; margin: 30px 0;'>
                    <a href='https://app.publimatik.com/dashboard' 
                       style='background-color: #059669; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block;'>
                        Accéder à votre tableau de bord
                    </a>
                </div>
                
                <p>Si vous avez des questions, n'hésitez pas à nous contacter à support@publimatik.com</p>
                
                <hr style='border: none; border-top: 1px solid #e5e7eb; margin: 30px 0;'>
                <p style='font-size: 12px; color: #9ca3af;'>
                    L'équipe Publimatik<br>
                    <a href='https://publimatik.com' style='color: #059669;'>publimatik.com</a>
                </p>
            </div>
        </body>
        </html>";
    }

    private string GetPaymentFailedTemplate(string userName, string planName, string failureReason)
    {
        return $@"
        <html>
        <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
            <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                <h1 style='color: #dc2626;'>Problème de paiement</h1>
                
                <p>Bonjour {userName},</p>
                
                <p>Nous n'avons pas pu traiter le paiement pour votre abonnement <strong>{planName}</strong>.</p>
                
                <div style='background-color: #fef2f2; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #dc2626;'>
                    <h3 style='margin-top: 0; color: #b91c1c;'>⚠️ Action requise</h3>
                    <p><strong>Raison :</strong> {failureReason}</p>
                    <p>Veuillez mettre à jour votre méthode de paiement pour continuer à utiliser Publimatik.</p>
                </div>
                
                <div style='text-align: center; margin: 30px 0;'>
                    <a href='https://app.publimatik.com/billing/payment-methods' 
                       style='background-color: #dc2626; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block;'>
                        Mettre à jour le paiement
                    </a>
                </div>
                
                <p><strong>Important :</strong> Si le paiement n'est pas résolu sous 3 jours, votre abonnement sera suspendu.</p>
                
                <hr style='border: none; border-top: 1px solid #e5e7eb; margin: 30px 0;'>
                <p style='font-size: 12px; color: #9ca3af;'>
                    L'équipe Publimatik<br>
                    <a href='https://publimatik.com' style='color: #dc2626;'>publimatik.com</a>
                </p>
            </div>
        </body>
        </html>";
    }

    private string GetCancellationTemplate(string userName, string planName, DateTime effectiveDate)
    {
        var isImmediate = effectiveDate <= DateTime.UtcNow.AddDays(1);
        
        return $@"
        <html>
        <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
            <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                <h1 style='color: #6b7280;'>Annulation confirmée</h1>
                
                <p>Bonjour {userName},</p>
                
                <p>Nous confirmons l'annulation de votre abonnement <strong>{planName}</strong>.</p>
                
                <div style='background-color: #f9fafb; padding: 20px; border-radius: 8px; margin: 20px 0;'>
                    {(isImmediate 
                        ? "<p><strong>Votre abonnement a été annulé immédiatement.</strong></p>"
                        : $"<p><strong>Votre abonnement restera actif jusqu'au {effectiveDate:dd/MM/yyyy}.</strong></p><p>Vous conservez l'accès à toutes les fonctionnalités jusqu'à cette date.</p>"
                    )}
                </div>
                
                <div style='background-color: #fff7ed; padding: 20px; border-radius: 8px; margin: 20px 0;'>
                    <h3 style='margin-top: 0; color: #ea580c;'>Nous sommes tristes de vous voir partir 😢</h3>
                    <p>Si vous changez d'avis, vous pouvez réactiver votre abonnement à tout moment.</p>
                </div>
                
                <div style='text-align: center; margin: 30px 0;'>
                    <a href='https://app.publimatik.com/billing/reactivate' 
                       style='background-color: #ea580c; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block;'>
                        Réactiver mon abonnement
                    </a>
                </div>
                
                <p>Merci d'avoir utilisé Publimatik. N'hésitez pas à nous faire part de vos commentaires !</p>
                
                <hr style='border: none; border-top: 1px solid #e5e7eb; margin: 30px 0;'>
                <p style='font-size: 12px; color: #9ca3af;'>
                    L'équipe Publimatik<br>
                    <a href='https://publimatik.com' style='color: #ea580c;'>publimatik.com</a>
                </p>
            </div>
        </body>
        </html>";
    }

    private string GetPlanChangeTemplate(string userName, string oldPlan, string newPlan, DateTime effectiveDate)
    {
        var isUpgrade = GetPlanTier(newPlan) > GetPlanTier(oldPlan);
        
        return $@"
        <html>
        <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
            <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                <h1 style='color: {(isUpgrade ? "#059669" : "#2563eb")};'>{(isUpgrade ? "Upgrade" : "Changement")} confirmé !</h1>
                
                <p>Bonjour {userName},</p>
                
                <p>Votre plan a été changé de <strong>{oldPlan}</strong> vers <strong>{newPlan}</strong>.</p>
                
                <div style='background-color: {(isUpgrade ? "#ecfdf5" : "#eff6ff")}; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid {(isUpgrade ? "#059669" : "#2563eb")};'>
                    <h3 style='margin-top: 0; color: {(isUpgrade ? "#047857" : "#1d4ed8")};'>{(isUpgrade ? "🚀" : "📋")} Changement effectif le {effectiveDate:dd/MM/yyyy}</h3>
                    {(isUpgrade 
                        ? "<p>Profitez dès maintenant de toutes les nouvelles fonctionnalités !</p>"
                        : "<p>Votre nouveau plan est maintenant actif.</p>"
                    )}
                </div>
                
                <div style='text-align: center; margin: 30px 0;'>
                    <a href='https://app.publimatik.com/dashboard' 
                       style='background-color: {(isUpgrade ? "#059669" : "#2563eb")}; color: white; padding: 12px 24px; text-decoration: none; border-radius: 6px; display: inline-block;'>
                        Découvrir les {(isUpgrade ? "nouvelles" : "")} fonctionnalités
                    </a>
                </div>
                
                <hr style='border: none; border-top: 1px solid #e5e7eb; margin: 30px 0;'>
                <p style='font-size: 12px; color: #9ca3af;'>
                    L'équipe Publimatik<br>
                    <a href='https://publimatik.com' style='color: {(isUpgrade ? "#059669" : "#2563eb")};'>publimatik.com</a>
                </p>
            </div>
        </body>
        </html>";
    }

    private int GetPlanTier(string planName)
    {
        return planName.ToLower() switch
        {
            var p when p.Contains("free") => 0,
            var p when p.Contains("basic") => 1,
            var p when p.Contains("pro") => 2,
            var p when p.Contains("enterprise") => 3,
            _ => 1
        };
    }
}