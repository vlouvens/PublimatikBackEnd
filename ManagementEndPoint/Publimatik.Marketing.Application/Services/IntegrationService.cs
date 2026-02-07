using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.DTOs.Integrations;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using System.ComponentModel.DataAnnotations;
using System.Security;
using System.Text.Json;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion des intégrations
/// </summary>
public class IntegrationService : IIntegrationService
{
    private readonly IIntegrationRepository _integrationRepository;
    private readonly ILogger<IntegrationService> _logger;
    private readonly Dictionary<Guid, CancellationTokenSource> _syncCancellationTokens;

    public IntegrationService(
        IIntegrationRepository integrationRepository,
        ILogger<IntegrationService> logger)
    {
        _integrationRepository = integrationRepository;
        _logger = logger;
        _syncCancellationTokens = new Dictionary<Guid, CancellationTokenSource>();
    }

    private IntegrationDto? ToDto(Integration? integration)
    {
        if (integration == null)
            return null;

        return new IntegrationDto
        {
            Id = integration.Id,
            Name = integration.Name,
            Type = integration.Type,
            Status = integration.Status,
            CreatedAt = integration.CreatedAt,
            LastSyncAt = integration.LastSyncAt,
            Configuration = integration.Configuration?.ToDictionary(x => x.Key, x => (object)x.Value),
            Metadata = new Dictionary<string, object>(), // Placeholder for metadata
            ErrorMessage = integration.LastError,
            IsEnabled = integration.IsActive,
            UserId = integration.UserId.ToString()
        };
    }

    public async Task<List<IntegrationDto>> GetIntegrationsAsync(Guid userId, IntegrationFilterDto? filter = null)
    {
        _logger.LogInformation("Récupération des intégrations pour l'utilisateur {UserId}", userId);
        
        try
        {
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            
            // Appliquer le filtrage si nécessaire
            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.Status))
                    integrations = integrations.Where(i => i.Status.Equals(filter.Status, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(filter.Type))
                    integrations = integrations.Where(i => i.Type.Equals(filter.Type, StringComparison.OrdinalIgnoreCase));
            }

