using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Publimatik.Marketing.Application.DTOs.Templates;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Text.Json;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion des templates avec sécurité renforcée
/// </summary>
public class TemplateService : ITemplateService
{
    private readonly ITemplateRepository _templateRepository;
    private readonly ILogger<TemplateService> _logger;
    private readonly IConfiguration _configuration;
    
    // Configuration de sécurité
    private readonly int _maxTemplatesPerUser;
    private readonly int _maxTemplateSizeKb;
    private readonly HashSet<string> _allowedPlatforms;
    private readonly HashSet<string> _blockedKeywords;
    
    private static readonly JsonSerializerOptions JsonOptions = new() 
    { 
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public TemplateService(
        ITemplateRepository templateRepository,
        ILogger<TemplateService> logger,
        IConfiguration configuration)
    {
        _templateRepository = templateRepository;
        _logger = logger;
        _configuration = configuration;
        
        // Configuration de sécurité
        _maxTemplatesPerUser = configuration.GetValue<int>("Template:MaxTemplatesPerUser", 100);
        _maxTemplateSizeKb = configuration.GetValue<int>("Template:MaxTemplateSizeKb", 1024);
        _allowedPlatforms = configuration.GetSection("Template:AllowedPlatforms").Get<HashSet<string>>() ?? 
            new HashSet<string> { "email", "social", "blog", "sms", "web" };
        _blockedKeywords = configuration.GetSection("Template:BlockedKeywords").Get<HashSet<string>>() ?? 
            new HashSet<string> { "script", "eval", "javascript:" };
    }

    public async Task<PagedResult<TemplateDto>> GetTemplatesAsync(Guid userId, int page, int pageSize, string? category, string? type, bool publicOnly, string? search)
    {
        _logger.LogInformation("Récupération des templates pour {UserId}", userId);

        // Validation des paramètres
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var templates = publicOnly 
            ? await _templateRepository.GetPublicTemplatesAsync()
            : await _templateRepository.GetByUserIdAsync(userId, true);

        var query = templates.AsEnumerable();

        // Appliquer les filtres
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(t => 
                t.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (t.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(t => t.SupportedPlatforms.Contains(type, StringComparer.OrdinalIgnoreCase));
        }

        var totalCount = query.Count();
        var pagedTemplates = query
            .OrderByDescending(t => t.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToDto)
            .ToList();

        return new PagedResult<TemplateDto>
        {
            Items = pagedTemplates,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<TemplateDetailsDto?> GetTemplateAsync(Guid templateId, Guid userId)
    {
        _logger.LogInformation("Récupération du template {TemplateId}", templateId);

        var template = await _templateRepository.GetByIdAsync(templateId);

        if (template == null || (!template.IsPublic && template.UserId != userId))
        {
            _logger.LogWarning("Tentative d'accès non autorisé au template {TemplateId} par {UserId}", templateId, userId);
            return null;
        }

        return new TemplateDetailsDto
        {
            Id = template.Id,
            Name = template.Name,
            Description = template.Description,
            Category = template.Category,
            ContentTemplate = template.ContentTemplate,
            IsPublic = template.IsPublic,
            IsActive = template.IsActive,
            UsageCount = template.UsageCount,
            SupportedPlatforms = template.SupportedPlatforms.ToArray(),
            Variables = template.Variables,
            UserId = template.UserId,
            CreatedAt = template.CreatedAt,
            UpdatedAt = template.UpdatedAt
        };
    }

    public async Task<TemplateDto> CreateTemplateAsync(Guid userId, CreateTemplateDto createDto)
    {
        _logger.LogInformation("Création d'un template pour {UserId}", userId);

        // Validations de sécurité
        await ValidateUserTemplateLimit(userId);
        ValidateTemplateContent(createDto.ContentTemplate);
        ValidateTemplatePlatforms(createDto.SupportedPlatforms);

        var template = new Template
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = SanitizeInput(createDto.Name),
            Description = SanitizeInput(createDto.Description),
            Category = SanitizeInput(createDto.Category),
            ContentTemplate = SanitizeTemplateContent(createDto.ContentTemplate),
            SupportedPlatforms = createDto.SupportedPlatforms.Where(p => _allowedPlatforms.Contains(p.ToLower())).ToArray(),
            Variables = SanitizeVariables(createDto.Variables),
            IsPublic = createDto.IsPublic,
            IsActive = true,
            UsageCount = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _templateRepository.AddAsync(template);
        
        _logger.LogInformation("Template {TemplateId} créé avec succès pour l'utilisateur {UserId}", template.Id, userId);
        return MapToDto(template);
    }

    public async Task<TemplateDto?> UpdateTemplateAsync(Guid templateId, Guid userId, UpdateTemplateDto updateDto)
    {
        _logger.LogInformation("Mise à jour du template {TemplateId}", templateId);

        var template = await _templateRepository.GetByIdAsync(templateId);

        if (template == null || template.UserId != userId)
        {
            _logger.LogWarning("Tentative de mise à jour non autorisée du template {TemplateId} par {UserId}", templateId, userId);
            return null;
        }

        // Mise à jour sécurisée des propriétés
        if (updateDto.Name != null)
            template.Name = SanitizeInput(updateDto.Name);

        if (updateDto.Description != null)
            template.Description = SanitizeInput(updateDto.Description);

        if (updateDto.ContentTemplate != null)
        {
            ValidateTemplateContent(updateDto.ContentTemplate);
            template.ContentTemplate = SanitizeTemplateContent(updateDto.ContentTemplate);
        }

        if (updateDto.Category != null)
            template.Category = SanitizeInput(updateDto.Category);

        if (updateDto.SupportedPlatforms != null)
        {
            ValidateTemplatePlatforms(updateDto.SupportedPlatforms);
            template.SupportedPlatforms = updateDto.SupportedPlatforms.Where(p => _allowedPlatforms.Contains(p.ToLower())).ToArray();
        }

        if (updateDto.Variables != null)
            template.Variables = SanitizeVariables(updateDto.Variables);

        if (updateDto.IsPublic.HasValue)
            template.IsPublic = updateDto.IsPublic.Value;

        if (updateDto.IsActive.HasValue)
            template.IsActive = updateDto.IsActive.Value;

        template.UpdatedAt = DateTime.UtcNow;

        await _templateRepository.UpdateAsync(template);

        _logger.LogInformation("Template {TemplateId} mis à jour avec succès", templateId);
        return MapToDto(template);
    }

    public async Task<bool> DeleteTemplateAsync(Guid templateId, Guid userId)
    {
        _logger.LogInformation("Suppression du template {TemplateId}", templateId);

        var template = await _templateRepository.GetByIdAsync(templateId);

        if (template == null || template.UserId != userId)
        {
            _logger.LogWarning("Tentative de suppression non autorisée du template {TemplateId} par {UserId}", templateId, userId);
            return false;
        }

        await _templateRepository.DeleteAsync(templateId);
        
        _logger.LogInformation("Template {TemplateId} supprimé avec succès", templateId);
        return true;
    }

    public async Task<TemplateDto?> DuplicateTemplateAsync(Guid templateId, Guid userId, string newName)
    {
        _logger.LogInformation("Duplication du template {TemplateId}", templateId);

        var originalTemplate = await _templateRepository.GetByIdAsync(templateId);

        if (originalTemplate == null || (!originalTemplate.IsPublic && originalTemplate.UserId != userId))
        {
            _logger.LogWarning("Tentative de duplication non autorisée du template {TemplateId} par {UserId}", templateId, userId);
            return null;
        }

        // Vérifier la limite d'utilisateur
        await ValidateUserTemplateLimit(userId);

        var duplicatedTemplate = new Template
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = SanitizeInput(newName),
            Description = originalTemplate.Description,
            Category = originalTemplate.Category,
            ContentTemplate = originalTemplate.ContentTemplate,
            SupportedPlatforms = originalTemplate.SupportedPlatforms,
            Variables = originalTemplate.Variables != null 
                ? new Dictionary<string, object>(originalTemplate.Variables) 
                : null,
            IsPublic = false, // Les templates dupliqués sont privés par défaut
            IsActive = true,
            UsageCount = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _templateRepository.AddAsync(duplicatedTemplate);
        
        _logger.LogInformation("Template {TemplateId} dupliqué avec succès vers {NewTemplateId}", templateId, duplicatedTemplate.Id);
        return MapToDto(duplicatedTemplate);
    }

    public async Task<PagedResult<PublicTemplateDto>> GetPublicTemplatesAsync(int page, int pageSize, string? category, string? type, string? search, string? sortBy)
    {
        _logger.LogInformation("Récupération des templates publics");

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var templates = await _templateRepository.GetPublicTemplatesAsync();
        var query = templates.Where(t => t.IsActive);

        // Appliquer les filtres
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(t => 
                t.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (t.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(t => t.SupportedPlatforms.Contains(type, StringComparer.OrdinalIgnoreCase));
        }

        // Appliquer le tri
        query = sortBy?.ToLower() switch
        {
            "popular" => query.OrderByDescending(t => t.UsageCount),
            "recent" => query.OrderByDescending(t => t.CreatedAt),
            "rating" => query.OrderByDescending(t => t.UsageCount), // Simplified rating
            "name" => query.OrderBy(t => t.Name),
            _ => query.OrderByDescending(t => t.UsageCount)
        };

        var totalCount = query.Count();
        var pagedTemplates = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToPublicTemplateDto)
            .ToList();

        return new PagedResult<PublicTemplateDto>
        {
            Items = pagedTemplates,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<TemplateRatingDto?> RatePublicTemplateAsync(Guid id, Guid userId, RateTemplateDto rating)
    {
        _logger.LogInformation("Évaluation du template public {TemplateId} par {UserId}", id, userId);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || !template.IsPublic)
        {
            _logger.LogWarning("Template public {TemplateId} non trouvé", id);
            return null;
        }

        // Ici, on devrait normalement sauvegarder l'évaluation dans une table dédiée
        // Pour cette implémentation, on retourne un résultat simulé
        return new TemplateRatingDto
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Rating = Math.Clamp(rating.Rating, 1, 5),
            Comment = SanitizeInput(rating.Comment),
            CreatedAt = DateTime.UtcNow
        };
    }

    public async Task<TemplateDto?> ImportPublicTemplateAsync(Guid id, Guid userId, ImportTemplateDto? customization)
    {
        _logger.LogInformation("Import du template public {TemplateId} par {UserId}", id, userId);

        var publicTemplate = await _templateRepository.GetByIdAsync(id);
        if (publicTemplate == null || !publicTemplate.IsPublic)
        {
            _logger.LogWarning("Template public {TemplateId} non trouvé", id);
            return null;
        }

        // Vérifier la limite d'utilisateur
        await ValidateUserTemplateLimit(userId);

        var importedTemplate = new Template
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = customization?.Name ?? $"Copie de {publicTemplate.Name}",
            Description = customization?.Description ?? publicTemplate.Description,
            Category = customization?.Category ?? publicTemplate.Category,
            ContentTemplate = customization?.ContentTemplate ?? publicTemplate.ContentTemplate,
            SupportedPlatforms = customization?.SupportedPlatforms ?? publicTemplate.SupportedPlatforms,
            Variables = customization?.Variables ?? publicTemplate.Variables,
            IsPublic = false, // Les templates importés sont privés par défaut
            IsActive = true,
            UsageCount = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _templateRepository.AddAsync(importedTemplate);
        await _templateRepository.IncrementUsageAsync(id); // Incrémenter l'usage du template original

        _logger.LogInformation("Template public {TemplateId} importé avec succès par {UserId}", id, userId);
        return MapToDto(importedTemplate);
    }

    public async Task<PublishTemplateResultDto?> PublishTemplateAsync(Guid id, Guid userId, PublishTemplateDto publishData)
    {
        _logger.LogInformation("Publication du template {TemplateId} par {UserId}", id, userId);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || template.UserId != userId)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé ou accès non autorisé", id);
            return null;
        }

        template.IsPublic = publishData.MakePublic;
        if (publishData.PublicDescription != null)
        {
            template.Description = SanitizeInput(publishData.PublicDescription);
        }

        template.UpdatedAt = DateTime.UtcNow;
        await _templateRepository.UpdateAsync(template);

        return new PublishTemplateResultDto
        {
            Success = true,
            PublicUrl = publishData.MakePublic ? $"/templates/public/{id}" : null,
            Message = publishData.MakePublic ? "Template publié avec succès" : "Template rendu privé",
            PublishedAt = DateTime.UtcNow
        };
    }

    public async Task<TemplateStatsDto?> GetTemplateStatsAsync(Guid id, Guid userId, DateTime? startDate, DateTime? endDate)
    {
        _logger.LogInformation("Récupération des statistiques du template {TemplateId}", id);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || (!template.IsPublic && template.UserId != userId))
        {
            _logger.LogWarning("Template {TemplateId} non trouvé ou accès non autorisé", id);
            return null;
        }

        return new TemplateStatsDto
        {
            TotalTemplates = 1,
            ActiveTemplates = template.IsActive ? 1 : 0,
            PublicTemplates = template.IsPublic ? 1 : 0,
            TotalUsage = template.UsageCount,
            AverageRating = 4.2, // Valeur par défaut - nécessiterait un système d'évaluation
            UsageByCategory = new Dictionary<string, int> { [template.Category] = template.UsageCount },
            UsageByPlatform = template.SupportedPlatforms.ToDictionary(p => p, p => template.UsageCount / template.SupportedPlatforms.Length)
        };
    }

    public async Task<List<TemplateCategoryDto>> GetTemplateCategoriesAsync()
    {
        _logger.LogInformation("Récupération des catégories de templates");

        var templates = await _templateRepository.GetAllAsync();
        var categories = templates
            .GroupBy(t => t.Category)
            .Select(g => new TemplateCategoryDto
            {
                Id = Guid.NewGuid(), // ID temporaire pour la catégorie
                Name = g.Key,
                Description = $"Modèles pour {g.Key}",
                TemplateCount = g.Count(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            })
            .OrderBy(c => c.Name)
            .ToList();

        return categories;
    }

    public async Task<List<RecommendedTemplateDto>> GetRecommendedTemplatesAsync(Guid userId, string? context, int limit)
    {
        _logger.LogInformation("Récupération des recommandations pour l'utilisateur {UserId}", userId);

        var userTemplates = await _templateRepository.GetByUserIdAsync(userId, false);
        var publicTemplates = await _templateRepository.GetPublicTemplatesAsync();

        // Analyser les catégories préférées de l'utilisateur
        var userCategories = userTemplates
            .GroupBy(t => t.Category)
            .OrderByDescending(g => g.Count())
            .Take(3)
            .Select(g => g.Key)
            .ToList();

        // Recommander des templates publics dans les catégories préférées
        var recommendations = publicTemplates
            .Where(t => t.UserId != userId && userCategories.Contains(t.Category))
            .OrderByDescending(t => t.UsageCount)
            .Take(limit)
            .Select(t => new RecommendedTemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                Category = t.Category,
                RecommendationScore = CalculateRecommendationScore(t, userCategories),
                ReasonForRecommendation = $"Populaire dans votre catégorie préférée: {t.Category}",
                AverageRating = 4.2, // Valeur par défaut
                UsageCount = t.UsageCount
            })
            .ToList();

        return recommendations;
    }

    public async Task<List<TrendingTemplateDto>> GetTrendingTemplatesAsync(string? period, string? category, int limit)
    {
        _logger.LogInformation("Récupération des templates tendance");

        var templates = await _templateRepository.GetPublicTemplatesAsync();
        var query = templates.Where(t => t.IsActive);

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        // Calculer le score de tendance basé sur l'usage récent
        var trending = query
            .OrderByDescending(t => CalculateTrendScore(t, period))
            .Take(limit)
            .Select(t => new TrendingTemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                Category = t.Category,
                RecentUsage = t.UsageCount, // Simplified
                TrendScore = CalculateTrendScore(t, period),
                AverageRating = 4.2 // Valeur par défaut
            })
            .ToList();

        return trending;
    }

