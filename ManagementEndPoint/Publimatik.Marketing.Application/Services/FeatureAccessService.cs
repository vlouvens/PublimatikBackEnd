using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Features;
using Publimatik.Marketing.Application.Interfaces;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service pour la vérification d'accès aux fonctionnalités
/// </summary>
public class FeatureAccessService : IFeatureAccessService
{
    private readonly IPlanFeatureService _planFeatureService;
    private readonly ILogger<FeatureAccessService> _logger;

    public FeatureAccessService(
        IPlanFeatureService planFeatureService,
        ILogger<FeatureAccessService> logger)
    {
        _planFeatureService = planFeatureService;
        _logger = logger;
    }

    /// <summary>
    /// Vérifie si un utilisateur a accès à une fonctionnalité
    /// </summary>
    public async Task<bool> HasAccessAsync(Guid userId, string featureCode)
    {
        try
        {
            var access = await _planFeatureService.CheckFeatureAccessAsync(userId, featureCode);
            return access.HasAccess;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification d'accès à la fonctionnalité {FeatureCode} pour l'utilisateur {UserId}",
                featureCode, userId);
            return false; // Par défaut, refuser l'accès en cas d'erreur
        }
    }

    /// <summary>
    /// Consomme une fonctionnalité (décrémente le quota)
    /// </summary>
    public async Task<bool> ConsumeFeatureAsync(Guid userId, string featureCode, int amount = 1)
    {
        try
        {
            // Vérifier l'accès d'abord
            var access = await _planFeatureService.CheckFeatureAccessAsync(userId, featureCode);
            if (!access.HasAccess)
            {
                return false;
            }

            // Si la fonctionnalité est illimitée, pas besoin de consommer
            if (access.IsUnlimited)
            {
                return true;
            }

            // Vérifier que l'utilisateur a assez de quota restant
            if (access.RemainingQuota < amount)
            {
                return false;
            }

            // Consommer la fonctionnalité
            await _planFeatureService.RecordFeatureUsageAsync(userId, new CreateFeatureUsageRequest(
                FeatureCode: featureCode,
                IncrementBy: amount
            ));

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la consommation de la fonctionnalité {FeatureCode} pour l'utilisateur {UserId}",
                featureCode, userId);
            return false;
        }
    }

    /// <summary>
    /// Vérifie l'accès et consomme la fonctionnalité en une seule opération
    /// </summary>
    public async Task<bool> HasAccessAndConsumeAsync(Guid userId, string featureCode, int amount = 1)
    {
        try
        {
            // Vérifier l'accès d'abord
            if (!await HasAccessAsync(userId, featureCode))
            {
                return false;
            }

            // Consommer la fonctionnalité
            return await ConsumeFeatureAsync(userId, featureCode, amount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification et consommation de la fonctionnalité {FeatureCode} pour l'utilisateur {UserId}",
                featureCode, userId);
            return false;
        }
    }

    /// <summary>
    /// Récupère les détails d'accès à une fonctionnalité
    /// </summary>
    public async Task<FeatureAccessDto> GetFeatureAccessAsync(Guid userId, string featureCode)
    {
        try
        {
            return await _planFeatureService.CheckFeatureAccessAsync(userId, featureCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des détails d'accès à la fonctionnalité {FeatureCode} pour l'utilisateur {UserId}",
                featureCode, userId);
            
            // Retourner un accès refusé en cas d'erreur
            return new FeatureAccessDto
            {
                FeatureCode = featureCode,
                HasAccess = false,
                RemainingQuota = 0,
                ResetDate = DateTime.UtcNow
            };
        }
    }

    /// <summary>
    /// Récupère l'utilisation de toutes les fonctionnalités d'un utilisateur
    /// </summary>
    public async Task<List<FeatureUsageDto>> GetUserFeatureUsageAsync(Guid userId)
    {
        try
        {
            // Cette méthode devrait être ajoutée à IPlanFeatureService
            // Pour l'instant, retourner une liste vide
            _logger.LogWarning("GetUserFeatureUsageAsync non implémentée - retour d'une liste vide");
            return new List<FeatureUsageDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'utilisation des fonctionnalités pour l'utilisateur {UserId}", userId);
            return new List<FeatureUsageDto>();
        }
    }

    /// <summary>
    /// Remet à zéro l'utilisation d'une fonctionnalité pour la période actuelle
    /// </summary>
    public async Task<bool> ResetFeatureUsageAsync(Guid userId, string featureCode)
    {
        try
        {
            // Cette méthode devrait être ajoutée à IPlanFeatureService
            // Pour l'instant, simuler un succès
            _logger.LogWarning("ResetFeatureUsageAsync non implémentée - simulation du succès");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la remise à zéro de l'utilisation de la fonctionnalité {FeatureCode} pour l'utilisateur {UserId}",
                featureCode, userId);
            return false;
        }
    }

    /// <summary>
    /// Récupère les limites de plan pour un utilisateur
    /// </summary>
    public async Task<Dictionary<string, int>> GetUserPlanLimitsAsync(Guid userId)
    {
        try
        {
            // Cette méthode devrait être ajoutée à IPlanFeatureService
            // Pour l'instant, retourner des limites par défaut
            _logger.LogWarning("GetUserPlanLimitsAsync non implémentée - retour de limites par défaut");
            
            return new Dictionary<string, int>
            {
                { "basic_posts", 5 },
                { "social_media_publishing", 10 },
                { "ai_content_generation", 0 },
                { "media_storage_gb", 1 },
                { "analytics_reports", 0 }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des limites de plan pour l'utilisateur {UserId}", userId);
            return new Dictionary<string, int>();
        }
    }
}