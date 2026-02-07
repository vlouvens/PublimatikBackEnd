using Publimatik.Marketing.Application.DTOs.Features;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.Interfaces
{
    /// <summary>
    /// Interface pour la gestion des fonctionnalités par plan d'abonnement
    /// </summary>
    public interface IPlanFeatureService
    {
        #region Gestion des fonctionnalités par plan

        /// <summary>
        /// Récupère toutes les fonctionnalités pour un type de plan
        /// </summary>
        Task<List<PlanFeatureDto>> GetPlanFeaturesAsync(PlanType planType);

        /// <summary>
        /// Récupère une fonctionnalité spécifique par code et plan
        /// </summary>
        Task<PlanFeatureDto?> GetPlanFeatureAsync(PlanType planType, string featureCode);

        /// <summary>
        /// Crée une nouvelle fonctionnalité pour un plan
        /// </summary>
        Task<PlanFeatureDto> CreatePlanFeatureAsync(CreatePlanFeatureRequest request, string adminId);

        /// <summary>
        /// Met à jour une fonctionnalité existante
        /// </summary>
        Task<PlanFeatureDto> UpdatePlanFeatureAsync(Guid featureId, UpdatePlanFeatureRequest request, string adminId);

        /// <summary>
        /// Supprime une fonctionnalité d'un plan
        /// </summary>
        Task<bool> DeletePlanFeatureAsync(Guid featureId, string adminId);

        /// <summary>
        /// Configuration en masse des fonctionnalités d'un plan
        /// </summary>
        Task<List<PlanFeatureDto>> BulkConfigureFeaturesAsync(BulkFeatureConfigRequest request, string adminId);

        #endregion

        #region Vérification d'accès et utilisation

        /// <summary>
        /// Vérifie si un utilisatUS a accès à une fonctionnalité
        /// </summary>
        Task<FeatureAccessDto> CheckFeatureAccessAsync(Guid userId, string featureCode);

        /// <summary>
        /// Enregistre l'utilisation d'une fonctionnalité par un utilisatUS
        /// </summary>
        Task<FeatureUsageDto> RecordFeatureUsageAsync(Guid userId, CreateFeatureUsageRequest request);

        /// <summary>
        /// Récupère l'utilisation actuelle d'un utilisatUS pour une fonctionnalité
        /// </summary>
        Task<FeatureUsageDto?> GetFeatureUsageAsync(Guid userId, string featureCode, LimitPeriod period);

        /// <summary>
        /// Récupère toutes les utilisations d'un utilisatUS
        /// </summary>
        Task<List<FeatureUsageDto>> GetUserFeatureUsagesAsync(Guid userId, DateTime? fromDate = null);

        /// <summary>
        /// Reset l'utilisation d'une fonctionnalité (pour une nouvelle période)
        /// </summary>
        Task<bool> ResetFeatureUsageAsync(Guid userId, string featureCode);

        #endregion

        #region Comparaisons et recommandations

        /// <summary>
        /// Compare tous les plans disponibles
        /// </summary>
        Task<List<PlanComparisonDto>> ComparePlansAsync(Guid? userId = null);

        /// <summary>
        /// Récupère le tableau de bord des fonctionnalités pour un utilisatUS
        /// </summary>
        Task<FeatureDashboardDto> GetUserFeatureDashboardAsync(Guid userId);

        /// <summary>
        /// Recommande un plan en fonction de l'utilisation de l'utilisatUS
        /// </summary>
        Task<PlanType?> RecommendPlanAsync(Guid userId);

        /// <summary>
        /// Récupère les alertes de limite pour un utilisatUS
        /// </summary>
        Task<List<FeatureLimitAlertDto>> GetUserLimitAlertsAsync(Guid userId);

        #endregion

        #region Administration (SuperAdmin uniquement)

        /// <summary>
        /// Récupère les statistiques globales d'utilisation des fonctionnalités
        /// </summary>
        Task<List<GlobalFeatureStatsDto>> GetGlobalFeatureStatsAsync(DateTime fromDate, DateTime toDate);

        /// <summary>
        /// Duplique toutes les fonctionnalités d'un plan vers un autre
        /// </summary>
        Task<List<PlanFeatureDto>> DuplicatePlanAsync(DuplicatePlanRequest request, string adminId);

        /// <summary>
        /// Initialise les fonctionnalités par défaut pour tous les plans
        /// </summary>
        Task<bool> InitializeDefaultFeaturesAsync(string adminId);

        /// <summary>
        /// Récupère tous les utilisatUSs qui ont atteint lUS limite pour une fonctionnalité
        /// </summary>
        Task<List<FeatureLimitAlertDto>> GetLimitAlertsAsync(string? featureCode = null, Publimatik.Marketing.Domain.Entities.AlertSeverity? severity = null);

        /// <summary>
        /// Met à jour les limites de toutes les instances d'une fonctionnalité
        /// </summary>
        Task<bool> UpdateFeatureLimitsGloballyAsync(string featureCode, Dictionary<PlanType, int> newLimits, string adminId);

        #endregion

        #region Helpers et utilitaires

        /// <summary>
        /// Récupère le plan actuel d'un utilisatUS
        /// </summary>
        Task<PlanType> GetUserPlanTypeAsync(Guid userId);

        /// <summary>
        /// Récupère toutes les catégories de fonctionnalités disponibles
        /// </summary>
        List<FeatureCategory> GetFeatureCategories();

        /// <summary>
        /// Valide qu'un code de fonctionnalité est unique
        /// </summary>
        Task<bool> IsFeatureCodeUniqueAsync(string featureCode, PlanType planType, Guid? excludeId = null);

        #endregion
    }

    /// <summary>
    /// Interface pour la vérification d'accès aux fonctionnalités
    /// </summary>
    public interface IFeatureAccessService
    {
        /// <summary>
        /// Vérifie si un utilisateur a accès à une fonctionnalité
        /// </summary>
        Task<bool> HasAccessAsync(Guid userId, string featureCode);

        /// <summary>
        /// Consomme une fonctionnalité (décrémente le quota)
        /// </summary>
        Task<bool> ConsumeFeatureAsync(Guid userId, string featureCode, int amount = 1);

        /// <summary>
        /// Récupère les détails d'accès à une fonctionnalité
        /// </summary>
        Task<FeatureAccessDto> GetFeatureAccessAsync(Guid userId, string featureCode);

        /// <summary>
        /// Vérifie l'accès et consomme si disponible
        /// </summary>
        Task<bool> HasAccessAndConsumeAsync(Guid userId, string featureCode, int amount = 1);
    }
}