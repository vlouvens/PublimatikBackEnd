using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Ideas;
using Publimatik.Marketing.Application.Interfaces;

namespace Publimatik.GestionMarketing.Api.Controllers;

[ApiController]
[Route("api/ideas")]
[Authorize]
public class IdeasController : ControllerBase
{
    private readonly IContentIdeaService _contentIdeaService;
    private readonly ILogger<IdeasController> _logger;

    public IdeasController(IContentIdeaService contentIdeaService, ILogger<IdeasController> logger)
    {
        _contentIdeaService = contentIdeaService;
        _logger = logger;
    }

    /// <summary>
    /// Générer des idées de contenu (OpenAI ou mock)
    /// </summary>
    [HttpPost("generate")]
    public async Task<ActionResult<GenerateIdeasResponse>> GenerateIdeas([FromBody] GenerateIdeasRequest request)
    {
        try
        {
            // Validate request
            if (request.Count <= 0 || request.Count > 10)
            {
                return BadRequest(new { message = "Le nombre d'idées doit étre entre 1 et 10" });
            }

            var result = await _contentIdeaService.GenerateIdeasAsync(request);
            
            _logger.LogInformation("Idées générées: {Count}, Industry: {Industry}, BusinessType: {BusinessType}", 
                result.TotalGenerated, request.Industry, request.BusinessType);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la génération d'idées");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Récupérer les idées sauvegardées
    /// </summary>
    [HttpGet("saved")]
    public async Task<ActionResult<IEnumerable<ContentIdeaDto>>> GetSavedIdeas()
    {
        try
        {
            var ideas = await _contentIdeaService.GetSavedIdeasAsync();
            return Ok(ideas);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des idées sauvegardées");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Marquer une idée comme utilisée
    /// </summary>
    [HttpPut("{id:guid}/mark-used")]
    public async Task<ActionResult> MarkIdeaAsUsed(Guid id)
    {
        try
        {
            var result = await _contentIdeaService.MarkIdeaAsUsedAsync(id);
            
            if (!result)
            {
                return NotFound(new { message = "Idée introuvable" });
            }

            _logger.LogInformation("Idée marquée comme utilisée: {IdeaId}", id);
            return Ok(new { message = "Idée marquée comme utilisée" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du marquage de l'idée comme utilisée");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }

    /// <summary>
    /// Obtenir des suggestions d'idées par catégorie
    /// </summary>
    [HttpGet("suggestions/{category}")]
    public async Task<ActionResult<GenerateIdeasResponse>> GetSuggestionsByCategory(string category)
    {
        try
        {
            // Pre-defined suggestions based on category
            var request = category.ToLower() switch
            {
                "promotion" => new GenerateIdeasRequest("Commerce", "PME locale", "Clients locaux", 5),
                "educatif" => new GenerateIdeasRequest("Services", "Consultant", "Professionnels", 5),
                "engagement" => new GenerateIdeasRequest("Communauté", "Association", "Membres", 5),
                "actualite" => new GenerateIdeasRequest("Actualité", "Média local", "Habitants", 5),
                _ => new GenerateIdeasRequest("Général", "Entreprise", "Public général", 5)
            };

            var result = await _contentIdeaService.GenerateIdeasAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des suggestions par catégorie");
            return StatusCode(500, new { message = "Erreur interne du serveur" });
        }
    }
}
