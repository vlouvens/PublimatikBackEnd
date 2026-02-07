using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.DTOs.Notifications;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface complète pour la gestion des abonnements avec Stripe
/// </summary>
public interface ISubscriptionService
{
    // ===== Gestion des abonnements de base =====
    Task<SubscriptionDto> CreateSubscriptionAsync(Guid userId, CreateSubscriptionRequest request);
    Task<SubscriptionStatusResponse> GetSubscriptionStatusAsync(Guid userId);
    Task<bool> CancelSubscriptionAsync(Guid userId);

    // ===== Intégration Stripe complète =====
    
    /// <summary>
    /// Créer un abonnement Stripe complet avec essai gratuit
    /// </summary>
    Task<StripeSubscriptionDetailsDto> CreateStripeSubscriptionAsync(Guid userId, CreateStripeSubscriptionDto request);
    
    /// <summary>
    /// Changer de plan d'abonnement
    /// </summary>
    Task<StripeSubscriptionDetailsDto> ChangePlanAsync(Guid userId, ChangePlanDto request);
    
    /// <summary>
    /// Changer la fréquence de facturation (mensuel ? annuel)
    /// </summary>
    Task<StripeSubscriptionDetailsDto> ChangeBillingFrequencyAsync(Guid userId, ChangeBillingFrequencyDto request);
    
    /// <summary>
    /// Annuler un abonnement avec options avancées
    /// </summary>
    Task<SubscriptionOperationResponse> CancelSubscriptionAsync(Guid userId, CancelSubscriptionDto request);
    
    /// <summary>
    /// Réactiver un abonnement annulé
    /// </summary>
    Task<StripeSubscriptionDetailsDto> ReactivateSubscriptionAsync(Guid userId, string? reason = null);
    
    /// <summary>
    /// Récupérer les détails complets d'un abonnement Stripe
    /// </summary>
    Task<StripeSubscriptionDetailsDto?> GetStripeSubscriptionDetailsAsync(Guid userId);
    
    // ===== Gestion des plans =====
    
    /// <summary>
    /// Récupérer tous les plans disponibles
    /// </summary>
    Task<List<SubscriptionPlanDetailsDto>> GetAvailablePlansAsync();
    
    /// <summary>
    /// Récupérer un plan spécifique
    /// </summary>
    Task<SubscriptionPlanDetailsDto?> GetPlanAsync(Guid planId);
    
    /// <summary>
    /// Créer un plan personnalisé (admin)
    /// </summary>
    Task<SubscriptionPlanDetailsDto> CreateCustomPlanAsync(SubscriptionPlanDetailsDto planDetails);
    
    // ===== Gestion des périodes d'essai =====
    
    /// <summary>
    /// Démarrer une période d'essai
    /// </summary>
    Task<TrialInfoDto> StartTrialAsync(Guid userId, Guid planId, int trialDays = 14);
    
    /// <summary>
    /// Étendre une période d'essai
    /// </summary>
    Task<TrialInfoDto> ExtendTrialAsync(Guid userId, int additionalDays, string? reason = null);
    
    /// <summary>
    /// Convertir un essai en abonnement payant
    /// </summary>
    Task<StripeSubscriptionDetailsDto> ConvertTrialToSubscriptionAsync(Guid userId, string paymentMethodId);
    
    /// <summary>
    /// Vérifier l'expiration des essais
    /// </summary>
    Task<List<TrialInfoDto>> GetExpiringTrialsAsync(int daysFromNow = 3);
    
    // ===== Gestion des méthodes de paiement =====
    
    /// <summary>
    /// Ajouter une méthode de paiement
    /// </summary>
    Task<PaymentMethodDto> AddPaymentMethodAsync(Guid userId, string paymentMethodId);
    
    /// <summary>
    /// Récupérer les méthodes de paiement d'un utilisatUS
    /// </summary>
    Task<List<PaymentMethodDto>> GetPaymentMethodsAsync(Guid userId);
    
    /// <summary>
    /// Définir une méthode de paiement par défaut
    /// </summary>
    Task<bool> SetDefaultPaymentMethodAsync(Guid userId, string paymentMethodId);
    
    /// <summary>
    /// Supprimer une méthode de paiement
    /// </summary>
    Task<bool> RemovePaymentMethodAsync(Guid userId, string paymentMethodId);
    
    // ===== Gestion des factures =====
    
    /// <summary>
    /// Récupérer les factures d'un utilisatUS
    /// </summary>
    Task<List<InvoiceDto>> GetInvoicesAsync(Guid userId, int limit = 10);
    
    /// <summary>
    /// Récupérer une facture spécifique
    /// </summary>
    Task<InvoiceDto?> GetInvoiceAsync(string invoiceId);
    
    /// <summary>
    /// Télécharger le PDF d'une facture
    /// </summary>
    Task<byte[]?> GetInvoicePdfAsync(string invoiceId);
    
    /// <summary>
    /// Relancer le paiement d'une facture
    /// </summary>
    Task<bool> RetryInvoicePaymentAsync(string invoiceId);
    
