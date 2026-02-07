namespace Publimatik.Marketing.Domain.Entities;

// Interactions utilisateurs avec les articles

// Likes d'articles
public class ArticleLike
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ArticleId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Article Article { get; set; } = null!;
    public User?User { get; set; } = null!;
}

// Partages d'articles
public class ArticleShare
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ArticleId { get; set; }
    public Guid? UserId { get; set; }
    public string Platform { get; set; } = string.Empty; // facebook, twitter, linkedin, email, etc.
    public string? SharUSl { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Article Article { get; set; } = null!;
    public User? User { get; set; }
}

// Vues d'articles (tracking analytics)
public class ArticleView
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ArticleId { get; set; }
    public Guid? UserId { get; set; }
    public string? SessionId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? RefererUrl { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? Device { get; set; }
    public string? Browser { get; set; }
    public string? Os { get; set; }
    public int? ReadingTimeSeconds { get; set; } // Temps pass� sur l'article
    public int? ReadingProgress { get; set; } // Pourcentage lu (0-100)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Article Article { get; set; } = null!;
    public User? User { get; set; }
}

// Commentaires d'articles
public class ArticleComment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ArticleId { get; set; }
    public Guid UserId { get; set; }
    public Guid? ParentCommentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsApproved { get; set; } = false;
    public bool IsDeleted { get; set; } = false;
    public int LikeCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Article Article { get; set; } = null!;
    public User User { get; set; } = null!;
    public ArticleComment? ParentComment { get; set; }
    public ICollection<ArticleComment> Replies { get; set; } = new List<ArticleComment>();
}

// Collections/S�ries d'articles
public class ArticleCollection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public Guid CreatorId { get; set; }
    public Guid? CoverImageId { get; set; }
    public int DisplayOrder { get; set; } = 0;
    public bool IsPublic { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User Creator { get; set; } = null!;
    public MediaUpload? CoverImage { get; set; }
    public ICollection<ArticleCollectionTranslation> Translations { get; set; } = new List<ArticleCollectionTranslation>();
    public ICollection<ArticleCollectionItem> Items { get; set; } = new List<ArticleCollectionItem>();
}

// Traductions des collections
public class ArticleCollectionTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CollectionId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Slug { get; set; } = string.Empty;

    // Navigation properties
    public ArticleCollection Collection { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}

// Articles dans les collections
public class ArticleCollectionItem
{
    public Guid CollectionId { get; set; }
    public Guid ArticleId { get; set; }
    public int DisplayOrder { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ArticleCollection Collection { get; set; } = null!;
    public Article Article { get; set; } = null!;
}