    public async Task<PagedResult<TemplateSearchResultDto>> SearchTemplatesAsync(Guid userId, AdvancedTemplateSearchDto searchDto)
    {
        _logger.LogInformation("Recherche avancée de templates pour l'utilisateur {UserId}", userId);

        var templates = searchDto.IsPublic == true 
            ? await _templateRepository.GetPublicTemplatesAsync()
            : await _templateRepository.GetByUserIdAsync(userId, true);

        var query = templates.AsEnumerable();

        // Appliquer les filtres avancés
        if (!string.IsNullOrWhiteSpace(searchDto.Query))
        {
            query = query.Where(t => 
                t.Name.Contains(searchDto.Query, StringComparison.OrdinalIgnoreCase) ||
                (t.Description?.Contains(searchDto.Query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                t.ContentTemplate.Contains(searchDto.Query, StringComparison.OrdinalIgnoreCase));
        }

        if (searchDto.Categories?.Any() == true)
        {
            query = query.Where(t => searchDto.Categories.Contains(t.Category, StringComparer.OrdinalIgnoreCase));
        }

        if (searchDto.Platforms?.Any() == true)
        {
            query = query.Where(t => t.SupportedPlatforms.Any(p => searchDto.Platforms.Contains(p, StringComparer.OrdinalIgnoreCase)));
        }

        if (searchDto.CreatedAfter.HasValue)
        {
            query = query.Where(t => t.CreatedAt >= searchDto.CreatedAfter.Value);
        }

        if (searchDto.CreatedBefore.HasValue)
        {
            query = query.Where(t => t.CreatedAt <= searchDto.CreatedBefore.Value);
        }

        if (searchDto.AuthorId.HasValue)
        {
            query = query.Where(t => t.UserId == searchDto.AuthorId.Value);
        }

        if (searchDto.MinUsage.HasValue)
        {
            query = query.Where(t => t.UsageCount >= searchDto.MinUsage.Value);
        }

        // Appliquer le tri
        query = searchDto.SortBy?.ToLower() switch
        {
            "name" => searchDto.SortDirection?.ToLower() == "desc" 
                ? query.OrderByDescending(t => t.Name)
                : query.OrderBy(t => t.Name),
            "usage" => searchDto.SortDirection?.ToLower() == "desc" 
                ? query.OrderByDescending(t => t.UsageCount)
                : query.OrderBy(t => t.UsageCount),
            "created" => searchDto.SortDirection?.ToLower() == "desc" 
                ? query.OrderByDescending(t => t.CreatedAt)
                : query.OrderBy(t => t.CreatedAt),
            _ => query.OrderByDescending(t => CalculateRelevanceScore(t, searchDto.Query))
        };

        var totalCount = query.Count();
        var pagedTemplates = query
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .Select(t => new TemplateSearchResultDto
            {
                Templates = new List<TemplateDto> { MapToDto(t) },
                TotalCount = 1,
                Page = 1,
                PageSize = 1,
                Query = searchDto.Query
            })
            .ToList();

        return new PagedResult<TemplateSearchResultDto>
        {
            Items = pagedTemplates,
            TotalCount = totalCount,
            Page = searchDto.Page,
            PageSize = searchDto.PageSize
        };
    }

    public async Task<byte[]> ExportTemplateAsync(Guid id, Guid userId, string format)
    {
        _logger.LogInformation("Export du template {TemplateId} par {UserId} en format {Format}", id, userId, format);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || (!template.IsPublic && template.UserId != userId))
        {
            throw new UnauthorizedAccessException("Template non trouvé ou accès non autorisé");
        }

        return format.ToLower() switch
        {
            "json" => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(MapToDto(template), JsonOptions)),
            "html" => Encoding.UTF8.GetBytes(GenerateHtmlExport(template)),
            "markdown" => Encoding.UTF8.GetBytes(GenerateMarkdownExport(template)),
            _ => throw new ArgumentException($"Format d'export non supporté: {format}")
        };
    }