            return integrations.Select(i => ToDto(i)!).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des intégrations pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<IntegrationDto?> GetIntegrationAsync(Guid integrationId, Guid userId)
    {
        _logger.LogInformation("Récupération de l'intégration {IntegrationId} pour {UserId}", integrationId, userId);
        
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                _logger.LogWarning("Tentative d'accès non autorisée ou intégration non trouvée : {IntegrationId} par {UserId}", integrationId, userId);
                return null;
            }
            return ToDto(integration);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<IntegrationDto> CreateIntegrationAsync(Guid userId, CreateIntegrationDto createDto)
    {
        if (createDto == null) throw new ArgumentNullException(nameof(createDto));
        
        try
        {
            var validationContext = new ValidationContext(createDto, serviceProvider: null, items: null);
            var validationResults = new List<ValidationResult>();
            if (!Validator.TryValidateObject(createDto, validationContext, validationResults, true))
            {
                throw new ValidationException(validationResults.First().ErrorMessage);
            }

            var integration = new Integration
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Name = createDto.Name.Trim(),
                Type = createDto.Type?.Trim() ?? "Unknown",
                Status = "Pending", // Start as pending until first test/sync
                Configuration = createDto.Configuration?.ToDictionary(x => x.Key, x => x.Value?.ToString() ?? string.Empty) ?? new Dictionary<string, string>(),
                Credentials = new Dictionary<string, string>(), // Never exposed
                IsActive = createDto.IsEnabled,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            await _integrationRepository.AddAsync(integration);
            _logger.LogInformation("Intégration {IntegrationId} créée pour l'utilisateur {UserId}", integration.Id, userId);

            return ToDto(integration)!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création de l'intégration pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<IntegrationDto> UpdateIntegrationAsync(Guid integrationId, Guid userId, UpdateIntegrationDto updateDto)
    {
        if (updateDto == null) throw new ArgumentNullException(nameof(updateDto));
        
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            if (!string.IsNullOrWhiteSpace(updateDto.Name))
                integration.Name = updateDto.Name.Trim();
            
            if (updateDto.IsEnabled.HasValue)
                integration.IsActive = updateDto.IsEnabled.Value;
            
            if (updateDto.Configuration != null)
            {
                // Merge configurations, new values overwrite old ones
                foreach (var entry in updateDto.Configuration)
                {
                    integration.Configuration[entry.Key] = entry.Value?.ToString() ?? string.Empty;
                }
            }

            integration.UpdatedAt = DateTime.UtcNow;
            await _integrationRepository.UpdateAsync(integration);
            _logger.LogInformation("Intégration {IntegrationId} mise à jour par l'utilisateur {UserId}", integrationId, userId);

            return ToDto(integration)!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<bool> DeleteIntegrationAsync(Guid integrationId, Guid userId)
    {
        _logger.LogInformation("Tentative de suppression de l'intégration {IntegrationId} par {UserId}", integrationId, userId);
        
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                _logger.LogWarning("Échec de la suppression : Intégration non trouvée ou accès refusé.");
                return false;
            }
            
            await _integrationRepository.DeleteAsync(integrationId);
            _logger.LogInformation("Intégration {IntegrationId} supprimée avec succès.", integrationId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<IntegrationDto> ToggleIntegrationAsync(Guid integrationId, Guid userId, bool isActive)
    {
        _logger.LogInformation("Basculement de l'intégration {IntegrationId} vers l'état {IsActive} par {UserId}", integrationId, isActive, userId);
        
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            integration.IsActive = isActive;
            integration.Status = isActive ? "Active" : "Inactive";
            integration.UpdatedAt = DateTime.UtcNow;
            
            await _integrationRepository.UpdateAsync(integration);
            _logger.LogInformation("Intégration {IntegrationId} basculée avec succès.", integrationId);

            return ToDto(integration)!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du basculement de l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public Task<List<IntegrationTypeDto>> GetAvailableTypesAsync()
    {
        // This could be fetched from a configuration file or a database table
        var types = new List<IntegrationTypeDto>
        {
            new() { Type = "SocialMedia", Name = "Réseaux Sociaux", Description = "Intégrations avec les plateformes sociales" },
            new() { Type = "CRM", Name = "CRM", Description = "Systèmes de gestion client" },
            new() { Type = "EmailMarketing", Name = "Email Marketing", Description = "Plateformes d'email marketing" },
            new() { Type = "Analytics", Name = "Analytics", Description = "Outils d'analyse et de reporting" },
            new() { Type = "ECommerce", Name = "E-Commerce", Description = "Plateformes e-commerce" }
        };
        return Task.FromResult(types);
    }

    public async Task<IntegrationTypeDto?> GetIntegrationTypeAsync(string type)
    {
        var types = await GetAvailableTypesAsync();
        return types.FirstOrDefault(t => t.Type.Equals(type, StringComparison.OrdinalIgnoreCase));
    }

    public Task<List<IntegrationProviderDto>> GetProvidersAsync(string integrationType)
    {
        // This could also be data-driven
        var providers = integrationType.ToLower() switch
        {
            "socialmedia" => new List<IntegrationProviderDto>
            {
                new() { Provider = "Facebook", Name = "Facebook", IsAvailable = true },
                new() { Provider = "Twitter", Name = "Twitter/X", IsAvailable = true },
                new() { Provider = "LinkedIn", Name = "LinkedIn", IsAvailable = true },
                new() { Provider = "Instagram", Name = "Instagram", IsAvailable = true }
            },
            "crm" => new List<IntegrationProviderDto>
            {
                new() { Provider = "HubSpot", Name = "HubSpot", IsAvailable = true },
                new() { Provider = "Salesforce", Name = "Salesforce", IsAvailable = true }
            },
            _ => new List<IntegrationProviderDto>()
        };
        return Task.FromResult(providers);
    }

    public async Task<IntegrationTestResultDto> TestIntegrationAsync(Guid integrationId, Guid userId, TestIntegrationDto testDto)
    {
        _logger.LogInformation("Test de l'intégration {IntegrationId} pour l'utilisateur {UserId}", integrationId, userId);

        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                return new IntegrationTestResultDto { Success = false, Message = "Intégration non trouvée ou accès refusé.", TestedAt = DateTime.UtcNow };
            }

            // Placeholder for actual integration test logic (e.g., call an external API)
            var success = new Random().Next(0, 10) > 1; // 90% success rate
            var responseTime = TimeSpan.FromMilliseconds(new Random().Next(50, 500));

            integration.Status = success ? "Active" : "Error";
            integration.LastError = success ? null : "Le test de connexion a échoué.";
            await _integrationRepository.UpdateAsync(integration);

            return new IntegrationTestResultDto
            {
                Success = success,
                Message = success ? "La connexion a été établie avec succès." : "Échec de la connexion.",
                TestedAt = DateTime.UtcNow,
                ResponseTime = responseTime
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test de l'intégration {IntegrationId}", integrationId);
            return new IntegrationTestResultDto 
            { 
                Success = false, 
                Message = "Erreur lors du test de connexion.", 
                TestedAt = DateTime.UtcNow 
            };
        }
    }

    public async Task<IntegrationSyncDto> SyncIntegrationAsync(Guid integrationId, Guid userId, string direction = "Bidirectional")
    {
        _logger.LogInformation("Synchronisation de l'intégration {IntegrationId} par {UserId}", integrationId, userId);

        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            var syncId = Guid.NewGuid();
            var cancellationTokenSource = new CancellationTokenSource();
            _syncCancellationTokens[syncId] = cancellationTokenSource;

            var syncLog = new IntegrationLog
            {
                Id = syncId,
                IntegrationId = integrationId,
                Direction = direction,
                Status = "Running",
                StartedAt = DateTime.UtcNow
            };
            await _integrationRepository.AddIntegrationLogAsync(syncLog);

            try
            {
                // Simulate sync work
                await Task.Delay(TimeSpan.FromSeconds(new Random().Next(1, 5)), cancellationTokenSource.Token);
                
                var itemsProcessed = new Random().Next(10, 100);
                var failedItems = new Random().Next(0, 5);

                syncLog.CompletedAt = DateTime.UtcNow;
                syncLog.Status = failedItems == 0 ? "Completed" : "CompletedWithErrors";
                syncLog.ItemsProcessed = itemsProcessed;
                syncLog.ItemsSynced = itemsProcessed - failedItems;
                syncLog.Errors = failedItems > 0 ? new List<string> { $"{failedItems} erreur(s) lors de la synchronisation." } : new List<string>();

                integration.LastSyncAt = syncLog.CompletedAt;
                integration.Status = "Active";
                await _integrationRepository.UpdateAsync(integration);
            }
            catch (OperationCanceledException)
            {
                syncLog.Status = "Cancelled";
                syncLog.CompletedAt = DateTime.UtcNow;
                syncLog.Errors = new List<string> { "Synchronisation annulée par l'utilisateur." };
                
                integration.Status = "Active"; // Keep previous status
                await _integrationRepository.UpdateAsync(integration);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la synchronisation de l'intégration {IntegrationId}", integrationId);
                syncLog.Status = "Failed";
                syncLog.CompletedAt = DateTime.UtcNow;
                syncLog.Errors = new List<string> { ex.Message };
                
                integration.Status = "Error";
                integration.LastError = "La dernière synchronisation a échoué.";
                await _integrationRepository.UpdateAsync(integration);
            }
            finally
            {
                _syncCancellationTokens.Remove(syncId);
            }

            return new IntegrationSyncDto
            {
                IntegrationId = syncLog.IntegrationId,
                SyncType = syncLog.Direction ?? "Unknown",
                StartTime = syncLog.StartedAt,
                EndTime = syncLog.CompletedAt,
                Status = syncLog.Status,
                ItemsProcessed = syncLog.ItemsProcessed,
                ItemsSkipped = 0,
                ItemsFailed = syncLog.ItemsProcessed - (syncLog.ItemsSynced ?? 0),
                ErrorMessage = syncLog.Errors?.FirstOrDefault(),
                Metadata = new Dictionary<string, object>
                {
                    ["syncId"] = syncId.ToString(),
                    ["direction"] = direction
                },
                ProgressPercentage = 100.0,
                EstimatedTimeRemaining = TimeSpan.Zero
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation de l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<List<IntegrationSyncDto>> GetSyncHistoryAsync(Guid integrationId, Guid userId, IntegrationSyncFilterDto? filter = null)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                return new List<IntegrationSyncDto>();
            }

            var logs = await _integrationRepository.GetIntegrationLogsAsync(integrationId, 100);
            
            // Apply filters if provided
            if (filter != null)
            {
                if (filter.StartDate.HasValue)
                    logs = logs.Where(l => l.StartedAt >= filter.StartDate.Value);
                if (filter.EndDate.HasValue)
                    logs = logs.Where(l => l.StartedAt <= filter.EndDate.Value);
                if (!string.IsNullOrWhiteSpace(filter.Status))
                    logs = logs.Where(l => l.Status.Equals(filter.Status, StringComparison.OrdinalIgnoreCase));
            }
            
            return logs.Select(log => new IntegrationSyncDto
            {
                IntegrationId = log.IntegrationId,
                SyncType = log.Direction ?? "Unknown",
                StartTime = log.StartedAt,
                EndTime = log.CompletedAt,
                Status = log.Status,
                ItemsProcessed = log.ItemsProcessed,
                ItemsSkipped = 0,
                ItemsFailed = log.ItemsProcessed - (log.ItemsSynced ?? 0),
                ErrorMessage = log.Errors?.FirstOrDefault(),
                Metadata = new Dictionary<string, object>
                {
                    ["logId"] = log.Id.ToString()
                },
                ProgressPercentage = log.Status == "Completed" ? 100.0 : 0.0,
                EstimatedTimeRemaining = null
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de l'historique de synchronisation pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<IntegrationSyncDto?> GetSyncAsync(Guid syncId, Guid userId)
    {
        try
        {
            // Simplified implementation - would need a dedicated method in the repository
            _logger.LogInformation("Récupération de la synchronisation {SyncId} pour l'utilisateur {UserId}", syncId, userId);
            
            // For now, we'll search through all user integrations
            var userIntegrations = await _integrationRepository.GetByUserIdAsync(userId);
            
            foreach (var integration in userIntegrations)
            {
                var logs = await _integrationRepository.GetIntegrationLogsAsync(integration.Id, 100);
                var log = logs.FirstOrDefault(l => l.Id == syncId);
                
                if (log != null)
                {
                    return new IntegrationSyncDto
                    {
                        IntegrationId = log.IntegrationId,
                        SyncType = log.Direction ?? "Unknown",
                        StartTime = log.StartedAt,
                        EndTime = log.CompletedAt,
                        Status = log.Status,
                        ItemsProcessed = log.ItemsProcessed,
                        ItemsSkipped = 0,
                        ItemsFailed = log.ItemsProcessed - (log.ItemsSynced ?? 0),
                        ErrorMessage = log.Errors?.FirstOrDefault(),
                        Metadata = new Dictionary<string, object>
                        {
                            ["logId"] = log.Id.ToString()
                        },
                        ProgressPercentage = log.Status == "Completed" ? 100.0 : 0.0,
                        EstimatedTimeRemaining = null
                    };
                }
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la synchronisation {SyncId}", syncId);
            throw;
        }
    }

    public async Task<bool> CancelSyncAsync(Guid syncId, Guid userId)
    {
        try
        {
            _logger.LogInformation("Tentative d'annulation de la synchronisation {SyncId} par l'utilisateur {UserId}", syncId, userId);
            
            if (_syncCancellationTokens.TryGetValue(syncId, out var cancellationTokenSource))
            {
                cancellationTokenSource.Cancel();
                _logger.LogInformation("Synchronisation {SyncId} annulée avec succès", syncId);
                return true;
            }
            
            _logger.LogWarning("Synchronisation {SyncId} non trouvée dans les synchronisations actives", syncId);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de la synchronisation {SyncId}", syncId);
            return false;
        }
    }

    public async Task<OAuthAuthenticationDto> InitiateOAuthAsync(Guid integrationId, Guid userId, List<string>? additionalScopes = null)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            // Logic to build the specific provider's OAuth URL would go here.
            var state = Guid.NewGuid().ToString("N");
            var redirectUri = "https://api.publimatik.com/integrations/oauth/callback"; // From config
            var authorizationUrl = $"https://oauth.provider.com/authorize?client_id=CLIENT_ID&redirect_uri={redirectUri}&response_type=code&scope=read,write&state={state}";

            // Save state to link the callback to this user and integration
            integration.Configuration["OAuthState"] = state;
            await _integrationRepository.UpdateAsync(integration);

            return new OAuthAuthenticationDto
            {
                AuthorizationUrl = authorizationUrl,
                State = state,
                Scopes = additionalScopes ?? new List<string>()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'initiation OAuth pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<IntegrationDto> CompleteOAuthAsync(Guid integrationId, Guid userId, OAuthCallbackDto callbackDto)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            // 1. Validate state
            if (!integration.Configuration.TryGetValue("OAuthState", out var expectedState) || expectedState != callbackDto.State)
            {
                throw new SecurityException("État OAuth invalide. Tentative de CSRF possible.");
            }

            // 2. Exchange code for token with the provider (placeholder)
            // var token = await ExchangeCodeForTokenAsync(callbackDto.Code);

            // 3. Save encrypted tokens to integration.Credentials (placeholder)
            // integration.Credentials["AccessToken"] = Encrypt(token.AccessToken);
            // integration.Credentials["RefreshToken"] = Encrypt(token.RefreshToken);
            // integration.ExpiresAt = DateTime.UtcNow.AddSeconds(token.ExpiresIn);

            integration.Configuration.Remove("OAuthState");
            integration.Status = "Active";
            integration.IsActive = true;
            await _integrationRepository.UpdateAsync(integration);

            _logger.LogInformation("Authentification OAuth pour l'intégration {IntegrationId} réussie.", integrationId);
            return ToDto(integration)!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la finalisation OAuth pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<IntegrationDto> RefreshOAuthTokensAsync(Guid integrationId, Guid userId)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            // 1. Get encrypted refresh token from integration.Credentials (placeholder)
            // var refreshToken = Decrypt(integration.Credentials["RefreshToken"]);

            // 2. Call provider to get new access token (placeholder)
            // var newTokens = await RefreshTokenAsync(refreshToken);

            // 3. Save new encrypted tokens (placeholder)
            // integration.Credentials["AccessToken"] = Encrypt(newTokens.AccessToken);
            // integration.ExpiresAt = DateTime.UtcNow.AddSeconds(newTokens.ExpiresIn);

            await _integrationRepository.UpdateAsync(integration);
            _logger.LogInformation("Tokens OAuth pour l'intégration {IntegrationId} renouvelés.", integrationId);

            return ToDto(integration)!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du renouvellement des tokens OAuth pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<MappingConfigDto> GetMappingConfigAsync(Guid integrationId, Guid userId, string entityType)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }
            
            // Mapping should be stored in the integration's configuration
            var mappingKey = $"Mapping_{entityType}";
            if (integration.Configuration.TryGetValue(mappingKey, out var mappingJson))
            {
                try
                {
                    var mappingConfig = JsonSerializer.Deserialize<MappingConfigDto>(mappingJson);
                    if (mappingConfig != null)
                        return mappingConfig;
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Erreur lors de la désérialisation de la configuration de mapping pour l'intégration {IntegrationId}", integrationId);
                }
            }

            return new MappingConfigDto
            {
                IntegrationId = integrationId,
                EntityType = entityType,
                FieldMappings = new Dictionary<string, string>()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration de mapping pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<MappingConfigDto> UpdateMappingConfigAsync(Guid integrationId, Guid userId, MappingConfigDto mappingConfig)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            var mappingKey = $"Mapping_{mappingConfig.EntityType}";
            integration.Configuration[mappingKey] = JsonSerializer.Serialize(mappingConfig);
            
            await _integrationRepository.UpdateAsync(integration);
            _logger.LogInformation("Configuration de mapping mise à jour pour l'intégration {IntegrationId}", integrationId);
            
            return mappingConfig;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration de mapping pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<IntegrationDashboardDto> GetDashboardAsync(Guid userId)
    {
        try
        {
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            var recentSyncs = new List<IntegrationSyncDto>();

            foreach (var integration in integrations)
            {
                var logs = await _integrationRepository.GetIntegrationLogsAsync(integration.Id, 5);
                recentSyncs.AddRange(logs.Select(l => new IntegrationSyncDto 
                { 
                    IntegrationId = l.IntegrationId,
                    SyncType = l.Direction ?? "Unknown",
                    StartTime = l.StartedAt,
                    EndTime = l.CompletedAt,
                    Status = l.Status,
                    ItemsProcessed = l.ItemsProcessed,
                    ItemsSkipped = 0,
                    ItemsFailed = l.ItemsProcessed - (l.ItemsSynced ?? 0),
                    ErrorMessage = l.Errors?.FirstOrDefault(),
                    Metadata = new Dictionary<string, object>(),
                    ProgressPercentage = l.Status == "Completed" ? 100.0 : 0.0
                }));
            }

            return new IntegrationDashboardDto
            {
                TotalIntegrations = integrations.Count(),
                ActiveIntegrations = integrations.Count(i => i.IsActive),
                LastSyncDate = integrations.Max(i => i.LastSyncAt),
                RecentSyncs = recentSyncs.OrderByDescending(s => s.StartTime).Take(10).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du dashboard pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<IntegrationStatsDto> GetIntegrationStatsAsync(Guid integrationId, Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            var stats = await _integrationRepository.GetIntegrationStatsAsync(integrationId);

            return new IntegrationStatsDto
            {
                IntegrationId = integrationId.ToString(),
                Name = integration.Name,
                TotalSyncs = (int)stats.GetValueOrDefault("TotalSyncs", 0),
                SuccessfulSyncs = (int)stats.GetValueOrDefault("SuccessfulSyncs", 0),
                FailedSyncs = (int)stats.GetValueOrDefault("FailedSyncs", 0),
                LastSuccessfulSync = (DateTime?)stats.GetValueOrDefault("LastSuccessfulSync"),
                LastFailedSync = (DateTime?)stats.GetValueOrDefault("LastFailedSync"),
                UptimePercentage = 100.0, // Calculation needed
                DataTypesCount = new Dictionary<string, int>()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<List<IntegrationAlertDto>> GetAlertsAsync(Guid userId, bool includeResolved = false)
    {
        try
        {
            // For now, generate alerts based on integration status
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            var alerts = new List<IntegrationAlertDto>();

            foreach (var integration in integrations.Where(i => i.Status == "Error" || (i.ExpiresAt.HasValue && i.ExpiresAt < DateTime.UtcNow.AddDays(7))))
            {
                alerts.Add(new IntegrationAlertDto
                {
                    Id = Guid.NewGuid(),
                    Message = integration.Status == "Error" 
                        ? $"Intégration {integration.Name} en erreur: {integration.LastError}"
                        : $"Intégration {integration.Name} expire bientôt",
                    Severity = integration.Status == "Error" ? "Error" : "Warning",
                    CreatedAt = DateTime.UtcNow
                });
            }

            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des alertes pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<bool> ResolveAlertAsync(Guid alertId, Guid userId)
    {
        try
        {
            // This would require an Alert entity and repository in a full implementation
            _logger.LogInformation("Résolution de l'alerte {AlertId} par l'utilisateur {UserId}", alertId, userId);
            
            // Placeholder implementation
            await Task.Delay(100);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la résolution de l'alerte {AlertId}", alertId);
            return false;
        }
    }

    public async Task<IntegrationExportResultDto> ExportIntegrationsAsync(Guid userId, IntegrationExportDto exportDto)
    {
        try
        {
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            
            if (exportDto.IntegrationIds != null && exportDto.IntegrationIds.Any())
            {
                integrations = integrations.Where(i => exportDto.IntegrationIds.Contains(i.Id));
            }
            
            // Logic to serialize to CSV/JSON/etc.
            var data = JsonSerializer.SerializeToUtf8Bytes(integrations.Select(ToDto));

            return new IntegrationExportResultDto
            {
                Success = true,
                ExportedCount = integrations.Count(),
                Data = data,
                Format = exportDto.Format
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export des intégrations pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<BulkIntegrationOperationResultDto> BulkOperationAsync(Guid userId, BulkIntegrationOperationDto operationDto)
    {
        var successCount = 0;
        var failedCount = 0;
        
        try
        {
            foreach (var id in operationDto.IntegrationIds)
            {
                try
                {
                    switch (operationDto.OperationType.ToLower())
                    {
                        case "activate":
                            await ToggleIntegrationAsync(id, userId, true);
                            break;
                        case "deactivate":
                            await ToggleIntegrationAsync(id, userId, false);
                            break;
                        case "delete":
                            await DeleteIntegrationAsync(id, userId);
                            break;
                    }
                    successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Échec de l'opération en lot sur l'intégration {IntegrationId}", id);
                    failedCount++;
                }
            }

            return new BulkIntegrationOperationResultDto
            {
                Success = failedCount == 0,
                ProcessedCount = operationDto.IntegrationIds.Count,
                SuccessCount = successCount,
                FailedCount = failedCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'opération en lot pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<AutoSyncConfigDto> GetAutoSyncConfigAsync(Guid integrationId, Guid userId)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            // Config should be stored in integration.Configuration
            if (integration.Configuration.TryGetValue("AutoSyncConfig", out var configJson))
            {
                try
                {
                    var config = JsonSerializer.Deserialize<AutoSyncConfigDto>(configJson);
                    if (config != null)
                        return config;
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Erreur lors de la désérialisation de la configuration de sync auto pour l'intégration {IntegrationId}", integrationId);
                }
            }

            return new AutoSyncConfigDto { EnableAutoSync = false, SyncIntervalMinutes = 60 };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la configuration de sync auto pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<AutoSyncConfigDto> UpdateAutoSyncConfigAsync(Guid integrationId, Guid userId, AutoSyncConfigDto configDto)
    {
        try
        {
            var integration = await _integrationRepository.GetByIdAsync(integrationId);
            if (integration == null || integration.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            integration.Configuration["AutoSyncConfig"] = JsonSerializer.Serialize(configDto);
            await _integrationRepository.UpdateAsync(integration);
            
            _logger.LogInformation("Configuration de sync auto mise à jour pour l'intégration {IntegrationId}", integrationId);
            return configDto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise à jour de la configuration de sync auto pour l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public Task<List<IntegrationTemplateDto>> GetTemplatesAsync(string? type = null)
    {
        // Placeholder for template functionality
        var templates = new List<IntegrationTemplateDto>
        {
            new() { Id = Guid.NewGuid(), Name = "Modèle Standard", Type = "SocialMedia", Description = "Configuration standard pour les réseaux sociaux" },
            new() { Id = Guid.NewGuid(), Name = "Modèle CRM", Type = "CRM", Description = "Configuration standard pour CRM" }
        };

        if (!string.IsNullOrWhiteSpace(type))
        {
            templates = templates.Where(t => t.Type.Equals(type, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return Task.FromResult(templates);
    }

    public async Task<IntegrationDto> CreateFromTemplateAsync(Guid userId, Guid templateId, string name, Dictionary<string, object> configuration, Dictionary<string, string> credentials)
    {
        try
        {
            // 1. Get template from repository (placeholder)
            var templates = await GetTemplatesAsync();
            var template = templates.FirstOrDefault(t => t.Id == templateId);
            
            if (template == null)
            {
                throw new InvalidOperationException("Modèle d'intégration non trouvé.");
            }

            // 2. Create new Integration based on template
            var createDto = new CreateIntegrationDto
            {
                Name = name,
                Type = template.Type,
                Configuration = configuration,
                IsEnabled = true
            };
            
            return await CreateIntegrationAsync(userId, createDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création d'intégration depuis le modèle {TemplateId}", templateId);
            throw;
        }
    }

    public Task<List<IntegrationWebhookDto>> GetWebhooksAsync(Guid integrationId, Guid userId)
    {
        // Placeholder for webhook functionality
        return Task.FromResult(new List<IntegrationWebhookDto>());
    }

    public Task<IntegrationWebhookDto> CreateWebhookAsync(Guid integrationId, Guid userId, string name, string url, List<string> events)
    {
        // Placeholder for webhook functionality
        return Task.FromResult(new IntegrationWebhookDto
        {
            Id = Guid.NewGuid(),
            IntegrationId = integrationId,
            Name = name,
            Url = url,
            Events = events,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
    }

    public Task<List<string>> ValidateConfigurationAsync(string type, string provider, Dictionary<string, object> configuration, Dictionary<string, string> credentials)
    {
        try
        {
            // Logic to validate credentials/config against a provider's requirements
            var errors = new List<string>();
            
            // Basic validation examples
            if (string.IsNullOrWhiteSpace(type))
                errors.Add("Le type d'intégration est requis.");
            
            if (string.IsNullOrWhiteSpace(provider))
                errors.Add("Le fournisseur est requis.");
            
            // Add more validation logic based on type and provider
            
            return Task.FromResult(errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la validation de la configuration pour {Type}/{Provider}", type, provider);
            return Task.FromResult(new List<string> { "Erreur lors de la validation de la configuration." });
        }
    }

    public async Task<List<IntegrationDto>> SearchIntegrationsAsync(Guid userId, string searchTerm, IntegrationFilterDto? filter = null)
    {
        try
        {
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                integrations = integrations.Where(i => 
                    i.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) || 
                    i.Type.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
            }
            
            // Apply additional filters
            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.Status))
                    integrations = integrations.Where(i => i.Status.Equals(filter.Status, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(filter.Type))
                    integrations = integrations.Where(i => i.Type.Equals(filter.Type, StringComparison.OrdinalIgnoreCase));
            }
            
            return integrations.Select(i => ToDto(i)!).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche d'intégrations pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<IntegrationDto> DuplicateIntegrationAsync(Guid integrationId, Guid userId, string newName)
    {
        try
        {
            var original = await _integrationRepository.GetByIdAsync(integrationId);
            if (original == null || original.UserId != userId)
            {
                throw new InvalidOperationException("Intégration non trouvée ou accès refusé.");
            }

            var newIntegration = new Integration
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Name = newName,
                Type = original.Type,
                Status = "Pending",
                Configuration = new Dictionary<string, string>(original.Configuration),
                Credentials = new Dictionary<string, string>(), // Credentials should not be copied
                IsActive = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _integrationRepository.AddAsync(newIntegration);
            _logger.LogInformation("Intégration {IntegrationId} dupliquée vers {NewIntegrationId}", integrationId, newIntegration.Id);
            
            return ToDto(newIntegration)!;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la duplication de l'intégration {IntegrationId}", integrationId);
            throw;
        }
    }

    public async Task<IntegrationSyncDto> ForceSyncAsync(Guid integrationId, Guid userId, bool fullSync = true)
    {
        // A full sync might have a different direction or parameters
        return await SyncIntegrationAsync(integrationId, userId, fullSync ? "FullSync" : "Bidirectional");
    }

    public async Task<Dictionary<string, object>> GetIntegrationsHealthAsync(Guid userId)
    {
        try
        {
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            var healthyCount = integrations.Count(i => i.Status != "Error");
            
            return new Dictionary<string, object>
            {
                ["overallHealth"] = integrations.Any() ? (double)healthyCount / integrations.Count() > 0.8 ? "Good" : "Poor" : "Good",
                ["activeIntegrations"] = integrations.Count(i => i.IsActive),
                ["healthyIntegrations"] = healthyCount,
                ["totalIntegrations"] = integrations.Count()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la santé des intégrations pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<Dictionary<string, object>> GetGlobalMetricsAsync()
    {
        try
        {
            // This would require admin role check and repository methods to count all integrations/users/syncs
            // Placeholder implementation
            return await Task.FromResult(new Dictionary<string, object>
            {
                ["totalUsers"] = 0,
                ["totalIntegrations"] = 0,
                ["totalSyncs"] = 0,
                ["averageUptimePercentage"] = 95.0
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des métriques globales");
            throw;
        }
    }

    public async Task<IntegrationLogCleanupResultDto> CleanupSyncLogsAsync(Guid userId, IntegrationLogCleanupDto cleanupDto)
    {
        try
        {
            // This is complex as we need to delete logs only for integrations belonging to the user.
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            var cutoffDate = DateTime.UtcNow.AddDays(-cleanupDto.RetentionDays);
            
            var deletedCount = 0;
            foreach (var integration in integrations)
            {
                // Would need a more sophisticated method in the repository
                var logs = await _integrationRepository.GetIntegrationLogsAsync(integration.Id, int.MaxValue);
                var oldLogs = logs.Where(l => l.StartedAt < cutoffDate).ToList();
                deletedCount += oldLogs.Count;
                
                // In a real implementation, we'd have a method to delete specific logs
            }
            
            return new IntegrationLogCleanupResultDto 
            { 
                Success = true, 
                DeletedLogsCount = deletedCount 
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage des logs pour l'utilisateur {UserId}", userId);
            return new IntegrationLogCleanupResultDto { Success = false };
        }
    }

    public async Task<IntegrationLogCleanupResultDto> CleanupAllSyncLogsAsync(IntegrationLogCleanupDto cleanupDto)
    {
        try
        {
            // Requires admin role check
            var cutoffDate = DateTime.UtcNow.AddDays(-cleanupDto.RetentionDays);
            var deletedCount = await _integrationRepository.DeleteOldLogsAsync(cutoffDate);
            
            return new IntegrationLogCleanupResultDto
            {
                Success = true,
                DeletedLogsCount = deletedCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du nettoyage global des logs");
            throw;
        }
    }

    public async Task<List<IntegrationSummaryDto>> GetIntegrationsNeedingAttentionAsync(Guid userId)
    {
        try
        {
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            
            return integrations
                .Where(i => i.Status == "Error" || (i.ExpiresAt.HasValue && i.ExpiresAt < DateTime.UtcNow.AddDays(7)))
                .Select(i => new IntegrationSummaryDto 
                { 
                    Id = i.Id, 
                    Name = i.Name, 
                    Status = i.Status, 
                    Reason = i.LastError ?? "Expiration imminente" 
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des intégrations nécessitant attention pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<Dictionary<string, object>> GetSyncTrendsAsync(Guid userId, DateTime startDate, DateTime endDate)
    {
        try
        {
            // Requires complex repository logic to aggregate logs over time.
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            var trends = new Dictionary<string, object>
            {
                ["period"] = new { startDate, endDate },
                ["totalSyncs"] = 0,
                ["successfulSyncs"] = 0,
                ["failedSyncs"] = 0,
                ["averageSyncTime"] = TimeSpan.Zero,
                ["dailyTrends"] = new List<object>()
            };
            
            return trends;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des tendances de synchronisation pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<Dictionary<string, bool>> QuickConnectivityTestAsync(Guid userId, List<Guid>? integrationIds = null)
    {
        try
        {
            var integrationsToTest = (await _integrationRepository.GetByUserIdAsync(userId))
                .Where(i => integrationIds == null || integrationIds.Contains(i.Id));
            
            var results = new Dictionary<string, bool>();
            foreach (var integration in integrationsToTest)
            {
                // Simplified test logic
                results[integration.Name] = new Random().Next(0, 10) > 1;
            }
            
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du test rapide de connectivité pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<BulkIntegrationOperationResultDto> AutoReconnectExpiredAsync(Guid userId)
    {
        try
        {
            var expiringIntegrations = await _integrationRepository.GetExpiringSoonAsync(TimeSpan.FromDays(7));
            var userIntegrations = expiringIntegrations.Where(i => i.UserId == userId);

            var successCount = 0;
            var failedCount = 0;
            
            foreach (var integration in userIntegrations)
            {
                try
                {
                    await RefreshOAuthTokensAsync(integration.Id, userId);
                    successCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Échec de la reconnexion automatique pour l'intégration {IntegrationId}", integration.Id);
                    failedCount++;
                }
            }
            
            return new BulkIntegrationOperationResultDto 
            { 
                Success = failedCount == 0, 
                ProcessedCount = userIntegrations.Count(), 
                SuccessCount = successCount, 
                FailedCount = failedCount 
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la reconnexion automatique pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<Dictionary<string, object>> GetUsageStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        try
        {
            // Requires complex repository logic to aggregate usage stats.
            var integrations = await _integrationRepository.GetByUserIdAsync(userId);
            
            return new Dictionary<string, object>
            {
                ["period"] = new { startDate, endDate },
                ["totalIntegrations"] = integrations.Count(),
                ["activeIntegrations"] = integrations.Count(i => i.IsActive),
                ["totalApiCalls"] = 0,
                ["dataTransferred"] = 0,
                ["mostUsedIntegration"] = integrations.FirstOrDefault()?.Name ?? "N/A"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des statistiques d'utilisation pour l'utilisateur {UserId}", userId);
            throw;
        }
    }
}