    // ===== Webhooks Stripe =====
    
    /// <summary>
    /// Traiter un événement webhook Stripe
    /// </summary>
    Task<bool> ProcessStripeWebhookAsync(string eventId, string eventType, Dictionary<string, object> eventData);
    
    /// <summary>
    /// Gérer la réussite d'un paiement de facture
    /// </summary>
    Task HandleInvoicePaymentSucceededAsync(string customerId, string invoiceId, decimal amount);
    
    /// <summary>
    /// Gérer l'échec d'un paiement
    /// </summary>
    Task HandleInvoicePaymentFailedAsync(string customerId, string invoiceId, string failureReason);
    
    /// <summary>
    /// Gérer la mise à jour d'un abonnement
    /// </summary>
    Task HandleSubscriptionUpdatedAsync(string subscriptionId, Dictionary<string, object> changes);
    
    /// <summary>
    /// Gérer la suppression d'un abonnement
    /// </summary>
    Task HandleSubscriptionDeletedAsync(string subscriptionId, string cancellationReason);
    
    /// <summary>
    /// Gérer l'expiration d'une période d'essai
    /// </summary>
    Task HandleTrialEndedAsync(string customerId, string subscriptionId);
    
    // ===== Notifications et alertes =====
    
    /// <summary>
    /// Envoyer une notification d'abonnement
    /// </summary>
    Task SendSubscriptionNotificationAsync(Guid userId, SubscriptionNotificationDto notification);
    
    /// <summary>
    /// Envoyer des rappels pour les essais qui expirent
    /// </summary>
    Task SendTrialExpirationRemindersAsync();
    
    /// <summary>
    /// Envoyer des notifications de paiement échoué
    /// </summary>
    Task SendPaymentFailureNotificationsAsync();
    
    /// <summary>
    /// Envoyer une confirmation de changement d'abonnement
    /// </summary>
    Task SendSubscriptionChangeNotificationAsync(Guid userId, string changeType, string oldPlan, string newPlan);
    
    /// <summary>
    /// Envoyer une confirmation d'annulation
    /// </summary>
    Task SendCancellationConfirmationAsync(Guid userId, string reason, DateTime effectiveDate);
    
    // ===== Métriques et usage =====
    
    /// <summary>
    /// Récupérer l'utilisation actuelle des fonctionnalités
    /// </summary>
    Task<List<SubscriptionUsageDto>> GetFeatureUsageAsync(Guid userId);
    
    /// <summary>
    /// Mettre à jour l'utilisation d'une fonctionnalité
    /// </summary>
    Task UpdateFeatureUsageAsync(Guid userId, string featureName, int increment = 1);
    
    /// <summary>
    /// Vérifier si une fonctionnalité est accessible
    /// </summary>
    Task<bool> CanUseFeatureAsync(Guid userId, string featureName);
    
    /// <summary>
    /// Récupérer les limites du plan actuel
    /// </summary>
    Task<Dictionary<string, int>> GetPlanLimitsAsync(Guid userId);
    
    // ===== Statistiques et reporting (Admin) =====
    
    /// <summary>
    /// Récupérer les statistiques d'abonnements
    /// </summary>
    Task<SubscriptionStatsDto> GetSubscriptionStatsAsync(DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Récupérer l'historique d'un abonnement
    /// </summary>
    Task<List<SubscriptionHistoryDto>> GetSubscriptionHistoryAsync(Guid userId);
    
    /// <summary>
    /// Récupérer les revenus récurrents
    /// </summary>
    Task<Dictionary<string, decimal>> GetRecurringRevenueAsync();
    
    /// <summary>
    /// Calculer le taux de désabonnement
    /// </summary>
    Task<double> CalculateChurnRateAsync(DateTime startDate, DateTime endDate);
    
    // ===== Promotions et remises =====
    
    /// <summary>
    /// Appliquer un code promotionnel
    /// </summary>
    Task<PromotionDto?> ApplyPromotionCodeAsync(Guid userId, string promoCode);
    
    /// <summary>
    /// Récupérer les promotions disponibles
    /// </summary>
    Task<List<PromotionDto>> GetAvailablePromotionsAsync(Guid userId);
    
    /// <summary>
    /// Créer une promotion (admin)
    /// </summary>
    Task<PromotionDto> CreatePromotionAsync(PromotionDto promotion);
    
    // ===== Utilitaires =====
    
    /// <summary>
    /// Synchroniser avec Stripe (vérification de cohérence)
    /// </summary>
    Task<bool> SyncWithStripeAsync(Guid userId);
    
    /// <summary>
    /// Calculer le montant au prorata pour un changement de plan
    /// </summary>
    Task<decimal> CalculateProrationAmountAsync(Guid userId, string newPlanId);
    
    /// <summary>
    /// Vérifier la santé des abonnements Stripe
    /// </summary>
    Task<Dictionary<string, object>> GetSubscriptionHealthCheckAsync();
}