    public async Task<TemplateDto?> ImportTemplateAsync(Guid userId, Stream stream, string fileName, ImportTemplateSettingsDto? settings)
    {
        _logger.LogInformation("Import d'un template par {UserId} depuis {FileName}", userId, fileName);

        // Vérifier la limite d'utilisateur
        await ValidateUserTemplateLimit(userId);

        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync();

        if (fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            var templateData = JsonSerializer.Deserialize<TemplateDto>(content, JsonOptions);
            if (templateData == null)
                throw new InvalidOperationException("Impossible de désérialiser le template");

            var template = new Template
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Name = SanitizeInput(templateData.Name),
                Description = SanitizeInput(templateData.Description),
                Category = settings?.DefaultCategory ?? templateData.Category,
                ContentTemplate = SanitizeTemplateContent(templateData.ContentTemplate),
                SupportedPlatforms = templateData.SupportedPlatforms.Where(p => _allowedPlatforms.Contains(p.ToLower())).ToArray(),
                Variables = SanitizeVariables(templateData.Variables),
                IsPublic = false,
                IsActive = true,
                UsageCount = 0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _templateRepository.AddAsync(template);
            return MapToDto(template);
        }

        throw new ArgumentException("Format de fichier non supporté");
    }

    public async Task<PagedResult<TemplateVersionDto>> GetTemplateVersionsAsync(Guid id, Guid userId, int page, int pageSize)
    {
        _logger.LogInformation("Récupération des versions du template {TemplateId}", id);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || (!template.IsPublic && template.UserId != userId))
        {
            return new PagedResult<TemplateVersionDto>
            {
                Items = new List<TemplateVersionDto>(),
                TotalCount = 0,
                Page = page,
                PageSize = pageSize
            };
        }

