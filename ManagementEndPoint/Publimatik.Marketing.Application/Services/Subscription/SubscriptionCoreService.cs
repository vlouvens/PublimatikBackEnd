using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using System.Runtime.CompilerServices;

namespace Publimatik.Marketing.Application.Services.Subscription
{
    /// <summary>
    /// Service principal de gestion des abonnements
    /// Principe de responsabilité unique (SRP)
    /// </summary>
    public sealed class SubscriptionCoreService : ISubscriptionCoreService
    {
        private readonly ISubscriptionRepository _subscriptionRepository;
        private readonly ISubscriptionHistoryRepository _subscriptionHistoryRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<SubscriptionCoreService> _logger;

        // Constantes pour éviter les allocations de chaînes répétées
        private const string StatusActive = "Active";
        private const string StatusTrial = "Trial";
        private const string StatusCancelling = "Cancelling";
        private const string StatusCancelled = "Cancelled";
        private const string ActionCreated = "created";
        private const string ActionCancelled = "cancelled";
        private const string ActionPlanChanged = "plan_changed";
        private const string PlanEnterprise = "Enterprise";
        private const string PlanFree = "Free";
        private const string DefaultCurrency = "USD";
        private const string DefaultStripeId = "local";
        private const string DefaultCustomerId = "customer";

        // Cache des statuts valides pour l'optimisation
        private static readonly HashSet<string> ActiveStatuses = new() { StatusActive, StatusTrial };
        private static readonly HashSet<string> ActiveOrCancellingStatuses = new() { StatusActive, StatusTrial, StatusCancelling };

