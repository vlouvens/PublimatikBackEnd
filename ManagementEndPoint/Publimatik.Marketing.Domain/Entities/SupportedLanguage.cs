namespace Publimatik.Marketing.Domain.Entities;

public class SupportedLanguage : BaseEntity
{
    public string Code { get; set; } = string.Empty; // fr, en, es, de, etc.
    public string Label { get; set; } = string.Empty;
    public string NativeName { get; set; } = string.Empty; // Français, English, Español, etc.
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; } = false;
    public string Direction { get; set; } = "ltr"; // ltr ou rtl
    public int DisplayOrder { get; set; } = 0;

    // Navigation properties
    public ICollection<I18nText> I18nTexts { get; set; } = new List<I18nText>();
    public ICollection<ArticleTranslation> ArticleTranslations { get; set; } = new List<ArticleTranslation>();
}