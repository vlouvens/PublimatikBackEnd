using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Subscription;

/// <summary>
/// Service de gestion des périodes d'essai (SRP)
/// </summary>
public class TrialManagementService : ITrialManagementService
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITrialRepository _trialRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<TrialManagementService> _logger;
    private const int MAX_TRIAL_EXTENSION_DAYS = 30;
    private const int MAX_TRIAL_DURATION_DAYS = 90;

    public TrialManagementService(
        ISubscriptionRepository subscriptionRepository,
        ITrialRepository trialRepository,
        IUserRepository userRepository,
        IEmailService emailService,
        ILogger<TrialManagementService> logger)
    {
        _subscriptionRepository = subscriptionRepository ?? throw new ArgumentNullException(nameof(subscriptionRepository));
        _trialRepository = trialRepository ?? throw new ArgumentNullException(nameof(trialRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TrialOperationResponse> StartTrialAsync(Guid userId, Guid planId, int durationDays = 14)
    {
        // Validation des paramètres
        if (planId == Guid.Empty)
            return new TrialOperationResponse(false, "L'identifiant utilisateur est invalide");

        if (userId == Guid.Empty)
            return new TrialOperationResponse(false, "L'identifiant du plan est requis");
        
        if (durationDays <= 0 || durationDays > MAX_TRIAL_DURATION_DAYS)
            return new TrialOperationResponse(false, $"La durée doit être entre 1 et {MAX_TRIAL_DURATION_DAYS} jours");

        try
        {
            // Vérifier si l'utilisateur existe
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
                return new TrialOperationResponse(false, "Utilisateur introuvable");

            // Vérifier si l'utilisateur a déjà une période d'essai active
            var existingTrial = await _trialRepository.GetActiveTrialAsync(userId);
            if (existingTrial != null)
                return new TrialOperationResponse(false, "Une période d'essai est déjà active");

            // Vérifier si l'utilisateur a déjà utilisé une période d'essai pour ce plan
            var previousTrial = await _trialRepository.GetTrialByUserAndPlanAsync(userId, planId);
            if (previousTrial != null)
                return new TrialOperationResponse(false, "Période d'essai déjà utilisée pour ce plan");

            var startDate = DateTime.UtcNow;
            var endDate = startDate.AddDays(durationDays);

            // Utiliser une transaction pour garantir la cohérence
            using var transaction = await _subscriptionRepository.BeginTransactionAsync();
            try
            {
                var trial = new Domain.Entities.Trial
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    PlanId = planId,
                    StartDate = startDate,
                    EndDate = endDate,
                    Status = "Active",
                    DurationDays = durationDays,
                    CreatedAt = startDate
                };

                await _trialRepository.AddAsync(trial);

                // Créer un abonnement d'essai
                var trialSubscription = new Domain.Entities.Subscription
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    //Plan = planId,
                    Status = "Trial",
                    StartDate = startDate,
                    EndDate = endDate,
                    CreatedAt = startDate,
                    Amount = 0,
                    Currency = "USD"
                };

                await _subscriptionRepository.AddAsync(trialSubscription);
                await transaction.CommitAsync();

                _logger.LogInformation("Période d'essai démarrée pour l'utilisateur {UserId}, plan {PlanId}, durée {DurationDays} jours",
                    userId, planId, durationDays);

                return new TrialOperationResponse(true, "Période d'essai démarrée avec succès")
                {
                    //TrialDetails = new TrialDetailsDto
                    //{
                    //    Id = trial.Id,
                    //    UserId = userId,
                    //    PlanId = planId,
                    //    StartDate = startDate,
                    //    EndDate = endDate,
                    //    Status = "Active",
                    //    DurationDays = durationDays,
                    //    DaysRemaining = (int)(endDate - DateTime.UtcNow).TotalDays
                    //}
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du démarrage de la période d'essai pour l'utilisateur {UserId}", userId);
            return new TrialOperationResponse(false, "Erreur lors du démarrage de la période d'essai");
        }
    }

    public async Task<TrialStatusDto?> GetTrialStatusAsync(Guid userId)
    {
        if (userId == Guid.Empty)
            return null;

        try
        {
            var activeTrial = await _trialRepository.GetActiveTrialAsync(userId);
            if (activeTrial == null)
                return null;

            var now = DateTime.UtcNow;
            var daysRemaining = Math.Max(0, (int)(activeTrial.EndDate - now).TotalDays);
            var hoursRemaining = Math.Max(0, (int)(activeTrial.EndDate - now).TotalHours);

            return new TrialStatusDto
            {
                Id = activeTrial.Id,
                UserId = userId,
                PlanId = activeTrial.PlanId,
                StartDate = activeTrial.StartDate,
                EndDate = activeTrial.EndDate,
                Status = activeTrial.Status,
                DurationDays = activeTrial.DurationDays,
                DaysRemaining = daysRemaining,
                HoursRemaining = hoursRemaining,
                IsExpired = now >= activeTrial.EndDate,
                WillExpireSoon = daysRemaining <= 3
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du statut d'essai pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<TrialOperationResponse> ExtendTrialAsync(Guid userId, int additionalDays)
    {
        if (userId == Guid.Empty)
            return new TrialOperationResponse(false, "L'identifiant utilisateur est invalide");
            
        if (additionalDays <= 0 || additionalDays > MAX_TRIAL_EXTENSION_DAYS)
            return new TrialOperationResponse(false, $"Le nombre de jours supplémentaires doit être entre 1 et {MAX_TRIAL_EXTENSION_DAYS}");

        try
        {
            var activeTrial = await _trialRepository.GetActiveTrialAsync(userId);
            if (activeTrial == null)
                return new TrialOperationResponse(false, "Aucune période d'essai active trouvée");

            // Vérifier que la durée totale ne dépasse pas la limite
            if (activeTrial.DurationDays + additionalDays > MAX_TRIAL_DURATION_DAYS)
                return new TrialOperationResponse(false, $"La durée totale ne peut pas dépasser {MAX_TRIAL_DURATION_DAYS} jours");

            using var transaction = await _subscriptionRepository.BeginTransactionAsync();
            try
            {
                var oldEndDate = activeTrial.EndDate;
                activeTrial.EndDate = activeTrial.EndDate.AddDays(additionalDays);
                activeTrial.DurationDays += additionalDays;
                activeTrial.UpdatedAt = DateTime.UtcNow;

                await _trialRepository.UpdateAsync(activeTrial);

                // Mettre à jour l'abonnement d'essai correspondant
                var trialSubscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == "Trial");
                
                if (trialSubscription != null)
                {
                    trialSubscription.EndDate = activeTrial.EndDate;
                    trialSubscription.UpdatedAt = DateTime.UtcNow;
                    await _subscriptionRepository.UpdateAsync(trialSubscription);
                }

                await transaction.CommitAsync();

                _logger.LogInformation("Période d'essai prolongée de {AdditionalDays} jours pour l'utilisateur {UserId} (de {OldEndDate} à {NewEndDate})",
                    additionalDays, userId, oldEndDate, activeTrial.EndDate);

                return new TrialOperationResponse(true, $"Période d'essai prolongée de {additionalDays} jours");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la prolongation de la période d'essai pour l'utilisateur {UserId}", userId);
            return new TrialOperationResponse(false, "Erreur lors de la prolongation de la période d'essai");
        }
    }

    public async Task<TrialOperationResponse> CancelTrialAsync(Guid userId, string? reason = null)
    {
        if (userId == Guid.Empty)
            return new TrialOperationResponse(false, "L'identifiant utilisateur est invalide");

        try
        {
            var activeTrial = await _trialRepository.GetActiveTrialAsync(userId);
            if (activeTrial == null)
                return new TrialOperationResponse(false, "Aucune période d'essai active trouvée");

            using var transaction = await _subscriptionRepository.BeginTransactionAsync();
            try
            {
                activeTrial.Status = "Cancelled";
                activeTrial.EndDate = DateTime.UtcNow;
                activeTrial.CancellationReason = reason?.Substring(0, Math.Min(reason.Length, 500)); // Limiter la taille
                activeTrial.UpdatedAt = DateTime.UtcNow;

                await _trialRepository.UpdateAsync(activeTrial);

                // Mettre à jour l'abonnement d'essai
                var trialSubscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == "Trial");
                
                if (trialSubscription != null)
                {
                    trialSubscription.Status = "Cancelled";
                    trialSubscription.EndDate = DateTime.UtcNow;
                    trialSubscription.UpdatedAt = DateTime.UtcNow;
                    await _subscriptionRepository.UpdateAsync(trialSubscription);
                }

                await transaction.CommitAsync();

                _logger.LogInformation("Période d'essai annulée pour l'utilisateur {UserId}. Raison: {Reason}",
                    userId, reason ?? "Non spécifiée");

                return new TrialOperationResponse(true, "Période d'essai annulée avec succès");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de la période d'essai pour l'utilisateur {UserId}", userId);
            return new TrialOperationResponse(false, "Erreur lors de l'annulation de la période d'essai");
        }
    }

    public async Task<TrialConversionResponse> ConvertTrialToSubscriptionAsync(Guid userId, string paymentMethodId)
    {
        if (userId == Guid.Empty)
            return new TrialConversionResponse(false, "L'identifiant utilisateur est invalide");
            
        if (string.IsNullOrWhiteSpace(paymentMethodId))
            return new TrialConversionResponse(false, "Le moyen de paiement est requis");

        try
        {
            var activeTrial = await _trialRepository.GetActiveTrialAsync(userId);
            if (activeTrial == null)
                return new TrialConversionResponse(false, "Aucune période d'essai active trouvée");

            using var transaction = await _subscriptionRepository.BeginTransactionAsync();
            try
            {
                // Marquer l'essai comme converti
                activeTrial.Status = "Converted";
                activeTrial.ConvertedAt = DateTime.UtcNow;
                activeTrial.UpdatedAt = DateTime.UtcNow;
                await _trialRepository.UpdateAsync(activeTrial);

                // Mettre à jour l'abonnement d'essai pour devenir un abonnement payant
                var trialSubscription = await _subscriptionRepository
                    .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == "Trial");

                if (trialSubscription != null)
                {
                    trialSubscription.Status = "Active";
                    trialSubscription.StartDate = DateTime.UtcNow;
                    trialSubscription.EndDate = DateTime.UtcNow.AddMonths(1);
                    trialSubscription.PaymentMethodId = paymentMethodId;
                    trialSubscription.UpdatedAt = DateTime.UtcNow;
                    // TODO: Le montant devra être défini selon le plan choisi
                    await _subscriptionRepository.UpdateAsync(trialSubscription);
                }

                await transaction.CommitAsync();

                _logger.LogInformation("Période d'essai convertie en abonnement payant pour l'utilisateur {UserId}",
                    userId);

                return new TrialConversionResponse(true, "Conversion réussie")
                {
                    SubscriptionId = trialSubscription?.Id.ToString(),
                    NewSubscriptionStatus = "Active"
                };
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la conversion de la période d'essai pour l'utilisateur {UserId}", userId);
            return new TrialConversionResponse(false, "Erreur lors de la conversion");
        }
    }

    public async Task<bool> IsEligibleForTrialAsync(Guid userId, Guid planId)
    {
        if (userId == Guid.Empty)
            return false;

        try
        {
            // Vérifier s'il y a déjà eu une période d'essai pour ce plan
            var previousTrial = await _trialRepository.GetTrialByUserAndPlanAsync(userId, planId);
            if (previousTrial != null)
                return false;

            // Vérifier s'il y a un abonnement actif
            var activeSubscription = await _subscriptionRepository
                .FirstOrDefaultAsync(s => s.UserId == userId && 
                    (s.Status == "Active" || s.Status == "Trial"));
            
            return activeSubscription == null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification d'éligibilité à l'essai pour l'utilisateur {UserId}", userId);
            return false;
        }
    }

    public async Task<List<TrialHistoryDto>> GetTrialHistoryAsync(Guid userId)
    {
        if (userId == Guid.Empty)
            return new List<TrialHistoryDto>();

        try
        {
            var trials = await _trialRepository.GetTrialHistoryAsync(userId);

            return trials.Select(t => new TrialHistoryDto
            {
                Id = t.Id,
                UserId = userId,
                PlanId = t.PlanId,
                StartDate = t.StartDate,
                EndDate = t.EndDate,
                Status = t.Status,
                ConvertedAt = t.ConvertedAt,
                CancellationReason = t.CancellationReason,
                CreatedAt = t.CreatedAt
            }).OrderByDescending(t => t.CreatedAt).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'historique d'essai pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<int> GetTrialDaysRemainingAsync(Guid userId)
    {
        if (userId == Guid.Empty)
            return 0;

        try
        {
            var trialStatus = await GetTrialStatusAsync(userId);
            return trialStatus?.DaysRemaining ?? 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du calcul des jours d'essai restants pour l'utilisateur {UserId}", userId);
            return 0;
        }
    }

    public async Task<List<TrialInfoDto>> GetExpiringTrialsAsync(int daysFromNow = 3)
    {
        if (daysFromNow < 0)
            daysFromNow = 3;

        try
        {
            var expirationDate = DateTime.UtcNow.AddDays(daysFromNow);
            var activeTrials = await _trialRepository.GetActiveTrialsExpiringBeforeAsync(expirationDate);

            return activeTrials.Select(trial => new TrialInfoDto
            {
                UserId = trial.UserId,
                PlanId = trial.PlanId,
                StartDate = trial.StartDate,
                EndDate = trial.EndDate,
                Status = trial.Status,
                DaysRemaining = Math.Max(0, (int)(trial.EndDate - DateTime.UtcNow).TotalDays),
                IsActive = trial.Status == "Active",
                HasConverted = trial.ConvertedAt.HasValue
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des essais expirant dans {DaysFromNow} jours", daysFromNow);
            return new List<TrialInfoDto>();
        }
    }

    public async Task SendTrialExpirationRemindersAsync()
    {
        try
        {
            // Rappel à 3 jours de l'expiration
            var trialsExpiringSoon = await GetExpiringTrialsAsync(3);
            
            foreach (var trial in trialsExpiringSoon.Where(t => t.DaysRemaining == 3))
            {
                var user = await _userRepository.GetByIdAsync(trial.UserId);
                if (user != null)
                {
                    //await _emailService.SendTrialExpirationReminderAsync(
                    //    user.Email, 
                    //    user.Name, 
                    //    trial.DaysRemaining,
                    //    trial.PlanId);
                    
                    _logger.LogInformation("Rappel d'expiration envoyé à l'utilisateur {UserId} - {DaysRemaining} jours restants", 
                        trial.UserId, trial.DaysRemaining);
                }
            }

            // Rappel à 1 jour de l'expiration
            var trialsExpiringTomorrow = await GetExpiringTrialsAsync(1);
            
            foreach (var trial in trialsExpiringTomorrow.Where(t => t.DaysRemaining == 1))
            {
                var user = await _userRepository.GetByIdAsync(trial.UserId);
                if (user != null)
                {
                    //await _emailService.SendTrialLastDayReminderAsync(
                    //    user.Email, 
                    //    user.Name, 
                    //    trial.PlanId);
                    
                    _logger.LogInformation("Rappel dernier jour envoyé à l'utilisateur {UserId}", trial.UserId);
                }
            }

            // Notification le jour de l'expiration
            var trialsExpiringToday = await GetExpiringTrialsAsync(0);
            
            foreach (var trial in trialsExpiringToday.Where(t => t.DaysRemaining == 0))
            {
                var user = await _userRepository.GetByIdAsync(trial.UserId);
                if (user != null)
                {
                    //await _emailService.SendTrialExpiredNotificationAsync(
                    //    user.Email, 
                    //    user.Name, 
                    //    trial.PlanId);
                    
                    _logger.LogInformation("Notification d'expiration envoyée à l'utilisateur {UserId}", trial.UserId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi des rappels d'expiration d'essai");
            // Ne pas lancer l'exception pour éviter d'interrompre le processus
        }
    }

    public async Task<TrialInfoDto> StartTrialLegacyAsync(Guid userId, Guid planId, int trialDays = 14)
    {
        var response = await StartTrialAsync(userId, planId, trialDays);
        return new TrialInfoDto
        {
            UserId = userId,
            PlanId = planId,
            StartDate = response.TrialDetails,
            EndDate = response.TrialDetails,
            Status = response.Success ? "Active" : "Failed",
            DaysRemaining = response.Success ? trialDays : 0,
            IsActive = response.Success,
            HasConverted = false
        };
    }

    public async Task<TrialInfoDto> ExtendTrialLegacyAsync(Guid userId, int additionalDays, string? reason = null)
    {
        var status = await GetTrialStatusAsync(userId);
        var response = await ExtendTrialAsync(userId, additionalDays);
        var remaining = await GetTrialDaysRemainingAsync(userId);
        
        return new TrialInfoDto
        {
            UserId = userId,
            //PlanId = status?.PlanId,
            StartDate = status?.TrialStartDate ?? DateTime.UtcNow,
            EndDate = status?.TrialEndDate!.Value.AddDays(additionalDays) ?? DateTime.UtcNow.AddDays(remaining),
            Status = response.Success ? "Extended" : "Failed",
            DaysRemaining = remaining,
            IsActive = response.Success,
            HasConverted = false
        };
    }

    public async Task<StripeSubscriptionDetailsDto> ConvertTrialToSubscriptionLegacyAsync(Guid userId, string paymentMethodId)
    {
        var trialStatus = await GetTrialStatusAsync(userId);
        var response = await ConvertTrialToSubscriptionAsync(userId, paymentMethodId);
         var remaining = await GetTrialDaysRemainingAsync(userId);
     
        return new StripeSubscriptionDetailsDto
        {
            StripeSubscriptionId = response.SubscriptionId ?? "",
            StripeCustomerId = userId.ToString(),
            Plan = new SubscriptionPlanDetailsDto 
            { 
                //StripeProductId = trialStatus?.PlanId ?? "trial_conversion", 
                StripePriceId = "converted_plan",
                Name = "Plan Converti",
                Amount = 29.99m,
                Currency = "USD",
                Interval = "month"
            },
            Billing = new BillingDetailsDto
            {
                Amount = 29.99m,
                Currency = "USD",
                Interval = "month",
                NextBillingDate = DateTime.UtcNow.AddMonths(1)
            },
            Status = response.Success ? "active" : "incomplete",
            CreatedAt = DateTime.UtcNow,
            CurrentPeriodStart = DateTime.UtcNow,
            CurrentPeriodEnd = DateTime.UtcNow.AddMonths(1),
            CancelAtPeriodEnd = false
        };
    }
}