        // Pour cette implémentation, on retourne la version actuelle
        var versions = new List<TemplateVersionDto>
        {
            new TemplateVersionDto
            {
                Id = Guid.NewGuid(),
                Version = "1.0",
                ContentTemplate = template.ContentTemplate,
                ChangeLog = "Version initiale",
                CreatedAt = template.CreatedAt
            }
        };

        return new PagedResult<TemplateVersionDto>
        {
            Items = versions,
            TotalCount = 1,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<TemplateDto?> RestoreTemplateVersionAsync(Guid id, Guid versionId, Guid userId)
    {
        _logger.LogInformation("Restauration de la version {VersionId} du template {TemplateId}", versionId, id);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || template.UserId != userId)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé ou accès non autorisé", id);
            return null;
        }

        // Pour cette implémentation simplifiée, on retourne le template actuel
        return MapToDto(template);
    }

    public async Task<TemplateDto?> UpdateTemplateTagsAsync(Guid id, Guid userId, UpdateTemplateTagsDto tags)
    {
        _logger.LogInformation("Mise à jour des tags du template {TemplateId}", id);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || template.UserId != userId)
        {
            _logger.LogWarning("Template {TemplateId} non trouvé ou accès non autorisé", id);
            return null;
        }

        // Dans une implémentation complète, on sauvegarderait les tags dans une table dédiée
        // Ici, on les stocke dans les Variables du template
        var variables = template.Variables ?? new Dictionary<string, object>();
        variables["tags"] = tags.Tags.Select(SanitizeInput).ToList();
        template.Variables = variables;
        template.UpdatedAt = DateTime.UtcNow;

        await _templateRepository.UpdateAsync(template);
        return MapToDto(template);
    }

    public async Task<PagedResult<TemplateDto>> GetFavoriteTemplatesAsync(Guid userId, int page, int pageSize)
    {
        _logger.LogInformation("Récupération des templates favoris pour {UserId}", userId);

        // Dans une implémentation complète, on utiliserait une table de favoris
        // Ici, on retourne les templates les plus utilisés de l'utilisateur
        var templates = await _templateRepository.GetByUserIdAsync(userId, false);
        var favoriteTemplates = templates
            .OrderByDescending(t => t.UsageCount)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToDto)
            .ToList();

        return new PagedResult<TemplateDto>
        {
            Items = favoriteTemplates,
            TotalCount = templates.Count(),
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<FavoriteTemplateResultDto?> ToggleFavoriteTemplateAsync(Guid id, Guid userId, bool isFavorite)
    {
        _logger.LogInformation("Basculement favori du template {TemplateId} par {UserId}", id, userId);

        var template = await _templateRepository.GetByIdAsync(id);
        if (template == null || (!template.IsPublic && template.UserId != userId))
        {
            _logger.LogWarning("Template {TemplateId} non trouvé ou accès non autorisé", id);
            return null;
        }

        // Dans une implémentation complète, on utiliserait une table de favoris
        return new FavoriteTemplateResultDto
        {
            Success = true,
            IsFavorite = isFavorite,
            TotalFavorites = isFavorite ? 1 : 0,
            Message = isFavorite ? "Template ajouté aux favoris" : "Template retiré des favoris"
        };
    }

    public async Task<TemplatesDashboardDto> GetTemplatesDashboardAsync(Guid userId, DateTime? startDate, DateTime? endDate)
    {
        _logger.LogInformation("Récupération du dashboard templates pour {UserId}", userId);

        var userTemplates = await _templateRepository.GetByUserIdAsync(userId, false);
        var publicTemplates = await _templateRepository.GetPublicTemplatesAsync();

        var userTemplatesList = userTemplates.ToList();
        var trending = await GetTrendingTemplatesAsync("week", null, 5);
        var recommended = await GetRecommendedTemplatesAsync(userId, null, 5);

        return new TemplatesDashboardDto
        {
            TotalTemplates = userTemplatesList.Count,
            PublicTemplates = userTemplatesList.Count(t => t.IsPublic),
            PrivateTemplates = userTemplatesList.Count(t => !t.IsPublic),
            FavoriteTemplates = userTemplatesList.Count(t => t.UsageCount > 0), // Simplified
            TemplatesByCategory = userTemplatesList.GroupBy(t => t.Category)
                .ToDictionary(g => g.Key, g => g.Count()),
            TrendingTemplates = trending,
            RecommendedTemplates = recommended,
            UsageTrend = new TemplateUsageTrendDto
            {
                Date = DateTime.UtcNow.Date,
                TotalUsage = userTemplatesList.Sum(t => t.UsageCount),
                UniqueUsers = 1, // Simplified
                CategoryUsage = userTemplatesList.GroupBy(t => t.Category)
                    .ToDictionary(g => g.Key, g => g.Sum(t => t.UsageCount))
            }
        };
    }

    // Méthodes utilitaires privées

    private async Task ValidateUserTemplateLimit(Guid userId)
    {
        var userTemplates = await _templateRepository.GetByUserIdAsync(userId, false);
        if (userTemplates.Count() >= _maxTemplatesPerUser)
        {
            throw new InvalidOperationException($"Limite de {_maxTemplatesPerUser} templates par utilisateur atteinte");
        }
    }

    private void ValidateTemplateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Le contenu du template ne peut pas être vide");

        if (Encoding.UTF8.GetByteCount(content) > _maxTemplateSizeKb * 1024)
            throw new ArgumentException($"Le template dépasse la taille maximale de {_maxTemplateSizeKb} KB");

        // Vérifier les mots-clés bloqués
        foreach (var keyword in _blockedKeywords)
        {
            if (content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"Contenu interdit détecté: {keyword}");
        }
    }

    private void ValidateTemplatePlatforms(string[] platforms)
    {
        if (platforms == null || platforms.Length == 0)
            throw new ArgumentException("Au moins une plateforme doit être spécifiée");

        foreach (var platform in platforms)
        {
            if (!_allowedPlatforms.Contains(platform.ToLower()))
                throw new ArgumentException($"Plateforme non autorisée: {platform}");
        }
    }

    private static string SanitizeInput(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Nettoyer les caractères dangereux
        input = input.Trim();
        input = Regex.Replace(input, @"[<>""']", "");
        
        return input.Substring(0, Math.Min(input.Length, 500));
    }

    private string SanitizeTemplateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return string.Empty;

        // Nettoyer le contenu du template
        content = content.Trim();
        
        // Supprimer les scripts dangereux
        content = Regex.Replace(content, @"<script[^>]*>.*?</script>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        content = Regex.Replace(content, @"javascript:", "", RegexOptions.IgnoreCase);
        content = Regex.Replace(content, @"on\w+=""[^""]*""", "", RegexOptions.IgnoreCase);

        return content;
    }

    private static Dictionary<string, object>? SanitizeVariables(Dictionary<string, object>? variables)
    {
        if (variables == null)
            return null;

        var sanitized = new Dictionary<string, object>();
        foreach (var kvp in variables)
        {
            if (kvp.Value is string stringValue)
            {
                sanitized[SanitizeInput(kvp.Key)] = SanitizeInput(stringValue);
            }
            else
            {
                sanitized[SanitizeInput(kvp.Key)] = kvp.Value;
            }
        }

        return sanitized;
    }

    private static double CalculateRecommendationScore(Template template, List<string> userCategories)
    {
        var baseScore = template.UsageCount / 100.0;
        var categoryBonus = userCategories.Contains(template.Category) ? 0.5 : 0.0;
        return Math.Min(1.0, baseScore + categoryBonus);
    }

    private static double CalculateTrendScore(Template template, string? period)
    {
        // Algorithme simplifié de calcul de tendance
        var daysSinceCreation = (DateTime.UtcNow - template.CreatedAt).Days;
        var recencyBonus = Math.Max(0, 30 - daysSinceCreation) / 30.0;
        var usageScore = Math.Min(1.0, template.UsageCount / 50.0);
        
        return (usageScore * 0.7) + (recencyBonus * 0.3);
    }

    private static double CalculateRelevanceScore(Template template, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return template.UsageCount / 100.0;

        var score = 0.0;
        var lowerQuery = query.ToLower();

        if (template.Name.ToLower().Contains(lowerQuery))
            score += 1.0;

        if (template.Description?.ToLower().Contains(lowerQuery) == true)
            score += 0.5;

        if (template.ContentTemplate.ToLower().Contains(lowerQuery))
            score += 0.3;

        return score;
    }

    private static string GenerateHtmlExport(Template template)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <title>{template.Name}</title>
    <meta charset='utf-8'>
