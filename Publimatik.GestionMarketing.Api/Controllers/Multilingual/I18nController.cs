using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.Interfaces.Multilingual;
using Publimatik.Marketing.Application.DTOs.Multilingual;
using System.Security.Claims;
using System.Text.Json;

namespace Publimatik.GestionMarketing.Api.Controllers.Multilingual
{
    [ApiController]
    [Route("api/multilingual/i18n")]
    [Authorize]
    public class I18nController : ControllerBase
    {
        private readonly II18nService _i18nService;
        private readonly ISupportedLanguageService _languageService;
        private readonly ILogger<I18nController> _logger;

        public I18nController(
            II18nService i18nService,
            ISupportedLanguageService languageService,
            ILogger<I18nController> logger)
        {
            _i18nService = i18nService;
            _languageService = languageService;
            _logger = logger;
        }

        private Guid GetUserId() => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? throw new UnauthorizedAccessException());

        /// <summary>
        /// Recupere un texte traduit avec fallback automatique
        /// </summary>
        [HttpGet("text/{key}")]
        [AllowAnonymous]
        public async Task<ActionResult<string>> GetText(
            string key, 
            [FromQuery] string locale = "fr", 
            [FromQuery] string? context = null,
            [FromQuery] string fallbackLocale = "en")
        {
            try
            {
                var text = await _i18nService.GetTextAsync(key, locale, context, fallbackLocale);
                return Ok(new { key, locale, text, context });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recuperation du texte {Key}", key);
                return BadRequest(new { message = "Erreur lors de la recuperation du texte", error = ex.Message });
            }
        }

