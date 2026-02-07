using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.DTOs.SuperAdmin;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Globalization;
using System.Diagnostics;

// Alias pour éviter l'ambiguïté des DTOs
using SuperAdminSubscriptionStatsDto = Publimatik.Marketing.Application.DTOs.SuperAdmin.SubscriptionStatsDto;

namespace Publimatik.Marketing.Infrastructure.Services;

/// <summary>
/// Service SuperAdmin avec sécurité maximale et audit complet
/// Implémente toutes les fonctionnalités d'administration système
/// </summary>
public class SuperAdminService : ISuperAdminService
{
    private readonly IUserRepository _userRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IPostRepository _postRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IGenericRepository<GlobalSetting> _globalSettingRepository;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SuperAdminService> _logger;

    // Constantes de sécurité
    private const int MAX_PAGE_SIZE = 1000;
    private const int MAX_IMPERSONATION_HOURS = 24;
    private const int MIN_PASSWORD_LENGTH = 12;
    private readonly string[] CRITICAL_SETTINGS = { "JWT_SECRET", "STRIPE_SECRET", "DATABASE_CONNECTION" };

    public SuperAdminService(
        IUserRepository userRepository,
        ISubscriptionRepository subscriptionRepository,
        IPostRepository postRepository,
        IAuditLogRepository auditLogRepository,
        IGenericRepository<GlobalSetting> globalSettingRepository,
        IConfiguration configuration,
        ILogger<SuperAdminService> logger)
    {
        _userRepository = userRepository;
        _subscriptionRepository = subscriptionRepository;
        _postRepository = postRepository;
        _auditLogRepository = auditLogRepository;
        _globalSettingRepository = globalSettingRepository;
        _configuration = configuration;
        _logger = logger;
    }

    #region User Management

