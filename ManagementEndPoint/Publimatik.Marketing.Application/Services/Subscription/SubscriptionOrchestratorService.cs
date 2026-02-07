using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using static Publimatik.Marketing.Application.DTOs.Subscriptions.SubscriptionStatusDto;

namespace Publimatik.Marketing.Application.Services.Subscription
{
    /// <summary>
    /// Service orchestrateur principal pour les abonnements
    /// Applique le pattern Facade et respecte le principe de responsabilité unique
    /// Ce service coordonne les services spécialisés sans contenir de logique métier
    /// </summary>
    public class SubscriptionService : ISubscriptionService
    {
        // Services spécialisés injectés (Dependency Inversion Principle)
        private readonly ISubscriptionCoreService _coreService;
        private readonly IStripeIntegrationService _stripeService;
        private readonly IPaymentMethodService _paymentMethodService;
        private readonly IInvoiceManagementService _invoiceService;
        private readonly IPromotionManagementService _promotionService;
        private readonly ITrialManagementService _trialService;
        private readonly IPlanManagementService _planService;
        private readonly ISubscriptionNotificationService _notificationService;
        private readonly ISubscriptionAnalyticsService _analyticsService;
        private readonly ILogger<SubscriptionService> _logger;

        public SubscriptionService(
            ISubscriptionCoreService coreService,
            IStripeIntegrationService stripeService,
            IPaymentMethodService paymentMethodService,
            IInvoiceManagementService invoiceService,
            IPromotionManagementService promotionService,
            ITrialManagementService trialService,
            IPlanManagementService planService,
            ISubscriptionNotificationService notificationService,
            ISubscriptionAnalyticsService analyticsService,
            ILogger<SubscriptionService> logger)
        {
            _coreService = coreService ?? throw new ArgumentNullException(nameof(coreService));
            _stripeService = stripeService ?? throw new ArgumentNullException(nameof(stripeService));
            _paymentMethodService = paymentMethodService ?? throw new ArgumentNullException(nameof(paymentMethodService));
            _invoiceService = invoiceService ?? throw new ArgumentNullException(nameof(invoiceService));
            _promotionService = promotionService ?? throw new ArgumentNullException(nameof(promotionService));
            _trialService = trialService ?? throw new ArgumentNullException(nameof(trialService));
            _planService = planService ?? throw new ArgumentNullException(nameof(planService));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _analyticsService = analyticsService ?? throw new ArgumentNullException(nameof(analyticsService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        #region Core Subscription Management (Délégation vers SubscriptionCoreService)

        public async Task<SubscriptionDto> CreateSubscriptionAsync(Guid userId, CreateSubscriptionRequest request)
        {
            try
            {
                _logger.LogInformation("Création d'abonnement démarrée pour l'utilisateur {UserId}", userId);

                // Déléguer vers le service principal
                var subscription = await _coreService.CreateSubscriptionAsync(userId, request);

                // Envoyer une notification de bienvenue
                await _notificationService.SendWelcomeNotificationAsync(userId, request.Plan);

                _logger.LogInformation("Abonnement créé avec succès pour l'utilisateur {UserId}", userId);
                return subscription;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création d'abonnement pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<SubscriptionStatusResponse> GetSubscriptionStatusAsync(Guid userId)
        {
            try
            {
                var response = await _coreService.GetSubscriptionStatusAsync(userId);
            
                // Enrichir avec les plans disponibles depuis le service de gestion des plans
                if (response.Success)
                {
                    var availablePlans = await _planService.GetAvailablePlansAsync();
                    // Convertir les plans en format DTO
                    var planDtos = availablePlans.Select(p => new SubscriptionPlanDto
                    {
                        //Id = Guid.TryParse(p.PlanCode, out var planId) ? planId : Guid.NewGuid(),
                        //Code = p.PlanCode,
                        Name = p.PlanName,
                        Description = p.Description,
                        Price = p.Price,
                        Currency = p.Currency,
                        Features = p.Features ?? new List<FeatureDto>()
                    }).ToList();
                    
                    // Créer une nouvelle réponse enrichie
                    return new SubscriptionStatusResponse
                    {
                        Success = response.Success,
                        Status = response.Status,
                        Message = response.Message,
                        NextBillingDate = response.NextBillingDate,
                        Amount = response.Amount,
                        Currency = response.Currency,
                        Errors = response.Errors
                    };
                }

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du statut pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<bool> CancelSubscriptionAsync(Guid userId)
        {
            try
            {
                var result = await _coreService.CancelSubscriptionAsync(userId);
            
                if (result)
                {
                    // Envoyer une notification d'annulation
                    await _notificationService.SendSubscriptionCancelledNotificationAsync(userId, DateTime.UtcNow.AddMonths(1));
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'annulation pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<StripeSubscriptionDetailsDto> ChangePlanAsync(Guid userId, ChangePlanDto request)
        {
            try
            {
                // Valider le changement de plan
                var isValid = await _planService.ValidatePlanChangeAsync(userId, request.NewPlanId);
                if (!isValid)
                    throw new InvalidOperationException("Changement de plan non valide");

                var result = await _coreService.ChangePlanAsync(userId, request);

                // Envoyer une notification de changement de plan
                var oldPlan = "Previous Plan"; // À récupérer depuis le contexte
                await _notificationService.SendPlanChangedNotificationAsync(userId, oldPlan, request.NewPlan);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du changement de plan pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<StripeSubscriptionDetailsDto> ChangeBillingFrequencyAsync(Guid userId, ChangeBillingFrequencyDto request)
        {
            return await _coreService.ChangeBillingFrequencyAsync(userId, request);
        }

        public async Task<SubscriptionOperationResponse> CancelSubscriptionAsync(Guid userId, CancelSubscriptionDto request)
        {
            return await _coreService.CancelSubscriptionAsync(userId, request);
        }

        public async Task<StripeSubscriptionDetailsDto> ReactivateSubscriptionAsync(Guid userId, string? reason = null)
        {
            return await _coreService.ReactivateSubscriptionAsync(userId, reason);
        }

        public async Task<StripeSubscriptionDetailsDto?> GetStripeSubscriptionDetailsAsync(Guid userId)
        {
            return await _coreService.GetStripeSubscriptionDetailsAsync(userId);
        }

        public async Task<List<SubscriptionHistoryDto>> GetSubscriptionHistoryAsync(Guid userId)
        {
            return await _coreService.GetSubscriptionHistoryAsync(userId);
        }

        #endregion

        #region Stripe Integration (Délégation vers StripeIntegrationService)

        public async Task<string> CreateStripeCustomerAsync(Guid userId, string email, string? name = null)
        {
            return await _stripeService.CreateStripeCustomerAsync(userId, email, name);
        }

        public async Task<string> CreateStripeSubscriptionAsync(CreateStripeSubscriptionDto request)
        {
            return await _stripeService.CreateStripeSubscriptionAsync(Guid.Empty, request);
        }

        public async Task<StripeSubscriptionDto?> GetStripeSubscriptionAsync(string stripeSubscriptionId)
        {
            return await _stripeService.GetStripeSubscriptionAsync(stripeSubscriptionId);
        }

        public async Task<bool> CancelStripeSubscriptionAsync(string stripeSubscriptionId, bool immediate = false)
        {
            return await _stripeService.CancelStripeSubscriptionAsync(stripeSubscriptionId, immediate);
        }

        public async Task<string> UpdateStripeSubscriptionAsync(string stripeSubscriptionId, UpdateStripeSubscriptionDto request)
        {
            return await _stripeService.UpdateStripeSubscriptionAsync(stripeSubscriptionId, request);
        }

        public async Task<bool> ProcessStripeWebhookAsync(string stripeEvent, string signature, string endpointSecret)
        {
            // Créer un dictionnaire d'événements basique - devrait être désérialisé correctement dans l'implémentation
            var eventData = new Dictionary<string, object> 
            { 
                { "raw_event", stripeEvent },
                { "signature", signature },
                { "endpoint_secret", endpointSecret }
            };
            return await _stripeService.ProcessStripeWebhookAsync(stripeEvent, "webhook.received", eventData);
        }

        public async Task<List<StripeCustomerDto>> ListStripeCustomersAsync(int limit = 100, string? startingAfter = null)
        {
            return await _stripeService.ListStripeCustomersAsync(limit, startingAfter);
        }

        public async Task<bool> SyncSubscriptionWithStripeAsync(Guid userId)
        {
            return await _stripeService.SyncSubscriptionWithStripeAsync(userId);
        }

        #endregion

        #region Payment Methods (Délégation vers PaymentMethodService)

        public async Task<List<PaymentMethodDto>> GetPaymentMethodsAsync(Guid userId)
        {
            return await _paymentMethodService.GetPaymentMethodsAsync(userId);
        }

        public async Task<PaymentMethodOperationResponse> AddPaymentMethodAsync(Guid userId, AddPaymentMethodRequest request)
        {
            return await _paymentMethodService.AddPaymentMethodAsync(userId, request);
        }

        public async Task<SetupIntentResponse> CreateSetupIntentAsync(Guid userId)
        {
            return await _paymentMethodService.CreateSetupIntentAsync(userId);
        }

        public async Task<PaymentMethodValidationResponse> ValidatePaymentMethodAsync(Guid userId, string paymentMethodId)
        {
            return await _paymentMethodService.ValidatePaymentMethodAsync(userId, paymentMethodId);
        }

        public async Task<PaymentMethodDto?> GetDefaultPaymentMethodAsync(Guid userId)
        {
            return await _paymentMethodService.GetDefaultPaymentMethodAsync(userId);
        }

        #endregion

        #region Invoice Management (Délégation vers InvoiceManagementService)

        public async Task<List<InvoiceDto>> GetInvoicesAsync(Guid userId, int limit = 20, string? status = null)
        {
            return await _invoiceService.GetInvoicesAsync(userId, limit, status);
        }

        public async Task<InvoiceDto?> GetInvoiceAsync(Guid userId, string invoiceId)
        {
            return await _invoiceService.GetInvoiceAsync(userId, invoiceId);
        }

        public async Task<string?> GetInvoicePdfAsync(Guid userId, string invoiceId)
        {
            return await _invoiceService.GetInvoicePdfAsync(userId, invoiceId);
        }

        public async Task<InvoiceOperationResponse> PayInvoiceAsync(Guid userId, string invoiceId)
        {
            var response = await _invoiceService.PayInvoiceAsync(userId, invoiceId);
        
            // Envoyer une notification si le paiement a réussi
            if (response.Success)
            {
                var invoice = await _invoiceService.GetInvoiceAsync(userId, invoiceId);
                if (invoice != null)
                {
                    await _notificationService.SendInvoiceAvailableNotificationAsync(userId, invoice.Id, invoice.Amount);
                }
            }

            return response;
        }

        public async Task<InvoiceOperationResponse> VoidInvoiceAsync(Guid userId, string invoiceId)
        {
            return await _invoiceService.VoidInvoiceAsync(userId, invoiceId);
        }

        public async Task<InvoiceStatsDto> GetInvoiceStatsAsync(Guid userId)
        {
            return await _invoiceService.GetInvoiceStatsAsync(userId);
        }

        public async Task<List<InvoiceDto>> GetOverdueInvoicesAsync(Guid userId)
        {
            return await _invoiceService.GetOverdueInvoicesAsync(userId);
        }

        #endregion

        #region Promotion Management (Délégation vers PromotionManagementService)

        public async Task<PromoCodeValidationResponse> ValidatePromoCodeAsync(string code, Guid userId)
        {
            return await _promotionService.ValidatePromoCodeAsync(code, userId);
        }

        public async Task<PromoCodeOperationResponse> ApplyPromoCodeAsync(Guid userId, string code)
        {
            return await _promotionService.ApplyPromoCodeAsync(userId, code);
        }

        public async Task<List<PromoCodeDto>> GetAvailablePromoCodesAsync(Guid userId)
        {
            return await _promotionService.GetAvailablePromoCodesAsync(userId);
        }

        public async Task<decimal> CalculateDiscountAsync(string code, decimal amount, string currency = "USD")
        {
            return await _promotionService.CalculateDiscountAsync(code, amount, currency);
        }

        public async Task<PromoCodeOperationResponse> CreatePromoCodeAsync(CreatePromoCodeRequest request)
        {
            return await _promotionService.CreatePromoCodeAsync(request);
        }

        public async Task<PromoCodeOperationResponse> DeactivatePromoCodeAsync(string code)
        {
            return await _promotionService.DeactivatePromoCodeAsync(code);
        }

        public async Task<PromoCodeStatsDto> GetPromoCodeStatsAsync(string code)
        {
            return await _promotionService.GetPromoCodeStatsAsync(code);
        }

        #endregion

        #region Trial Management (Délégation vers TrialManagementService)

        public async Task<TrialStatusDto?> GetTrialStatusAsync(Guid userId)
        {
            var status = await _trialService.GetTrialStatusAsync(userId);
        
            // Envoyer une notification si l'essai expire bientôt
            if (status != null && status.WillExpireSoon && !status.IsExpired)
            {
                await _notificationService.SendTrialExpirationWarningAsync(userId, status.DaysRemaining);
            }

            return status;
        }

        public async Task<TrialOperationResponse> ExtendTrialAsync(Guid userId, int additionalDays)
        {
            return await _trialService.ExtendTrialAsync(userId, additionalDays);
        }

        public async Task<TrialOperationResponse> CancelTrialAsync(Guid userId, string? reason = null)
        {
            return await _trialService.CancelTrialAsync(userId, reason);
        }

        public async Task<bool> IsEligibleForTrialAsync(Guid userId, Guid planId)
        {
            return await _trialService.IsEligibleForTrialAsync(userId, planId);
        }

        public async Task<List<TrialHistoryDto>> GetTrialHistoryAsync(Guid userId)
        {
            return await _trialService.GetTrialHistoryAsync(userId);
        }

        public async Task<int> GetTrialDaysRemainingAsync(Guid userId)
        {
            return await _trialService.GetTrialDaysRemainingAsync(userId);
        }

        #endregion

        #region Plan Management (Délégation vers PlanManagementService)

        public async Task<SubscriptionPlanDetailsDto?> GetPlanDetailsAsync(Guid planId)
        {
            return await _planService.GetPlanDetailsAsync(planId);
        }

        public async Task<List<FeatureDto>> GetPlanFeaturesAsync(Guid planId)
        {
            return await _planService.GetPlanFeaturesAsync(planId);
        }

        public async Task<bool> HasFeatureAsync(Guid userId, string featureName)
        {
            return await _planService.HasFeatureAsync(userId, featureName);
        }

        public async Task<int?> GetFeatureLimitAsync(Guid userId, string featureName)
        {
            return await _planService.GetFeatureLimitAsync(userId, featureName);
        }

        public async Task<PlanComparisonDto> ComparePlansAsync(List<Guid> planIds)
        {
            return await _planService.ComparePlansAsync(planIds);
        }

        public async Task<List<string>> GetUserAvailableUpgradesAsync(Guid userId)
        {
            return await _planService.GetUserAvailableUpgradesAsync(userId);
        }

        public async Task<List<string>> GetUserAvailableDowngradesAsync(Guid userId)
        {
            return await _planService.GetUserAvailableDowngradesAsync(userId);
        }

        public async Task<decimal> CalculateProratedAmountAsync(Guid userId, Guid newPlanId, DateTime changeDate)
        {
            return await _planService.CalculateProratedAmountAsync(userId, newPlanId, changeDate);
        }

        public async Task<bool> ValidatePlanChangeAsync(Guid userId, Guid newPlanId)
        {
            return await _planService.ValidatePlanChangeAsync(userId, newPlanId);
        }

        #endregion

        #region Notifications (Délégation vers SubscriptionNotificationService)

        public async Task<bool> SendWelcomeNotificationAsync(Guid userId, string planName)
        {
            return await _notificationService.SendWelcomeNotificationAsync(userId, planName);
        }

        public async Task<bool> SendTrialExpirationWarningAsync(Guid userId, int daysRemaining)
        {
            return await _notificationService.SendTrialExpirationWarningAsync(userId, daysRemaining);
        }

        public async Task<bool> SendPaymentFailedNotificationAsync(Guid userId, string invoiceNumber, decimal amount)
        {
            return await _notificationService.SendPaymentFailedNotificationAsync(userId, invoiceNumber, amount);
        }

        public async Task<bool> SendSubscriptionCancelledNotificationAsync(Guid userId, DateTime endDate)
        {
            return await _notificationService.SendSubscriptionCancelledNotificationAsync(userId, endDate);
        }

        public async Task<bool> SendPlanChangedNotificationAsync(Guid userId, string oldPlan, string newPlan)
        {
            return await _notificationService.SendPlanChangedNotificationAsync(userId, oldPlan, newPlan);
        }

        public async Task<bool> SendInvoiceAvailableNotificationAsync(Guid userId, string invoiceNumber, decimal amount)
        {
            return await _notificationService.SendInvoiceAvailableNotificationAsync(userId, invoiceNumber, amount);
        }

        public async Task<bool> SendRenewalReminderAsync(Guid userId, DateTime renewalDate, decimal amount)
        {
            return await _notificationService.SendRenewalReminderAsync(userId, renewalDate, amount);
        }

        public async Task<bool> SendPaymentMethodExpiringNotificationAsync(Guid userId, string last4Digits, DateTime expirationDate)
        {
            return await _notificationService.SendPaymentMethodExpiringNotificationAsync(userId, last4Digits, expirationDate);
        }

        public async Task<List<Publimatik.Marketing.Application.DTOs.Notifications.NotificationDto>> GetSubscriptionNotificationsAsync(Guid userId, int limit = 20)
        {
            return await _notificationService.GetSubscriptionNotificationsAsync(userId, limit);
        }

        public async Task<bool> MarkNotificationAsReadAsync(Guid userId, Guid notificationId)
        {
            return await _notificationService.MarkNotificationAsReadAsync(userId, notificationId);
        }

        #endregion

        #region Analytics (Délégation vers SubscriptionAnalyticsService)

        public async Task<SubscriptionStatsDto> GetSubscriptionStatsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            return await _analyticsService.GetSubscriptionStatsAsync(startDate, endDate);
        }

        public async Task<List<RevenueAnalyticsDto>> GetRevenueAnalyticsAsync(DateTime startDate, DateTime endDate, string groupBy = "month")
        {
            return await _analyticsService.GetRevenueAnalyticsAsync(startDate, endDate, groupBy);
        }

        public async Task<List<PlanPopularityDto>> GetPlanPopularityAsync()
        {
            return await _analyticsService.GetPlanPopularityAsync();
        }

        public async Task<ChurnAnalysisDto> GetChurnAnalysisAsync(DateTime startDate, DateTime endDate)
        {
            return await _analyticsService.GetChurnAnalysisAsync(startDate, endDate);
        }

        public async Task<UserBehaviorAnalysisDto> GetUserBehaviorAnalysisAsync(Guid userId)
        {
            return await _analyticsService.GetUserBehaviorAnalysisAsync(userId);
        }

        public async Task<List<SubscriptionForecastDto>> GetSubscriptionForecastAsync(int monthsAhead = 6)
        {
            return await _analyticsService.GetSubscriptionForecastAsync(monthsAhead);
        }

        #endregion

        #region Implementation complémentaire pour ISubscriptionService

        // Méthodes Stripe avec délégation vers StripeIntegrationService
        public async Task<StripeSubscriptionDetailsDto> CreateStripeSubscriptionAsync(Guid userId, CreateStripeSubscriptionDto request)
        {
            // Cette méthode devrait retourner StripeSubscriptionDetailsDto pas string
            var subscriptionId = await _stripeService.CreateStripeSubscriptionAsync(userId, request);
        
            // Convertir en StripeSubscriptionDetailsDto - peut nécessiter une méthode Get
            // Pour l'instant, retourner un objet par défaut
            return new StripeSubscriptionDetailsDto
            {
                Id = userId,
                StripeSubscriptionId = subscriptionId,
                StripeCustomerId = "customer_" + userId,
                Status = "active",
                Plan = new SubscriptionPlanDetailsDto
                {
                    Id = request.PlanId,
                    Name = "Plan " + request.PlanId,
                    Description = "Plan description",
                    Amount = request.CustomAmount ?? 0,
                    Currency = "USD",
                    Interval = request.BillingInterval,
                    Features = new List<FeatureDto>()
                },
                Billing = new BillingDetailsDto
                {
                    NextBillingDate = DateTime.UtcNow.AddMonths(1),
                    Amount = request.CustomAmount ?? 0,
                    PaymentMethod = await _paymentMethodService.GetDefaultPaymentMethodAsync(userId)
                },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        // Méthodes Plan avec délégation vers PlanManagementService
        public async Task<List<SubscriptionPlanDetailsDto>> GetAvailablePlansAsync()
        {
            var plans = await _planService.GetAvailablePlansAsync();
            return plans.Select(p => new SubscriptionPlanDetailsDto
            {
                Id = p.PlanCode,
                Name = p.PlanName,
                Description = "Description for " + p.PlanName,
                Amount = p.Price,
                Currency = p.Currency,
                Interval = "month",
                Features = p.Features ?? new List<FeatureDto>()
            }).ToList();
        }

        public async Task<SubscriptionPlanDetailsDto?> GetPlanAsync(Guid planId)
        {
            return await _planService.GetPlanDetailsAsync(planId);
        }

        public async Task<SubscriptionPlanDetailsDto> CreateCustomPlanAsync(SubscriptionPlanDetailsDto planDetails)
        {
            return await _planService.CreateCustomPlanAsync(planDetails);
        }

        // Méthodes Trial avec délégation vers TrialManagementService
        public async Task<TrialInfoDto> StartTrialAsync(Guid userId, Guid planId, int trialDays)
        {
            var response = await _trialService.StartTrialAsync(userId, planId, trialDays);
        
            if (response.Success && response.TrialStatus != null)
            {
                return new TrialInfoDto
                {
                    StartDate = response.TrialStatus.TrialStartDate ?? DateTime.UtcNow,
                    EndDate = response.TrialStatus.TrialEndDate ?? DateTime.UtcNow.AddDays(trialDays),
                    DaysRemaining = response.TrialStatus.DaysRemaining
                };
            }
        
            throw new InvalidOperationException(response.Message);
        }

        public async Task<TrialInfoDto> ExtendTrialAsync(Guid userId, int additionalDays, string? reason = null)
        {
            var response = await _trialService.ExtendTrialAsync(userId, additionalDays);
        
            if (response.Success && response.TrialStatus != null)
            {
                return new TrialInfoDto
                {
                    StartDate = response.TrialStatus.TrialStartDate ?? DateTime.UtcNow,
                    EndDate = response.TrialStatus.TrialEndDate ?? DateTime.UtcNow.AddDays(additionalDays),
                    DaysRemaining = response.TrialStatus.DaysRemaining
                };
            }
        
            throw new InvalidOperationException(response.Message);
        }

        public async Task<StripeSubscriptionDetailsDto> ConvertTrialToSubscriptionAsync(Guid userId, string paymentMethodId)
        {
            var response = await _trialService.ConvertTrialToSubscriptionAsync(userId, paymentMethodId);
        
            if (response.Success && !string.IsNullOrEmpty(response.SubscriptionId))
            {
                // Retourner les détails de l'abonnement créé
                return await GetStripeSubscriptionDetailsAsync(userId) ?? throw new InvalidOperationException("Failed to retrieve subscription details");
            }
        
            throw new InvalidOperationException(response.Message);
        }

        public async Task<List<TrialInfoDto>> GetExpiringTrialsAsync(int daysFromNow = 3)
        {
            return await _trialService.GetExpiringTrialsAsync(daysFromNow);
        }

        // Méthodes Payment Method avec délégation vers PaymentMethodService (supprimé pour éviter les doublons)
        // Les implémentations se trouvent dans la section Payment Methods plus haut
    
        // Implémentations avec signatures attendues par ISubscriptionService
        public async Task<PaymentMethodDto> AddPaymentMethodAsync(Guid userId, string paymentMethodId)
        {
            var request = new AddPaymentMethodRequest 
            { 
                PaymentMethodId = paymentMethodId, 
                SetAsDefault = false 
            };
            var response = await _paymentMethodService.AddPaymentMethodAsync(userId, request);
        
            if (response.Success)
            {
                var methods = await _paymentMethodService.GetPaymentMethodsAsync(userId);
                return methods.FirstOrDefault(m => m.Id == paymentMethodId) ?? throw new InvalidOperationException("Payment method not found after creation");
            }
        
            throw new InvalidOperationException(response.Message);
        }

        public async Task<bool> SetDefaultPaymentMethodAsync(Guid userId, string paymentMethodId)
        {
            var response = await _paymentMethodService.SetDefaultPaymentMethodAsync(userId, paymentMethodId);
            return response.Success;
        }

        public async Task<bool> RemovePaymentMethodAsync(Guid userId, string paymentMethodId)
        {
            var response = await _paymentMethodService.RemovePaymentMethodAsync(userId, paymentMethodId);
            return response.Success;
        }

        // Méthodes Invoice avec délégation vers InvoiceManagementService (supprimé pour éviter les doublons)
        // Les implémentations se trouvent dans la section Invoice Management plus haut
    
        // Implémentations avec signatures attendues par ISubscriptionService
        public async Task<List<InvoiceDto>> GetInvoicesAsync(Guid userId, int limit = 10)
        {
            return await _invoiceService.GetInvoicesAsync(userId, limit);
        }

        public async Task<InvoiceDto?> GetInvoiceAsync(string invoiceId)
        {
            return await _invoiceService.GetInvoiceAsync(Guid.Empty, invoiceId);
        }

        public async Task<byte[]?> GetInvoicePdfAsync(string invoiceId)
        {
            var pdfBase64 = await _invoiceService.GetInvoicePdfAsync(Guid.Empty, invoiceId);
            return !string.IsNullOrEmpty(pdfBase64) ? Convert.FromBase64String(pdfBase64) : null;
        }

        public async Task<bool> RetryInvoicePaymentAsync(string invoiceId)
        {
            return await _invoiceService.RetryInvoicePaymentAsync(invoiceId);
        }

        // Méthodes Webhook avec délégation vers StripeIntegrationService
        public async Task<bool> ProcessStripeWebhookAsync(string eventId, string eventType, Dictionary<string, object> eventData)
        {
            return await _stripeService.ProcessStripeWebhookAsync(eventId, eventType, eventData);
        }

        public async Task HandleInvoicePaymentSucceededAsync(string customerId, string invoiceId, decimal amount)
        {
            await _stripeService.HandleInvoicePaymentSucceededAsync(customerId, invoiceId, amount);
        }

        public async Task HandleInvoicePaymentFailedAsync(string customerId, string invoiceId, string failureReason)
        {
            await _stripeService.HandleInvoicePaymentFailedAsync(customerId, invoiceId, failureReason);
        }

        public async Task HandleSubscriptionUpdatedAsync(string subscriptionId, Dictionary<string, object> changes)
        {
            await _stripeService.HandleSubscriptionUpdatedAsync(subscriptionId, changes);
        }

        public async Task HandleSubscriptionDeletedAsync(string subscriptionId, string cancellationReason)
        {
            await _stripeService.HandleSubscriptionDeletedAsync(subscriptionId, cancellationReason);
        }

        public async Task HandleTrialEndedAsync(string customerId, string subscriptionId)
        {
            await _stripeService.HandleTrialEndedAsync(customerId, subscriptionId);
        }

        // Méthodes Notification avec délégation vers SubscriptionNotificationService
        public async Task SendSubscriptionNotificationAsync(Guid userId, SubscriptionNotificationDto notification)
        {
            await _notificationService.SendSubscriptionNotificationAsync(userId, notification);
        }

        public async Task SendTrialExpirationRemindersAsync()
        {
            await _notificationService.SendTrialExpirationRemindersAsync();
        }

        public async Task SendPaymentFailureNotificationsAsync()
        {
            await _notificationService.SendPaymentFailureNotificationsAsync();
        }

        public async Task SendSubscriptionChangeNotificationAsync(Guid userId, string changeType, string oldPlan, string newPlan)
        {
            await _notificationService.SendSubscriptionChangeNotificationAsync(userId, changeType, oldPlan, newPlan);
        }

        public async Task SendCancellationConfirmationAsync(Guid userId, string reason, DateTime effectiveDate)
        {
            await _notificationService.SendCancellationConfirmationAsync(userId, reason, effectiveDate);
        }

        // Méthodes Feature Usage avec délégation vers PlanManagementService
        public async Task<List<SubscriptionUsageDto>> GetFeatureUsageAsync(Guid userId)
        {
            return await _planService.GetFeatureUsageAsync(userId);
        }

        public async Task UpdateFeatureUsageAsync(Guid userId, string featureName, int increment = 1)
        {
            await _planService.UpdateFeatureUsageAsync(userId, featureName, increment);
        }

        public async Task<bool> CanUseFeatureAsync(Guid userId, string featureName)
        {
            return await _planService.CanUseFeatureAsync(userId, featureName);
        }

        public async Task<Dictionary<string, int>> GetPlanLimitsAsync(Guid userId)
        {
            return await _planService.GetPlanLimitsAsync(userId);
        }

        // Méthodes Analytics avec délégation vers SubscriptionAnalyticsService
        public async Task<Dictionary<string, decimal>> GetRecurringRevenueAsync()
        {
            return await _analyticsService.GetRecurringRevenueAsync();
        }

        public async Task<double> CalculateChurnRateAsync(DateTime startDate, DateTime endDate)
        {
            return await _analyticsService.CalculateChurnRateAsync(startDate, endDate);
        }

        // Méthodes Promotion avec délégation vers PromotionManagementService
        public async Task<PromotionDto?> ApplyPromotionCodeAsync(Guid userId, string promoCode)
        {
            return await _promotionService.ApplyPromotionCodeAsync(userId, promoCode);
        }

        public async Task<List<PromotionDto>> GetAvailablePromotionsAsync(Guid userId)
        {
            return await _promotionService.GetAvailablePromotionsAsync(userId);
        }

        public async Task<PromotionDto> CreatePromotionAsync(PromotionDto promotion)
        {
            return await _promotionService.CreatePromotionAsync(promotion);
        }

        // Méthodes utilitaires avec délégation vers services appropriés
        public async Task<bool> SyncWithStripeAsync(Guid userId)
        {
            return await _stripeService.SyncSubscriptionWithStripeAsync(userId);
        }

        public async Task<decimal> CalculateProrationAmountAsync(Guid userId, string newPlanId)
        {
            return await _analyticsService.CalculateProrationAmountAsync(userId, newPlanId);
        }

        public async Task<Dictionary<string, object>> GetSubscriptionHealthCheckAsync()
        {
            return await _stripeService.GetSubscriptionHealthCheckAsync();
        }

        #endregion
    }
}