        /// <summary>
        /// Recupere plusiUSs textes traduits en une fois
        /// </summary>
        [HttpPost("texts")]
        [Consumes("application/json")]
        [AllowAnonymous]
        public async Task<ActionResult<Dictionary<string, string>>> GetTexts([FromBody] GetTextsRequest request)
        {
            try
            {
                var texts = await _i18nService.GetTextsAsync(
                    request.Keys, 
                    request.Locale ?? "fr", 
                    request.Context,
                    request.FallbackLocale ?? "en");

                return Ok(new { 
                    locale = request.Locale, 
                    context = request.Context,
                    texts 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recuperation des textes");
                return BadRequest(new { message = "Erreur lors de la recuperation des textes", error = ex.Message });
            }
        }

        /// <summary>
        /// Recupere tous les textes pour une langue donnee
        /// </summary>
        [HttpGet("all/{locale}")]
        [AllowAnonymous]
        public async Task<ActionResult<Dictionary<string, string>>> GetAllTexts(
            string locale, 
            [FromQuery] string? context = null)
        {
            try
            {
                var texts = await _i18nService.GetAllTextsAsync(locale, context);
                return Ok(new { locale, context, count = texts.Count, texts });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recuperation de tous les textes pour {Locale}", locale);
                return BadRequest(new { message = "Erreur lors de la recuperation des textes", error = ex.Message });
            }
        }

        /// <summary>
        /// Cree une nouvelle traduction
        /// </summary>
        [HttpPost("text")]
        [Consumes("application/json")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> CreateText([FromBody] CreateTextRequest request)
        {
            try
            {
                var id = await _i18nService.CreateTextAsync(
                    request.Key,
                    request.Locale,
                    request.Value,
                    request.Context,
                    request.Category,
                    request.IsHtml ?? false);

                _logger.LogInformation("Texte cree par {UserId}: {Key} ({Locale})", GetUserId(), request.Key, request.Locale);

                return Ok(new { id, message = "Traduction creee avec succes" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la creation du texte {Key}", request.Key);
                return BadRequest(new { message = "Erreur lors de la creation", error = ex.Message });
            }
        }

        /// <summary>
        /// Cree plusiUSs traductions pour une meme cle
        /// </summary>
        [HttpPost("texts/bulk")]
        [Consumes("application/json")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> CreateTexts([FromBody] CreateTextsRequest request)
        {
            try
            {
                await _i18nService.CreateTextsAsync(
                    request.Key,
                    request.Translations,
                    request.Context,
                    request.Category,
                    request.IsHtml ?? false);

                _logger.LogInformation("Traductions multiples creees par {UserId}: {Key}", GetUserId(), request.Key);

                return Ok(new { message = $"Traductions creees pour {request.Translations.Count} langues" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la creation des traductions pour {Key}", request.Key);
                return BadRequest(new { message = "Erreur lors de la creation", error = ex.Message });
            }
        }

        /// <summary>
        /// Met e jour une traduction existante
        /// </summary>
        [HttpPut("text/{id}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> UpdateText(Guid id, [FromBody] UpdateTextRequest request)
        {
            try
            {
                await _i18nService.UpdateTextAsync(id, request.Value, request.Context, request.Category, request.IsHtml);

                _logger.LogInformation("Texte modifie par {UserId}: {Id}", GetUserId(), id);

                return Ok(new { message = "Traduction mise e jour avec succes" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise e jour du texte {Id}", id);
                return BadRequest(new { message = "Erreur lors de la mise e jour", error = ex.Message });
            }
        }

        /// <summary>
        /// Supprime une traduction
        /// </summary>
        [HttpDelete("text/{id}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> DeleteText(Guid id)
        {
            try
            {
                await _i18nService.DeleteTextAsync(id);

                _logger.LogInformation("Texte supprime par {UserId}: {Id}", GetUserId(), id);

                return Ok(new { message = "Traduction supprimee avec succes" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du texte {Id}", id);
                return BadRequest(new { message = "Erreur lors de la suppression", error = ex.Message });
            }
        }

        /// <summary>
        /// Recupere les statistiques des traductions
        /// </summary>
        [HttpGet("stats")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult<TranslationStatsDto>> GetStats()
        {
            try
            {
                var stats = await _i18nService.GetStatsAsync();
                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recuperation des statistiques");
                return BadRequest(new { message = "Erreur lors de la recuperation des statistiques", error = ex.Message });
            }
        }

        /// <summary>
        /// Recupere le pourcentage de completion des traductions par langue
        /// </summary>
        [HttpGet("completion")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult<Dictionary<string, double>>> GetCompletion()
        {
            try
            {
                var completion = await _i18nService.GetCompletionPercentageAsync();
                return Ok(completion);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du calcul du pourcentage de completion");
                return BadRequest(new { message = "Erreur lors du calcul", error = ex.Message });
            }
        }

        /// <summary>
        /// Exporte toutes les traductions au format JSON
        /// </summary>
        [HttpGet("export")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> ExportTranslations([FromQuery] string? context = null)
        {
            try
            {
                var translations = await _i18nService.ExportTranslationsAsync(context);
            
                var fileName = $"translations_{context ?? "all"}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";
            
                return File(
                    JsonSerializer.SerializeToUtf8Bytes(translations, new JsonSerializerOptions { WriteIndented = true }),
                    "application/json",
                    fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'export des traductions");
                return BadRequest(new { message = "Erreur lors de l'export", error = ex.Message });
            }
        }

        /// <summary>
        /// Importe des traductions depuis un fichier JSON
        /// </summary>
        [HttpPost("import")]
        [Consumes("application/json")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> ImportTranslations(
            [FromBody] ImportTranslationsRequest request)
        {
            try
            {
                await _i18nService.ImportTranslationsAsync(request.Translations, request.OverwriteExisting ?? false);

                _logger.LogInformation("Traductions importees par {UserId}", GetUserId());

                return Ok(new { message = "Import termine avec succes" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'import des traductions");
                return BadRequest(new { message = "Erreur lors de l'import", error = ex.Message });
            }
        }

        /// <summary>
        /// Vide le cache des traductions
        /// </summary>
        [HttpPost("cache/clear")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> ClearCache()
        {
            try
            {
                await _i18nService.ClearCacheAsync();
                return Ok(new { message = "Cache vide avec succes" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du vidage du cache");
                return BadRequest(new { message = "Erreur lors du vidage du cache", error = ex.Message });
            }
        }

        /// <summary>
        /// Precharge le cache pour une langue
        /// </summary>
        [HttpPost("cache/warmup/{locale}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> WarmupCache(string locale)
        {
            try
            {
                await _i18nService.WarmupCacheAsync(locale);
                return Ok(new { message = $"Cache prechauffe pour {locale}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du prechauffage du cache pour {Locale}", locale);
                return BadRequest(new { message = "Erreur lors du prechauffage", error = ex.Message });
            }
        }

        // ================================
        // GESTION DES LANGUES SUPPORTeES
        // ================================

        /// <summary>
        /// Recupere toutes les langues supportees
        /// </summary>
        [HttpGet("languages")]
        [AllowAnonymous]
        public async Task<ActionResult<List<SupportedLanguageDto>>> GetLanguages()
        {
            try
            {
                var languages = await _languageService.GetAllAsync();
                return Ok(languages);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recuperation des langues");
                return BadRequest(new { message = "Erreur lors de la recuperation des langues", error = ex.Message });
            }
        }

        /// <summary>
        /// Recupere les langues actives uniquement
        /// </summary>
        [HttpGet("languages/active")]
        [AllowAnonymous]
        public async Task<ActionResult<List<SupportedLanguageDto>>> GetActiveLanguages()
        {
            try
            {
                var languages = await _languageService.GetActiveAsync();
                return Ok(languages);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recuperation des langues actives");
                return BadRequest(new { message = "Erreur lors de la recuperation des langues", error = ex.Message });
            }
        }

        /// <summary>
        /// Recupere une langue par son code
        /// </summary>
        [HttpGet("languages/{code}")]
        [AllowAnonymous]
        public async Task<ActionResult<SupportedLanguageDto>> GetLanguage(string code)
        {
            try
            {
                var language = await _languageService.GetByCodeAsync(code);
                if (language == null)
                    return NotFound(new { message = "Langue introuvable" });

                return Ok(language);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recuperation de la langue {Code}", code);
                return BadRequest(new { message = "Erreur lors de la recuperation de la langue", error = ex.Message });
            }
        }

        /// <summary>
        /// Cree une nouvelle langue supportee
        /// </summary>
        [HttpPost("languages")]
        [Consumes("application/json")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult<SupportedLanguageDto>> CreateLanguage([FromBody] CreateSupportedLanguageDto dto)
        {
            try
            {
                var language = await _languageService.CreateAsync(dto);

                _logger.LogInformation("Langue creee par {UserId}: {Code}", GetUserId(), dto.Code);

                return CreatedAtAction(
                    nameof(GetLanguage),
                    new { code = language.Code },
                    language);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la creation de la langue {Code}", dto.Code);
                return BadRequest(new { message = "Erreur lors de la creation", error = ex.Message });
            }
        }

        /// <summary>
        /// Met e jour une langue existante
        /// </summary>
        [HttpPut("languages/{code}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult<SupportedLanguageDto>> UpdateLanguage(string code, [FromBody] UpdateSupportedLanguageDto dto)
        {
            try
            {
                var language = await _languageService.UpdateAsync(code, dto);

                _logger.LogInformation("Langue modifiee par {UserId}: {Code}", GetUserId(), code);

                return Ok(language);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise e jour de la langue {Code}", code);
                return BadRequest(new { message = "Erreur lors de la mise e jour", error = ex.Message });
            }
        }

        /// <summary>
        /// Supprime une langue
        /// </summary>
        [HttpDelete("languages/{code}")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult> DeleteLanguage(string code)
        {
            try
            {
                await _languageService.DeleteAsync(code);

                _logger.LogInformation("Langue supprimee par {UserId}: {Code}", GetUserId(), code);

                return Ok(new { message = "Langue supprimee avec succes" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression de la langue {Code}", code);
                return BadRequest(new { message = "Erreur lors de la suppression", error = ex.Message });
            }
        }

        /// <summary>
        /// Definit une langue comme langue par defaut
        /// </summary>
        [HttpPost("languages/{code}/set-default")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<ActionResult<SupportedLanguageDto>> SetDefaultLanguage(string code)
        {
            try
            {
                var language = await _languageService.SetDefaultAsync(code);

                _logger.LogInformation("Langue par defaut definie par {UserId}: {Code}", GetUserId(), code);

                return Ok(language);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la definition de la langue par defaut {Code}", code);
                return BadRequest(new { message = "Erreur lors de la definition", error = ex.Message });
            }
        }
    }

    // DTOs pour les requetes
    public record GetTextsRequest(List<string> Keys, string? Locale = null, string? Context = null, string? FallbackLocale = null);
    public record CreateTextRequest(string Key, string Locale, string Value, string? Context = null, string? Category = null, bool? IsHtml = null);
    public record CreateTextsRequest(string Key, Dictionary<string, string> Translations, string? Context = null, string? Category = null, bool? IsHtml = null);
    public record UpdateTextRequest(string? Value = null, string? Context = null, string? Category = null, bool? IsHtml = null);
    public record ImportTranslationsRequest(Dictionary<string, Dictionary<string, string>> Translations, bool? OverwriteExisting = null);
}