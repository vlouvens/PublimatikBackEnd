using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Stripe;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Subscription;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Microsoft.Extensions.Logging;
using SubscriptionService = Publimatik.Marketing.Application.Services.Subscription.SubscriptionService;

namespace Publimatik.Marketing.Application.DependencyInjection;

/// <summary>
/// Configuration de l'injection de dépendances pour les services d'abonnement SOLID
/// </summary>
public static class SubscriptionServiceRegistration
{
    /// <summary>
    /// Enregistre tous les services d'abonnement suivant les principes SOLID
    /// </summary>
    public static IServiceCollection AddSubscriptionServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configuration Stripe
        var stripeSecretKey = configuration["Stripe:SecretKey"];
        if (!string.IsNullOrEmpty(stripeSecretKey))
        {
            StripeConfiguration.ApiKey = stripeSecretKey;
        }

        // Services Stripe (External Dependencies)
        services.AddScoped<CustomerService>();
        services.AddScoped<Stripe.SubscriptionService>();
        services.AddScoped<Stripe.PaymentMethodService>();
        services.AddScoped<InvoiceService>();
        services.AddScoped<SetupIntentService>();

        // Services spécialisés (Single Responsibility Principle)
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<ISubscriptionCoreService, SubscriptionCoreService>();
        services.AddScoped<IStripeIntegrationService, StripeIntegrationService>();
        services.AddScoped<IPaymentMethodService, Services.Subscription.PaymentMethodService>();
        services.AddScoped<IInvoiceManagementService, InvoiceManagementService>();
        services.AddScoped<IPromotionManagementService, PromotionManagementService>();
        services.AddScoped<ITrialManagementService, TrialManagementService>();
        services.AddScoped<IPlanManagementService, PlanManagementService>();
        services.AddScoped<ISubscriptionNotificationService, SubscriptionNotificationService>();
        services.AddScoped<ISubscriptionAnalyticsService, SubscriptionAnalyticsService>();


        return services;
    }

    /// <summary>
    /// Validation de la configuration des services d'abonnement
    /// </summary>
    public static void ValidateSubscriptionServicesConfiguration(this IServiceProvider serviceProvider)
    {
        try
        {
            // Vérifier que tous les services requis sont enregistrés
            var subscriptionService = serviceProvider.GetRequiredService<ISubscriptionService>();
            var coreService = serviceProvider.GetRequiredService<ISubscriptionCoreService>();
            var stripeService = serviceProvider.GetRequiredService<IStripeIntegrationService>();
            var paymentService = serviceProvider.GetRequiredService<IPaymentMethodService>();
            var invoiceService = serviceProvider.GetRequiredService<IInvoiceManagementService>();
            var promotionService = serviceProvider.GetRequiredService<IPromotionManagementService>();
            var trialService = serviceProvider.GetRequiredService<ITrialManagementService>();
            var planService = serviceProvider.GetRequiredService<IPlanManagementService>();
            var notificationService = serviceProvider.GetRequiredService<ISubscriptionNotificationService>();
            var analyticsService = serviceProvider.GetRequiredService<ISubscriptionAnalyticsService>();

            // Vérifier les services Stripe
            var stripeCustomerService = serviceProvider.GetRequiredService<CustomerService>();
            var stripeSubscriptionService = serviceProvider.GetRequiredService<Stripe.SubscriptionService>();

            Console.WriteLine("✅ Configuration des services d'abonnement SOLID validée avec succès");
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"Configuration des services d'abonnement invalide: {ex.Message}", ex);
        }
    }
}

/// <summary>
/// Options de configuration pour les services d'abonnement
/// </summary>
public class SubscriptionServiceOptions
{
    public const string SectionName = "SubscriptionServices";

    public StripeOptions Stripe { get; set; } = new();
    public NotificationOptions Notifications { get; set; } = new();
    public AnalyticsOptions Analytics { get; set; } = new();

    public class StripeOptions
    {
        public string SecretKey { get; set; } = string.Empty;
        public string PublishableKey { get; set; } = string.Empty;
        public string WebhookSecret { get; set; } = string.Empty;
        public bool EnableWebhooks { get; set; } = true;
    }

    public class NotificationOptions
    {
        public bool SendWelcomeNotifications { get; set; } = true;
        public bool SendTrialExpirationWarnings { get; set; } = true;
        public bool SendPaymentFailureNotifications { get; set; } = true;
        public int TrialExpirationWarningDays { get; set; } = 3;
    }

    public class AnalyticsOptions
    {
        public bool EnableAnalytics { get; set; } = true;
        public int DefaultForecastMonths { get; set; } = 6;
        public bool EnableChurnAnalysis { get; set; } = true;
    }
}
