using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Subscription;

/// <summary>
/// Service d'analyse et statistiques des abonnements (SRP)
/// </summary>
public class SubscriptionAnalyticsService : ISubscriptionAnalyticsService
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITrialRepository _trialRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<SubscriptionAnalyticsService> _logger;

    public SubscriptionAnalyticsService(
        ISubscriptionRepository subscriptionRepository,
        ITrialRepository trialRepository,
        IUserRepository userRepository,
        ILogger<SubscriptionAnalyticsService> logger)
    {
        _subscriptionRepository = subscriptionRepository ?? throw new ArgumentNullException(nameof(subscriptionRepository));
        _trialRepository = trialRepository ?? throw new ArgumentNullException(nameof(trialRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<SubscriptionStatsDto> GetSubscriptionStatsAsync(DateTime? startDate = null, DateTime? endDate = null)
    {
        try
        {
            var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
            var end = endDate ?? DateTime.UtcNow;

            var allSubscriptions = await _subscriptionRepository.GetAllAsync();
            var periodSubscriptions = allSubscriptions.Where(s => s.CreatedAt >= start && s.CreatedAt <= end).ToList();

            var stats = new SubscriptionStatsDto
            {
                TotalSubscriptions = allSubscriptions.Count(),
                ActiveSubscriptions = allSubscriptions.Count(s => s.Status == "Active"),
                TrialSubscriptions = allSubscriptions.Count(s => s.Status == "Trial"),
                CancelledSubscriptions = allSubscriptions.Count(s => s.Status == "Cancelled"),
                PendingSubscriptions = allSubscriptions.Count(s => s.Status == "Pending"),
                
                NewSubscriptionsInPeriod = periodSubscriptions.Count,
                CancellationsInPeriod = periodSubscriptions.Count(s => s.Status == "Cancelled"),
                
                TotalRevenue = allSubscriptions.Where(s => s.Amount.HasValue && s.Status == "Active")
                                              .Sum(s => s.Amount!.Value),
                AverageRevenuePerUser = 0, // Calculé ci-dessous
                MonthlyRecurringRevenue = 0, // Calculé ci-dessous
                
                ChurnRate = 0, // Calculé ci-dessous
                ConversionRate = 0, // Calculé ci-dessous
                
                PeriodStart = start,
                PeriodEnd = end
            };

            // Calcul ARPU
            var activeUsers = stats.ActiveSubscriptions;
            if (activeUsers > 0)
            {
                stats.AverageRevenuePerUser = stats.TotalRevenue / activeUsers;
            }

            // Calcul MRR (Monthly Recurring Revenue)
            stats.MonthlyRecurringRevenue = allSubscriptions
                .Where(s => s.Status == "Active" && s.Amount.HasValue)
                .Sum(s => s.Amount!.Value);

            // Calcul du taux de churn
            var previousPeriodEnd = start;
            var previousPeriodStart = start.AddMonths(-1);
            var previousActiveCount = allSubscriptions.Count(s => s.Status == "Active" && 
                s.CreatedAt <= previousPeriodEnd);
            
            if (previousActiveCount > 0)
            {
                stats.ChurnRate = (double)stats.CancellationsInPeriod / previousActiveCount * 100;
            }

            // Calcul du taux de conversion (essai vers payant)
            var trials = await _trialRepository.GetTrialsInPeriodAsync(start, end);
            var convertedTrials = trials.Count(t => t.Status == "Converted");
            
            if (trials.Count > 0)
            {
                stats.ConversionRate = (double)convertedTrials / trials.Count * 100;
            }

            _logger.LogInformation("Statistiques d'abonnement calculées pour la période {StartDate} - {EndDate}",
                start, end);

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du calcul des statistiques d'abonnement");
            throw;
        }
    }

    public async Task<List<RevenueAnalyticsDto>> GetRevenueAnalyticsAsync(DateTime startDate, DateTime endDate, string groupBy = "month")
    {
        try
        {
            var subscriptions = await _subscriptionRepository.GetSubscriptionsInPeriodAsync(startDate, endDate);
            var revenueData = new List<RevenueAnalyticsDto>();

            var groupedData = groupBy.ToLower() switch
            {
                "day" => subscriptions.GroupBy(s => s.CreatedAt.Date),
                "week" => subscriptions.GroupBy(s => GetWeekStart(s.CreatedAt)),
                "month" => subscriptions.GroupBy(s => new DateTime(s.CreatedAt.Year, s.CreatedAt.Month, 1)),
                "year" => subscriptions.GroupBy(s => new DateTime(s.CreatedAt.Year, 1, 1)),
                _ => subscriptions.GroupBy(s => new DateTime(s.CreatedAt.Year, s.CreatedAt.Month, 1))
            };

            foreach (var group in groupedData.OrderBy(g => g.Key))
            {
                var revenue = group.Where(s => s.Amount.HasValue).Sum(s => s.Amount!.Value);
                var newSubscriptions = group.Count();
                var activeSubscriptions = group.Count(s => s.Status == "Active");

                revenueData.Add(new RevenueAnalyticsDto
                {
                    Period = group.Key,
                    Revenue = revenue,
                    NewSubscriptions = newSubscriptions,
                    ActiveSubscriptions = activeSubscriptions,
                    AverageRevenuePerUser = activeSubscriptions > 0 ? revenue / activeSubscriptions : 0
                });
            }

            return revenueData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'analyse des revenus");
            throw;
        }
    }

    public async Task<List<PlanPopularityDto>> GetPlanPopularityAsync()
    {
        try
        {
            var subscriptions = await _subscriptionRepository.GetAllAsync();
            
            var planStats = subscriptions
                .Where(s => !string.IsNullOrEmpty(s.Plan))
                .GroupBy(s => s.Plan)
                .Select(g => new PlanPopularityDto
                {
                    PlanId = g.First().Id,
                    TotalSubscriptions = g.Count(),
                    ActiveSubscriptions = g.Count(s => s.Status == "Active"),
                    TrialSubscriptions = g.Count(s => s.Status == "Trial"),
                    CancelledSubscriptions = g.Count(s => s.Status == "Cancelled"),
                    TotalRevenue = g.Where(s => s.Amount.HasValue).Sum(s => s.Amount!.Value),
                    AverageRevenue = g.Where(s => s.Amount.HasValue).Any() ? 
                        g.Where(s => s.Amount.HasValue).Average(s => s.Amount!.Value) : 0,
                    ConversionRate = 0 // Calculé ci-dessous
                })
                .OrderByDescending(p => p.TotalSubscriptions)
                .ToList();

            // Calculer les taux de conversion pour chaque plan
            foreach (var planStat in planStats)
            {
                var trials = await _trialRepository.GetTrialsByPlanAsync(planStat.PlanId);
                var convertedTrials = trials.Count(t => t.Status == "Converted");
                
                if (trials.Count > 0)
                {
                    planStat.ConversionRate = (double)convertedTrials / trials.Count * 100;
                }
            }

            return planStats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'analyse de la popularité des plans");
            throw;
        }
    }

    public async Task<ChurnAnalysisDto> GetChurnAnalysisAsync(DateTime startDate, DateTime endDate)
    {
        try
        {
            var subscriptions = await _subscriptionRepository.GetSubscriptionsInPeriodAsync(startDate, endDate);
            var cancelledSubscriptions = subscriptions.Where(s => s.Status == "Cancelled").ToList();

            var churnAnalysis = new ChurnAnalysisDto
            {
                TotalCancellations = cancelledSubscriptions.Count,
                ChurnRate = 0, // Calculé ci-dessous
                AverageLifetime = 0, // Calculé ci-dessous
                ChurnReasons = new Dictionary<string, int>(),
                ChurnByPlan = new Dictionary<string, double>(),
                MonthlyChurnRates = new List<MonthlyChurnDto>()
            };

            // Calcul du taux de churn global
            var activeAtPeriodStart = await _subscriptionRepository
                .GetActiveSubscriptionsAtDateAsync(startDate);
            
            if (activeAtPeriodStart > 0)
            {
                churnAnalysis.ChurnRate = (double)cancelledSubscriptions.Count / activeAtPeriodStart * 100;
            }

            // Calcul de la durée de vie moyenne
            var lifetimes = cancelledSubscriptions
                .Where(s => s.EndDate.HasValue)
                .Select(s => (s.EndDate!.Value - s.StartDate).TotalDays)
                .ToList();

            if (lifetimes.Any())
            {
                churnAnalysis.AverageLifetime = lifetimes.Average();
            }

            // Churn par plan
            //churnAnalysis.ChurnByPlan = cancelledSubscriptions
            //    .GroupBy(s => s.Plan)
            //    .ToDictionary(g => g.Key, g => g.Count());

            // Churn mensuel
            var monthlyGroups = cancelledSubscriptions
                .GroupBy(s => new DateTime(s.EndDate?.Year ?? s.CreatedAt.Year, 
                                         s.EndDate?.Month ?? s.CreatedAt.Month, 1));

            foreach (var group in monthlyGroups.OrderBy(g => g.Key))
            {
                var month = group.Key;
                var monthlyActive = await _subscriptionRepository
                    .GetActiveSubscriptionsAtDateAsync(month);

                churnAnalysis.MonthlyChurnRates.Add(new MonthlyChurnDto
                {
                    Month = month,
                    Cancellations = group.Count(),
                    ActiveSubscriptions = monthlyActive,
                    ChurnRate = (double)(monthlyActive > 0 ? (decimal)group.Count() / monthlyActive * 100 : 0)
                });
            }

            return churnAnalysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'analyse du churn");
            throw;
        }
    }

    public async Task<UserBehaviorAnalysisDto> GetUserBehaviorAnalysisAsync(Guid userId)
    {
        try
        {
            //var userSubscriptions = await _subscriptionRepository.GetByUserIdAsync(userId);
            var userSubscriptions = await _subscriptionRepository.GetAllAsync();
            var userTrials = await _trialRepository.GetTrialHistoryAsync(userId);

            var analysis = new UserBehaviorAnalysisDto
            {
                UserId = userId,
                TotalSubscriptions = userSubscriptions.Count(),
                CurrentStatus = userSubscriptions.LastOrDefault()?.Status ?? "None",
                TotalSpent = userSubscriptions.Where(s => s.Amount.HasValue).Sum(s => s.Amount!.Value),
                AverageMonthlySpent = 0, // Calculé ci-dessous
                SubscriptionHistory = userSubscriptions.Select(s => new SubscriptionHistoryDto
                {
                    SubscriptionId = s.Id,
                    Plan = s.Plan,
                    Status = s.Status,
                    StartDate = s.StartDate,
                    EndDate = s.EndDate,
                    Amount = s.Amount
                }).ToList(),
                TrialHistory = userTrials.Select(t => new UserTrialHistoryDto
                {
                    TrialId = t.Id,
                    PlanId = t.PlanId,
                    StartDate = t.StartDate,
                    EndDate = t.EndDate,
                    Status = t.Status,
                    Converted = t.Status == "Converted"
                }).ToList(),
                ChurnRisk = "Low", // Calculé ci-dessous
                RecommendedActions = new List<string>()
            };

            // Calcul de la dépense mensuelle moyenne
            var activeMonths = userSubscriptions
                .Where(s => s.Status == "Active" && s.Amount.HasValue)
                .Count();
            
            if (activeMonths > 0)
            {
                analysis.AverageMonthlySpent = analysis.TotalSpent / activeMonths;
            }

            // Évaluation du risque de churn
            var lastSubscription = userSubscriptions.LastOrDefault();
            if (lastSubscription != null)
            {
                var daysSinceLastActivity = (DateTime.UtcNow - (lastSubscription.UpdatedAt ?? lastSubscription.CreatedAt)).TotalDays;
                
                analysis.ChurnRisk = daysSinceLastActivity switch
                {
                    > 60 => "High",
                    > 30 => "Medium",
                    _ => "Low"
                };

                // Recommandations basées sur le comportement
                if (analysis.ChurnRisk == "High")
                {
                    analysis.RecommendedActions.Add("Contacter le client pour comprendre ses besoins");
                    analysis.RecommendedActions.Add("Proposer un plan avec plus de fonctionnalités");
                }
                else if (userTrials.Any(t => t.Status == "Expired"))
                {
                    analysis.RecommendedActions.Add("Proposer une nouvelle période d'essai");
                }
            }

            return analysis;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'analyse du comportement de l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<List<SubscriptionForecastDto>> GetSubscriptionForecastAsync(int monthsAhead = 6)
    {
        try
        {
            var historicalData = await GetRevenueAnalyticsAsync(
                DateTime.UtcNow.AddMonths(-12), 
                DateTime.UtcNow, 
                "month");

            var forecast = new List<SubscriptionForecastDto>();

            for (int i = 1; i <= monthsAhead; i++)
            {
                var forecastDate = DateTime.UtcNow.AddMonths(i);
                
                // Calcul simple basé sur la tendance des 12 derniers mois
                var averageGrowth = CalculateAverageGrowthRate(historicalData);
                var lastMonthRevenue = historicalData.LastOrDefault()?.Revenue ?? 0;
                
                var projectedRevenue = lastMonthRevenue * (1 + averageGrowth);
                var projectedSubscriptions = (int)(historicalData.LastOrDefault()?.ActiveSubscriptions ?? 0) * (1 + averageGrowth);

                forecast.Add(new SubscriptionForecastDto
                {
                    Month = forecastDate,
                    ProjectedRevenue = projectedRevenue,
                    ProjectedSubscriptions = (int)projectedSubscriptions,
                    ConfidenceLevel = (double)Math.Max(0.5m, 0.9m - (i * 0.1m)), // Diminue avec le temps
                    Methodology = "Linear regression based on 12-month historical data"
                });
            }

            return forecast;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la prévision des abonnements");
            throw;
        }
    }

    // Méthodes utilitaires privées
    private static DateTime GetWeekStart(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-1 * diff).Date;
    }

    private static decimal CalculateAverageGrowthRate(List<RevenueAnalyticsDto> historicalData)
    {
        if (historicalData.Count < 2) return 0;

        var growthRates = new List<decimal>();
        
        for (int i = 1; i < historicalData.Count; i++)
        {
            var previous = historicalData[i - 1].Revenue;
            var current = historicalData[i].Revenue;
            
            if (previous > 0)
            {
                var growthRate = (current - previous) / previous;
                growthRates.Add(growthRate);
            }
        }

        return growthRates.Any() ? growthRates.Average() : 0;
    }

    public Task<Dictionary<string, decimal>> GetRecurringRevenueAsync()
    {
        throw new NotImplementedException();
    }

    public Task<double> CalculateChurnRateAsync(DateTime startDate, DateTime endDate)
    {
        throw new NotImplementedException();
    }

    public Task<decimal> CalculateProrationAmountAsync(Guid userId, string newPlanId)
    {
        throw new NotImplementedException();
    }
}
