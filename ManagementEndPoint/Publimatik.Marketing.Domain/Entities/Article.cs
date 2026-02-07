namespace Publimatik.Marketing.Domain.Entities;

// Table principale des articles
public class Article
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AuthorId { get; set; }
    public Guid CategoryId { get; set; }
    public string Status { get; set; } = "draft"; // draft, published, archived, scheduled
    public int Priority { get; set; } = 0; // 0=normal, 1=featured, 2=trending
    public int ReadingTimeMinutes { get; set; } = 5;
    public int ViewCount { get; set; } = 0;
    public int LikeCount { get; set; } = 0;
    public int ShareCount { get; set; } = 0;
    public int CommentCount { get; set; } = 0;
    public Guid? FeaturedImageId { get; set; }
    public DateTime? ScheduledDate { get; set; } // Pour publication programm�e
    public DateTime? PublishedAt { get; set; }
    public Guid? LastModifiedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User Author { get; set; } = null!;
    public ArticleCategory Category { get; set; } = null!;
    public MediaUpload? FeaturedImage { get; set; }
    public User? LastModifier { get; set; }
    public ICollection<ArticleTranslation> Translations { get; set; } = new List<ArticleTranslation>();
    public ICollection<ArticleTagAssociation> TagAssociations { get; set; } = new List<ArticleTagAssociation>();
    public ICollection<ArticleLike> Likes { get; set; } = new List<ArticleLike>();
    public ICollection<ArticleShare> Shares { get; set; } = new List<ArticleShare>();
    public ICollection<ArticleView> Views { get; set; } = new List<ArticleView>();
    public ICollection<ArticleComment> Comments { get; set; } = new List<ArticleComment>();
}

// Traductions des articles
public class ArticleTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ArticleId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string Excerpt { get; set; } = string.Empty; // Description courte pour preview
    public string Content { get; set; } = string.Empty; // Contenu complet de l'article
    public string Slug { get; set; } = string.Empty; // URL-friendly slug
    
    // SEO et m�tadonn�es
    public string? MetaTitle { get; set; } // Titre SEO (max 70 chars)
    public string? MetaDescription { get; set; } // Description SEO (max 160 chars)
    public string? MetaKeywords { get; set; }
    public string? OpenGraphTitle { get; set; } // Titre pour partage social
    public string? OpenGraphDescription { get; set; } // Description pour partage social
    
    // Contenu structur� (JSON)
    public string? TableOfContents { get; set; } // Sommaire g�n�r� automatiquement
    public string? ReadingProgress { get; set; } // Points de progression pour tracking

    // Navigation properties
    public Article Article { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}

// Table des cat�gories d'articles
public class ArticleCategory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty; // reseaux-sociaux, marketing-digital, etc.
    public string? Color { get; set; } // CoulUS hex pour affichage (#FF5733)
    public string? Icon { get; set; } // Classe CSS ou nom d'ic�ne
    public int DisplayOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<ArticleCategoryTranslation> Translations { get; set; } = new List<ArticleCategoryTranslation>();
    public ICollection<Article> Articles { get; set; } = new List<Article>();
}

// Traductions des cat�gories
public class ArticleCategoryTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CategoryId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Slug { get; set; } = string.Empty; // reseaux-sociaux, social-networks, etc.

    // Navigation properties
    public ArticleCategory Category { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}

// Table des tags
public class ArticleTag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty; // automation, authenticite, social-media, etc.
    public string? Color { get; set; } // CoulUS pour affichage
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<ArticleTagTranslation> Translations { get; set; } = new List<ArticleTagTranslation>();
    public ICollection<ArticleTagAssociation> ArticleAssociations { get; set; } = new List<ArticleTagAssociation>();
}

// Traductions des tags
public class ArticleTagTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TagId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty; // automation, automatisation, etc.

    // Navigation properties
    public ArticleTag Tag { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}

// Association many-to-many articles et tags
public class ArticleTagAssociation
{
    public Guid ArticleId { get; set; }
    public Guid TagId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Article Article { get; set; } = null!;
    public ArticleTag Tag { get; set; } = null!;
}