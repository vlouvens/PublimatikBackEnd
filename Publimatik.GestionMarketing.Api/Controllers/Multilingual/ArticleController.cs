using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.Interfaces.Multilingual;
using Publimatik.Marketing.Application.DTOs.Multilingual;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers.Multilingual;

[ApiController]
[Route("api/multilingual/articles")]
[Authorize]
public class ArticleController : ControllerBase
{
    private readonly IArticleService _articleService;
    private readonly IArticleCategoryService _categoryService;
    private readonly IArticleTagService _tagService;
    private readonly IArticleCollectionService _collectionService;
    private readonly ILogger<ArticleController> _logger;

    public ArticleController(
        IArticleService articleService,
        IArticleCategoryService categoryService,
        IArticleTagService tagService,
        IArticleCollectionService collectionService,
        ILogger<ArticleController> logger)
    {
        _articleService = articleService;
        _categoryService = categoryService;
        _tagService = tagService;
        _collectionService = collectionService;
        _logger = logger;
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? throw new UnauthorizedAccessException());

    // ================================
    // GESTION DES ARTICLES
    // ================================

    /// <summary>
    /// R�cup�re un article par son ID
    /// </summary>
    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<ArticleDto>> GetById(Guid id, [FromQuery] string locale = "fr")
    {
        try
        {
            var article = await _articleService.GetByIdAsync(id, locale);
            if (article == null)
                return NotFound(new { message = "Article introuvable" });

            return Ok(article);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re un article par son slug
    /// </summary>
    [HttpGet("slug/{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<ArticleDto>> GetBySlug(string slug, [FromQuery] string locale = "fr")
    {
        try
        {
            var article = await _articleService.GetBySlugAsync(slug, locale);
            if (article == null)
                return NotFound(new { message = "Article introuvable" });

            // Enregistrer la vue
            await _articleService.RecordViewAsync(article.Id, User.Identity?.IsAuthenticated == true ? GetUserId() : null);

            return Ok(article);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration de l'article {Slug}", slug);
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re tous les articles avec pagination
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleDto>>> GetAll(
        [FromQuery] string locale = "fr",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var articles = await _articleService.GetAllAsync(locale, page, pageSize);
            return Ok(new
            {
                articles,
                page,
                pageSize,
                total = articles.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des articles");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les articles publi�s
    /// </summary>
    [HttpGet("published")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleDto>>> GetPublished(
        [FromQuery] string locale = "fr",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var articles = await _articleService.GetPublishedAsync(locale, page, pageSize);
            return Ok(new
            {
                articles,
                page,
                pageSize,
                total = articles.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des articles publi�s");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Recherche d'articles
    /// </summary>
    [HttpGet("search")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleDto>>> Search(
        [FromQuery] string query,
        [FromQuery] string locale = "fr",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var articles = await _articleService.SearchAsync(query, locale, page, pageSize);
            return Ok(new
            {
                query,
                articles,
                page,
                pageSize,
                total = articles.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la recherche d'articles");
            return BadRequest(new { message = "Erreur lors de la recherche", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les articles par cat�gorie
    /// </summary>
    [HttpGet("category/{categoryId}")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleDto>>> GetByCategory(
        Guid categoryId,
        [FromQuery] string locale = "fr",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var articles = await _articleService.GetByCategoryAsync(categoryId, locale, page, pageSize);
            return Ok(new
            {
                categoryId,
                articles,
                page,
                pageSize,
                total = articles.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des articles par cat�gorie");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les articles par tag
    /// </summary>
    [HttpGet("tag/{tagId}")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleDto>>> GetByTag(
        Guid tagId,
        [FromQuery] string locale = "fr",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var articles = await _articleService.GetByTagAsync(tagId, locale, page, pageSize);
            return Ok(new
            {
                tagId,
                articles,
                page,
                pageSize,
                total = articles.Count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des articles par tag");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Cr�e un nouvel article
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin,Editor")]
    public async Task<ActionResult<ArticleDto>> Create([FromBody] CreateArticleDto dto)
    {
        try
        {
            var userId = GetUserId();
            var article = await _articleService.CreateAsync(userId, dto);

            _logger.LogInformation("Article cr�� par {UserId}: {Id}", userId, article.Id);

            return CreatedAtAction(
                nameof(GetById),
                new { id = article.Id },
                article);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la cr�ation de l'article");
            return BadRequest(new { message = "Erreur lors de la cr�ation", error = ex.Message });
        }
    }

    /// <summary>
    /// Met � jour un article
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,SuperAdmin,Editor")]
    public async Task<ActionResult<ArticleDto>> Update(Guid id, [FromBody] UpdateArticleDto dto)
    {
        try
        {
            var article = await _articleService.UpdateAsync(id, dto);

            _logger.LogInformation("Article modifi� par {UserId}: {Id}", GetUserId(), id);

            return Ok(article);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la mise � jour de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors de la mise � jour", error = ex.Message });
        }
    }

    /// <summary>
    /// Supprime un article
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,SuperAdmin,Editor")]
    public async Task<ActionResult> Delete(Guid id)
    {
        try
        {
            await _articleService.DeleteAsync(id);

            _logger.LogInformation("Article supprim� par {UserId}: {Id}", GetUserId(), id);

            return Ok(new { message = "Article supprim� avec succ�s" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors de la suppression", error = ex.Message });
        }
    }

    /// <summary>
    /// Publie un article
    /// </summary>
    [HttpPost("{id}/publish")]
    [Authorize(Roles = "Admin,SuperAdmin,Editor")]
    public async Task<ActionResult<ArticleDto>> Publish(Guid id, [FromBody] PublishArticleRequest? request = null)
    {
        try
        {
            var article = await _articleService.PublishAsync(id, request?.PublishedAt);

            _logger.LogInformation("Article publi� par {UserId}: {Id}", GetUserId(), id);

            return Ok(article);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la publication de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors de la publication", error = ex.Message });
        }
    }

    /// <summary>
    /// D�publie un article
    /// </summary>
    [HttpPost("{id}/unpublish")]
    [Authorize(Roles = "Admin,SuperAdmin,Editor")]
    public async Task<ActionResult<ArticleDto>> Unpublish(Guid id)
    {
        try
        {
            var article = await _articleService.UnpublishAsync(id);

            _logger.LogInformation("Article d�publi� par {UserId}: {Id}", GetUserId(), id);

            return Ok(article);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la d�publication de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors de la d�publication", error = ex.Message });
        }
    }

    // ================================
    // INTERACTIONS
    // ================================

    /// <summary>
    /// Like un article
    /// </summary>
    [HttpPost("{id}/like")]
    public async Task<ActionResult> Like(Guid id)
    {
        try
        {
            var userId = GetUserId();
            var success = await _articleService.LikeAsync(id, userId);

            if (success)
                return Ok(new { message = "Article lik�" });
            else
                return BadRequest(new { message = "Article d�j� lik�" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du like de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors du like", error = ex.Message });
        }
    }

    /// <summary>
    /// Unlike un article
    /// </summary>
    [HttpDelete("{id}/like")]
    public async Task<ActionResult> Unlike(Guid id)
    {
        try
        {
            var userId = GetUserId();
            var success = await _articleService.UnlikeAsync(id, userId);

            if (success)
                return Ok(new { message = "Like retir�" });
            else
                return BadRequest(new { message = "Article pas encore lik�" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du unlike de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors du unlike", error = ex.Message });
        }
    }

    /// <summary>
    /// Partage un article
    /// </summary>
    [HttpPost("{id}/share")]
    public async Task<ActionResult> Share(Guid id, [FromBody] ShareArticleRequest request)
    {
        try
        {
            var userId = User.Identity?.IsAuthenticated == true ? (Guid?)GetUserId() : null;
            await _articleService.ShareAsync(id, request.Platform, userId, request.SharUSl);

            return Ok(new { message = "Article partag�" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du partage de l'article {Id}", id);
            return BadRequest(new { message = "Erreur lors du partage", error = ex.Message });
        }
    }

    // ================================
    // COMMENTAIRES
    // ================================

    /// <summary>
    /// R�cup�re les commentaires d'un article
    /// </summary>
    [HttpGet("{id}/comments")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleCommentDto>>> GetComments(Guid id, [FromQuery] bool approvedOnly = true)
    {
        try
        {
            var comments = await _articleService.GetCommentsAsync(id, approvedOnly);
            return Ok(comments);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des commentaires");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Ajoute un commentaire � un article
    /// </summary>
    [HttpPost("{id}/comments")]
    public async Task<ActionResult<ArticleCommentDto>> AddComment(Guid id, [FromBody] CreateArticleCommentDto dto)
    {
        try
        {
            var userId = GetUserId();
            var comment = await _articleService.AddCommentAsync(id, userId, dto);

            _logger.LogInformation("Commentaire ajout� par {UserId} sur article {ArticleId}", userId, id);

            return CreatedAtAction(
                nameof(GetComments),
                new { id },
                comment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'ajout du commentaire");
            return BadRequest(new { message = "Erreur lors de l'ajout", error = ex.Message });
        }
    }

    /// <summary>
    /// Approuve un commentaire
    /// </summary>
    [HttpPost("comments/{commentId}/approve")]
    [Authorize(Roles = "Admin,SuperAdmin,Moderator")]
    public async Task<ActionResult<ArticleCommentDto>> ApproveComment(Guid commentId)
    {
        try
        {
            var comment = await _articleService.ApproveCommentAsync(commentId);

            _logger.LogInformation("Commentaire approuv� par {UserId}: {CommentId}", GetUserId(), commentId);

            return Ok(comment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'approbation du commentaire {CommentId}", commentId);
            return BadRequest(new { message = "Erreur lors de l'approbation", error = ex.Message });
        }
    }

    /// <summary>
    /// Supprime un commentaire
    /// </summary>
    [HttpDelete("comments/{commentId}")]
    [Authorize(Roles = "Admin,SuperAdmin,Moderator")]
    public async Task<ActionResult> DeleteComment(Guid commentId)
    {
        try
        {
            await _articleService.DeleteCommentAsync(commentId);

            _logger.LogInformation("Commentaire supprim� par {UserId}: {CommentId}", GetUserId(), commentId);

            return Ok(new { message = "Commentaire supprim�" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la suppression du commentaire {CommentId}", commentId);
            return BadRequest(new { message = "Erreur lors de la suppression", error = ex.Message });
        }
    }

    // ================================
    // STATISTIQUES
    // ================================

    /// <summary>
    /// R�cup�re les statistiques g�n�rales des articles
    /// </summary>
    [HttpGet("stats")]
    [Authorize(Roles = "Admin,SuperAdmin,Editor")]
    public async Task<ActionResult<ArticleStatsDto>> GetStats()
    {
        try
        {
            var stats = await _articleService.GetStatsAsync();
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des statistiques");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les articles populaires
    /// </summary>
    [HttpGet("popular")]
    [AllowAnonymous]
    public async Task<ActionResult<List<PopularArticleDto>>> GetPopular(
        [FromQuery] string locale = "fr",
        [FromQuery] int count = 10)
    {
        try
        {
            var articles = await _articleService.GetPopularArticlesAsync(locale, count);
            return Ok(articles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des articles populaires");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les articles r�cents
    /// </summary>
    [HttpGet("recent")]
    [AllowAnonymous]
    public async Task<ActionResult<List<RecentArticleDto>>> GetRecent(
        [FromQuery] string locale = "fr",
        [FromQuery] int count = 10)
    {
        try
        {
            var articles = await _articleService.GetRecentArticlesAsync(locale, count);
            return Ok(articles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des articles r�cents");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    // ================================
    // CAT�GORIES
    // ================================

    /// <summary>
    /// R�cup�re toutes les cat�gories
    /// </summary>
    [HttpGet("categories")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleCategoryDto>>> GetCategories([FromQuery] string locale = "fr")
    {
        try
        {
            var categories = await _categoryService.GetAllAsync(locale);
            return Ok(categories);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des cat�gories");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Cr�e une nouvelle cat�gorie
    /// </summary>
    [HttpPost("categories")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ArticleCategoryDto>> CreateCategory([FromBody] CreateArticleCategoryDto dto)
    {
        try
        {
            var category = await _categoryService.CreateAsync(dto);

            _logger.LogInformation("Cat�gorie cr��e par {UserId}: {Id}", GetUserId(), category.Id);

            return Ok(category);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la cr�ation de la cat�gorie");
            return BadRequest(new { message = "Erreur lors de la cr�ation", error = ex.Message });
        }
    }

    // ================================
    // TAGS
    // ================================

    /// <summary>
    /// R�cup�re tous les tags
    /// </summary>
    [HttpGet("tags")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleTagDto>>> GetTags([FromQuery] string locale = "fr")
    {
        try
        {
            var tags = await _tagService.GetAllAsync(locale);
            return Ok(tags);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des tags");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// R�cup�re les tags populaires
    /// </summary>
    [HttpGet("tags/popular")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleTagDto>>> GetPopularTags(
        [FromQuery] string locale = "fr",
        [FromQuery] int count = 20)
    {
        try
        {
            var tags = await _tagService.GetPopularTagsAsync(locale, count);
            return Ok(tags);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des tags populaires");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    // ================================
    // COLLECTIONS
    // ================================

    /// <summary>
    /// R�cup�re toutes les collections
    /// </summary>
    [HttpGet("collections")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ArticleCollectionDto>>> GetCollections([FromQuery] string locale = "fr")
    {
        try
        {
            var collections = await _collectionService.GetAllAsync(locale);
            return Ok(collections);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la r�cup�ration des collections");
            return BadRequest(new { message = "Erreur lors de la r�cup�ration", error = ex.Message });
        }
    }

    /// <summary>
    /// Cr�e une nouvelle collection
    /// </summary>
    [HttpPost("collections")]
    [Authorize(Roles = "Admin,SuperAdmin,Editor")]
    public async Task<ActionResult<ArticleCollectionDto>> CreateCollection([FromBody] CreateArticleCollectionDto dto)
    {
        try
        {
            var userId = GetUserId();
            var collection = await _collectionService.CreateAsync(userId, dto);

            _logger.LogInformation("Collection cr��e par {UserId}: {Id}", userId, collection.Id);

            return Ok(collection);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la cr�ation de la collection");
            return BadRequest(new { message = "Erreur lors de la cr�ation", error = ex.Message });
        }
    }
}

// DTOs pour les requ�tes
public record PublishArticleRequest(DateTime? PublishedAt = null);
public record ShareArticleRequest(string Platform, string? SharUSl = null);