        public SubscriptionCoreService(
            ISubscriptionRepository subscriptionRepository,
            ISubscriptionHistoryRepository subscriptionHistoryRepository,
            IUserRepository userRepository,
            ILogger<SubscriptionCoreService> logger)
        {
            _subscriptionRepository = subscriptionRepository ?? throw new ArgumentNullException(nameof(subscriptionRepository));
            _subscriptionHistoryRepository = subscriptionHistoryRepository ?? throw new ArgumentNullException(nameof(subscriptionHistoryRepository));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<SubscriptionDto> CreateSubscriptionAsync(Guid userId, CreateSubscriptionRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            try
            {
                var user = await _userRepository.GetByIdAsync(userId).ConfigureAwait(false);
                if (user is null)
                {
                    throw new KeyNotFoundException($"Utilisateur {userId} introuvable");
                }

                var now = DateTime.UtcNow;
                var subscription = new Domain.Entities.Subscription
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Plan = request.Plan ?? request.PlanId,
                    Status = StatusActive,
                    StartDate = now,
                    EndDate = now.AddMonths(1),
                    CreatedAt = now,
                    Amount = request.Amount,
                    Currency = request.Currency ?? DefaultCurrency,
                    StripeSubscriptionId = request.StripeSubscriptionId
                };

                await _subscriptionRepository.AddAsync(subscription).ConfigureAwait(false);

                // Enregistrer l'historique en parallèle avec la création
                var historyTask = _subscriptionHistoryRepository.LogSubscriptionChangeAsync(
                    subscription.Id,
                    ActionCreated,
                    null,
                    $"Plan: {request.Plan ?? request.PlanId}",
                    "Création d'abonnement",
                    userId.ToString()
                );

                _logger.LogInformation("Abonnement {SubscriptionId} créé pour l'utilisateur {UserId} avec le plan {Plan}",
                    subscription.Id, userId, request.Plan ?? request.PlanId);

                await historyTask.ConfigureAwait(false);

                return new SubscriptionDto
                {
                    Id = subscription.Id,
                    UserId = subscription.UserId,
                    PlanId = subscription.Id,
                    Plan = subscription.Plan,
                    Status = subscription.Status,
                    StartDate = subscription.StartDate,
                    EndDate = subscription.EndDate,
                    Amount = subscription.Amount ?? 0,
                    Currency = subscription.Currency,
                    CreatedAt = subscription.CreatedAt
                };
            }
            catch (Exception ex) when (ex is not KeyNotFoundException and not ArgumentNullException)
            {
                _logger.LogError(ex, "Erreur lors de la création de l'abonnement pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<SubscriptionStatusResponse> GetSubscriptionStatusAsync(Guid userId)
        {
            try
            {
                var currentSubscription = await GetSubscriptionAsync(userId).ConfigureAwait(false);
            
                var canUpgrade = currentSubscription?.Plan != PlanEnterprise;
                var canDowngrade = currentSubscription?.Plan != PlanFree;

                var statusDto = new SubscriptionStatusDto(
                    status: currentSubscription?.Status ?? "Inactive",
                    plan: currentSubscription?.Plan ?? PlanFree,
                    nextBillingDate: currentSubscription?.NextBillingDate,
                    amount: currentSubscription?.Amount ?? 0,
                    currency: currentSubscription?.Currency ?? DefaultCurrency,
                    isActive: currentSubscription != null && ActiveStatuses.Contains(currentSubscription.Status)
                );

                return new SubscriptionStatusResponse
                {
                    Success = true,
                    Status = statusDto.Status,
                    NextBillingDate = statusDto.NextBillingDate,
                    Amount = statusDto.Amount,
                    Currency = statusDto.Currency,
                    Message = "Statut récupéré avec succès"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du statut d'abonnement pour l'utilisateur {UserId}", userId);
                return new SubscriptionStatusResponse
                {
                    Success = false,
                    Message = "Erreur lors de la récupération du statut",
                    Status = "Error",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<bool> CancelSubscriptionAsync(Guid userId)
        {
            try
            {
                var subscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == StatusActive)
                    .ConfigureAwait(false);

                if (subscription is null)
                    return false;

                var now = DateTime.UtcNow;
                subscription.Status = StatusCancelled;
                subscription.EndDate = now;
                subscription.UpdatedAt = now;

                await _subscriptionRepository.UpdateAsync(subscription).ConfigureAwait(false);

                // Enregistrer l'historique de manière asynchrone
                var historyTask = _subscriptionHistoryRepository.LogSubscriptionChangeAsync(
                    subscription.Id,
                    ActionCancelled,
                    StatusActive,
                    StatusCancelled,
                    "Annulation par l'utilisateur",
                    userId.ToString()
                );

                _logger.LogInformation("Abonnement {SubscriptionId} annulé pour l'utilisateur {UserId}",
                    subscription.Id, userId);

                await historyTask.ConfigureAwait(false);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'annulation de l'abonnement pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<StripeSubscriptionDetailsDto> ChangePlanAsync(Guid userId, ChangePlanDto request)
        {
            ArgumentNullException.ThrowIfNull(request);

            try
            {
                var subscription = await GetActiveSubscriptionAsync(userId).ConfigureAwait(false);
                if (subscription is null)
                {
                    throw new InvalidOperationException("Aucun abonnement actif trouvé");
                }

                var oldPlan = subscription.Plan;
                var now = DateTime.UtcNow;
                subscription.Plan = request.NewPlan ?? request.NewPlanId.ToString();
                subscription.UpdatedAt = now;

                await _subscriptionRepository.UpdateAsync(subscription).ConfigureAwait(false);

                var historyTask = _subscriptionHistoryRepository.LogSubscriptionChangeAsync(
                    subscription.Id,
                    ActionPlanChanged,
                    oldPlan,
                    subscription.Plan,
                    request.Reason ?? "Changement de plan",
                    userId.ToString()
                );

                var result = CreateStripeSubscriptionDetailsDto(subscription);
            
                await historyTask.ConfigureAwait(false);

                return result;
            }
            catch (Exception ex) when (ex is not InvalidOperationException)
            {
                _logger.LogError(ex, "Erreur lors du changement de plan pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<StripeSubscriptionDetailsDto> ChangeBillingFrequencyAsync(Guid userId, ChangeBillingFrequencyDto request)
        {
            ArgumentNullException.ThrowIfNull(request);

            try
            {
                var subscription = await GetActiveSubscriptionAsync(userId).ConfigureAwait(false);
                if (subscription is null)
                {
                    throw new InvalidOperationException("Aucun abonnement actif trouvé");
                }

                subscription.UpdatedAt = DateTime.UtcNow;
                await _subscriptionRepository.UpdateAsync(subscription).ConfigureAwait(false);

                var historyTask = _subscriptionHistoryRepository.LogSubscriptionChangeAsync(
                    subscription.Id,
                    "billing_frequency_changed",
                    subscription.Plan,
                    subscription.Plan,
                    $"Billing frequency changed to {request.NewBillingInterval}",
                    userId.ToString()
                );

                var result = CreateStripeSubscriptionDetailsDto(subscription);
                await historyTask.ConfigureAwait(false);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du changement de fréquence de facturation pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<SubscriptionOperationResponse> CancelSubscriptionAsync(Guid userId, CancelSubscriptionDto request)
        {
            try
            {
                var success = await CancelSubscriptionAsync(userId).ConfigureAwait(false);
                return new SubscriptionOperationResponse(
                    success, 
                    success ? "Subscription cancelled successfully" : "Failed to cancel subscription"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'annulation d'abonnement pour l'utilisateur {UserId}", userId);
                return new SubscriptionOperationResponse(
                    false, 
                    "Error occurred while cancelling subscription", 
                    new List<string> { ex.Message }
                );
            }
        }

        public async Task<StripeSubscriptionDetailsDto> ReactivateSubscriptionAsync(Guid userId, string? reason = null)
        {
            try
            {
                var subscription = await GetActiveSubscriptionAsync(userId).ConfigureAwait(false);
                if (subscription is null)
                {
                    throw new InvalidOperationException("Aucun abonnement trouvé à réactiver");
                }

                subscription.Status = StatusActive;
                subscription.UpdatedAt = DateTime.UtcNow;
                await _subscriptionRepository.UpdateAsync(subscription).ConfigureAwait(false);

                var historyTask = _subscriptionHistoryRepository.LogSubscriptionChangeAsync(
                    subscription.Id,
                    "reactivated",
                    "cancelled",
                    StatusActive,
                    reason ?? "Subscription reactivation",
                    userId.ToString()
                );

                var result = CreateStripeSubscriptionDetailsDto(subscription);
                await historyTask.ConfigureAwait(false);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la réactivation d'abonnement pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<StripeSubscriptionDetailsDto?> GetStripeSubscriptionDetailsAsync(Guid userId)
        {
            try
            {
                var subscription = await GetActiveSubscriptionAsync(userId).ConfigureAwait(false);
                return subscription is null ? null : CreateStripeSubscriptionDetailsDto(subscription);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des détails d'abonnement Stripe pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<List<SubscriptionHistoryDto>> GetSubscriptionHistoryAsync(Guid userId)
        {
            try
            {
                var historyEntries = await _subscriptionHistoryRepository.GetByUserIdAsync(userId).ConfigureAwait(false);
            
                // Optimisation : utiliser une List avec capacité connue
                var historyList = historyEntries as IList<SubscriptionHistory> ?? historyEntries.ToList();
                var result = new List<SubscriptionHistoryDto>(historyList.Count);

                foreach (var h in historyList)
                {
                    result.Add(new SubscriptionHistoryDto
                    {
                        SubscriptionId = h.SubscriptionId,
                        PlanName = h.NewValue ?? "Unknown",
                        Status = "completed",
                        StartDate = h.Timestamp,
                        EndDate = null,
                        MonthlyAmount = h.AmountChanged ?? 0,
                        Currency = DefaultCurrency
                    });
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de l'historique pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        // Méthodes utilitaires privées
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private async Task<SubscriptionDto?> GetSubscriptionAsync(Guid userId)
        {
            var subscription = await _subscriptionRepository
                .FirstOrDefaultAsync(s => s.UserId == userId && ActiveStatuses.Contains(s.Status))
                .ConfigureAwait(false);

            if (subscription is null)
                return null;

            return new SubscriptionDto
            {
                Id = subscription.Id,
                UserId = subscription.UserId,
                PlanId = subscription.Id,
                Plan = subscription.Plan,
                Status = subscription.Status,
                StartDate = subscription.StartDate,
                EndDate = subscription.EndDate,
                Amount = subscription.Amount ?? 0,
                Currency = subscription.Currency,
                CreatedAt = subscription.CreatedAt,
                NextBillingDate = subscription.EndDate
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private async Task<Domain.Entities.Subscription?> GetActiveSubscriptionAsync(Guid userId)
        {
            return await _subscriptionRepository
                .FirstOrDefaultAsync(s => s.UserId == userId && ActiveOrCancellingStatuses.Contains(s.Status))
                .ConfigureAwait(false);
        }

        private static StripeSubscriptionDetailsDto CreateStripeSubscriptionDetailsDto(Domain.Entities.Subscription subscription)
        {
            var now = DateTime.UtcNow;
            return new StripeSubscriptionDetailsDto
            {
                StripeSubscriptionId = subscription.StripeSubscriptionId ?? DefaultStripeId,
                StripeCustomerId = subscription.StripeCustomerId ?? DefaultCustomerId,
                Status = subscription.Status,
                CreatedAt = subscription.CreatedAt,
                CurrentPeriodStart = subscription.StartDate,
                CurrentPeriodEnd = subscription.EndDate ?? now.AddMonths(1),
                Plan = new SubscriptionPlanDetailsDto
                {
                    Id = subscription.Id,
                    Code = subscription.Plan,
                    Name = subscription.Plan,
                    Description = $"Plan {subscription.Plan}",
                    Price = subscription.Amount ?? 0,
                    Currency = subscription.Currency ?? DefaultCurrency,
                    Interval = "month",
                    StripeProductId = DefaultStripeId,
                    StripePriceId = DefaultStripeId,
                    Features = new List<FeatureDto>(),
                    CreatedAt = subscription.CreatedAt
                },
                Billing = new BillingDetailsDto
                {
                    Amount = subscription.Amount ?? 0,
                    Currency = subscription.Currency ?? DefaultCurrency,
                    Interval = "month",
                    NextBillingDate = subscription.EndDate ?? now.AddMonths(1)
                }
            };
        }
    }
}
