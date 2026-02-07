namespace Publimatik.Marketing.Domain.Entities.Content;

public class Page
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Slug { get; set; } = string.Empty;
    public string Type { get; set; } = "page"; // page, landing, system
    public string Status { get; set; } = "draft"; // draft, published, archived
    public DateTime? PublishedAt { get; set; }
    public Guid? AuthorId { get; set; }
    public Guid? ParentId { get; set; }
    public int MenuOrder { get; set; } = 0;
    public Guid? FeaturedImageId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PageTranslation> Translations { get; set; } = new List<PageTranslation>();
}

public class PageTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PageId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public string? MetaTitle { get; set; }
    public string? MetaDescription { get; set; }
    public string? MetaKeywords { get; set; }

    public Page Page { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}
