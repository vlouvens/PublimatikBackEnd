using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Subscription
{
    /// <summary>
    /// Service de gestion des plans et fonctionnalités (SRP)
    /// </summary>
    public class PlanManagementService : IPlanManagementService
    {
        private readonly ISubscriptionPlanRepository _planRepository;
        private readonly IFeatureRepository _featureRepository;
        private readonly ISubscriptionRepository _subscriptionRepository;
        private readonly ILogger<PlanManagementService> _logger;

        public PlanManagementService(
            ISubscriptionPlanRepository planRepository,
            IFeatureRepository featureRepository,
            ISubscriptionRepository subscriptionRepository,
            ILogger<PlanManagementService> logger)
        {
            _planRepository = planRepository ?? throw new ArgumentNullException(nameof(planRepository));
            _featureRepository = featureRepository ?? throw new ArgumentNullException(nameof(featureRepository));
            _subscriptionRepository = subscriptionRepository ?? throw new ArgumentNullException(nameof(subscriptionRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<List<SubscriptionPlanDto>> GetAvailablePlansAsync()
        {
            try
            {
                var plans = await _planRepository.GetActiveAsync();

                var planDtos = new List<SubscriptionPlanDto>();

                foreach (var plan in plans)
                {
                    var features = await _featureRepository.GetByPlanIdAsync(plan.Id);

                    planDtos.Add(new SubscriptionPlanDto
                    {
                        Id = plan.Id,
                        Name = plan.Name,
                        Description = plan.Description,
                        Price = plan.Price,
                        Currency = plan.Currency,
                        BillingInterval = plan.BillingInterval,
                        TrialDays = plan.TrialDays,
                        //Features = features.Select(f => f.Name).ToList(),
                        Limits = features.Where(f => f.LimitValue.HasValue)
                                       .ToDictionary(f => f.Name, f => f.LimitValue!.Value),
                        IsPopular = plan.IsPopular,
                        SortOrder = plan.SortOrder,
                        StripePriceId = plan.StripePriceId,
                        IsActive = plan.IsActive
                    });
                }

                return planDtos.OrderBy(p => p.SortOrder).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des plans disponibles");
                throw;
            }
        }

        public async Task<SubscriptionPlanDetailsDto?> GetPlanDetailsAsync(Guid planId)
        {
            try
            {
                var plan = await _planRepository.GetByIdAsync(planId);
                if (plan == null)
                    return null;

                var features = await _featureRepository.GetByPlanIdAsync(plan.Id);

                return new SubscriptionPlanDetailsDto
                {
                    StripeProductId = plan.StripeProductId ?? plan.Id.ToString(),
                    StripePriceId = plan.StripePriceId ?? plan.Id.ToString(),
                    Name = plan.Name,
                    Description = plan.Description,
                    Amount = plan.Price,
                    Currency = plan.Currency,
                    Interval = plan.BillingInterval ?? "month",
                    TrialPeriodDays = plan.TrialDays ?? 0,
                    Features = features.Select(f => new FeatureDto
                    {
                        Name = f.Name ?? "",
                        Description = f.Description ?? "",
                        Category = f.FeatureType ?? "",
                        Limit = f.LimitValue,
                        IsEnabled = f.IsEnabled,
                        IsUnlimited = f.LimitValue == null,
                        DisplayOrder = f.DisplayOrder
                    }).ToList(),
                    AdditionalData = new Dictionary<string, object>
                    {
                        ["is_popular"] = plan.IsPopular,
                        ["sort_order"] = plan.SortOrder,
                        ["stripe_price_id"] = plan.StripePriceId ?? ""
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des détails du plan {PlanId}", planId);
                throw;
            }
        }

        public async Task<List<FeatureDto>> GetPlanFeaturesAsync(Guid planId)
        {
            try
            {
                var features = await _featureRepository.GetByPlanIdAsync(planId);

                return features.Select(f => new FeatureDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    Description = f.Description,
                    FeatureType = f.FeatureType,
                    LimitValue = f.LimitValue,
                    IsEnabled = f.IsEnabled,
                    DisplayOrder = f.DisplayOrder
                }).OrderBy(f => f.DisplayOrder).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des fonctionnalités du plan {PlanId}", planId);
                throw;
            }
        }

        public async Task<bool> HasFeatureAsync(Guid userId, string featureName)
        {
            try
            {
                var subscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && 
                        (s.Status == "Active" || s.Status == "Trial"));

                if (subscription == null)
                    return false;

                var feature = await _featureRepository
                    .GetByPlanAndFeatureNameAsync(subscription.Id, featureName);

                return feature != null && feature.IsEnabled;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la vérification de la fonctionnalité {FeatureName} pour l'utilisateur {UserId}",
                    featureName, userId);
                return false;
            }
        }

        public async Task<int?> GetFeatureLimitAsync(Guid userId, string featureName)
        {
            try
            {
                var subscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && 
                        (s.Status == "Active" || s.Status == "Trial"));

                if (subscription == null)
                    return null;

                var feature = await _featureRepository
                    .GetByPlanAndFeatureNameAsync(subscription.Id, featureName);

                return feature?.LimitValue;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la limite de la fonctionnalité {FeatureName} pour l'utilisateur {UserId}",
                    featureName, userId);
                return null;
            }
        }

        public async Task<PlanComparisonDto> ComparePlansAsync(List<Guid> planIds)
        {
            try
            {
                var plans = new List<SubscriptionPlanDetailsDto>();
                var allFeatures = new HashSet<string>();

                foreach (var planId in planIds)
                {
                    var plan = await GetPlanDetailsAsync(planId);
                    if (plan != null)
                    {
                        plans.Add(plan);
                        foreach (var feature in plan.Features)
                        {
                            allFeatures.Add(feature.Name);
                        }
                    }
                }

                var comparison = new PlanComparisonDto
                {
                    Plans = plans.Select(p => new SubscriptionPlanDetailsDto
                    {
                        Id = Guid.Parse(p.StripeProductId),
                        Code = p.StripeProductId,
                        Name = p.Name ?? "",
                        Description = p.Description,
                        Price = p.Amount,
                        Currency = p.Currency,
                        BillingCycle = 1,
                        TrialDays = p.TrialPeriodDays,
                        IsActive = p.IsActive,
                        Features = p.Features,
                        CreatedAt = DateTime.UtcNow
                    }).ToList(),
                    AllFeatures = allFeatures.ToList(),
                    FeatureMatrix = new Dictionary<string, Dictionary<string, FeatureAvailabilityDto>>()
                };

                // Construire la matrice de comparaison des fonctionnalités
                foreach (var feature in allFeatures)
                {
                    comparison.FeatureMatrix[feature] = new Dictionary<string, FeatureAvailabilityDto>();
                    foreach (var plan in plans)
                    {
                        var planFeature = plan.Features.FirstOrDefault(f => f.Name == feature);
                        comparison.FeatureMatrix[feature][plan.Name ?? ""] = new FeatureAvailabilityDto
                        {
                            IsAvailable = planFeature != null,
                            Limit = planFeature?.Limit,
                            IsUnlimited = planFeature?.IsUnlimited ?? false,
                            Description = planFeature?.Description ?? ""
                        };
                    }
                }

                return comparison;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la comparaison des plans {PlanIds}", string.Join(", ", planIds));
                throw;
            }
        }

        public async Task<List<string>> GetUserAvailableUpgradesAsync(Guid userId)
        {
            try
            {
                var currentSubscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && 
                        (s.Status == "Active" || s.Status == "Trial"));

                if (currentSubscription == null)
                {
                    // Si pas d'abonnement, tous les plans sont disponibles
                    var allPlans = await GetAvailablePlansAsync();
                    return allPlans.Select(p => p.Id.ToString()).ToList();
                }

                var currentPlan = await _planRepository.GetByIdAsync(currentSubscription.Id);
                if (currentPlan == null)
                    return new List<string>();

                var availablePlans = await GetAvailablePlansAsync();
            
                // Retourner les plans avec un prix supérieur (upgrade)
                return availablePlans
                    .Where(p => p.Price > currentPlan.Price)
                    .Select(p => p.Id.ToString())
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des upgrades disponibles pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<List<string>> GetUserAvailableDowngradesAsync(Guid userId)
        {
            try
            {
                var currentSubscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && 
                        (s.Status == "Active" || s.Status == "Trial"));

                if (currentSubscription == null)
                    return new List<string>();

                var currentPlan = await _planRepository.GetByIdAsync(currentSubscription.Id);
                if (currentPlan == null)
                    return new List<string>();

                var availablePlans = await GetAvailablePlansAsync();
            
                // Retourner les plans avec un prix inférieur (downgrade)
                return availablePlans
                    .Where(p => p.Price < currentPlan.Price)
                    .Select(p => p.Id.ToString())
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des downgrades disponibles pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<decimal> CalculateProratedAmountAsync(Guid userId, Guid newPlanId, DateTime changeDate)
        {
            try
            {
                var currentSubscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == "Active");

                if (currentSubscription == null)
                    return 0;

                var currentPlan = await _planRepository.GetByIdAsync(currentSubscription.Id);
                var newPlan = await _planRepository.GetByIdAsync(newPlanId);

                if (currentPlan == null || newPlan == null)
                    return 0;

                var currentPeriodStart = currentSubscription.StartDate;
                var currentPeriodEnd = currentSubscription.EndDate ?? DateTime.UtcNow.AddMonths(1);
            
                var totalDays = (currentPeriodEnd - currentPeriodStart).TotalDays;
                var remainingDays = (currentPeriodEnd - changeDate).TotalDays;
            
                if (remainingDays <= 0)
                    return newPlan.Price;

                // Calculer le remboursement proportionnel du plan actuel
                var currentPlanRefund = (decimal)(remainingDays / totalDays) * currentPlan.Price;
            
                // Calculer le coût proportionnel du nouveau plan
                var newPlanCost = (decimal)(remainingDays / totalDays) * newPlan.Price;
            
                // Montant à payer = nouveau coût - remboursement
                var proratedAmount = newPlanCost - currentPlanRefund;

                return Math.Max(0, Math.Round(proratedAmount, 2));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du calcul du montant proratisé pour l'utilisateur {UserId}", userId);
                return 0;
            }
        }

        public async Task<bool> ValidatePlanChangeAsync(Guid userId, Guid newPlanId)
        {
            try
            {
                var newPlan = await _planRepository.GetByIdAsync(newPlanId);
                if (newPlan == null || !newPlan.IsActive)
                    return false;

                var currentSubscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && 
                        (s.Status == "Active" || s.Status == "Trial"));

                // Si pas d'abonnement actuel, le changement est valide
                if (currentSubscription == null)
                    return true;

                // Empêcher le changement vers le même plan
                if (currentSubscription.Id == newPlanId)
                    return false;

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la validation du changement de plan pour l'utilisateur {UserId}", userId);
                return false;
            }
        }

        public async Task<SubscriptionPlanDetailsDto?> GetPlanAsync(Guid planId)
        {
            return await GetPlanDetailsAsync(planId);
        }

        public async Task<SubscriptionPlanDetailsDto> CreateCustomPlanAsync(SubscriptionPlanDetailsDto planDetails)
        {
            try
            {
                var newPlan = new Domain.Entities.SubscriptionPlan
                {
                    Id = Guid.NewGuid(),
                    Name = planDetails.Name ?? "Custom Plan",
                    Description = planDetails.Description,
                    Price = planDetails.Amount,
                    Currency = planDetails.Currency,
                    BillingInterval = planDetails.Interval,
                    TrialDays = planDetails.TrialPeriodDays,
                    IsActive = true,
                    IsDefault = false,
                    SortOrder = 999, // Plans personnalisés en fin de liste
                    StripeProductId = planDetails.StripeProductId,
                    StripePriceId = planDetails.StripePriceId,
                    CreatedAt = DateTime.UtcNow
                };

                await _planRepository.AddAsync(newPlan);

                return new SubscriptionPlanDetailsDto
                {
                    StripeProductId = newPlan.StripeProductId ?? newPlan.Id.ToString(),
                    StripePriceId = newPlan.StripePriceId ?? newPlan.Id.ToString(),
                    Name = newPlan.Name,
                    Description = newPlan.Description,
                    Amount = newPlan.Price,
                    Currency = newPlan.Currency,
                    Interval = newPlan.BillingInterval ?? "month",
                    TrialPeriodDays = newPlan.TrialDays ?? 0,
                    Features = planDetails.Features ?? new List<FeatureDto>(),
                    AdditionalData = planDetails.AdditionalData ?? new Dictionary<string, object>()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du plan personnalisé");
                throw;
            }
        }

        public async Task<List<SubscriptionUsageDto>> GetFeatureUsageAsync(Guid userId)
        {
            try
            {
                var subscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && 
                        (s.Status == "Active" || s.Status == "Trial"));

                if (subscription == null)
                    return new List<SubscriptionUsageDto>();

                var features = await _featureRepository.GetByPlanIdAsync(subscription.Id);
                var usages = new List<SubscriptionUsageDto>();

                foreach (var feature in features)
                {
                    // TODO: Implémenter la récupération de l'usage réel depuis une table de tracking
                    usages.Add(new SubscriptionUsageDto
                    {
                        UserId = userId,
                        SubscriptionId = subscription.Id,
                        PlanCode = subscription.Plan ?? "",
                        PostsUsed = 0, // À remplacer par la valeur réelle
                        PostsLimit = feature.LimitValue ?? 0,
                        AccountsUsed = 0,
                        AccountsLimit = feature.LimitValue ?? 0,
                        BillingPeriodStart = DateTime.UtcNow.AddDays(-30),
                        BillingPeriodEnd = subscription.EndDate ?? DateTime.UtcNow.AddMonths(1),
                        LastResetDate = DateTime.UtcNow.AddDays(-30),
                        FeatureUsage = new Dictionary<string, int> { [feature.Name ?? ""] = 0 }
                    });
                }

                return usages;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de l'usage des fonctionnalités pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task UpdateFeatureUsageAsync(Guid userId, string featureName, int increment = 1)
        {
            try
            {
                // TODO: Implémenter la mise à jour de l'usage dans une table de tracking
                _logger.LogInformation("Mise à jour de l'usage de la fonctionnalité {FeatureName} pour l'utilisateur {UserId} (+{Increment})",
                    featureName, userId, increment);
            
                await Task.CompletedTask; // Placeholder
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour de l'usage de la fonctionnalité {FeatureName} pour l'utilisateur {UserId}",
                    featureName, userId);
                throw;
            }
        }

        public async Task<bool> CanUseFeatureAsync(Guid userId, string featureName)
        {
            try
            {
                var hasFeature = await HasFeatureAsync(userId, featureName);
                if (!hasFeature)
                    return false;

                var limit = await GetFeatureLimitAsync(userId, featureName);
                if (limit == null)
                    return true; // Pas de limite = usage illimité

                // TODO: Récupérer l'usage actuel depuis une table de tracking
                var currentUsage = 0; // Placeholder
            
                return currentUsage < limit.Value;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la vérification de la possibilité d'utiliser la fonctionnalité {FeatureName} pour l'utilisateur {UserId}",
                    featureName, userId);
                return false;
            }
        }

        public async Task<Dictionary<string, int>> GetPlanLimitsAsync(Guid userId)
        {
            try
            {
                var subscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && 
                        (s.Status == "Active" || s.Status == "Trial"));

                if (subscription == null)
                    return new Dictionary<string, int>();

                var features = await _featureRepository.GetByPlanIdAsync(subscription.Id);

                return features
                    .Where(f => f.LimitValue.HasValue)
                    .ToDictionary(f => f.Name, f => f.LimitValue!.Value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des limites du plan pour l'utilisateur {UserId}", userId);
                throw;
            }
        }
    }
}
