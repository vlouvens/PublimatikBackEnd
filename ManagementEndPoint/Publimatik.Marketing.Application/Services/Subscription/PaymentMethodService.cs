using Microsoft.Extensions.Logging;
using Stripe;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Subscription
{
    /// <summary>
    /// Service de gestion des méthodes de paiement (SRP)
    /// </summary>
    public class PaymentMethodService : IPaymentMethodService
    {
        private readonly Stripe.PaymentMethodService _stripePaymentMethodService;
        private readonly SetupIntentService _stripeSetupIntentService;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<PaymentMethodService> _logger;

        public PaymentMethodService(
            Stripe.PaymentMethodService stripePaymentMethodService,
            SetupIntentService stripeSetupIntentService,
            IUserRepository userRepository,
            ILogger<PaymentMethodService> logger)
        {
            _stripePaymentMethodService = stripePaymentMethodService ?? throw new ArgumentNullException(nameof(stripePaymentMethodService));
            _stripeSetupIntentService = stripeSetupIntentService ?? throw new ArgumentNullException(nameof(stripeSetupIntentService));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<List<PaymentMethodDto>> GetPaymentMethodsAsync(Guid userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user?.StripeCustomerId == null)
                {
                    _logger.LogWarning("Aucun client Stripe trouvé pour l'utilisateur {UserId}", userId);
                    return new List<PaymentMethodDto>();
                }

                var options = new PaymentMethodListOptions
                {
                    Customer = user.StripeCustomerId,
                    Type = "card"
                };

                var paymentMethods = await _stripePaymentMethodService.ListAsync(options);

                return paymentMethods.Data.Select(pm => new PaymentMethodDto
                {
                    Id = pm.Id,
                    Type = pm.Type,
                    Card = pm.Card != null ? new CardDetailsDto
                    {
                        Last4 = pm.Card.Last4,
                        Brand = pm.Card.Brand,
                        ExpMonth = (int)pm.Card.ExpMonth,
                        ExpYear = (int)pm.Card.ExpYear,
                        Country = pm.Card.Country
                    } : null,
                    IsDefault = pm.Metadata.ContainsKey("is_default") && pm.Metadata["is_default"] == "true",
                    CreatedAt = pm.Created
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des méthodes de paiement pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<PaymentMethodOperationResponse> AddPaymentMethodAsync(Guid userId, AddPaymentMethodRequest request)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user?.StripeCustomerId == null)
                    return new PaymentMethodOperationResponse(false, "Client Stripe non trouvé");

                var attachOptions = new PaymentMethodAttachOptions
                {
                    Customer = user.StripeCustomerId
                };

                var paymentMethod = await _stripePaymentMethodService.AttachAsync(request.PaymentMethodId, attachOptions);

                // Marquer comme méthode par défaut si demandé
                if (request.SetAsDefault)
                {
                    await SetDefaultPaymentMethodAsync(userId, request.PaymentMethodId);
                }

                _logger.LogInformation("Méthode de paiement {PaymentMethodId} ajoutée pour l'utilisateur {UserId}",
                    request.PaymentMethodId, userId);

                return new PaymentMethodOperationResponse(true, "Méthode de paiement ajoutée avec succès");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'ajout de la méthode de paiement pour l'utilisateur {UserId}", userId);
                return new PaymentMethodOperationResponse(false, $"Erreur: {ex.Message}");
            }
        }

        public async Task<PaymentMethodOperationResponse> RemovePaymentMethodAsync(Guid userId, string paymentMethodId)
        {
            try
            {
                await _stripePaymentMethodService.DetachAsync(paymentMethodId);

                _logger.LogInformation("Méthode de paiement {PaymentMethodId} supprimée pour l'utilisateur {UserId}",
                    paymentMethodId, userId);

                return new PaymentMethodOperationResponse(true, "Méthode de paiement supprimée avec succès");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression de la méthode de paiement {PaymentMethodId} pour l'utilisateur {UserId}",
                    paymentMethodId, userId);
                return new PaymentMethodOperationResponse(false, $"Erreur: {ex.Message}");
            }
        }

        public async Task<PaymentMethodOperationResponse> SetDefaultPaymentMethodAsync(Guid userId, string paymentMethodId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user?.StripeCustomerId == null)
                    return new PaymentMethodOperationResponse(false, "Client Stripe non trouvé");

                // Retirer le marquage "par défaut" des autres méthodes
                var existingMethods = await GetPaymentMethodsAsync(userId);
                foreach (var method in existingMethods.Where(m => m.IsDefault))
                {
                    var updateOptions = new PaymentMethodUpdateOptions
                    {
                        Metadata = new Dictionary<string, string>
                        {
                            ["is_default"] = "false"
                        }
                    };
                    await _stripePaymentMethodService.UpdateAsync(method.Id, updateOptions);
                }

                // Marquer la nouvelle méthode comme par défaut
                var setDefaultOptions = new PaymentMethodUpdateOptions
                {
                    Metadata = new Dictionary<string, string>
                    {
                        ["is_default"] = "true"
                    }
                };
                await _stripePaymentMethodService.UpdateAsync(paymentMethodId, setDefaultOptions);

                _logger.LogInformation("Méthode de paiement par défaut définie {PaymentMethodId} pour l'utilisateur {UserId}",
                    paymentMethodId, userId);

                return new PaymentMethodOperationResponse(true, "Méthode de paiement par défaut définie avec succès");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la définition de la méthode de paiement par défaut pour l'utilisateur {UserId}", userId);
                return new PaymentMethodOperationResponse(false, $"Erreur: {ex.Message}");
            }
        }

        public async Task<SetupIntentResponse> CreateSetupIntentAsync(Guid userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user?.StripeCustomerId == null)
                    return new SetupIntentResponse(false, "Client Stripe non trouvé");

                var options = new SetupIntentCreateOptions
                {
                    Customer = user.StripeCustomerId,
                    PaymentMethodTypes = new List<string> { "card" },
                    Usage = "off_session",
                    Metadata = new Dictionary<string, string>
                    {
                        ["user_id"] = userId.ToString()
                    }
                };

                var setupIntent = await _stripeSetupIntentService.CreateAsync(options);

                _logger.LogInformation("SetupIntent créé {SetupIntentId} pour l'utilisateur {UserId}",
                    setupIntent.Id, userId);

                return new SetupIntentResponse(true, "SetupIntent créé avec succès")
                {
                    SetupIntentId = setupIntent.Id,
                    ClientSecret = setupIntent.ClientSecret
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du SetupIntent pour l'utilisateur {UserId}", userId);
                return new SetupIntentResponse(false, $"Erreur: {ex.Message}");
            }
        }

        public async Task<PaymentMethodValidationResponse> ValidatePaymentMethodAsync(Guid userId, string paymentMethodId)
        {
            try
            {
                var paymentMethod = await _stripePaymentMethodService.GetAsync(paymentMethodId);
            
                var user = await _userRepository.GetByIdAsync(userId);
                if (user?.StripeCustomerId == null)
                    return new PaymentMethodValidationResponse(false, "Client Stripe non trouvé");

                var isValid = paymentMethod != null && 
                             paymentMethod.CustomerId == user.StripeCustomerId &&
                             paymentMethod.Type == "card";

                var validationDetails = new PaymentMethodValidationDto
                {
                    IsValid = isValid,
                    PaymentMethodId = paymentMethodId,
                    Type = paymentMethod?.Type,
                    Last4 = paymentMethod?.Card?.Last4,
                    ExpirationDate = paymentMethod?.Card != null ? 
                        new DateTime((int)paymentMethod.Card.ExpYear, (int)paymentMethod.Card.ExpMonth, 1) : null
                };

                return new PaymentMethodValidationResponse(isValid, isValid ? "Méthode de paiement valide" : "Méthode de paiement invalide")
                {
                    ValidationDetails = validationDetails
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la validation de la méthode de paiement {PaymentMethodId} pour l'utilisateur {UserId}",
                    paymentMethodId, userId);
            
                return new PaymentMethodValidationResponse(false, $"Erreur lors de la validation: {ex.Message}")
                {
                    ValidationDetails = new PaymentMethodValidationDto
                    {
                        IsValid = false,
                        PaymentMethodId = paymentMethodId,
                        Type = "unknown"
                    }
                };
            }
        }

        public async Task<PaymentMethodDto?> GetDefaultPaymentMethodAsync(Guid userId)
        {
            try
            {
                var paymentMethods = await GetPaymentMethodsAsync(userId);
                return paymentMethods.FirstOrDefault(pm => pm.IsDefault);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la méthode de paiement par défaut pour l'utilisateur {UserId}", userId);
                throw;
            }
        }
    }
}
