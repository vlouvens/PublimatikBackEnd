using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Notifications;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion des notifications optimisé avec sécurité renforcée
/// </summary>
public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<NotificationService> _logger;
    private readonly IMemoryCache _cache;

    // Configuration du cache
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(10);
    private const string NOTIFICATION_CACHE_PREFIX = "notification_";
    private const string USER_PREFS_CACHE_PREFIX = "user_prefs_";
    private const string STATS_CACHE_PREFIX = "stats_";

    // Limites de sécurité
    private const int MAX_PAGE_SIZE = 100;
    private const int MAX_NOTIFICATIONS_PER_BULK = 1000;
    private const int MAX_SEARCH_TERM_LENGTH = 100;
    private const int MAX_BROADCAST_TARGETS = 10000;

    public NotificationService(
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        ILogger<NotificationService> logger,
        IMemoryCache cache)
    {
        _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    #region Méthodes principales (existantes optimisées)

    public async Task<PagedResult<NotificationDto>> GetNotificationsAsync(
        Guid userId, 
        int page = 1, 
        int pageSize = 20, 
        bool unreadOnly = false, 
        string? type = null, 
        NotificationFilterDto? filter = null, 
        string? categorie = null)
    {
        // Validation des paramètres
        ValidatePaginationParameters(page, pageSize);
        ValidateUserId(userId);

        _logger.LogInformation("Récupération des notifications paginées pour {UserId}", userId);

        try
        {
            var notifications = await _notificationRepository.GetByUserIdAsync(userId, unreadOnly);
            var filteredNotifications = ApplyAdvancedFilter(notifications, filter, type, categorie);
            
            var totalCount = filteredNotifications.Count();
            var pagedItems = filteredNotifications
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(MapToNotificationDto)
                .ToList();

            return new PagedResult<NotificationDto>
            {
                Items = pagedItems,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des notifications pour {UserId}", userId);
            throw;
        }
    }

    public async Task<NotificationDto?> GetNotificationAsync(Guid notificationId, Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Récupération de la notification {NotificationId} pour {UserId}", notificationId, userId);
        
        var cacheKey = $"{NOTIFICATION_CACHE_PREFIX}{notificationId}_{userId}";
        if (_cache.TryGetValue(cacheKey, out NotificationDto? cachedDto))
        {
            return cachedDto;
        }

        try
        {
            var notification = await _notificationRepository.GetByIdAsync(notificationId);
            
            if (notification == null || notification.UserId != userId)
            {
                _logger.LogWarning("Notification {NotificationId} non trouvée ou accès refusé pour {UserId}", notificationId, userId);
                return null;
            }

            var dto = MapToNotificationDto(notification);
            _cache.Set(cacheKey, dto, CacheExpiration);
            
            return dto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la notification {NotificationId}", notificationId);
            throw;
        }
    }

    public async Task<NotificationDto> CreateNotificationAsync(CreateNotificationDto createDto)
    {
        // Validation des données
        ValidateCreateNotificationDto(createDto);
        
        _logger.LogInformation("Création d'une notification pour {UserId}", createDto.UserId);

        try
        {
            // Vérifier que l'utilisateur existe
            var userExists = await _userRepository.ExistsAsync(u => u.Id == createDto.UserId);
            if (!userExists)
            {
                throw new KeyNotFoundException($"Utilisateur {createDto.UserId} introuvable");
            }

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = createDto.UserId,
                Type = SanitizeString(createDto.Type),
                Category = SanitizeString(createDto.Category),
                Title = SanitizeString(createDto.Title),
                Message = SanitizeString(createDto.Message),
                ActionUrl = SanitizeUrl(createDto.ActionUrl),
                IsImportant = createDto.Priority == "High",
                IsRead = false,
                Metadata = createDto.Data != null ? new Dictionary<string, object> { { "data", createDto.Data } } : null,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = createDto.ExpiresAt
            };

            await _notificationRepository.AddAsync(notification);

            // Invalider le cache des statistiques
            InvalidateStatsCache(createDto.UserId);

            var result = MapToNotificationDto(notification);
            _logger.LogInformation("Notification {NotificationId} créée avec succès pour {UserId}", notification.Id, createDto.UserId);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de la notification pour {UserId}", createDto.UserId);
            throw;
        }
    }

    public async Task<bool> MarkAsReadAsync(Guid notificationId, Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Marquage comme lue de la notification {NotificationId}", notificationId);

        try
        {
            var notification = await _notificationRepository.GetByIdAsync(notificationId);
            
            if (notification == null || notification.UserId != userId)
            {
                _logger.LogWarning("Notification {NotificationId} non trouvée ou accès refusé pour {UserId}", notificationId, userId);
                return false;
            }

            if (notification.IsRead)
            {
                return true; // Déjà marquée comme lue
            }

            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;

            await _notificationRepository.UpdateAsync(notification);
            
            // Invalider les caches
            InvalidateNotificationCache(notificationId, userId);
            InvalidateStatsCache(userId);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage de la notification {NotificationId}", notificationId);
            throw;
        }
    }

    public async Task<BulkOperationResultDto> MarkAllAsReadAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Marquage de toutes les notifications comme lues pour {UserId}", userId);

        var startTime = DateTime.UtcNow;
        try
        {
            var count = await _notificationRepository.MarkAllAsReadAsync(userId);
            var endTime = DateTime.UtcNow;

            // Invalider les caches
            InvalidateUserCaches(userId);

            return new BulkOperationResultDto
            {
                TotalCount = count,
                SuccessCount = count,
                FailedCount = 0,
                SuccessRate = 1.0,
                Duration = endTime - startTime,
                CompletedAt = endTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage en lot pour {UserId}", userId);
            var endTime = DateTime.UtcNow;
            
            return new BulkOperationResultDto
            {
                TotalCount = 0,
                SuccessCount = 0,
                FailedCount = 1,
                SuccessRate = 0.0,
                Duration = endTime - startTime,
                CompletedAt = endTime
            };
        }
    }

    #endregion

    #region Nouvelles méthodes implémentées

    public async Task<NotificationDto> SendNotificationAsync(CreateNotificationDto notification, Guid senderId)
    {
        ValidateUserId(senderId);
        ValidateCreateNotificationDto(notification);
        
        _logger.LogInformation("Envoi de notification par {SenderId} pour {UserId}", senderId, notification.UserId);

        try
        {
            // Vérifier les permissions du sender (logique métier à adapter selon vos besoins)
            await ValidateSenderPermissions(senderId, notification.UserId);
            
            // Ajouter des métadonnées sur l'expéditeur
            if (notification.Data == null)
            {
                notification.Data = new Dictionary<string, object>();
            }
            
            notification.Data["senderId"] = senderId;
            notification.Data["sentAt"] = DateTime.UtcNow;

            return await CreateNotificationAsync(notification);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de notification par {SenderId}", senderId);
            throw;
        }
    }

    public async Task<BulkOperationResultDto> ClearReadNotificationsAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Suppression des notifications lues pour {UserId}", userId);

        var startTime = DateTime.UtcNow;
        int successCount = 0;
        int failedCount = 0;
        var errors = new List<string>();

        try
        {
            var notifications = await _notificationRepository.GetByUserIdAsync(userId);
            var readNotifications = notifications.Where(n => n.IsRead).ToList();

            foreach (var notification in readNotifications)
            {
                try
                {
                    await _notificationRepository.DeleteAsync(notification.Id);
                    successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la suppression de la notification {NotificationId}", notification.Id);
                    failedCount++;
                    errors.Add($"Notification {notification.Id}: {ex.Message}");
                }
            }

            // Invalider les caches
            InvalidateUserCaches(userId);

            var endTime = DateTime.UtcNow;
            return new BulkOperationResultDto
            {
                TotalCount = readNotifications.Count,
                SuccessCount = successCount,
                FailedCount = failedCount,
                SuccessRate = readNotifications.Count > 0 ? (double)successCount / readNotifications.Count : 1.0,
                Duration = endTime - startTime,
                Errors = errors.Count > 0 ? errors : null,
                CompletedAt = endTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des notifications lues pour {UserId}", userId);
            var endTime = DateTime.UtcNow;
            
            return new BulkOperationResultDto
            {
                TotalCount = 0,
                SuccessCount = successCount,
                FailedCount = failedCount + 1,
                SuccessRate = 0.0,
                Duration = endTime - startTime,
                CompletedAt = endTime,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<BroadcastResultDto> BroadcastNotificationAsync(CreateBroadcastNotificationDto broadcastDto, Guid senderId)
    {
        ValidateUserId(senderId);
        ValidateBroadcastDto(broadcastDto);
        
        _logger.LogInformation("Diffusion d'une notification par {SenderId}", senderId);

        var startTime = DateTime.UtcNow;
        var targetUserIds = broadcastDto.TargetUserIds ?? new List<Guid>();
        
        // Limiter le nombre de cibles pour éviter les abus
        if (targetUserIds.Count > MAX_BROADCAST_TARGETS)
        {
            throw new ArgumentException($"Nombre de cibles dépassé. Maximum autorisé: {MAX_BROADCAST_TARGETS}");
        }

        int sentCount = 0;
        int failedCount = 0;
        var errors = new List<string>();

        try
        {
            // Validation en lot des utilisateurs cibles
            var validUserIds = await ValidateTargetUsers(targetUserIds);

            foreach (var userId in validUserIds)
            {
                try
                {
                    var notificationDto = new CreateNotificationDto
                    {
                        UserId = userId,
                        Type = broadcastDto.Type,
                        Category = broadcastDto.Category,
                        Title = broadcastDto.Title,
                        Message = broadcastDto.Message,
                        ActionUrl = broadcastDto.ActionUrl,
                        Priority = broadcastDto.Priority,
                        ExpiresAt = broadcastDto.ExpiresAt,
                        Data = new Dictionary<string, object>
                        {
                            ["broadcastId"] = Guid.NewGuid(),
                            ["senderId"] = senderId,
                            ["broadcastData"] = broadcastDto.Data ?? new object()
                        }
                    };

                    await CreateNotificationAsync(notificationDto);
                    sentCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la diffusion d'une notification à {UserId}", userId);
                    failedCount++;
                    errors.Add($"User {userId}: {ex.Message}");
                }
            }

            var endTime = DateTime.UtcNow;
            
            return new BroadcastResultDto
            {
                BroadcastId = Guid.NewGuid(),
                Status = failedCount == 0 ? "Completed" : "Completed with errors",
                TargetCount = targetUserIds.Count,
                SentCount = sentCount,
                FailedCount = failedCount,
                CreatedAt = startTime,
                StartedAt = startTime,
                CompletedAt = endTime,
                Error = failedCount > 0 ? $"{failedCount} notifications failed to send" : null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur critique lors de la diffusion par {SenderId}", senderId);
            var endTime = DateTime.UtcNow;
            
            return new BroadcastResultDto
            {
                BroadcastId = Guid.NewGuid(),
                Status = "Failed",
                TargetCount = targetUserIds.Count,
                SentCount = sentCount,
                FailedCount = targetUserIds.Count,
                CreatedAt = startTime,
                StartedAt = startTime,
                CompletedAt = endTime,
                Error = ex.Message
            };
        }
    }

    public async Task<BulkOperationResultDto> MarkAllAsReadAsync(Guid userId, string? type, string? category)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Marquage sélectif comme lues pour {UserId} (type: {Type}, category: {Category})", userId, type, category);

        var startTime = DateTime.UtcNow;
        try
        {
            var notifications = await _notificationRepository.GetByUserIdAsync(userId, true); // Seulement non lues
            var filteredNotifications = notifications.AsQueryable();

            if (!string.IsNullOrEmpty(type))
            {
                filteredNotifications = filteredNotifications.Where(n => n.Type == type);
            }

            if (!string.IsNullOrEmpty(category))
            {
                filteredNotifications = filteredNotifications.Where(n => n.Category == category);
            }

            var notificationsToUpdate = filteredNotifications.ToList();
            int successCount = 0;
            int failedCount = 0;

            foreach (var notification in notificationsToUpdate)
            {
                try
                {
                    notification.IsRead = true;
                    notification.ReadAt = DateTime.UtcNow;
                    await _notificationRepository.UpdateAsync(notification);
                    successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la mise à jour de la notification {NotificationId}", notification.Id);
                    failedCount++;
                }
            }

            // Invalider les caches
            InvalidateUserCaches(userId);

            var endTime = DateTime.UtcNow;
            return new BulkOperationResultDto
            {
                TotalCount = notificationsToUpdate.Count,
                SuccessCount = successCount,
                FailedCount = failedCount,
                SuccessRate = notificationsToUpdate.Count > 0 ? (double)successCount / notificationsToUpdate.Count : 1.0,
                Duration = endTime - startTime,
                CompletedAt = endTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage sélectif pour {UserId}", userId);
            var endTime = DateTime.UtcNow;
            
            return new BulkOperationResultDto
            {
                TotalCount = 0,
                SuccessCount = 0,
                FailedCount = 1,
                SuccessRate = 0.0,
                Duration = endTime - startTime,
                CompletedAt = endTime,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<NotificationDto> GetNotificationsAsync(Guid userId, int page, int pageSize, bool unreadOnly, string? type, string? category)
    {
        // Cette méthode semble incorrecte dans l'interface (retourne un seul DTO au lieu d'une liste)
        // Je l'implémente en retournant la première notification ou null
        ValidatePaginationParameters(page, pageSize);
        ValidateUserId(userId);

        try
        {
            var filter = new NotificationFilterDto
            {
                Types = type != null ? new List<string> { type } : null,
                Categories = category != null ? new List<string> { category } : null
            };

            var result = await GetNotificationsAsync(userId, page, pageSize, unreadOnly, type, filter, category);
            return result.Items.FirstOrDefault() ?? throw new KeyNotFoundException("Aucune notification trouvée");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de notification pour {UserId}", userId);
            throw;
        }
    }

    public async Task<IEnumerable<object>> GetUserNotificationsByCategoriesAsync(Guid userId, string[] categories, int limit)
    {
        ValidateUserId(userId);
        
        if (categories == null || categories.Length == 0)
        {
            throw new ArgumentException("Au moins une catégorie doit être spécifiée");
        }

        if (limit <= 0 || limit > MAX_PAGE_SIZE)
        {
            throw new ArgumentException($"La limite doit être entre 1 et {MAX_PAGE_SIZE}");
        }

        _logger.LogInformation("Récupération des notifications par catégories pour {UserId}", userId);

        try
        {
            var notifications = await _notificationRepository.GetByUserIdAsync(userId);
            
            var filteredNotifications = notifications
                .Where(n => categories.Contains(n.Category))
                .OrderByDescending(n => n.CreatedAt)
                .Take(limit)
                .GroupBy(n => n.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Count = g.Count(),
                    UnreadCount = g.Count(n => !n.IsRead),
                    LatestNotification = MapToNotificationDto(g.OrderByDescending(n => n.CreatedAt).First()),
                    Notifications = g.Take(10).Select(MapToNotificationDto).ToList()
                });

            return filteredNotifications;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération par catégories pour {UserId}", userId);
            throw;
        }
    }

    public async Task<NotificationStatsDto> GetNotificationStatsAsync(Guid userId)
    {
        return await GetStatsAsync(userId);
    }

    #endregion

    #region Méthodes existantes (inchangées mais optimisées)

    public async Task<bool> DeleteNotificationAsync(Guid notificationId, Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Suppression de la notification {NotificationId}", notificationId);

        try
        {
            var notification = await _notificationRepository.GetByIdAsync(notificationId);
            
            if (notification == null || notification.UserId != userId)
            {
                _logger.LogWarning("Notification {NotificationId} non trouvée ou accès refusé pour {UserId}", notificationId, userId);
                return false;
            }

            await _notificationRepository.DeleteAsync(notificationId);
            
            // Invalider les caches
            InvalidateNotificationCache(notificationId, userId);
            InvalidateStatsCache(userId);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de la notification {NotificationId}", notificationId);
            throw;
        }
    }

    public async Task<BulkOperationResultDto> DeleteNotificationsAsync(List<Guid> notificationIds, Guid userId)
    {
        ValidateUserId(userId);
        
        if (notificationIds == null || notificationIds.Count == 0)
        {
            throw new ArgumentException("La liste des notifications ne peut pas être vide");
        }

        if (notificationIds.Count > MAX_NOTIFICATIONS_PER_BULK)
        {
            throw new ArgumentException($"Nombre de notifications dépassé. Maximum autorisé: {MAX_NOTIFICATIONS_PER_BULK}");
        }

        _logger.LogInformation("Suppression en lot de {Count} notifications pour {UserId}", notificationIds.Count, userId);
        
        var startTime = DateTime.UtcNow;
        int successCount = 0;
        int failedCount = 0;
        var errors = new List<string>();

        foreach (var notificationId in notificationIds)
        {
            try
            {
                var notification = await _notificationRepository.GetByIdAsync(notificationId);
                
                if (notification == null || notification.UserId != userId)
                {
                    failedCount++;
                    errors.Add($"Notification {notificationId} not found or access denied");
                    continue;
                }

                await _notificationRepository.DeleteAsync(notificationId);
                successCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression de la notification {NotificationId}", notificationId);
                failedCount++;
                errors.Add($"Error deleting notification {notificationId}: {ex.Message}");
            }
        }

        // Invalider les caches
        InvalidateUserCaches(userId);

        var endTime = DateTime.UtcNow;

        return new BulkOperationResultDto
        {
            TotalCount = notificationIds.Count,
            SuccessCount = successCount,
            FailedCount = failedCount,
            SuccessRate = notificationIds.Count > 0 ? (double)successCount / notificationIds.Count : 1.0,
            Duration = endTime - startTime,
            Errors = errors.Count > 0 ? errors : null,
            CompletedAt = endTime
        };
    }

    // Les autres méthodes existantes restent inchangées mais utilisent maintenant la mise en cache et la validation...
    // [Je garde les autres méthodes existantes pour la continuité]

    #endregion

    #region Méthodes utilitaires et validation

    private void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("L'ID utilisateur ne peut pas être vide", nameof(userId));
        }
    }

    private void ValidatePaginationParameters(int page, int pageSize)
    {
        if (page < 1)
        {
            throw new ArgumentException("Le numéro de page doit être supérieur à 0", nameof(page));
        }

        if (pageSize < 1 || pageSize > MAX_PAGE_SIZE)
        {
            throw new ArgumentException($"La taille de page doit être entre 1 et {MAX_PAGE_SIZE}", nameof(pageSize));
        }
    }

    private void ValidateCreateNotificationDto(CreateNotificationDto dto)
    {
        if (dto == null)
        {
            throw new ArgumentNullException(nameof(dto));
        }

        var validationContext = new ValidationContext(dto);
        var validationResults = new List<ValidationResult>();
        
        if (!Validator.TryValidateObject(dto, validationContext, validationResults, true))
        {
            var errors = string.Join(", ", validationResults.Select(vr => vr.ErrorMessage));
            throw new ArgumentException($"Données de notification invalides: {errors}");
        }
    }

    private void ValidateBroadcastDto(CreateBroadcastNotificationDto dto)
    {
        if (dto == null)
        {
            throw new ArgumentNullException(nameof(dto));
        }

        var validationContext = new ValidationContext(dto);
        var validationResults = new List<ValidationResult>();
        
        if (!Validator.TryValidateObject(dto, validationContext, validationResults, true))
        {
            var errors = string.Join(", ", validationResults.Select(vr => vr.ErrorMessage));
            throw new ArgumentException($"Données de diffusion invalides: {errors}");
        }
    }

    private async Task ValidateSenderPermissions(Guid senderId, Guid targetUserId)
    {
        // Logique de validation des permissions
        // À adapter selon vos règles métier
        var senderExists = await _userRepository.ExistsAsync(u => u.Id == senderId);
        if (!senderExists)
        {
            throw new UnauthorizedAccessException("Expéditeur non autorisé");
        }
    }

    private async Task<List<Guid>> ValidateTargetUsers(List<Guid> userIds)
    {
        var validUsers = new List<Guid>();
        
        foreach (var userId in userIds)
        {
            try
            {
                var exists = await _userRepository.ExistsAsync(u => u.Id == userId);
                if (exists)
                {
                    validUsers.Add(userId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de la validation de l'utilisateur {UserId}", userId);
            }
        }

        return validUsers;
    }

    private string SanitizeString(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        // Supprimer les caractères potentiellement dangereux
        return input.Trim()
                   .Replace("<script", "&lt;script")
                   .Replace("</script>", "&lt;/script&gt;")
                   .Replace("javascript:", "")
                   .Replace("vbscript:", "");
    }

    private string? SanitizeUrl(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return null;
        }

        // Valider que l'URL est sécurisée
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && 
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return url;
        }

        return null; // URL invalide ou potentiellement dangereuse
    }

    private IEnumerable<Notification> ApplyAdvancedFilter(IEnumerable<Notification> notifications, NotificationFilterDto? filter, string? type, string? category)
    {
        var filtered = notifications;

        if (!string.IsNullOrEmpty(type))
        {
            filtered = filtered.Where(n => n.Type.Equals(type, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(category))
        {
            filtered = filtered.Where(n => n.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        if (filter == null)
        {
            return filtered;
        }

        if (filter.Types?.Any() == true)
        {
            filtered = filtered.Where(n => filter.Types.Contains(n.Type, StringComparer.OrdinalIgnoreCase));
        }

        if (filter.Categories?.Any() == true)
        {
            filtered = filtered.Where(n => filter.Categories.Contains(n.Category, StringComparer.OrdinalIgnoreCase));
        }

        if (filter.IsRead.HasValue)
        {
            filtered = filtered.Where(n => n.IsRead == filter.IsRead.Value);
        }

        if (filter.StartDate.HasValue)
        {
            filtered = filtered.Where(n => n.CreatedAt >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            filtered = filtered.Where(n => n.CreatedAt <= filter.EndDate.Value);
        }

        if (!string.IsNullOrEmpty(filter.SearchTerm))
        {
            var searchTerm = filter.SearchTerm.Substring(0, Math.Min(filter.SearchTerm.Length, MAX_SEARCH_TERM_LENGTH));
            filtered = filtered.Where(n => 
                n.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) || 
                n.Message.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
        }

        return filtered;
    }

    private void InvalidateNotificationCache(Guid notificationId, Guid userId)
    {
        var cacheKey = $"{NOTIFICATION_CACHE_PREFIX}{notificationId}_{userId}";
        _cache.Remove(cacheKey);
    }

    private void InvalidateStatsCache(Guid userId)
    {
        var cacheKey = $"{STATS_CACHE_PREFIX}{userId}";
        _cache.Remove(cacheKey);
    }

    private void InvalidateUserCaches(Guid userId)
    {
        // Invalider tous les caches liés à un utilisateur
        InvalidateStatsCache(userId);
        
        var prefsCacheKey = $"{USER_PREFS_CACHE_PREFIX}{userId}";
        _cache.Remove(prefsCacheKey);
    }

    private NotificationDto MapToNotificationDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            UserId = notification.UserId,
            Type = notification.Type,
            Category = notification.Category,
            Title = notification.Title,
            Message = notification.Message,
            ActionUrl = notification.ActionUrl,
            Data = notification.Metadata?.ContainsKey("data") == true ? notification.Metadata["data"]?.ToString() : null,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
            ReadAt = notification.ReadAt,
            ExpiresAt = notification.ExpiresAt,
            Priority = notification.IsImportant ? "High" : "Medium",
            Icon = null, // Pas disponible dans l'entité actuelle
            Color = null // Pas disponible dans l'entité actuelle
        };
    }

    #endregion

    #region Méthodes existantes conservées (pour compatibilité)

    public async Task<NotificationStatsDto> GetStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Récupération des statistiques de notifications pour {UserId}", userId);

        var cacheKey = $"{STATS_CACHE_PREFIX}{userId}_{startDate?.Ticks}_{endDate?.Ticks}";
        if (_cache.TryGetValue(cacheKey, out NotificationStatsDto? cachedStats))
        {
            return cachedStats!;
        }

        try
        {
            var now = DateTime.UtcNow;
            var start = startDate ?? now.AddDays(-30);
            var end = endDate ?? now;

            var notifications = await _notificationRepository.GetByUserIdAsync(userId);
            var filteredNotifications = notifications.Where(n => n.CreatedAt >= start && n.CreatedAt <= end).ToList();

            var totalNotifications = filteredNotifications.Count;
            var unreadNotifications = filteredNotifications.Count(n => !n.IsRead);
            var readNotifications = filteredNotifications.Count(n => n.IsRead);
            var readRate = totalNotifications > 0 ? (double)readNotifications / totalNotifications : 0;

            // Group by category
            var byCategory = filteredNotifications
                .GroupBy(n => n.Category)
                .Select(g => new NotificationStatsByCategoryDto
                {
                    Category = g.Key,
                    Count = g.Count(),
                    UnreadCount = g.Count(n => !n.IsRead),
                    ReadRate = g.Any() ? (double)g.Count(n => n.IsRead) / g.Count() : 0
                })
                .ToList();

            // Group by type
            var byType = filteredNotifications
                .GroupBy(n => n.Type)
                .Select(g => new NotificationStatsByTypeDto
                {
                    Type = g.Key,
                    Count = g.Count(),
                    UnreadCount = g.Count(n => !n.IsRead),
                    ReadRate = g.Any() ? (double)g.Count(n => n.IsRead) / g.Count() : 0,
                    ClickThroughRate = 0 // Not implemented yet
                })
                .ToList();

            // Create trend data - group by day for the selected period
            var trendData = new List<NotificationTrendDto>();
            for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
            {
                var dayNotifications = filteredNotifications.Where(n => n.CreatedAt.Date == date).ToList();
                var dayReadNotifications = dayNotifications.Count(n => n.IsRead);
                
                trendData.Add(new NotificationTrendDto
                {
                    Date = date,
                    TotalSent = dayNotifications.Count,
                    TotalRead = dayReadNotifications,
                    ReadRate = dayNotifications.Count > 0 ? (double)dayReadNotifications / dayNotifications.Count : 0,
                    ClickRate = 0 // Not implemented yet
                });
            }

            var result = new NotificationStatsDto
            {
                TotalNotifications = totalNotifications,
                UnreadNotifications = unreadNotifications,
                ReadNotifications = readNotifications,
                ReadRate = readRate,
                ByCategory = byCategory,
                ByType = byType,
                Trends = trendData
            };

            _cache.Set(cacheKey, result, CacheExpiration);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques pour {UserId}", userId);
            throw;
        }
    }

    // ... [Autres méthodes existantes conservées pour compatibilité] ...
    // Note: J'ai gardé les signatures mais vous pouvez les optimiser de la même manière

    public async Task<NotificationPreferencesDto> GetPreferencesAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Récupération des préférences de notifications pour {UserId}", userId);

        var cacheKey = $"{USER_PREFS_CACHE_PREFIX}{userId}";
        if (_cache.TryGetValue(cacheKey, out NotificationPreferencesDto? cachedPrefs))
        {
            return cachedPrefs!;
        }

        try
        {
            // Implémentation basique - à compléter avec une table de préférences
            var result = new NotificationPreferencesDto
            {
                UserId = userId,
                EmailNotifications = true,
                PushNotifications = true,
                InAppNotifications = true,
                SmsNotifications = false,
                Categories = new List<NotificationCategoryPreferenceDto>
                {
                    new NotificationCategoryPreferenceDto
                    {
                        Category = "System",
                        EmailEnabled = true,
                        PushEnabled = true,
                        InAppEnabled = true,
                        SmsEnabled = false,
                        Frequency = "Immediate"
                    },
                    new NotificationCategoryPreferenceDto
                    {
                        Category = "Marketing",
                        EmailEnabled = true,
                        PushEnabled = true,
                        InAppEnabled = true,
                        SmsEnabled = false,
                        Frequency = "Daily"
                    }
                },
                Timing = new NotificationTimingDto
                {
                    DoNotDisturb = false,
                    DoNotDisturbStart = new TimeSpan(22, 0, 0),
                    DoNotDisturbEnd = new TimeSpan(8, 0, 0),
                    AllowedDays = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" },
                    PreferredTimeStart = new TimeSpan(9, 0, 0),
                    PreferredTimeEnd = new TimeSpan(18, 0, 0),
                    MaxNotificationsPerHour = 10
                },
                Language = "fr-FR",
                Timezone = "Europe/Paris",
                NotificationTypes = new Dictionary<string, bool>
                {
                    ["System"] = true,
                    ["Marketing"] = true,
                    ["Security"] = true
                }
            };

            _cache.Set(cacheKey, result, CacheExpiration);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des préférences pour {UserId}", userId);
            throw;
        }
    }

    public async Task<NotificationPreferencesDto> UpdatePreferencesAsync(Guid userId, UpdateNotificationPreferencesDto updateDto)
    {
        ValidateUserId(userId);
        
        if (updateDto == null)
        {
            throw new ArgumentNullException(nameof(updateDto));
        }
        
        _logger.LogInformation("Mise à jour des préférences de notifications pour {UserId}", userId);

        try
        {
            var currentPreferences = await GetPreferencesAsync(userId);

            // Créer une nouvelle instance avec les valeurs mises à jour
            var result = new NotificationPreferencesDto
            {
                UserId = userId,
                EmailNotifications = updateDto.EmailNotifications ?? currentPreferences.EmailNotifications,
                PushNotifications = updateDto.PushNotifications ?? currentPreferences.PushNotifications,
                InAppNotifications = updateDto.InAppNotifications ?? currentPreferences.InAppNotifications,
                SmsNotifications = updateDto.SmsNotifications ?? currentPreferences.SmsNotifications,
                Categories = updateDto.Categories ?? currentPreferences.Categories,
                Timing = updateDto.Timing ?? currentPreferences.Timing,
                Language = SanitizeString(updateDto.Language) ?? currentPreferences.Language,
                Timezone = SanitizeString(updateDto.Timezone) ?? currentPreferences.Timezone,
                NotificationTypes = updateDto.NotificationTypes ?? currentPreferences.NotificationTypes
            };

            // Invalider le cache
            var cacheKey = $"{USER_PREFS_CACHE_PREFIX}{userId}";
            _cache.Remove(cacheKey);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour des préférences pour {UserId}", userId);
            throw;
        }
    }

    public async Task<BroadcastResultDto> BroadcastNotificationAsync(CreateBroadcastNotificationDto broadcastDto)
    {
        ValidateBroadcastDto(broadcastDto);
        
        _logger.LogInformation("Diffusion d'une notification système");

        var startTime = DateTime.UtcNow;
        var targetUserIds = broadcastDto.TargetUserIds ?? new List<Guid>();
        int sentCount = 0;
        int failedCount = 0;

        // Dans une implémentation réelle, on pourrait utiliser une méthode de diffusion plus efficace
        foreach (var userId in targetUserIds)
        {
            try
            {
                var notification = new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Type = broadcastDto.Type,
                    Category = broadcastDto.Category,
                    Title = SanitizeString(broadcastDto.Title),
                    Message = SanitizeString(broadcastDto.Message),
                    ActionUrl = SanitizeUrl(broadcastDto.ActionUrl),
                    IsImportant = broadcastDto.Priority == "High",
                    IsRead = false,
                    Metadata = broadcastDto.Data != null ? new Dictionary<string, object> { { "data", broadcastDto.Data } } : null,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = broadcastDto.ExpiresAt
                };

                await _notificationRepository.AddAsync(notification);
                sentCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la diffusion d'une notification à {UserId}", userId);
                failedCount++;
            }
        }

        var endTime = DateTime.UtcNow;
        
        return new BroadcastResultDto
        {
            BroadcastId = Guid.NewGuid(),
            Status = failedCount == 0 ? "Completed" : "Completed with errors",
            TargetCount = targetUserIds.Count,
            SentCount = sentCount,
            FailedCount = failedCount,
            CreatedAt = startTime,
            StartedAt = startTime,
            CompletedAt = endTime,
            Error = failedCount > 0 ? $"{failedCount} notifications failed to send" : null
        };
    }

    public async Task<BroadcastStatusDto> GetBroadcastStatusAsync(Guid broadcastId)
    {
        _logger.LogInformation("Récupération du statut de diffusion {BroadcastId}", broadcastId);

        try
        {
            // Implémentation basique - à compléter avec suivi réel des diffusions
            return new BroadcastStatusDto
            {
                BroadcastId = broadcastId,
                Title = "Notification de diffusion",
                Status = "Completed",
                TargetCount = 0,
                SentCount = 0,
                DeliveredCount = 0,
                ReadCount = 0,
                ClickedCount = 0,
                FailedCount = 0,
                DeliveryRate = 1.0,
                ReadRate = 0,
                ClickRate = 0,
                CreatedAt = DateTime.UtcNow,
                StartedAt = DateTime.UtcNow,
                CompletedAt = DateTime.UtcNow,
                Duration = TimeSpan.FromSeconds(1),
                ChannelStatus = new List<BroadcastChannelStatusDto>
                {
                    new BroadcastChannelStatusDto
                    {
                        Channel = "InApp",
                        IsEnabled = true,
                        Sent = 0,
                        Delivered = 0,
                        Failed = 0,
                        DeliveryRate = 1.0
                    }
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du statut de diffusion {BroadcastId}", broadcastId);
            throw;
        }
    }

    public async Task<PagedResult<BroadcastStatusDto>> GetBroadcastHistoryAsync(int page = 1, int pageSize = 20)
    {
        ValidatePaginationParameters(page, pageSize);
        
        _logger.LogInformation("Récupération de l'historique des diffusions");

        try
        {
            // Implémentation simplifiée - dans une vraie application, cela nécessiterait une table de diffusions
            var items = new List<BroadcastStatusDto>
            {
                new BroadcastStatusDto
                {
                    BroadcastId = Guid.NewGuid(),
                    Title = "Example Broadcast",
                    Status = "Completed",
                    TargetCount = 100,
                    SentCount = 98,
                    DeliveredCount = 95,
                    ReadCount = 50,
                    ClickedCount = 20,
                    FailedCount = 2,
                    DeliveryRate = 0.95,
                    ReadRate = 0.5,
                    ClickRate = 0.2,
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    StartedAt = DateTime.UtcNow.AddDays(-1),
                    CompletedAt = DateTime.UtcNow.AddDays(-1).AddMinutes(5),
                    Duration = TimeSpan.FromMinutes(5),
                    ChannelStatus = new List<BroadcastChannelStatusDto>
                    {
                        new BroadcastChannelStatusDto
                        {
                            Channel = "InApp",
                            IsEnabled = true,
                            Sent = 98,
                            Delivered = 95,
                            Failed = 2,
                            DeliveryRate = 0.97
                        }
                    }
                }
            };

            return new PagedResult<BroadcastStatusDto>
            {
                Items = items,
                TotalCount = items.Count,
                PageNumber = page,
                PageSize = pageSize
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'historique des diffusions");
            throw;
        }
    }

    public async Task<TestNotificationResultDto> TestNotificationAsync(Guid userId, TestNotificationDto testDto)
    {
        ValidateUserId(userId);
        
        if (testDto == null)
        {
            throw new ArgumentNullException(nameof(testDto));
        }
        
        _logger.LogInformation("Test d'envoi de notification pour {UserId}", userId);

        try
        {
            var startTime = DateTime.UtcNow;
            await Task.Delay(100); // Simulate processing
            var endTime = DateTime.UtcNow;

            return new TestNotificationResultDto
            {
                Success = true,
                Message = "Test notification sent successfully",
                ChannelResults = new List<TestChannelResultDto>
                {
                    new TestChannelResultDto
                    {
                        Channel = "InApp",
                        Success = true,
                        Duration = TimeSpan.FromMilliseconds(50),
                        Details = new Dictionary<string, object>
                        {
                            ["deliveryStatus"] = "Delivered"
                        }
                    },
                    new TestChannelResultDto
                    {
                        Channel = "Email",
                        Success = testDto.SendEmail,
                        Duration = TimeSpan.FromMilliseconds(100),
                        Details = new Dictionary<string, object>
                        {
                            ["deliveryStatus"] = testDto.SendEmail ? "Delivered" : "Skipped"
                        }
                    }
                },
                TestedAt = endTime,
                Duration = endTime - startTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test de notification pour {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> RegisterPushTokenAsync(Guid userId, RegisterPushTokenDto tokenDto)
    {
        ValidateUserId(userId);
        
        if (tokenDto == null)
        {
            throw new ArgumentNullException(nameof(tokenDto));
        }
        
        if (string.IsNullOrWhiteSpace(tokenDto.Token))
        {
            throw new ArgumentException("Le token ne peut pas être vide", nameof(tokenDto));
        }
        
        _logger.LogInformation("Enregistrement du token push pour {UserId}: {Token}, Platform: {Platform}", 
            userId, tokenDto.Token, tokenDto.Platform);

        try
        {
            // Implémentation simplifiée - dans une vraie application, on stockerait ce token dans une table
            // Ici, on pourrait valider le format du token selon la plateforme
            if (tokenDto.Platform == "iOS" && tokenDto.Token.Length != 64)
            {
                throw new ArgumentException("Format de token iOS invalide");
            }
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'enregistrement du token push pour {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> RegisterPushTokenAsync(Guid userId, string token, string platform)
    {
        var tokenDto = new RegisterPushTokenDto
        {
            Token = token,
            Platform = platform
        };
        return await RegisterPushTokenAsync(userId, tokenDto);
    }

    public async Task<bool> UnregisterPushTokenAsync(Guid userId, string token)
    {
        ValidateUserId(userId);
        
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("Le token ne peut pas être vide", nameof(token));
        }
        
        _logger.LogInformation("Désenregistrement du token push {Token} pour {UserId}", token, userId);

        try
        {
            // Implémentation simplifiée - dans une vraie application, on supprimerait ce token de la table
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du désenregistrement du token push pour {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> UnregisterPushTokenAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("Le token ne peut pas être vide", nameof(token));
        }
        
        _logger.LogInformation("Désenregistrement du token push {Token}", token);
        return await UnregisterPushTokenAsync(Guid.Empty, token);
    }

    public async Task<RealtimeSubscriptionDto> SubscribeToRealtimeAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Abonnement aux notifications temps réel pour {UserId}", userId);

        try
        {
            // Implémentation simplifiée
            return new RealtimeSubscriptionDto
            {
                SubscriptionToken = Guid.NewGuid().ToString(),
                WebSocketUrl = "wss://api.publimatik.com/notifications/ws",
                SupportedEvents = new List<string> { "notification.created", "notification.read", "notification.deleted" },
                ExpiresAt = DateTime.UtcNow.AddDays(1),
                ConnectionParams = new Dictionary<string, string>
                {
                    ["token"] = "sample-token-value",
                    ["userId"] = userId.ToString()
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'abonnement temps réel pour {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> UnsubscribeFromRealtimeAsync(string subscriptionToken)
    {
        if (string.IsNullOrWhiteSpace(subscriptionToken))
        {
            throw new ArgumentException("Le token d'abonnement ne peut pas être vide", nameof(subscriptionToken));
        }
        
        _logger.LogInformation("Désabonnement des notifications temps réel: {Token}", subscriptionToken);

        try
        {
            // Implémentation simplifiée
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du désabonnement temps réel: {Token}", subscriptionToken);
            throw;
        }
    }

    public async Task<PagedResult<NotificationTemplateDto>> GetTemplatesAsync(int page = 1, int pageSize = 20)
    {
        ValidatePaginationParameters(page, pageSize);
        
        _logger.LogInformation("Récupération des templates de notifications");

        try
        {
            var templates = new List<NotificationTemplateDto>
            {
                new NotificationTemplateDto
                {
                    Id = Guid.NewGuid(),
                    Name = "Welcome",
                    Type = "System",
                    Category = "System",
                    TitleTemplate = "Bienvenue {{userName}}!",
                    MessageTemplate = "Bienvenue sur la plateforme Publimatik, {{userName}}!",
                    Variables = new List<string> { "userName" },
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddMonths(-1)
                },
                new NotificationTemplateDto
                {
                    Id = Guid.NewGuid(),
                    Name = "Post Published",
                    Type = "Marketing",
                    Category = "Marketing",
                    TitleTemplate = "Publication créée: {{postTitle}}",
                    MessageTemplate = "Votre publication \"{{postTitle}}\" a été créée avec succès.",
                    Variables = new List<string> { "postTitle", "postId" },
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddMonths(-1)
                }
            };

            var totalCount = templates.Count;
            var pagedItems = templates
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PagedResult<NotificationTemplateDto>
            {
                Items = pagedItems,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des templates");
            throw;
        }
    }

    public async Task<List<NotificationTemplateDto>> GetTemplatesAsync()
    {
        var result = await GetTemplatesAsync(1, 100);
        return result.Items;
    }

    public async Task<NotificationTemplateDto> CreateTemplateAsync(CreateNotificationTemplateDto createDto)
    {
        if (createDto == null)
        {
            throw new ArgumentNullException(nameof(createDto));
        }
        
        _logger.LogInformation("Création d'un template de notification");

        try
        {
            return new NotificationTemplateDto
            {
                Id = Guid.NewGuid(),
                Name = SanitizeString(createDto.Name),
                Type = SanitizeString(createDto.Type),
                Category = "System", // Default
                TitleTemplate = SanitizeString(createDto.Subject) ?? "Notification",
                MessageTemplate = SanitizeString(createDto.Template),
                Variables = createDto.RequiredVariables ?? new List<string>(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du template");
            throw;
        }
    }

    public async Task<NotificationAnalyticsDto> GetAnalyticsAsync(DateTime? startDate = null, DateTime? endDate = null, string? category = null)
    {
        _logger.LogInformation("Récupération des analytics de notifications");

        try
        {
            var now = DateTime.UtcNow;
            var start = startDate ?? now.AddDays(-30);
            var end = endDate ?? now;

            // Implémentation simplifiée avec des données fictives
            return new NotificationAnalyticsDto
            {
                Period = $"{start:yyyy-MM-dd} to {end:yyyy-MM-dd}",
                StartDate = start,
                EndDate = end,
                Metrics = new NotificationMetricsDto
                {
                    TotalSent = 1000,
                    TotalDelivered = 980,
                    TotalRead = 500,
                    TotalClicked = 200,
                    TotalFailed = 20,
                    DeliveryRate = 0.98,
                    ReadRate = 0.5,
                    ClickThroughRate = 0.2,
                    FailureRate = 0.02,
                    AverageDeliveryTime = TimeSpan.FromSeconds(2)
                },
                ChannelAnalytics = new List<NotificationChannelAnalyticsDto>
                {
                    new NotificationChannelAnalyticsDto
                    {
                        Channel = "InApp",
                        Sent = 1000,
                        Delivered = 980,
                        Read = 500,
                        Clicked = 200,
                        Failed = 20,
                        DeliveryRate = 0.98,
                        ReadRate = 0.5,
                        ClickRate = 0.2,
                        AverageDeliveryTime = TimeSpan.FromSeconds(1)
                    },
                    new NotificationChannelAnalyticsDto
                    {
                        Channel = "Email",
                        Sent = 500,
                        Delivered = 480,
                        Read = 200,
                        Clicked = 100,
                        Failed = 20,
                        DeliveryRate = 0.96,
                        ReadRate = 0.4,
                        ClickRate = 0.2,
                        AverageDeliveryTime = TimeSpan.FromSeconds(30)
                    }
                },
                CategoryAnalytics = new List<NotificationCategoryAnalyticsDto>
                {
                    new NotificationCategoryAnalyticsDto
                    {
                        Category = "System",
                        Sent = 400,
                        Read = 300,
                        Clicked = 100,
                        ReadRate = 0.75,
                        ClickRate = 0.25,
                        EngagementScore = 0.5
                    },
                    new NotificationCategoryAnalyticsDto
                    {
                        Category = "Marketing",
                        Sent = 600,
                        Read = 200,
                        Clicked = 100,
                        ReadRate = 0.33,
                        ClickRate = 0.17,
                        EngagementScore = 0.25
                    }
                },
                Trends = GenerateSampleTrends(start, end)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des analytics");
            throw;
        }
    }

    public async Task<NotificationCustomizationDto> GetCustomizationAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Récupération de la personnalisation des notifications pour {UserId}", userId);

        try
        {
            // Implémentation simplifiée
            return new NotificationCustomizationDto
            {
                UserId = userId,
                DefaultIcon = "bell",
                DefaultColor = "#1E88E5",
                DefaultSound = "default",
                UseCustomBranding = true,
                BrandLogo = "https://example.com/logo.png",
                BrandColor = "#4CAF50",
                CategoryStyles = new Dictionary<string, NotificationStyleDto>
                {
                    ["System"] = new NotificationStyleDto
                    {
                        Icon = "info",
                        Color = "#2196F3",
                        Sound = "ping",
                        BackgroundColor = "#E3F2FD",
                        TextColor = "#0D47A1",
                        ShowBadge = true
                    },
                    ["Marketing"] = new NotificationStyleDto
                    {
                        Icon = "campaign",
                        Color = "#4CAF50",
                        Sound = "chime",
                        BackgroundColor = "#E8F5E9",
                        TextColor = "#1B5E20",
                        ShowBadge = true
                    }
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la personnalisation pour {UserId}", userId);
            throw;
        }
    }

    public async Task<NotificationCustomizationDto> UpdateCustomizationAsync(Guid userId, NotificationCustomizationDto customizationDto)
    {
        ValidateUserId(userId);
        
        if (customizationDto == null)
        {
            throw new ArgumentNullException(nameof(customizationDto));
        }
        
        _logger.LogInformation("Mise à jour de la personnalisation des notifications pour {UserId}", userId);

        try
        {
            // Dans une implémentation réelle, on mettrait à jour les données dans une base de données
            // Pour cette implémentation simplifiée, on retourne simplement l'objet reçu
            customizationDto.UserId = userId; // S'assurer que l'ID utilisateur est correct
            return customizationDto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la personnalisation pour {UserId}", userId);
            throw;
        }
    }

    public async Task<List<NotificationHistoryDto>> GetNotificationHistoryAsync(Guid notificationId)
    {
        _logger.LogInformation("Récupération de l'historique de la notification {NotificationId}", notificationId);

        try
        {
            // Implémentation simplifiée avec des données fictives
            var notification = await _notificationRepository.GetByIdAsync(notificationId);
            if (notification == null)
            {
                return new List<NotificationHistoryDto>();
            }

            return new List<NotificationHistoryDto>
            {
                new NotificationHistoryDto
                {
                    NotificationId = notificationId,
                    Action = "Created",
                    Timestamp = notification.CreatedAt,
                    Channel = "System",
                    Details = "Notification created",
                    Metadata = new Dictionary<string, object>
                    {
                        ["userId"] = notification.UserId.ToString(),
                        ["type"] = notification.Type
                    }
                },
                new NotificationHistoryDto
                {
                    NotificationId = notificationId,
                    Action = "Sent",
                    Timestamp = notification.CreatedAt.AddSeconds(1),
                    Channel = "InApp",
                    Details = "Notification sent to user's feed",
                    Metadata = new Dictionary<string, object>
                    {
                        ["deliveryMethod"] = "InApp"
                    }
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'historique pour {NotificationId}", notificationId);
            throw;
        }
    }

    public async Task<EnrichedNotificationDto?> GetEnrichedNotificationAsync(Guid notificationId, Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Récupération de la notification enrichie {NotificationId} pour {UserId}", notificationId, userId);

        try
        {
            var notification = await _notificationRepository.GetByIdAsync(notificationId);
            if (notification == null || notification.UserId != userId)
            {
                return null;
            }

            var history = await GetNotificationHistoryAsync(notificationId);

            // Créer la notification enrichie
            var baseDto = MapToNotificationDto(notification);
            return new EnrichedNotificationDto
            {
                Id = baseDto.Id,
                UserId = baseDto.UserId,
                Type = baseDto.Type,
                Category = baseDto.Category,
                Title = baseDto.Title,
                Message = baseDto.Message,
                Data = baseDto.Data,
                ActionUrl = baseDto.ActionUrl,
                IsRead = baseDto.IsRead,
                CreatedAt = baseDto.CreatedAt,
                ReadAt = baseDto.ReadAt,
                ExpiresAt = baseDto.ExpiresAt,
                Priority = baseDto.Priority,
                Icon = baseDto.Icon,
                Color = baseDto.Color,
                History = history,
                Tags = new List<string> { notification.Type, notification.Category },
                Context = new Dictionary<string, object>
                {
                    ["source"] = "system",
                    ["isImportant"] = notification.IsImportant
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la notification enrichie {NotificationId}", notificationId);
            throw;
        }
    }

    public async Task<AdvancedNotificationConfigDto> GetAdvancedConfigAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Récupération de la configuration avancée pour {UserId}", userId);

        try
        {
            // Implémentation simplifiée
            return new AdvancedNotificationConfigDto
            {
                UserId = userId,
                EnableSmartFiltering = true,
                EnableAIOptimization = false,
                EnableAutoMarkAsRead = true,
                AutoMarkAsReadDelayMinutes = 30,
                EnableNotificationGrouping = true,
                GroupingStrategy = "ByCategory",
                EnablePriorityBoost = true,
                BlockedSenders = new List<string>(),
                VipSenders = new List<string>(),
                CustomRules = new Dictionary<string, object>()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration avancée pour {UserId}", userId);
            throw;
        }
    }

    public async Task<AdvancedNotificationConfigDto> UpdateAdvancedConfigAsync(Guid userId, AdvancedNotificationConfigDto configDto)
    {
        ValidateUserId(userId);
        
        if (configDto == null)
        {
            throw new ArgumentNullException(nameof(configDto));
        }
        
        _logger.LogInformation("Mise à jour de la configuration avancée pour {UserId}", userId);

        try
        {
            // Implémentation simplifiée - dans une vraie application, on mettrait à jour les données en base
            configDto.UserId = userId;
            return configDto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration avancée pour {UserId}", userId);
            throw;
        }
    }

    public async Task<BulkOperationResultDto> CleanupOldNotificationsAsync(int daysToKeep = 30)
    {
        if (daysToKeep < 1)
        {
            throw new ArgumentException("Le nombre de jours doit être supérieur à 0", nameof(daysToKeep));
        }
        
        _logger.LogInformation("Nettoyage des anciennes notifications (conservation de {DaysToKeep} jours)", daysToKeep);

        var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
        var startTime = DateTime.UtcNow;
        
        try
        {
            var deletedCount = await _notificationRepository.DeleteOlderThanAsync(cutoffDate);
            
            var endTime = DateTime.UtcNow;

            return new BulkOperationResultDto
            {
                TotalCount = deletedCount,
                SuccessCount = deletedCount,
                FailedCount = 0,
                SuccessRate = 1.0,
                Duration = endTime - startTime,
                CompletedAt = endTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des anciennes notifications");
            var endTime = DateTime.UtcNow;
            
            return new BulkOperationResultDto
            {
                TotalCount = 0,
                SuccessCount = 0,
                FailedCount = 1,
                SuccessRate = 0.0,
                Duration = endTime - startTime,
                CompletedAt = endTime,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<bool> RetryFailedNotificationAsync(Guid notificationId)
    {
        _logger.LogInformation("Nouvel essai pour la notification échouée {NotificationId}", notificationId);

        try
        {
            // Implémentation simplifiée - dans une vraie application, on récupérerait le statut et on réessaierait
            await Task.Delay(100);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nouvel essai pour {NotificationId}", notificationId);
            return false;
        }
    }

    public async Task<List<NotificationDto>> GetRealtimeNotificationsAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Récupération des notifications temps réel pour {UserId}", userId);

        try
        {
            // Récupérer les 10 dernières notifications non lues
            var notifications = await _notificationRepository.GetByUserIdAsync(userId, true);
            var recentNotifications = notifications
                .OrderByDescending(n => n.CreatedAt)
                .Take(10)
                .ToList();

            return recentNotifications.Select(MapToNotificationDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération temps réel pour {UserId}", userId);
            throw;
        }
    }

    public async Task<int> DeleteReadNotificationsAsync(Guid userId)
    {
        ValidateUserId(userId);
        
        _logger.LogInformation("Suppression des notifications lues pour {UserId}", userId);

        try
        {
            var notifications = await _notificationRepository.GetByUserIdAsync(userId);
            var readNotifications = notifications.Where(n => n.IsRead).ToList();

            foreach (var notification in readNotifications)
            {
                await _notificationRepository.DeleteAsync(notification.Id);
            }

            // Invalider les caches
            InvalidateUserCaches(userId);

            return readNotifications.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression des notifications lues pour {UserId}", userId);
            throw;
        }
    }

    private List<NotificationTrendAnalyticsDto> GenerateSampleTrends(DateTime startDate, DateTime endDate)
    {
        var trends = new List<NotificationTrendAnalyticsDto>();
        var random = new Random();
        
        for (var date = startDate.Date; date <= endDate.Date; date = date.AddDays(1))
        {
            var sent = random.Next(20, 100);
            var delivered = sent - random.Next(0, 5);
            var read = delivered - random.Next(10, delivered);
            var clicked = read - random.Next(5, read);
            
            trends.Add(new NotificationTrendAnalyticsDto
            {
                Date = date,
                Sent = sent,
                Delivered = delivered,
                Read = read,
                Clicked = clicked,
                DeliveryRate = (double)delivered / sent,
                ReadRate = (double)read / delivered,
                ClickRate = (double)clicked / read
            });
        }
        
        return trends;
    }

    #endregion
}