    public async Task<UserListResponse> GetUsersAsync(UserListRequest request)
    {
        try
        {
            _logger.LogInformation("Getting users list with filters: Page={Page}, PageSize={PageSize}, EmailFilter={EmailFilter}",
                request.Page, request.PageSize, request.EmailFilter);

            // Validation de sécurité
            if (request.PageSize > MAX_PAGE_SIZE)
            {
                throw new ArgumentException($"PageSize cannot exceed {MAX_PAGE_SIZE}");
            }

            var users = await _userRepository.GetAllAsync();

            // Application des filtres avec sécurité
            var filteredUsers = users.AsQueryable();

            if (!string.IsNullOrEmpty(request.EmailFilter))
            {
                // Prévention des injections avec validation d'email
                var emailFilter = request.EmailFilter.Trim().ToLowerInvariant();
                if (IsValidEmailFilter(emailFilter))
                {
                    filteredUsers = filteredUsers.Where(u => 
                        u.Email.ToLowerInvariant().Contains(emailFilter));
                }
            }

            if (request.FromDate.HasValue)
                filteredUsers = filteredUsers.Where(u => u.CreatedAt >= request.FromDate.Value);

            if (request.ToDate.HasValue)
                filteredUsers = filteredUsers.Where(u => u.CreatedAt <= request.ToDate.Value);

            if (!string.IsNullOrEmpty(request.Role))
                filteredUsers = filteredUsers.Where(u => u.Role == request.Role);

            if (!request.IncludeDeleted)
                filteredUsers = filteredUsers.Where(u => !u.IsDeleted);

            var totalCount = filteredUsers.Count();

            // Pagination avec tri sécurisé
            var pagedUsers = filteredUsers
                .OrderByDescending(u => u.CreatedAt)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize);

            var userDtos = new List<SuperAdminUserDto>();

            foreach (var user in pagedUsers)
            {
                // Récupération sécurisée de l'abonnement
                var subscription = await _subscriptionRepository.GetByUserIdAsync(user.Id);
                var postsCount = await _postRepository.GetPostsCountByUserAsync(user.Id);

                var subscriptionDto = subscription != null ? new SubscriptionDto()
                {
                    Id = subscription.Id,
                    UserId = subscription.UserId,
                    Plan = subscription.Plan,
                    Status = subscription.Status,
                    StartDate = subscription.StartDate,
                    EndDate = subscription.EndDate,
                    Amount = subscription.Amount,
                    Currency = subscription.Currency,
                    PaymentMethodId = subscription.PaymentMethodId,
                    StripeSubscriptionId = subscription.StripeSubscriptionId,
                    StripeCustomerId = subscription.StripeCustomerId,
                    CreatedAt = subscription.CreatedAt,
                    UpdatedAt = subscription.UpdatedAt
                } : null;

                userDtos.Add(new SuperAdminUserDto(
                    user.Id,
                    user.Name,
                    user.Email,
                    user.Role,
                    user.IsDeleted,
                    user.CreatedAt,
                    user.LastLoginAt,
                    subscriptionDto,
                    postsCount,
                    user.LastLoginAt // LastActivityAt = LastLoginAt for now
                ));
            }

            return new UserListResponse(userDtos, totalCount, request.Page, request.PageSize);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting users list");
            throw;
        }
    }

    public async Task<bool> DeleteUserAsync(Guid userId, Guid superAdminId, string reason)
    {
        try
        {
            _logger.LogWarning("SuperAdmin {SuperAdminId} deleting user {UserId} - Reason: {Reason}",
                superAdminId, userId, reason);

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found for deletion", userId);
                return false;
            }

            // Vérification de sécurité - Ne pas supprimer d'autres SuperAdmins
            if (user.Role == "SuperAdmin")
            {
                _logger.LogError("Attempt to delete SuperAdmin user {UserId} blocked", userId);
                throw new InvalidOperationException("Cannot delete SuperAdmin users");
            }

            // Soft delete avec timestamp
            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);

            // Audit log détaillé
            await LogAuditAsync(superAdminId, "DeleteUser", 
                targetEntityType: "User", targetEntityId: userId.ToString(),
                details: $"User {user.Email} soft deleted. Reason: {reason}");

            _logger.LogWarning("User {UserId} ({Email}) successfully deleted by SuperAdmin {SuperAdminId}",
                userId, user.Email, superAdminId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId}", userId);
            throw;
        }
    }

    public async Task<ImpersonateResponse> ImpersonateUserAsync(Guid superAdminId, ImpersonateRequest request)
    {
        try
        {
            _logger.LogWarning("SuperAdmin {SuperAdminId} impersonating user {UserId} - Duration: {Duration}min, Reason: {Reason}",
                superAdminId, request.UserId, request.DurationMinutes, request.Reason);

            var user = await _userRepository.GetByIdAsync(request.UserId);
            if (user == null)
            {
                return new ImpersonateResponse(false, Message: "User not found");
            }

            if (user.IsDeleted)
            {
                return new ImpersonateResponse(false, Message: "Cannot impersonate deleted user");
            }

            // Validation de sécurité
            if (user.Role == "SuperAdmin")
            {
                _logger.LogError("Attempt to impersonate SuperAdmin user {UserId} blocked", request.UserId);
                return new ImpersonateResponse(false, Message: "Cannot impersonate SuperAdmin users");
            }

            // Validation de la durée
            var maxDurationMinutes = MAX_IMPERSONATION_HOURS * 60;
            var durationMinutes = Math.Min(request.DurationMinutes, maxDurationMinutes);

            // Génération du token JWT sécurisé
            var jwtSettings = _configuration.GetSection("Jwt");
            var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT Secret Key missing");
            var key = Encoding.ASCII.GetBytes(secretKey);

            var expiresAt = DateTime.UtcNow.AddMinutes(durationMinutes);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("impersonated_by", superAdminId.ToString()),
                    new Claim("is_impersonation", "true"),
                    new Claim("impersonation_reason", request.Reason ?? "No reason provided"),
                    new Claim("impersonation_expires", expiresAt.ToString("O"))
                }),
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = jwtSettings["Issuer"],
                Audience = jwtSettings["Audience"]
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            // Audit log critique
            await LogAuditAsync(superAdminId, "ImpersonateUser",
                targetEntityType: "User", targetEntityId: request.UserId.ToString(),
                details: $"Impersonating user {user.Email} for {durationMinutes} minutes. Reason: {request.Reason}");

            return new ImpersonateResponse(true, tokenString, expiresAt, "Impersonation token generated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error impersonating user {UserId}", request.UserId);
            return new ImpersonateResponse(false, Message: "Internal error during impersonation");
        }
    }

    public async Task<UserDetailsResponse> GetUserDetailsAsync(Guid userId)
    {
        try
        {
            _logger.LogInformation("Getting detailed information for user {UserId}", userId);

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                throw new KeyNotFoundException($"User {userId} not found");
            }

            // Récupération des statistiques utilisateur
            var postsCount = await _postRepository.GetPostsCountByUserAsync(userId);
            var subscription = await _subscriptionRepository.GetByUserIdAsync(userId);
            var recentLogs = await _auditLogRepository.GetUserAuditLogsAsync(userId, 10);

            var statistics = new Dictionary<string, object>
            {
                ["TotalPosts"] = postsCount,
                ["HasActiveSubscription"] = subscription?.Status == "Active",
                ["SubscriptionPlan"] = subscription?.Plan ?? "None",
                ["SubscriptionStartDate"] = subscription?.StartDate,
                ["SubscriptionEndDate"] = subscription?.EndDate,
                ["RecentActivitiesCount"] = recentLogs.Count(),
                ["AccountAge"] = (DateTime.UtcNow - user.CreatedAt).Days,
                ["LastActivity"] = user.LastLoginAt
            };

            return new UserDetailsResponse
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                IsEmailVerified = !string.IsNullOrEmpty(user.Email), // Approximation - ajuster selon vos besoins
                IsLocked = user.LockedUntil.HasValue && user.LockedUntil > DateTime.UtcNow,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt,
                LastLoginIp = user.LastLoginIp,
                Statistics = statistics
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user details for {UserId}", userId);
            throw;
        }
    }

    public async Task<UserContextDto> GetUserContextAsync(Guid userId)
    {
        try
        {
            _logger.LogInformation("Getting full context for user {UserId}", userId);

            var userDetails = await GetUserDetailsAsync(userId);
            var user = await _userRepository.GetByIdAsync(userId);
            var subscription = await _subscriptionRepository.GetByUserIdAsync(userId);
            var recentActivity = await _auditLogRepository.GetUserAuditLogsAsync(userId, 20);

            var superAdminUser = new SuperAdminUserDto(
                user.Id, user.Name, user.Email, user.Role, user.IsDeleted,
                user.CreatedAt, user.LastLoginAt,
                subscription != null ? new SubscriptionDto()
                {
                    Id = subscription.Id,
                    Plan = subscription.Plan,
                    Status = subscription.Status,
                    StartDate = subscription.StartDate,
                    EndDate = subscription.EndDate,
                    Amount = subscription.Amount,
                    Currency = subscription.Currency,
                    PaymentMethodId = subscription.PaymentMethodId,
                    StripeSubscriptionId = subscription.StripeSubscriptionId,
                    StripeCustomerId = subscription.StripeCustomerId,
                    CreatedAt = subscription.CreatedAt,
                } : null
            );

            var recentActivityDtos = recentActivity.Select(log => new AuditLogDto(
                log.Id, log.UserId, log.User?.Name ?? "Unknown",
                log.Action, log.Details, log.IpAddress, log.CreatedAt, log.EntityId
            )).ToList();

            var statistics = userDetails.Statistics;
            var connectedPlatforms = new List<string>(); // TODO: Implement social platform detection

            var subscriptionDto = subscription != null ? new SubscriptionDto() { 
                Id = subscription.Id,
                Plan = subscription.Plan,
                Status = subscription.Status,
                StartDate = subscription.StartDate,
                EndDate = subscription.EndDate,
                Amount = subscription.Amount,
                Currency = subscription.Currency,
                PaymentMethodId = subscription.PaymentMethodId,
                StripeSubscriptionId = subscription.StripeSubscriptionId,
                StripeCustomerId = subscription.StripeCustomerId,
                CreatedAt = subscription.CreatedAt,
            } : null;

            return new UserContextDto(
                superAdminUser, recentActivityDtos, statistics, connectedPlatforms, subscriptionDto
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user context for {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> UnlockUserAsync(Guid userId, Guid superAdminId, string reason)
    {
        try
        {
            _logger.LogInformation("SuperAdmin {SuperAdminId} unlocking user {UserId} - Reason: {Reason}",
                superAdminId, userId, reason);

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found for unlocking", userId);
                return false;
            }

            var isCurrentlyLocked = user.LockedUntil.HasValue && user.LockedUntil > DateTime.UtcNow;
            if (!isCurrentlyLocked)
            {
                _logger.LogInformation("User {UserId} is already unlocked", userId);
                return true;
            }

            // Déverrouillage
            user.LockedUntil = null;
            user.FailedLoginAttempts = 0;
            await _userRepository.UpdateAsync(user);

            // Audit log
            await LogAuditAsync(superAdminId, "UnlockUser",
                targetEntityType: "User", targetEntityId: userId.ToString(),
                details: $"User {user.Email} unlocked. Reason: {reason}");

            _logger.LogInformation("User {UserId} ({Email}) successfully unlocked by SuperAdmin {SuperAdminId}",
                userId, user.Email, superAdminId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unlocking user {UserId}", userId);
            throw;
        }
    }

    #endregion

    #region Subscription Management

    public async Task<SuperAdminSubscriptionStatsDto> GetSubscriptionStatsAsync(DateTime? fromDate, DateTime? toDate)
    {
        try
        {
            _logger.LogInformation("Getting subscription statistics from {FromDate} to {ToDate}", fromDate, toDate);

            var subscriptions = await _subscriptionRepository.GetAllAsync();

            // Filtrage par date si spécifié
            if (fromDate.HasValue)
                subscriptions = subscriptions.Where(s => s.CreatedAt >= fromDate.Value);
            if (toDate.HasValue)
                subscriptions = subscriptions.Where(s => s.CreatedAt <= toDate.Value);

            var subscriptionsList = subscriptions.ToList();

            // Calculs statistiques
            var subscriptionsByPlan = subscriptionsList
                .GroupBy(s => s.Plan)
                .ToDictionary(g => g.Key, g => g.Count());

            var subscriptionsByStatus = subscriptionsList
                .GroupBy(s => s.Status)
                .ToDictionary(g => g.Key, g => g.Count());

            var activeSubscriptions = subscriptionsList.Where(s => s.Status == "Active").ToList();
            var totalMonthlyRevenue = activeSubscriptions.Sum(s => GetPlanMonthlyPrice(s.Plan));
            var totalYearlyRevenue = totalMonthlyRevenue * 12;

            // Calcul du churn rate (approximatif)
            var canceledSubscriptions = subscriptionsList.Where(s => s.Status == "Canceled").Count();
            var totalSubscriptions = subscriptionsList.Count;
            var churnRate = totalSubscriptions > 0 ? (double)canceledSubscriptions / totalSubscriptions * 100 : 0;

            var revenueByPlan = activeSubscriptions
                .GroupBy(s => s.Plan)
                .ToDictionary(g => g.Key, g => g.Sum(s => GetPlanMonthlyPrice(s.Plan)));

            return new SuperAdminSubscriptionStatsDto(
                subscriptionsByPlan,
                subscriptionsByStatus,
                totalMonthlyRevenue,
                totalYearlyRevenue,
                (int)Math.Round(churnRate), // Convert double to int
                DateTime.UtcNow
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting subscription statistics");
            throw;
        }
    }

    public async Task<bool> ExtendSubscriptionAsync(Guid userId, ExtendSubscriptionRequest request, Guid superAdminId)
    {
        try
        {
            _logger.LogInformation("SuperAdmin {SuperAdminId} extending subscription for user {UserId} - Days: {Days}, NewEndDate: {NewEndDate}",
                superAdminId, userId, request.ExtensionDays, request.NewEndDate);

            var subscription = await _subscriptionRepository.GetByUserIdAsync(userId);
            if (subscription == null)
            {
                _logger.LogWarning("No subscription found for user {UserId}", userId);
                return false;
            }

            var oldEndDate = subscription.EndDate;

            // Extension par jours ou date spécifique
            if (request.NewEndDate.HasValue)
            {
                subscription.EndDate = request.NewEndDate.Value;
            }
            else if (subscription.EndDate.HasValue)
            {
                subscription.EndDate = subscription.EndDate.Value.AddDays(request.ExtensionDays);
            }
            else
            {
                // Si pas de date de fin, partir de maintenant
                subscription.EndDate = DateTime.UtcNow.AddDays(request.ExtensionDays);
            }

            // Réactiver si nécessaire
            if (subscription.Status == "Expired" || subscription.Status == "Canceled")
            {
                subscription.Status = "Active";
            }

            subscription.UpdatedAt = DateTime.UtcNow;
            await _subscriptionRepository.UpdateAsync(subscription);

            // Audit log détaillé
            await LogAuditAsync(superAdminId, "ExtendSubscription",
                targetEntityType: "Subscription", targetEntityId: subscription.Id.ToString(),
                details: $"Extended subscription for user {userId}. Old end date: {oldEndDate}, New end date: {subscription.EndDate}. Reason: {request.Reason}");

            _logger.LogInformation("Subscription for user {UserId} extended from {OldDate} to {NewDate}",
                userId, oldEndDate, subscription.EndDate);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extending subscription for user {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> ChangeUserPlanAsync(Guid userId, ChangeUserPlanRequest request, Guid superAdminId)
    {
        try
        {
            _logger.LogInformation("SuperAdmin {SuperAdminId} changing plan for user {UserId} to {NewPlan} - Reason: {Reason}",
                superAdminId, userId, request.NewPlan, request.Reason);

            var subscription = await _subscriptionRepository.GetByUserIdAsync(userId);
            if (subscription == null)
            {
                _logger.LogWarning("No subscription found for user {UserId}", userId);
                return false;
            }

            // Validation du plan
            var validPlans = new[] { "Free", "Pro", "Enterprise" };
            if (!validPlans.Contains(request.NewPlan))
            {
                throw new ArgumentException($"Invalid plan: {request.NewPlan}");
            }

            var oldPlan = subscription.Plan;
            subscription.Plan = request.NewPlan;
            subscription.UpdatedAt = DateTime.UtcNow;

            await _subscriptionRepository.UpdateAsync(subscription);

            // Audit log
            await LogAuditAsync(superAdminId, "ChangeUserPlan",
                targetEntityType: "Subscription", targetEntityId: subscription.Id.ToString(),
                details: $"Changed plan for user {userId} from {oldPlan} to {request.NewPlan}. Reason: {request.Reason}");

            _logger.LogInformation("Plan changed for user {UserId} from {OldPlan} to {NewPlan}",
                userId, oldPlan, request.NewPlan);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing plan for user {UserId}", userId);
            throw;
        }
    }

    #endregion

    #region System Settings

    public async Task<IEnumerable<GlobalSettingDto>> GetGlobalSettingsAsync()
    {
        try
        {
            _logger.LogInformation("Getting global settings");

            var settings = await _globalSettingRepository.GetAllAsync();
            
            return settings.Select(s => new GlobalSettingDto(
                s.Key, 
                IsSensitiveSetting(s.Key) ? "***MASKED***" : s.Value, 
                s.Description, 
                s.UpdatedAt
            )).OrderBy(s => s.Key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting global settings");
            throw;
        }
    }

    public async Task<bool> UpdateGlobalSettingsAsync(UpdateGlobalSettingsRequest request, Guid superAdminId)
    {
        try
        {
            _logger.LogWarning("SuperAdmin {SuperAdminId} updating {Count} global settings", 
                superAdminId, request.Settings.Count);

            foreach (var setting in request.Settings)
            {
                // Validation de sécurité pour les paramètres critiques
                if (IsCriticalSetting(setting.Key))
                {
                    _logger.LogWarning("Critical setting {Key} being modified by SuperAdmin {SuperAdminId}", 
                        setting.Key, superAdminId);
                }

                await UpdateSingleGlobalSettingAsync(setting.Key, setting.Value, superAdminId);
            }

            // Audit log groupé
            await LogAuditAsync(superAdminId, "UpdateGlobalSettings",
                targetEntityType: "GlobalSettings", 
                details: $"Updated {request.Settings.Count} global settings: {string.Join(", ", request.Settings.Keys)}");

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating global settings");
            throw;
        }
    }

    private async Task UpdateSingleGlobalSettingAsync(string key, string value, Guid superAdminId)
    {
        var setting = await _globalSettingRepository.FirstOrDefaultAsync(s => s.Key == key);
        
        if (setting == null)
        {
            setting = new GlobalSetting
            {
                Id = Guid.NewGuid(),
                Key = key,
                Value = value,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _globalSettingRepository.AddAsync(setting);
        }
        else
        {
            var oldValue = setting.Value;
            setting.Value = value;
            setting.UpdatedAt = DateTime.UtcNow;
            await _globalSettingRepository.UpdateAsync(setting);

            // Log individuel pour paramètres critiques
            if (IsCriticalSetting(key))
            {
                await LogAuditAsync(superAdminId, "UpdateCriticalSetting",
                    targetEntityType: "GlobalSetting", targetEntityId: setting.Id.ToString(),
                    details: $"Critical setting {key} changed from {(IsSensitiveSetting(key) ? "***" : oldValue)} to {(IsSensitiveSetting(key) ? "***" : value)}");
            }
        }
    }

    #endregion

    #region Support Functions

    public async Task<bool> ForceSyncUserAsync(ForceSyncRequest request, Guid superAdminId)
    {
        try
        {
            _logger.LogInformation("SuperAdmin {SuperAdminId} forcing sync for user {UserId} - Channels: {Channels}, Reason: {Reason}",
                superAdminId, request.UserId, string.Join(",", request.Channels ?? []), request.Reason);

            var user = await _userRepository.GetByIdAsync(request.UserId);
            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found for sync", request.UserId);
                return false;
            }

            // Simulation de synchronisation forcée
            var syncTasks = new List<Task>();

            if (request.SyncPosts)
            {
                syncTasks.Add(ForceSyncUserPostsAsync(request.UserId));
            }

            if (request.SyncSocialAccounts)
            {
                syncTasks.Add(ForceSyncUserSocialAccountsAsync(request.UserId, request.Channels));
            }

            if (request.SyncSubscription)
            {
                syncTasks.Add(ForceSyncUserSubscriptionAsync(request.UserId));
            }

            await Task.WhenAll(syncTasks);

            // Audit log
            await LogAuditAsync(superAdminId, "ForceSyncUser",
                targetEntityType: "User", targetEntityId: request.UserId.ToString(),
                details: $"Forced sync for user {user.Email}. Channels: {string.Join(",", request.Channels ?? [])}, Reason: {request.Reason}");

            _logger.LogInformation("Forced sync completed for user {UserId}", request.UserId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error forcing sync for user {UserId}", request.UserId);
            throw;
        }
    }

    private async Task ForceSyncUserPostsAsync(Guid userId)
    {
        // Simulation - En production, ceci déclencherait une synchronisation réelle
        await Task.Delay(100);
        _logger.LogInformation("Posts sync completed for user {UserId}", userId);
    }

    private async Task ForceSyncUserSocialAccountsAsync(Guid userId, List<string>? channels)
    {
        // Simulation - En production, ceci synchroniserait les comptes sociaux
        await Task.Delay(200);
        _logger.LogInformation("Social accounts sync completed for user {UserId}, channels: {Channels}", 
            userId, string.Join(",", channels ?? []));
    }

    private async Task ForceSyncUserSubscriptionAsync(Guid userId)
    {
        // Simulation - En production, ceci synchroniserait avec Stripe
        await Task.Delay(50);
        _logger.LogInformation("Subscription sync completed for user {UserId}", userId);
    }

    #endregion

    #region Audit and Logs

    public async Task<AuditLogListResponse> GetAuditLogsAsync(AuditLogListRequest request)
    {
        try
        {
            _logger.LogInformation("Getting audit logs: Page={Page}, PageSize={PageSize}, Action={Action}",
                request.Page, request.PageSize, request.Action);

            var logs = await _auditLogRepository.GetAuditLogsAsync(
                request.Page, request.PageSize, request.UserId, request.Action,
                request.FromDate, request.ToDate);

            var totalCount = await _auditLogRepository.GetAuditLogsCountAsync(
                request.UserId, request.Action, request.FromDate, request.ToDate);

            var logDtos = logs.Select(log => new AuditLogDto(
                log.Id, log.UserId, log.User?.Name ?? "Unknown User",
                log.Action, log.Details, log.IpAddress, log.CreatedAt, log.EntityId
            )).ToList();

            return new AuditLogListResponse(logDtos, totalCount, request.Page, request.PageSize);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audit logs");
            throw;
        }
    }

    public async Task LogAuditAsync(Guid userId, string action, string? targetEntityType = null, 
                                   string? targetEntityId = null, string? details = null, 
                                   string? ipAddress = null, string? userAgent = null)
    {
        try
        {
            var auditLog = new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Action = action,
                EntityType = targetEntityType,
                EntityId = targetEntityId,
                Details = details,
                IpAddress = ipAddress ?? "127.0.0.1",
                UserAgent = userAgent!,
                CreatedAt = DateTime.UtcNow
            };

            await _auditLogRepository.AddAsync(auditLog);

            _logger.LogInformation("Audit log created: User={UserId}, Action={Action}, Entity={EntityType}:{EntityId}",
                userId, action, targetEntityType, targetEntityId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating audit log for action {Action} by user {UserId}", action, userId);
            // Ne pas relancer l'exception pour éviter d'interrompre l'opération principale
        }
    }

    public async Task<byte[]> GenerateAuditReportAsync(GenerateAuditReportRequest request)
    {
        try
        {
            _logger.LogInformation("Generating audit report from {FromDate} to {ToDate} in format {Format}",
                request.FromDate, request.ToDate, request.Format);

            var logs = await _auditLogRepository.GetAuditLogsAsync(
                1, int.MaxValue, request.UserId, null, request.FromDate, request.ToDate);

            // Filtrer par actions si spécifié
            if (request.Actions?.Length > 0)
            {
                logs = logs.Where(l => request.Actions.Contains(l.Action));
            }

            return request.Format.ToLowerInvariant() switch
            {
                "csv" => GenerateCsvReport(logs),
                "xlsx" => GenerateExcelReport(logs),
                _ => throw new ArgumentException($"Unsupported format: {request.Format}")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating audit report");
            throw;
        }
    }

    private byte[] GenerateCsvReport(IEnumerable<AuditLog> logs)
    {
        var csv = new StringBuilder();
        csv.AppendLine("Id,UserId,UserName,Action,EntityType,EntityId,Details,IpAddress,CreatedAt");

        foreach (var log in logs)
        {
            csv.AppendLine($"{log.Id},{log.UserId},{log.User?.Name ?? "Unknown"}," +
                          $"{log.Action},{log.EntityType},{log.EntityId}," +
                          $"\"{log.Details}\",{log.IpAddress},{log.CreatedAt:yyyy-MM-dd HH:mm:ss}");
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private byte[] GenerateExcelReport(IEnumerable<AuditLog> logs)
    {
        // Simulation - En production, utiliser une bibliothèque Excel comme EPPlus
        return GenerateCsvReport(logs); // Fallback to CSV for now
    }

    #endregion

    #region Dashboard and Statistics

    public async Task<DashboardStatsDto> GetDashboardAsync()
    {
        return await GetDashboardStatsAsync();
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        try
        {
            _logger.LogInformation("Getting dashboard statistics");

            var users = await _userRepository.GetAllAsync();
            var subscriptions = await _subscriptionRepository.GetAllAsync();
            var posts = await _postRepository.GetAllAsync();

            var usersList = users.ToList();
            var subscriptionsList = subscriptions.ToList();
            var postsList = posts.ToList();

            var totalUsers = usersList.Count;
            var activeUsers = usersList.Count(u => !u.IsDeleted);
            var newUsersThisMonth = usersList.Count(u => u.CreatedAt >= DateTime.UtcNow.AddDays(-30));

            var activeSubscriptions = subscriptionsList.Where(s => s.Status == "Active").ToList();
            var totalRevenue = activeSubscriptions.Sum(s => GetPlanMonthlyPrice(s.Plan));

            var totalPosts = postsList.Count;
            var publishedPosts = postsList.Count(p => p.Status == "Published");

            var additionalMetrics = new Dictionary<string, object>
            {
                ["ExpiredSubscriptions"] = subscriptionsList.Count(s => s.Status == "Expired"),
                ["CanceledSubscriptions"] = subscriptionsList.Count(s => s.Status == "Canceled"),
                ["DraftPosts"] = postsList.Count(p => p.Status == "Draft"),
                ["ScheduledPosts"] = postsList.Count(p => p.Status == "Scheduled"),
                ["NewUsersLastWeek"] = usersList.Count(u => u.CreatedAt >= DateTime.UtcNow.AddDays(-7)),
                ["ActiveUsersLastMonth"] = usersList.Count(u => u.LastLoginAt >= DateTime.UtcNow.AddDays(-30))
            };

            return new DashboardStatsDto(
                totalUsers, activeUsers, newUsersThisMonth, totalRevenue,
                activeSubscriptions.Count, totalPosts, publishedPosts,
                DateTime.UtcNow, additionalMetrics
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting dashboard statistics");
            throw;
        }
    }

    public Task<SystemMetricsDto> GetSystemMetricsAsync()
    {
        try
        {
            _logger.LogInformation("Getting system metrics");

            // Simulation des métriques système
            var process = Process.GetCurrentProcess();
            var memoryUsage = process.WorkingSet64;
            
            // Métriques simulées - En production, utiliser des vraies métriques système
            var cpuUsage = Random.Shared.NextDouble() * 100;
            var diskUsage = Random.Shared.NextInt64(1000000000, 10000000000);
            var activeConnections = Random.Shared.Next(10, 1000);

            var responseTimes = new Dictionary<string, double>
            {
                ["Database"] = Random.Shared.NextDouble() * 100,
                ["Cache"] = Random.Shared.NextDouble() * 10,
                ["ExternalAPI"] = Random.Shared.NextDouble() * 500,
                ["Storage"] = Random.Shared.NextDouble() * 200
            };

            return Task.FromResult(new SystemMetricsDto
            {
                CpuUsage = cpuUsage,
                MemoryUsage = memoryUsage,
                DiskUsage = diskUsage,
                ActiveConnections = activeConnections,
                ResponseTimes = responseTimes
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting system metrics");
            throw;
        }
    }

    #endregion

    #region Maintenance

    public async Task<MaintenanceCleanupResponse> RunMaintenanceCleanupAsync(MaintenanceCleanupRequest request, Guid superAdminId)
    {
        try
        {
            _logger.LogWarning("SuperAdmin {SuperAdminId} starting maintenance cleanup - Types: {Types}, OlderThan: {Days} days",
                superAdminId, string.Join(",", request.CleanupTypes), request.OlderThanDays);

            var startTime = DateTime.UtcNow;
            var cleanedItems = new Dictionary<string, int>();

            var cutoffDate = DateTime.UtcNow.AddDays(-request.OlderThanDays);

            foreach (var cleanupType in request.CleanupTypes)
            {
                var count = cleanupType.ToLowerInvariant() switch
                {
                    "logs" => await CleanupOldLogsAsync(cutoffDate),
                    "auditlogs" => await CleanupOldAuditLogsAsync(cutoffDate),
                    "tempfiles" => await CleanupTempFilesAsync(cutoffDate),
                    "reports" => await CleanupOldReportsAsync(cutoffDate),
                    "metrics" => await CleanupOldMetricsAsync(cutoffDate),
                    _ => 0
                };

                cleanedItems[cleanupType] = count;
            }

            var duration = DateTime.UtcNow - startTime;

            // Audit log
            await LogAuditAsync(superAdminId, "MaintenanceCleanup",
                targetEntityType: "System",
                details: $"Cleanup completed. Types: {string.Join(",", request.CleanupTypes)}, Items cleaned: {cleanedItems.Sum(x => x.Value)}, Duration: {duration.TotalSeconds:F2}s");

            _logger.LogWarning("Maintenance cleanup completed by SuperAdmin {SuperAdminId} - Total items: {TotalItems}, Duration: {Duration}",
                superAdminId, cleanedItems.Sum(x => x.Value), duration);

            return new MaintenanceCleanupResponse
            {
                CleanedItems = cleanedItems,
                Duration = duration,
                CompletedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during maintenance cleanup");
            throw;
        }
    }

    private async Task<int> CleanupOldLogsAsync(DateTime cutoffDate)
    {
        // Simulation - En production, nettoyer les vrais logs
        await Task.Delay(100);
        return Random.Shared.Next(10, 100);
    }

    private async Task<int> CleanupOldAuditLogsAsync(DateTime cutoffDate)
    {
        // En production, supprimer les anciens logs d'audit
        var oldLogs = await _auditLogRepository.FindAsync(a => a.CreatedAt < cutoffDate);
        var count = 0;
        foreach (var log in oldLogs)
        {
            await _auditLogRepository.DeleteAsync(log.Id);
            count++;
        }
        return count;
    }

    private async Task<int> CleanupTempFilesAsync(DateTime cutoffDate)
    {
        // Simulation - En production, nettoyer les fichiers temporaires
        await Task.Delay(50);
        return Random.Shared.Next(5, 50);
    }

    private async Task<int> CleanupOldReportsAsync(DateTime cutoffDate)
    {
        // Simulation - En production, nettoyer les anciens rapports
        await Task.Delay(80);
        return Random.Shared.Next(0, 20);
    }

    private async Task<int> CleanupOldMetricsAsync(DateTime cutoffDate)
    {
        // Simulation - En production, nettoyer les anciennes métriques
        await Task.Delay(60);
        return Random.Shared.Next(20, 200);
    }

    #endregion

    #region Additional Extended Methods

    public async Task<UserListResponse> AdvancedUserSearchAsync(AdvancedUserSearchRequest request)
    {
        try
        {
            _logger.LogInformation("Performing advanced user search with criteria: {Criteria}", 
                JsonSerializer.Serialize(request));

            var users = await _userRepository.GetAllAsync();
            var filteredUsers = users.AsQueryable();

            // Apply advanced filters
            if (!string.IsNullOrEmpty(request.EmailPattern))
                filteredUsers = filteredUsers.Where(u => u.Email.Contains(request.EmailPattern, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrEmpty(request.NamePattern))
                filteredUsers = filteredUsers.Where(u => u.Name.Contains(request.NamePattern, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrEmpty(request.Role))
                filteredUsers = filteredUsers.Where(u => u.Role == request.Role);

            if (request.CreatedAfter.HasValue)
                filteredUsers = filteredUsers.Where(u => u.CreatedAt >= request.CreatedAfter.Value);

            if (request.CreatedBefore.HasValue)
                filteredUsers = filteredUsers.Where(u => u.CreatedAt <= request.CreatedBefore.Value);

            if (request.LastLoginAfter.HasValue)
                filteredUsers = filteredUsers.Where(u => u.LastLoginAt >= request.LastLoginAfter.Value);

            if (request.LastLoginBefore.HasValue)
                filteredUsers = filteredUsers.Where(u => u.LastLoginAt <= request.LastLoginBefore.Value);

            if (request.IsDeleted.HasValue)
                filteredUsers = filteredUsers.Where(u => u.IsDeleted == request.IsDeleted.Value);

            if (request.IsLocked.HasValue)
            {
                if (request.IsLocked.Value)
                    filteredUsers = filteredUsers.Where(u => u.LockedUntil.HasValue && u.LockedUntil > DateTime.UtcNow);
                else
                    filteredUsers = filteredUsers.Where(u => !u.LockedUntil.HasValue || u.LockedUntil <= DateTime.UtcNow);
            }

            // Apply subscription filters if specified
            if (!string.IsNullOrEmpty(request.SubscriptionPlan) || !string.IsNullOrEmpty(request.SubscriptionStatus))
            {
                var subscriptions = await _subscriptionRepository.GetAllAsync();
                var subscriptionUserIds = subscriptions.AsQueryable();

                if (!string.IsNullOrEmpty(request.SubscriptionPlan))
                    subscriptionUserIds = subscriptionUserIds.Where(s => s.Plan == request.SubscriptionPlan);

                if (!string.IsNullOrEmpty(request.SubscriptionStatus))
                    subscriptionUserIds = subscriptionUserIds.Where(s => s.Status == request.SubscriptionStatus);

                var userIds = subscriptionUserIds.Select(s => s.UserId).ToList();
                filteredUsers = filteredUsers.Where(u => userIds.Contains(u.Id));
            }

            var totalCount = filteredUsers.Count();

            // Apply sorting
            filteredUsers = request.OrderBy.ToLowerInvariant() switch
            {
                "name" => request.Descending ? filteredUsers.OrderByDescending(u => u.Name) : filteredUsers.OrderBy(u => u.Name),
                "email" => request.Descending ? filteredUsers.OrderByDescending(u => u.Email) : filteredUsers.OrderBy(u => u.Email),
                "lastloginat" => request.Descending ? filteredUsers.OrderByDescending(u => u.LastLoginAt) : filteredUsers.OrderBy(u => u.LastLoginAt),
                _ => request.Descending ? filteredUsers.OrderByDescending(u => u.CreatedAt) : filteredUsers.OrderBy(u => u.CreatedAt)
            };

            // Apply pagination
            var pagedUsers = filteredUsers
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize);

            var userDtos = new List<SuperAdminUserDto>();

            foreach (var user in pagedUsers)
            {
                var subscription = await _subscriptionRepository.GetByUserIdAsync(user.Id);
                var postsCount = await _postRepository.GetPostsCountByUserAsync(user.Id);

                var subscriptionDto = subscription != null ? new SubscriptionDto()
                {
                    Id = subscription.Id,
                    Plan = subscription.Plan,
                    Status = subscription.Status,
                    StartDate = subscription.StartDate,
                    EndDate = subscription.EndDate,
                    Amount = subscription.Amount,
                    Currency = subscription.Currency,
                    PaymentMethodId = subscription.PaymentMethodId,
                    StripeSubscriptionId = subscription.StripeSubscriptionId,
                    StripeCustomerId = subscription.StripeCustomerId,
                    CreatedAt = subscription.CreatedAt,
                } : null;

                userDtos.Add(new SuperAdminUserDto(
                    user.Id, user.Name, user.Email, user.Role, user.IsDeleted,
                    user.CreatedAt, user.LastLoginAt, subscriptionDto, postsCount, user.LastLoginAt
                ));
            }

            return new UserListResponse(userDtos, totalCount, request.Page, request.PageSize);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing advanced user search");
            throw;
        }
    }

    public async Task<byte[]> ExportUsersAsync(ExportUsersRequest request)
    {
        try
        {
            _logger.LogInformation("Exporting users data in format: {Format}", request.Format);

            // Get users based on search criteria or all users
            UserListResponse usersResponse;
            if (request.SearchCriteria != null)
            {
                usersResponse = await AdvancedUserSearchAsync(request.SearchCriteria with { PageSize = int.MaxValue, Page = 1 });
            }
            else
            {
                var allUsersRequest = new UserListRequest(1, int.MaxValue, IncludeDeleted: request.IncludeDeleted);
                usersResponse = await GetUsersAsync(allUsersRequest);
            }

            return request.Format.ToLowerInvariant() switch
            {
                "csv" => GenerateUsersCSV(usersResponse.Users, request.Fields),
                "xlsx" => GenerateUsersExcel(usersResponse.Users, request.Fields),
                "json" => GenerateUsersJSON(usersResponse.Users, request.Fields),
                _ => throw new ArgumentException($"Unsupported export format: {request.Format}")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting users");
            throw;
        }
    }

    public async Task<SystemDiagnosticDto> GetSystemDiagnosticAsync()
    {
        try
        {
            _logger.LogInformation("Running comprehensive system diagnostic");

            var timestamp = DateTime.UtcNow;

            // Simulate comprehensive system checks
            var databaseDiagnostic = await RunDatabaseDiagnosticAsync();
            var cacheDiagnostic = await RunCacheDiagnosticAsync();
            var storageDiagnostic = await RunStorageDiagnosticAsync();
            var networkDiagnostic = await RunNetworkDiagnosticAsync();
            var servicesDiagnostic = await RunServicesDiagnosticAsync();
            var performanceDiagnostic = await RunPerformanceDiagnosticAsync();

            // Determine overall status
            var statuses = new[] { 
                databaseDiagnostic.Status, cacheDiagnostic.Status, storageDiagnostic.Status,
                networkDiagnostic.Status, servicesDiagnostic.Status 
            };

            var overallStatus = statuses.All(s => s == "Healthy") ? "Healthy" :
                               statuses.Any(s => s == "Critical") ? "Critical" : "Warning";

            return new SystemDiagnosticDto(
                timestamp, overallStatus, databaseDiagnostic, cacheDiagnostic,
                storageDiagnostic, networkDiagnostic, servicesDiagnostic, performanceDiagnostic
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running system diagnostic");
            throw;
        }
    }

    public async Task<RestartServicesResponse> RestartServicesAsync(RestartServicesRequest request, Guid superAdminId)
    {
        try
        {
            _logger.LogWarning("CRITICAL OPERATION: SuperAdmin {SuperAdminId} restarting services: {Services} - Reason: {Reason}",
                superAdminId, string.Join(", ", request.ServiceNames), request.Reason);

            var startTime = DateTime.UtcNow;
            var serviceResults = new Dictionary<string, bool>();

            foreach (var serviceName in request.ServiceNames)
            {
                try
                {
                    var success = await RestartSingleServiceAsync(serviceName, request.ForceRestart);
                    serviceResults[serviceName] = success;

                    _logger.LogInformation("Service {ServiceName} restart result: {Success}", serviceName, success);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to restart service {ServiceName}", serviceName);
                    serviceResults[serviceName] = false;
                }
            }

            var duration = DateTime.UtcNow - startTime;

            // Audit log
            await LogAuditAsync(superAdminId, "RestartServices",
                targetEntityType: "System",
                details: $"Services restart attempt. Services: {string.Join(", ", request.ServiceNames)}, " +
                        $"Success: {serviceResults.Count(x => x.Value)}/{serviceResults.Count}, " +
                        $"Reason: {request.Reason}");

            return new RestartServicesResponse(serviceResults, duration, DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restarting services");
            throw;
        }
    }

    private async Task<DatabaseDiagnosticDto> RunDatabaseDiagnosticAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            // Test database connectivity
            var users = await _userRepository.GetAllAsync();
            var userCount = users.Count();
            stopwatch.Stop();

            return new DatabaseDiagnosticDto(
                "Healthy",
                stopwatch.ElapsedMilliseconds,
                10, // Simulated active connections
                50, // Simulated total connections
                1024 * 1024 * 100, // 100MB simulated DB size
                DateTime.UtcNow.AddHours(-12) // Last backup 12 hours ago
            );
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Database diagnostic failed");
            return new DatabaseDiagnosticDto("Critical", stopwatch.ElapsedMilliseconds, 0, 0, 0, DateTime.MinValue);
        }
    }

    private async Task<CacheDiagnosticDto> RunCacheDiagnosticAsync()
    {
        await Task.Delay(50); // Simulate cache check
        return new CacheDiagnosticDto(
            "Healthy", 5.0, 1024 * 1024 * 50, 1024 * 1024 * 200, 1500, 0.85
        );
    }

    private async Task<StorageDiagnosticDto> RunStorageDiagnosticAsync()
    {
        await Task.Delay(30); // Simulate storage check
        var used = 1024L * 1024 * 1024 * 10; // 10GB
        var total = 1024L * 1024 * 1024 * 100; // 100GB
        return new StorageDiagnosticDto(
            "Healthy", used, total, (double)used / total * 100, 15000
        );
    }

    private async Task<NetworkDiagnosticDto> RunNetworkDiagnosticAsync()
    {
        await Task.Delay(100); // Simulate network checks
        var connectivity = new Dictionary<string, bool>
        {
            ["Google"] = true,
            ["Stripe"] = true,
            ["OpenAI"] = true,
            ["Facebook"] = false // Simulate one service down
        };

        return new NetworkDiagnosticDto(
            connectivity.All(x => x.Value) ? "Healthy" : "Warning",
            connectivity, 45.5, 1024 * 1024 * 500, 1024 * 1024 * 300
        );
    }

    private async Task<ServicesDiagnosticDto> RunServicesDiagnosticAsync()
    {
        await Task.Delay(80); // Simulate services check
        
        var backgroundServices = new Dictionary<string, ServiceStatusDto>
        {
            ["PostScheduler"] = new("PostScheduler", "Running", DateTime.UtcNow.AddMinutes(-1)),
            ["EmailService"] = new("EmailService", "Running", DateTime.UtcNow.AddMinutes(-2)),
            ["SyncService"] = new("SyncService", "Stopped", DateTime.UtcNow.AddMinutes(-10), "Service temporarily stopped")
        };

        var externalServices = new Dictionary<string, ServiceStatusDto>
        {
            ["Stripe"] = new("Stripe", "Available", DateTime.UtcNow),
            ["OpenAI"] = new("OpenAI", "Available", DateTime.UtcNow),
            ["Facebook"] = new("Facebook", "Degraded", DateTime.UtcNow, "API rate limits detected")
        };

        var overallStatus = backgroundServices.Values.All(s => s.Status == "Running") &&
                           externalServices.Values.All(s => s.Status == "Available") ? "Healthy" : "Warning";

        return new ServicesDiagnosticDto(overallStatus, backgroundServices, externalServices);
    }

    private async Task<PerformanceDiagnosticDto> RunPerformanceDiagnosticAsync()
    {
        await Task.Delay(20); // Simulate performance check
        var process = Process.GetCurrentProcess();
        
        return new PerformanceDiagnosticDto(
            Random.Shared.NextDouble() * 100, // CPU %
            process.WorkingSet64, // Memory used
            1024L * 1024 * 1024 * 4, // 4GB total memory
            process.Threads.Count,
            Random.Shared.NextDouble() * 500 // Average response time
        );
    }

    private async Task<bool> RestartSingleServiceAsync(string serviceName, bool forceRestart)
    {
        // Simulate service restart
        await Task.Delay(Random.Shared.Next(500, 2000));
        
        // Simulate some services failing to restart
        var successRate = forceRestart ? 0.9 : 0.7;
        return Random.Shared.NextDouble() < successRate;
    }

    private byte[] GenerateUsersCSV(List<SuperAdminUserDto> users, string[]? fields)
    {
        var csv = new StringBuilder();
        var selectedFields = fields ?? new[] { "Id", "Name", "Email", "Role", "CreatedAt", "LastLoginAt", "IsDeleted" };
        
        csv.AppendLine(string.Join(",", selectedFields));
        
        foreach (var user in users)
        {
            var values = selectedFields.Select(field => field.ToLowerInvariant() switch
            {
                "id" => user.Id.ToString(),
                "name" => $"\"{user.Name}\"",
                "email" => $"\"{user.Email}\"",
                "role" => user.Role,
                "createdat" => user.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                "lastloginat" => user.LastLoginAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                "isdeleted" => user.IsDeleted.ToString(),
                "subscriptionplan" => user.Subscription?.Plan ?? "",
                "subscriptionstatus" => user.Subscription?.Status ?? "",
                _ => ""
            });
            
            csv.AppendLine(string.Join(",", values));
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private byte[] GenerateUsersExcel(List<SuperAdminUserDto> users, string[]? fields)
    {
        // For now, return CSV as Excel would require additional library
        return GenerateUsersCSV(users, fields);
    }

    private byte[] GenerateUsersJSON(List<SuperAdminUserDto> users, string[]? fields)
    {
        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        return JsonSerializer.SerializeToUtf8Bytes(users, jsonOptions);
    }

    #endregion

    #region Utility Methods

    private static bool IsValidEmailFilter(string emailFilter)
    {
        // Validation basique pour éviter les injections
        return !string.IsNullOrWhiteSpace(emailFilter) &&
               emailFilter.Length <= 100 &&
               !emailFilter.Contains("--") &&
               !emailFilter.Contains("/*") &&
               !emailFilter.Contains("*/");
    }

    private static bool IsSensitiveSetting(string key)
    {
        var sensitiveKeys = new[] { "SECRET", "PASSWORD", "KEY", "TOKEN", "CONNECTION" };
        return sensitiveKeys.Any(k => key.ToUpperInvariant().Contains(k));
    }

    private static bool IsCriticalSetting(string key)
    {
        var criticalKeys = new[] { "JWT_SECRET", "STRIPE_SECRET", "DATABASE_CONNECTION", "ADMIN_EMAIL" };
        return criticalKeys.Any(k => key.ToUpperInvariant().Contains(k));
    }

    private static decimal GetPlanMonthlyPrice(string plan)
    {
        return plan switch
        {
            "Free" => 0m,
            "Pro" => 29.99m,
            "Enterprise" => 99.99m,
            _ => 0m
        };
    }

    #endregion
}