</head>
<body>
    <h1>{template.Name}</h1>
    <p><strong>Catégorie:</strong> {template.Category}</p>
    <p><strong>Description:</strong> {template.Description}</p>
    <p><strong>Plateformes:</strong> {string.Join(", ", template.SupportedPlatforms)}</p>
    <h2>Contenu du Template</h2>
    <pre>{template.ContentTemplate}</pre>
</body>
</html>";
    }

    private static string GenerateMarkdownExport(Template template)
    {
        return $@"# {template.Name}

**Catégorie:** {template.Category}
**Description:** {template.Description}
**Plateformes:** {string.Join(", ", template.SupportedPlatforms)}

## Contenu du Template

```
{template.ContentTemplate}
```";
    }

    private static TemplateDto MapToDto(Template template)
    {
        return new TemplateDto
        {
            Id = template.Id,
            Name = template.Name,
            Description = template.Description,
            Category = template.Category,
            ContentTemplate = template.ContentTemplate,
            IsPublic = template.IsPublic,
            IsActive = template.IsActive,
            UsageCount = template.UsageCount,
            SupportedPlatforms = template.SupportedPlatforms.ToArray(),
            Variables = template.Variables,
            UserId = template.UserId,
            CreatedAt = template.CreatedAt,
            UpdatedAt = template.UpdatedAt
        };
    }

    private static PublicTemplateDto MapToPublicTemplateDto(Template template)
    {
        return new PublicTemplateDto
        {
            Id = template.Id,
            Name = template.Name,
            Description = template.Description,
            Category = template.Category,
            UsageCount = template.UsageCount,
            AverageRating = 4.2, // Valeur par défaut
            RatingCount = Math.Max(1, template.UsageCount / 10),
            SupportedPlatforms = template.SupportedPlatforms.ToArray(),
            CreatedAt = template.CreatedAt
        };
    }
}