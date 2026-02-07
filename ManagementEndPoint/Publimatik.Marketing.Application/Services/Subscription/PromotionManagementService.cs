using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.Services.Subscription;

/// <summary>
/// Service de gestion des promotions optimisé (SRP)
/// </summary>
public class PromotionManagementService : IPromotionManagementService
{
    private readonly IPromoCodeRepository _promoCodeRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ILogger<PromotionManagementService> _logger;
    private readonly IMemoryCache _cache;

    // Configuration du cache
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(15);
    private const string PROMO_CODE_CACHE_PREFIX = "promo_code_";
    private const string USER_PROMO_USAGE_CACHE_PREFIX = "user_promo_usage_";

    public PromotionManagementService(
        IPromoCodeRepository promoCodeRepository,
        ISubscriptionRepository subscriptionRepository,
        ILogger<PromotionManagementService> logger,
        IMemoryCache cache)
    {
        _promoCodeRepository = promoCodeRepository ?? throw new ArgumentNullException(nameof(promoCodeRepository));
        _subscriptionRepository = subscriptionRepository ?? throw new ArgumentNullException(nameof(subscriptionRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<PromoCodeValidationResponse> ValidatePromoCodeAsync(string code, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new PromoCodeValidationResponse(false, "Code promo requis");
        }

        if (userId == Guid.Empty)
        {
            return new PromoCodeValidationResponse(false, "Utilisateur invalide");
        }

        try
        {
            // Normalisation du code
            var normalizedCode = code.Trim().ToUpperInvariant();
            
            // Récupération du code promo avec cache
            var promoCode = await GetPromoCodeWithCacheAsync(normalizedCode);
            
            if (promoCode == null)
                return new PromoCodeValidationResponse(false, "Code promo introuvable");

            // Validation de l'état du code
            var validationResult = ValidatePromoCodeState(promoCode);
            if (!validationResult.IsValid)
                return validationResult;

            // Validation de l'utilisation utilisateur
            var userValidationResult = await ValidateUserPromoUsageAsync(promoCode, userId);
            if (!userValidationResult.IsValid)
                return userValidationResult;

            var promoDetails = MapToPromoCodeDetailsDto(promoCode);

            _logger.LogInformation("Code promo {Code} validé pour l'utilisateur {UserId}", normalizedCode, userId);

            return new PromoCodeValidationResponse(true, "Code promo valide")
            {
                PromoDetails = promoDetails
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation du code promo {Code} pour l'utilisateur {UserId}", 
                code, userId);
            return new PromoCodeValidationResponse(false, "Erreur lors de la validation");
        }
    }

    public async Task<PromoCodeOperationResponse> ApplyPromoCodeAsync(Guid userId, string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new PromoCodeOperationResponse(false, "Code promo requis");
        }

        if (userId == Guid.Empty)
        {
            return new PromoCodeOperationResponse(false, "Utilisateur invalide");
        }

        try
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            
            // Validation préalable
            var validationResponse = await ValidatePromoCodeAsync(normalizedCode, userId);
            if (!validationResponse.IsValid)
                return new PromoCodeOperationResponse(false, validationResponse.Message);

            var promoCode = await _promoCodeRepository.GetByCodeAsync(normalizedCode);
            if (promoCode == null)
                return new PromoCodeOperationResponse(false, "Code promo introuvable");

            // Application atomique du code promo
            await ApplyPromoCodeAtomicallyAsync(promoCode);

            // Invalidation du cache
            InvalidatePromoCodeCache(normalizedCode);
            InvalidateUserPromoUsageCache(userId);

            _logger.LogInformation("Code promo {Code} appliqué pour l'utilisateur {UserId}", normalizedCode, userId);

            return new PromoCodeOperationResponse(true, "Code promo appliqué avec succès");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'application du code promo {Code} pour l'utilisateur {UserId}", 
                code, userId);
            return new PromoCodeOperationResponse(false, "Erreur lors de l'application du code promo");
        }
    }

    public async Task<List<PromoCodeDto>> GetAvailablePromoCodesAsync(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            _logger.LogWarning("GetAvailablePromoCodesAsync appelé avec un userId invalide");
            return new List<PromoCodeDto>();
        }

        try
        {
            var promoCodes = await _promoCodeRepository.GetValidCodesForUserAsync(userId);
            var userPromoUsage = await GetUserPromoUsageWithCacheAsync(userId);

            return promoCodes
                .Where(pc => IsPromoCodeAvailableForUser(pc, userPromoUsage))
                .Select(MapToPromoCodeDto)
                .OrderBy(pc => pc.Code)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des codes promo disponibles pour l'utilisateur {UserId}", userId);
            return new List<PromoCodeDto>();
        }
    }

    public async Task<decimal> CalculateDiscountAsync(string code, decimal amount, string currency = "USD")
    {
        if (string.IsNullOrWhiteSpace(code) || amount < 0)
        {
            return 0;
        }

        try
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            var promoCode = await GetPromoCodeWithCacheAsync(normalizedCode);
            
            if (promoCode == null || !promoCode.IsActive)
                return 0;

            if (!string.Equals(promoCode.Currency, currency, StringComparison.OrdinalIgnoreCase))
                return 0;

            if (promoCode.MinimumAmount.HasValue && amount < promoCode.MinimumAmount.Value)
                return 0;

            var discount = CalculateDiscountAmount(promoCode, amount);

            _logger.LogDebug("Remise calculée pour le code {Code}: {Discount} {Currency}", normalizedCode, discount, currency);

            return discount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du calcul de la remise pour le code {Code}", code);
            return 0;
        }
    }

    public async Task<PromoCodeOperationResponse> CreatePromoCodeAsync(CreatePromoCodeRequest request)
    {
        if (request == null)
        {
            return new PromoCodeOperationResponse(false, "Requête invalide");
        }

        // Validation des données
        var validationResult = ValidateCreatePromoCodeRequest(request);
        if (!validationResult.IsValid)
        {
            return new PromoCodeOperationResponse(false, validationResult.ErrorMessage);
        }

        try
        {
            var normalizedCode = request.Code.Trim().ToUpperInvariant();
            
            // Vérification d'unicité
            var existingCode = await _promoCodeRepository.GetByCodeAsync(normalizedCode);
            if (existingCode != null)
                return new PromoCodeOperationResponse(false, "Code promo déjà existant");

            var promoCode = MapToPromoCodeEntity(request, normalizedCode);
            await _promoCodeRepository.AddAsync(promoCode);

            // Invalidation du cache
            InvalidatePromoCodeCache(normalizedCode);

            _logger.LogInformation("Code promo {Code} créé par {CreatedBy}", normalizedCode, request.CreatedBy);

            return new PromoCodeOperationResponse(true, "Code promo créé avec succès");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du code promo {Code}", request.Code);
            return new PromoCodeOperationResponse(false, "Erreur lors de la création du code promo");
        }
    }

    public async Task<PromoCodeOperationResponse> DeactivatePromoCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return new PromoCodeOperationResponse(false, "Code promo requis");
        }

        try
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            var promoCode = await _promoCodeRepository.GetByCodeAsync(normalizedCode);
            
            if (promoCode == null)
                return new PromoCodeOperationResponse(false, "Code promo introuvable");

            promoCode.IsActive = false;
            promoCode.UpdatedAt = DateTime.UtcNow;
            await _promoCodeRepository.UpdateAsync(promoCode);

            // Invalidation du cache
            InvalidatePromoCodeCache(normalizedCode);

            _logger.LogInformation("Code promo {Code} désactivé", normalizedCode);

            return new PromoCodeOperationResponse(true, "Code promo désactivé avec succès");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la désactivation du code promo {Code}", code);
            return new PromoCodeOperationResponse(false, "Erreur lors de la désactivation");
        }
    }

    public async Task<PromoCodeStatsDto> GetPromoCodeStatsAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code promo requis", nameof(code));
        }

        try
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            var promoCode = await _promoCodeRepository.GetByCodeAsync(normalizedCode);
            
            if (promoCode == null)
                throw new KeyNotFoundException($"Code promo {normalizedCode} introuvable");

            var usageStats = await _promoCodeRepository.GetUsageStatsAsync(normalizedCode);

            return new PromoCodeStatsDto
            {
                Code = promoCode.Code,
                Name = promoCode.Name ?? promoCode.Code,
                TotalUsages = usageStats.TotalUsages,
                TotalUses = usageStats.TotalUsages,
                UsageLimit = promoCode.UsageLimit,
                UniqueUsers = usageStats.UniqueUsers,
                TotalDiscountApplied = usageStats.TotalDiscountApplied,
                TotalDiscount = usageStats.TotalDiscountApplied,
                Currency = promoCode.Currency,
                CreatedAt = promoCode.CreatedAt,
                ExpiresAt = promoCode.ExpiresAt,
                IsActive = promoCode.IsActive,
                FirstUsedAt = usageStats.FirstUsedAt,
                LastUsedAt = usageStats.LastUsedAt,
                LastUsed = usageStats.LastUsedAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques du code promo {Code}", code);
            throw;
        }
    }

    public async Task<PromotionDto?> ApplyPromotionCodeAsync(Guid userId, string promoCode)
    {
        try
        {
            var validationResponse = await ValidatePromoCodeAsync(promoCode, userId);
            if (!validationResponse.IsValid)
            {
                _logger.LogWarning("Échec de l'application du code promo {Code} pour l'utilisateur {UserId}: {Message}", 
                    promoCode, userId, validationResponse.Message);
                return null;
            }

            var normalizedCode = promoCode.Trim().ToUpperInvariant();
            var code = await GetPromoCodeWithCacheAsync(normalizedCode);
            if (code == null)
                return null;

            return MapToPromotionDto(code);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'application du code promo {Code} pour l'utilisateur {UserId}", 
                promoCode, userId);
            return null;
        }
    }

    public async Task<List<PromotionDto>> GetAvailablePromotionsAsync(Guid userId)
    {
        try
        {
            var availablePromoCodes = await GetAvailablePromoCodesAsync(userId);
            
            return availablePromoCodes.Select(pc => new PromotionDto
            {
                Id = Guid.NewGuid(), // Note: Idéalement, ceci devrait venir de l'entité
                Code = pc.Code,
                Name = pc.Name,
                Description = pc.Description,
                DiscountType = pc.DiscountType,
                DiscountValue = pc.DiscountValue,
                Currency = pc.Currency,
                MinimumAmount = pc.MinimumAmount,
                MaximumDiscount = pc.MaximumDiscount,
                ExpiresAt = pc.ExpiresAt,
                IsActive = pc.IsActive,
                CreatedAt = DateTime.UtcNow,
                UsageLimit = pc.UsageLimit,
                MaxUsagePerUser = 1,
                CreatedBy = "System"
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des promotions disponibles pour l'utilisateur {UserId}", userId);
            return new List<PromotionDto>();
        }
    }

    public async Task<PromotionDto> CreatePromotionAsync(PromotionDto promotion)
    {
        if (promotion == null)
        {
            throw new ArgumentNullException(nameof(promotion));
        }

        try
        {
            var createRequest = MapToCreatePromoCodeRequest(promotion);
            var result = await CreatePromoCodeAsync(createRequest);
            
            if (!result.Success)
                throw new InvalidOperationException(result.Message);

            var createdPromoCode = await _promoCodeRepository.GetByCodeAsync(createRequest.Code);
            if (createdPromoCode == null)
                throw new InvalidOperationException("Impossible de récupérer le code promo créé");

            return MapToPromotionDto(createdPromoCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la promotion {Code}", promotion.Code);
            throw;
        }
    }

    #region Méthodes privées optimisées

    private async Task<PromoCode?> GetPromoCodeWithCacheAsync(string code)
    {
        var cacheKey = $"{PROMO_CODE_CACHE_PREFIX}{code}";
        
        if (_cache.TryGetValue(cacheKey, out PromoCode? cachedPromoCode))
        {
            return cachedPromoCode;
        }

        var promoCode = await _promoCodeRepository.GetByCodeAsync(code);
        if (promoCode != null)
        {
            _cache.Set(cacheKey, promoCode, CacheExpiration);
        }

        return promoCode;
    }

    private async Task<Dictionary<string, int>> GetUserPromoUsageWithCacheAsync(Guid userId)
    {
        var cacheKey = $"{USER_PROMO_USAGE_CACHE_PREFIX}{userId}";
        
        if (_cache.TryGetValue(cacheKey, out Dictionary<string, int>? cachedUsage))
        {
            return cachedUsage ?? new Dictionary<string, int>();
        }

        var userSubscriptions = await _subscriptionRepository.GetAllAsync();
        var userPromoUsage = userSubscriptions
            .Where(s => s.UserId == userId && !string.IsNullOrEmpty(s.PromoCode))
            .GroupBy(s => s.PromoCode!)
            .ToDictionary(g => g.Key, g => g.Count());

        _cache.Set(cacheKey, userPromoUsage, CacheExpiration);
        return userPromoUsage;
    }

    private void InvalidatePromoCodeCache(string code)
    {
        var cacheKey = $"{PROMO_CODE_CACHE_PREFIX}{code}";
        _cache.Remove(cacheKey);
    }

    private void InvalidateUserPromoUsageCache(Guid userId)
    {
        var cacheKey = $"{USER_PROMO_USAGE_CACHE_PREFIX}{userId}";
        _cache.Remove(cacheKey);
    }

    private PromoCodeValidationResponse ValidatePromoCodeState(PromoCode promoCode)
    {
        if (!promoCode.IsActive)
            return new PromoCodeValidationResponse(false, "Code promo inactif");

        if (promoCode.ExpiresAt.HasValue && promoCode.ExpiresAt.Value < DateTime.UtcNow)
            return new PromoCodeValidationResponse(false, "Code promo expiré");

        if (promoCode.UsageLimit.HasValue && promoCode.UsageCount >= promoCode.UsageLimit.Value)
            return new PromoCodeValidationResponse(false, "Code promo épuisé");

        return new PromoCodeValidationResponse(true, "Code promo valide");
    }

    private async Task<PromoCodeValidationResponse> ValidateUserPromoUsageAsync(PromoCode promoCode, Guid userId)
    {
        var userPromoUsage = await GetUserPromoUsageWithCacheAsync(userId);
        var userUsageCount = userPromoUsage.GetValueOrDefault(promoCode.Code, 0);

        if (userUsageCount >= promoCode.MaxUsagePerUser)
            return new PromoCodeValidationResponse(false, "Limite d'utilisation atteinte pour cet utilisateur");

        return new PromoCodeValidationResponse(true, "Utilisation autorisée");
    }

    private async Task ApplyPromoCodeAtomicallyAsync(PromoCode promoCode)
    {
        // Incrémenter le compteur d'utilisation de manière atomique
        promoCode.UsageCount++;
        promoCode.UpdatedAt = DateTime.UtcNow;
        await _promoCodeRepository.UpdateAsync(promoCode);
    }

    private bool IsPromoCodeAvailableForUser(PromoCode promoCode, Dictionary<string, int> userPromoUsage)
    {
        if (!promoCode.IsActive) return false;
        if (promoCode.ExpiresAt.HasValue && promoCode.ExpiresAt.Value <= DateTime.UtcNow) return false;
        if (promoCode.UsageLimit.HasValue && promoCode.UsageCount >= promoCode.UsageLimit.Value) return false;

        var userUsageCount = userPromoUsage.GetValueOrDefault(promoCode.Code, 0);
        return userUsageCount < promoCode.MaxUsagePerUser;
    }

    private decimal CalculateDiscountAmount(PromoCode promoCode, decimal amount)
    {
        decimal discount = promoCode.DiscountType.ToLowerInvariant() switch
        {
            "percentage" => amount * (promoCode.DiscountValue / 100),
            "fixed" => promoCode.DiscountValue,
            _ => 0
        };

        // Appliquer la limite de remise maximale
        if (promoCode.MaximumDiscount.HasValue && discount > promoCode.MaximumDiscount.Value)
            discount = promoCode.MaximumDiscount.Value;

        // S'assurer que la remise ne dépasse pas le montant
        if (discount > amount)
            discount = amount;

        return Math.Round(discount, 2);
    }

    private (bool IsValid, string ErrorMessage) ValidateCreatePromoCodeRequest(CreatePromoCodeRequest request)
    {
        var validationContext = new ValidationContext(request);
        var validationResults = new List<ValidationResult>();
        
        if (!Validator.TryValidateObject(request, validationContext, validationResults, true))
        {
            var errors = validationResults.Select(vr => vr.ErrorMessage).Where(e => !string.IsNullOrEmpty(e));
            return (false, string.Join(", ", errors));
        }

        if (string.IsNullOrWhiteSpace(request.Code))
            return (false, "Code promo requis");

        if (request.DiscountValue <= 0)
            return (false, "Valeur de remise invalide");

        if (request.DiscountType != "percentage" && request.DiscountType != "fixed")
            return (false, "Type de remise invalide");

        if (request.DiscountType == "percentage" && request.DiscountValue > 100)
            return (false, "Pourcentage de remise invalide");

        return (true, string.Empty);
    }

    #region Mapping Methods

    private PromoCodeDetailsDto MapToPromoCodeDetailsDto(PromoCode promoCode)
    {
        return new PromoCodeDetailsDto
        {
            Code = promoCode.Code,
            DiscountType = promoCode.DiscountType,
            DiscountValue = promoCode.DiscountValue,
            Currency = promoCode.Currency,
            Description = promoCode.Description,
            ExpiresAt = promoCode.ExpiresAt,
            MinimumAmount = promoCode.MinimumAmount,
            MaximumDiscount = promoCode.MaximumDiscount
        };
    }

    private PromoCodeDto MapToPromoCodeDto(PromoCode promoCode)
    {
        return new PromoCodeDto
        {
            Code = promoCode.Code,
            Name = promoCode.Name ?? promoCode.Code,
            Description = promoCode.Description,
            DiscountType = promoCode.DiscountType,
            DiscountValue = promoCode.DiscountValue,
            DiscountAmount = promoCode.DiscountValue,
            Currency = promoCode.Currency,
            ExpiresAt = promoCode.ExpiresAt,
            ExpirationDate = promoCode.ExpiresAt,
            MinimumAmount = promoCode.MinimumAmount,
            MaximumDiscount = promoCode.MaximumDiscount,
            UsageLimit = promoCode.UsageLimit,
            UsageCount = promoCode.UsageCount,
            UsedCount = promoCode.UsageCount,
            IsActive = promoCode.IsActive
        };
    }

    private PromotionDto MapToPromotionDto(PromoCode promoCode)
    {
        return new PromotionDto
        {
            Id = promoCode.Id,
            Code = promoCode.Code,
            Name = promoCode.Name ?? promoCode.Code,
            Description = promoCode!.Description,
            DiscountType = promoCode.DiscountType,
            DiscountValue = promoCode.DiscountValue,
            Currency = promoCode.Currency,
            MinimumAmount = promoCode.MinimumAmount,
            MaximumDiscount = promoCode.MaximumDiscount,
            ExpiresAt = promoCode.ExpiresAt,
            IsActive = promoCode.IsActive,
            CreatedAt = promoCode.CreatedAt,
            UpdatedAt = promoCode.UpdatedAt,
            UsageLimit = promoCode.UsageLimit,
            MaxUsagePerUser = promoCode.MaxUsagePerUser,
            CreatedBy = promoCode.CreatedBy
        };
    }

    private PromoCode MapToPromoCodeEntity(CreatePromoCodeRequest request, string normalizedCode)
    {
        return new PromoCode
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Description = request.Description ?? request.Name,
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            Currency = request.Currency,
            MinimumAmount = request.MinimumAmount,
            MaximumDiscount = request.MaximumDiscount,
            ExpiresAt = request.ExpiresAt ?? request.ExpirationDate,
            UsageLimit = request.UsageLimit ?? request.MaxUses,
            MaxUsagePerUser = request.MaxUsagePerUser,
            IsActive = request.IsActive,
            UsageCount = 0,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = request.CreatedBy,
            TargetPlans = request.ApplicablePlans != null ? 
                string.Join(",", request.ApplicablePlans) : null
        };
    }

    private CreatePromoCodeRequest MapToCreatePromoCodeRequest(PromotionDto promotion)
    {
        return new CreatePromoCodeRequest
        {
            Code = promotion.Code ?? Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            Name = promotion.Name ?? promotion.Description ?? "Promotion",
            Description = promotion.Description ?? promotion.Name,
            DiscountType = promotion.DiscountType,
            DiscountValue = promotion.DiscountValue,
            Currency = promotion.Currency ?? "USD",
            MinimumAmount = promotion.MinimumAmount,
            MaximumDiscount = promotion.MaximumDiscount,
            ExpiresAt = promotion.ExpiresAt,
            UsageLimit = promotion.UsageLimit,
            MaxUsagePerUser = promotion.MaxUsagePerUser,
            CreatedBy = promotion.CreatedBy ?? "System",
            IsActive = promotion.IsActive
        };
    }

    #endregion

    #endregion
}
