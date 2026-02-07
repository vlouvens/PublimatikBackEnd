using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Ideas;
using Publimatik.Marketing.Application.Interfaces;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service pour la gestion des idées de contenu - Version optimisée et conforme aux bonnes pratiques
/// </summary>
public class ContentIdeaService : IContentIdeaService
{
    private readonly ILogger<ContentIdeaService> _logger;
    // Simule une base de données en mémoire pour les idées sauvegardées et utilisées
    private static readonly List<ContentIdeaDto> _savedIdeas = new();
    private static readonly HashSet<Guid> _usedIdeaIds = new();
    private static readonly object _lock = new();

    public ContentIdeaService(ILogger<ContentIdeaService> logger)
    {
        _logger = logger;
    }

    // Génère une idée unique (pour compatibilité avec d'autres usages)
    public async Task<ContentIdeaDto> GenerateIdeaAsync(GenerateIdeasRequest request)
    {
        _logger.LogInformation("Génération d'une idée pour l'industrie: {Industry}, audience: {Audience}", request.Industry, request.TargetAudience);
        var idea = new ContentIdeaDto(
            Guid.NewGuid(),
            $"Idée pour {request.Industry ?? "générique"}",
            $"Description auto-générée pour {request.Industry ?? "générique"}",
            request.Industry ?? "Général",
            $"Contenu exemple",
            new[] { "marketing", "idée" },
            DateTime.UtcNow
        );
        lock (_lock)
        {
            _savedIdeas.Add(idea);
        }
        return await Task.FromResult(idea);
    }

    public Task<GenerateIdeasResponse> GenerateIdeasAsync(GenerateIdeasRequest request)
    {
        _logger.LogInformation("Génération de {Count} idées pour l'industrie: {Industry}, audience: {Audience}", request.Count, request.Industry, request.TargetAudience);
        var ideas = Enumerable.Range(1, request.Count).Select(i =>
            new ContentIdeaDto(
                Guid.NewGuid(),
                $"Idée #{i} pour {request.Industry ?? "générique"}",
                $"Description auto-générée pour {request.Industry ?? "générique"}",
                request.Industry ?? "Général",
                $"Contenu exemple {i}",
                new[] { "marketing", "idée" },
                DateTime.UtcNow
            )
        ).ToList();
        lock (_lock)
        {
            _savedIdeas.AddRange(ideas);
        }
        return Task.FromResult(new GenerateIdeasResponse(ideas, ideas.Count));
    }

    public Task<IEnumerable<ContentIdeaDto>> GetSavedIdeasAsync()
    {
        _logger.LogDebug("Récupération des idées sauvegardées (total: {Count})", _savedIdeas.Count);
        lock (_lock)
        {
            return Task.FromResult(_savedIdeas.AsEnumerable());
        }
    }

    public Task<bool> MarkIdeaAsUsedAsync(Guid ideaId)
    {
        _logger.LogInformation("Marquage de l'idée {IdeaId} comme utilisée", ideaId);
        lock (_lock)
        {
            if (_savedIdeas.Any(i => i.Id == ideaId))
            {
                _usedIdeaIds.Add(ideaId);
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
    }
}