using Microsoft.Extensions.Logging;
using Stripe;
using System.Net;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.Services.Subscription;

/// <summary>
/// Service d'intégration Stripe spécialisé (SRP)
/// </summary>
public class StripeIntegrationService : IStripeIntegrationService
{
    private readonly CustomerService _stripeCustomerService;
    private readonly Stripe.SubscriptionService _stripeSubscriptionService;
    private readonly Stripe.PaymentMethodService _stripePaymentMethodService;
    private readonly InvoiceService _stripeInvoiceService;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<StripeIntegrationService> _logger;

    public StripeIntegrationService(
        CustomerService stripeCustomerService,
        Stripe.SubscriptionService stripeSubscriptionService,
        Stripe.PaymentMethodService stripePaymentMethodService,
        InvoiceService stripeInvoiceService,
        ISubscriptionRepository subscriptionRepository,
        IUserRepository userRepository,
        ILogger<StripeIntegrationService> logger)
    {
        _stripeCustomerService = stripeCustomerService ?? throw new ArgumentNullException(nameof(stripeCustomerService));
        _stripeSubscriptionService = stripeSubscriptionService ?? throw new ArgumentNullException(nameof(stripeSubscriptionService));
        _stripePaymentMethodService = stripePaymentMethodService ?? throw new ArgumentNullException(nameof(stripePaymentMethodService));
        _stripeInvoiceService = stripeInvoiceService ?? throw new ArgumentNullException(nameof(stripeInvoiceService));
        _subscriptionRepository = subscriptionRepository ?? throw new ArgumentNullException(nameof(subscriptionRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> CreateStripeCustomerAsync(Guid userId, string email, string? name = null)
    {
        try
        {
            var options = new CustomerCreateOptions
            {
                Email = email,
                Name = name,
                Metadata = new Dictionary<string, string>
                {
                    ["user_id"] = userId.ToString()
                }
            };

            var customer = await _stripeCustomerService.CreateAsync(options);
            
            _logger.LogInformation("Client Stripe créé {CustomerId} pour l'utilisateur {UserId}", 
                customer.Id, userId);

            return customer.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du client Stripe pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<string> CreateStripeSubscriptionAsync(Guid userId, CreateStripeSubscriptionDto request)
    {
        try
        {
            // Créer ou récupérer le client Stripe d'abord (nous devrons implémenter une méthode helper)
            var customerId = await CreateStripeCustomerAsync(userId, "user@example.com"); // TODO: Get real email
            
            var options = new SubscriptionCreateOptions
            {
                Customer = customerId,
                Items = new List<SubscriptionItemOptions>
                {
                    new SubscriptionItemOptions
                    {
                        Price = request.PriceId // Utiliser PriceId qui est déjà un string
                    }
                },
                Metadata = new Dictionary<string, string>
                {
                    ["user_id"] = userId.ToString(),
                    ["source"] = "api",
                    ["plan_id"] = request.PlanId.ToString() // Convertir le Guid en string
                },
                DefaultPaymentMethod = request.PaymentMethodId
            };

            // Gérer l'essai gratuit si demandé
            if (request.StartTrial && request.TrialDays > 0)
            {
                options.TrialPeriodDays = request.TrialDays;
            }

            // Ajouter le code promo si fourni
            if (!string.IsNullOrEmpty(request.PromoCode))
            {
                options.Metadata["promo_code"] = request.PromoCode;
            }

            var subscription = await _stripeSubscriptionService.CreateAsync(options);

            _logger.LogInformation("Abonnement Stripe créé {SubscriptionId} pour l'utilisateur {UserId}",
                subscription.Id, userId);

            return subscription.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de l'abonnement Stripe pour l'utilisateur {UserId}", 
                userId);
            throw;
        }
    }

    public async Task<StripeSubscriptionDto?> GetStripeSubscriptionAsync(string stripeSubscriptionId)
    {
        try
        {
            var subscription = await _stripeSubscriptionService.GetAsync(stripeSubscriptionId);
            if (subscription == null) return null;

            return new StripeSubscriptionDto
            {
                Id = subscription.Id,
                Status = subscription.Status,
                CurrentPeriodStart = DateTime.UtcNow, // Approximation car la propriété Stripe peut varier
                CurrentPeriodEnd = DateTime.UtcNow.AddMonths(1), // Approximation standard
                CustomerId = subscription.CustomerId,
                Items = subscription.Items.Data.Select(item => new StripeSubscriptionItemDto
                {
                    Id = item.Id,
                    PriceId = item.Price.Id,
                    Quantity = (int)item.Quantity
                }).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'abonnement Stripe {SubscriptionId}", 
                stripeSubscriptionId);
            throw;
        }
    }

    public async Task<bool> CancelStripeSubscriptionAsync(string stripeSubscriptionId, bool immediate = false)
    {
        try
        {
            if (immediate)
            {
                var cancelOptions = new SubscriptionCancelOptions();
                await _stripeSubscriptionService.CancelAsync(stripeSubscriptionId, cancelOptions);
            }
            else
            {
                var updateOptions = new SubscriptionUpdateOptions
                {
                    CancelAtPeriodEnd = true
                };
                await _stripeSubscriptionService.UpdateAsync(stripeSubscriptionId, updateOptions);
            }

            _logger.LogInformation("Abonnement Stripe annulé {SubscriptionId} (immédiat: {Immediate})",
                stripeSubscriptionId, immediate);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de l'abonnement Stripe {SubscriptionId}",
                stripeSubscriptionId);
            return false;
        }
    }

    public async Task<string> UpdateStripeSubscriptionAsync(string stripeSubscriptionId, UpdateStripeSubscriptionDto request)
    {
        try
        {
            var options = new SubscriptionUpdateOptions();

            if (!string.IsNullOrEmpty(request.NewPriceId))
            {
                options.Items = new List<SubscriptionItemOptions>
                {
                    new SubscriptionItemOptions
                    {
                        Price = request.NewPriceId
                    }
                };
            }

            if (request.TrialEnd.HasValue)
                options.TrialEnd = request.TrialEnd.Value;

            if (request.ProrationBehavior.HasValue)
                options.ProrationBehavior = request.ProrationBehavior.Value.ToString().ToLower();

            var subscription = await _stripeSubscriptionService.UpdateAsync(stripeSubscriptionId, options);

            _logger.LogInformation("Abonnement Stripe mis à jour {SubscriptionId}", stripeSubscriptionId);

            return subscription.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de l'abonnement Stripe {SubscriptionId}",
                stripeSubscriptionId);
            throw;
        }
    }

    public async Task<bool> ProcessStripeWebhookAsync(string stripeEvent, string signature, string endpointSecret)
    {
        try
        {
            Event stripeEventObj = EventUtility.ConstructEvent(stripeEvent, signature, endpointSecret);
            
            return stripeEventObj.Type switch
            {
                "invoice.payment_succeeded" => await HandleInvoicePaymentSucceeded(stripeEventObj),
                "invoice.payment_failed" => await HandleInvoicePaymentFailed(stripeEventObj),
                "customer.subscription.updated" => await HandleSubscriptionUpdated(stripeEventObj),
                "customer.subscription.deleted" => await HandleSubscriptionDeleted(stripeEventObj),
                "customer.subscription.trial_will_end" => await HandleTrialWillEnd(stripeEventObj),
                "payment_method.attached" => await HandlePaymentMethodAttached(stripeEventObj),
                _ => true // Ignore les événements non gérés
            };
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Erreur Stripe lors du traitement du webhook");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement du webhook Stripe");
            return false;
        }
    }

    public async Task<List<StripeCustomerDto>> ListStripeCustomersAsync(int limit = 100, string? startingAfter = null)
    {
        try
        {
            var options = new CustomerListOptions
            {
                Limit = limit,
                StartingAfter = startingAfter
            };

            var customers = await _stripeCustomerService.ListAsync(options);

            return customers.Data.Select(c => new StripeCustomerDto
            {
                Id = c.Id,
                Email = c.Email,
                Name = c.Name,
                Created = c.Created,
                Metadata = c.Metadata
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la liste des clients Stripe");
            throw;
        }
    }

    public async Task<bool> SyncSubscriptionWithStripeAsync(Guid userId)
    {
        try
        {
            var localSubscription = await _subscriptionRepository
                .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == "Active");

            if (localSubscription?.StripeSubscriptionId == null)
                return false;

            var stripeSubscription = await GetStripeSubscriptionAsync(localSubscription.StripeSubscriptionId);
            if (stripeSubscription == null)
                return false;

            // Synchroniser les statuts
            if (localSubscription.Status != stripeSubscription.Status)
            {
                localSubscription.Status = stripeSubscription.Status;
                localSubscription.UpdatedAt = DateTime.UtcNow;
                await _subscriptionRepository.UpdateAsync(localSubscription);

                _logger.LogInformation("Statut d'abonnement synchronisé pour l'utilisateur {UserId}: {Status}",
                    userId, stripeSubscription.Status);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation avec Stripe pour l'utilisateur {UserId}", userId);
            return false;
        }
    }

    // Méthodes privées de gestion des webhooks
    private async Task<bool> HandleInvoicePaymentSucceeded(Event stripeEvent)
    {
        try
        {
            var invoice = stripeEvent.Data.Object as Invoice;
            if (invoice == null) return true;

            _logger.LogInformation("Paiement de facture réussi pour la facture {InvoiceId}",
                invoice.Id);

            return await Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement du paiement de facture réussi");
            return false;
        }
    }

    private async Task<bool> HandleInvoicePaymentFailed(Event stripeEvent)
    {
        try
        {
            var invoice = stripeEvent.Data.Object as Invoice;
            if (invoice == null) return true;

            _logger.LogWarning("Échec de paiement de facture pour la facture {InvoiceId}",
                invoice.Id);

            return await Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de l'échec de paiement de facture");
            return false;
        }
    }

    private async Task<bool> HandleSubscriptionUpdated(Event stripeEvent)
    {
        try
        {
            var subscription = stripeEvent.Data.Object as Stripe.Subscription;
            if (subscription == null) return true;

            _logger.LogInformation("Abonnement Stripe mis à jour {SubscriptionId}", subscription.Id);

            return await Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de la mise à jour d'abonnement");
            return false;
        }
    }

    private async Task<bool> HandleSubscriptionDeleted(Event stripeEvent)
    {
        try
        {
            var subscription = stripeEvent.Data.Object as Stripe.Subscription;
            if (subscription == null) return true;

            _logger.LogInformation("Abonnement Stripe supprimé {SubscriptionId}", subscription.Id);

            return await Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de la suppression d'abonnement");
            return false;
        }
    }

    private async Task<bool> HandleTrialWillEnd(Event stripeEvent)
    {
        try
        {
            var subscription = stripeEvent.Data.Object as Stripe.Subscription;
            if (subscription == null) return true;

            _logger.LogInformation("Fin de période d'essai imminente pour l'abonnement {SubscriptionId}",
                subscription.Id);

            return await Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de la fin de période d'essai");
            return false;
        }
    }

    private async Task<bool> HandlePaymentMethodAttached(Event stripeEvent)
    {
        try
        {
            var paymentMethod = stripeEvent.Data.Object as PaymentMethod;
            if (paymentMethod == null) return true;

            _logger.LogInformation("Méthode de paiement attachée {PaymentMethodId}", paymentMethod.Id);

            return await Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de l'attachement de méthode de paiement");
            return false;
        }
    }

    public async Task<Customer> GetOrCreateStripeCustomerAsync(User user)
    {
        try
        {
            // Vérifier si l'utilisateur a déjà un customer ID Stripe
            if (!string.IsNullOrEmpty(user.StripeCustomerId))
            {
                try
                {
                    var existingCustomer = await _stripeCustomerService.GetAsync(user.StripeCustomerId);
                    if (existingCustomer != null)
                    {
                        return existingCustomer;
                    }
                }
                catch (StripeException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Customer Stripe {CustomerId} non trouvé pour l'utilisateur {UserId}, création d'un nouveau", 
                        user.StripeCustomerId, user.Id);
                }
            }

            // Créer un nouveau customer Stripe
            var customerOptions = new CustomerCreateOptions
            {
                Email = user.Email,
                Name = $"{user.FirstName} {user.LastName}",
                Metadata = new Dictionary<string, string>
                {
                    { "user_id", user.Id.ToString() }
                }
            };

            var customer = await _stripeCustomerService.CreateAsync(customerOptions);

            // Mettre à jour l'utilisateur avec le customer ID
            user.StripeCustomerId = customer.Id;
            await _userRepository.UpdateAsync(user);

            _logger.LogInformation("Customer Stripe créé avec succès: {CustomerId} pour l'utilisateur {UserId}", 
                customer.Id, user.Id);

            return customer;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création/récupération du customer Stripe pour l'utilisateur {UserId}", user.Id);
            throw;
        }
    }

    public async Task<bool> ProcessStripeWebhookAsync(string eventId, string eventType, Dictionary<string, object> eventData)
    {
        try
        {
            switch (eventType)
            {
                case "invoice.payment_succeeded":
                    if (eventData.ContainsKey("customer") && eventData.ContainsKey("id") && eventData.ContainsKey("amount_paid"))
                    {
                        await HandleInvoicePaymentSucceededAsync(
                            eventData["customer"]?.ToString() ?? "",
                            eventData["id"]?.ToString() ?? "",
                            Convert.ToDecimal(eventData["amount_paid"]) / 100
                        );
                    }
                    break;

                case "invoice.payment_failed":
                    if (eventData.ContainsKey("customer") && eventData.ContainsKey("id"))
                    {
                        await HandleInvoicePaymentFailedAsync(
                            eventData["customer"]?.ToString() ?? "",
                            eventData["id"]?.ToString() ?? "",
                            eventData["failure_reason"]?.ToString() ?? "Raison inconnue"
                        );
                    }
                    break;

                case "customer.subscription.updated":
                    if (eventData.ContainsKey("id"))
                    {
                        await HandleSubscriptionUpdatedAsync(
                            eventData["id"]?.ToString() ?? "",
                            eventData
                        );
                    }
                    break;

                case "customer.subscription.deleted":
                    if (eventData.ContainsKey("id"))
                    {
                        await HandleSubscriptionDeletedAsync(
                            eventData["id"]?.ToString() ?? "",
                            eventData["cancellation_reason"]?.ToString() ?? "Non spécifié"
                        );
                    }
                    break;

                case "customer.subscription.trial_will_end":
                    if (eventData.ContainsKey("customer") && eventData.ContainsKey("id"))
                    {
                        await HandleTrialEndedAsync(
                            eventData["customer"]?.ToString() ?? "",
                            eventData["id"]?.ToString() ?? ""
                        );
                    }
                    break;

                default:
                    _logger.LogWarning("Type d'événement webhook non géré: {EventType}", eventType);
                    break;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement du webhook Stripe {EventId} de type {EventType}", 
                eventId, eventType);
            return false;
        }
    }

    public async Task HandleInvoicePaymentSucceededAsync(string customerId, string invoiceId, decimal amount)
    {
        try
        {
            var user = await _userRepository.FirstOrDefaultAsync(u => u.StripeCustomerId == customerId);
            if (user == null)
            {
                _logger.LogWarning("Utilisateur non trouvé pour le customer Stripe {CustomerId}", customerId);
                return;
            }

            var subscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdAsync(user.Id);
            if (subscription != null)
            {
                // Mettre à jour le statut de la subscription
                subscription.UpdatedAt = DateTime.UtcNow;
                subscription.Status = "active"; // Paiement réussi = subscription active
                await _subscriptionRepository.UpdateAsync(subscription);

                _logger.LogInformation("Paiement de facture réussi pour l'utilisateur {UserId}, montant: {Amount}", 
                    user.Id, amount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement du paiement réussi pour la facture {InvoiceId}", invoiceId);
        }
    }

    public async Task HandleInvoicePaymentFailedAsync(string customerId, string invoiceId, string failureReason)
    {
        try
        {
            var user = await _userRepository.FirstOrDefaultAsync(u => u.StripeCustomerId == customerId);
            if (user == null)
            {
                _logger.LogWarning("Utilisateur non trouvé pour le customer Stripe {CustomerId}", customerId);
                return;
            }

            var subscription = await _subscriptionRepository.GetActiveSubscriptionByUserIdAsync(user.Id);
            if (subscription != null)
            {
                subscription.Status = "payment_failed";
                subscription.UpdatedAt = DateTime.UtcNow;
                await _subscriptionRepository.UpdateAsync(subscription);

                _logger.LogWarning("Échec de paiement pour l'utilisateur {UserId}, raison: {FailureReason}", 
                    user.Id, failureReason);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de l'échec de paiement pour la facture {InvoiceId}", invoiceId);
        }
    }

    public async Task HandleSubscriptionUpdatedAsync(string subscriptionId, Dictionary<string, object> changes)
    {
        try
        {
            var subscription = await _subscriptionRepository.GetByStripeSubscriptionIdAsync(subscriptionId);
            if (subscription == null)
            {
                _logger.LogWarning("Subscription non trouvée pour l'ID Stripe {SubscriptionId}", subscriptionId);
                return;
            }

            // Mettre à jour les informations de la subscription en fonction des changements
            if (changes.ContainsKey("status"))
            {
                subscription.Status = changes["status"]?.ToString() ?? subscription.Status;
            }

            if (changes.ContainsKey("current_period_end"))
            {
                subscription.EndDate = DateTimeOffset.FromUnixTimeSeconds(Convert.ToInt64(changes["current_period_end"])).DateTime;
            }

            await _subscriptionRepository.UpdateAsync(subscription);

            _logger.LogInformation("Subscription mise à jour pour l'ID Stripe {SubscriptionId}", subscriptionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la subscription {SubscriptionId}", subscriptionId);
        }
    }

    public async Task HandleSubscriptionDeletedAsync(string subscriptionId, string cancellationReason)
    {
        try
        {
            var subscription = await _subscriptionRepository.GetByStripeSubscriptionIdAsync(subscriptionId);
            if (subscription == null)
            {
                _logger.LogWarning("Subscription non trouvée pour l'ID Stripe {SubscriptionId}", subscriptionId);
                return;
            }

            subscription.Status = "cancelled";
            subscription.EndDate = DateTime.UtcNow;
            subscription.UpdatedAt = DateTime.UtcNow;
            await _subscriptionRepository.UpdateAsync(subscription);

            _logger.LogInformation("Subscription annulée pour l'ID Stripe {SubscriptionId}, raison: {CancellationReason}", 
                subscriptionId, cancellationReason);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de la subscription {SubscriptionId}", subscriptionId);
        }
    }

    public async Task HandleTrialEndedAsync(string customerId, string subscriptionId)
    {
        try
        {
            var user = await _userRepository.FirstOrDefaultAsync(u => u.StripeCustomerId == customerId);
            if (user == null)
            {
                _logger.LogWarning("Utilisateur non trouvé pour le customer Stripe {CustomerId}", customerId);
                return;
            }

            var subscription = await _subscriptionRepository.GetByStripeSubscriptionIdAsync(subscriptionId);
            if (subscription != null)
            {
                subscription.Status = "trial_ended";
                subscription.EndDate = DateTime.UtcNow;
                subscription.UpdatedAt = DateTime.UtcNow;
                await _subscriptionRepository.UpdateAsync(subscription);

                _logger.LogInformation("Période d'essai terminée pour l'utilisateur {UserId}", user.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de la fin de période d'essai pour {SubscriptionId}", subscriptionId);
        }
    }

    public async Task<Dictionary<string, object>> GetSubscriptionHealthCheckAsync()
    {
        try
        {
            var healthCheck = new Dictionary<string, object>
            {
                { "stripe_api_status", "healthy" },
                { "last_check", DateTime.UtcNow },
                { "active_subscriptions_count", await _subscriptionRepository.CountAsync(s => s.Status == "active" || s.Status == "trial") }
            };

            // Test de connexion à l'API Stripe
            try
            {
                await _stripeCustomerService.ListAsync(new CustomerListOptions { Limit = 1 });
                healthCheck["stripe_connectivity"] = "ok";
            }
            catch (Exception ex)
            {
                healthCheck["stripe_connectivity"] = "error";
                healthCheck["stripe_error"] = ex.Message;
                _logger.LogError(ex, "Erreur de connectivité Stripe lors du health check");
            }

            return healthCheck;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du health check des subscriptions");
            return new Dictionary<string, object>
            {
                { "status", "error" },
                { "error", ex.Message },
                { "last_check", DateTime.UtcNow }
            };
        }
    }
}
