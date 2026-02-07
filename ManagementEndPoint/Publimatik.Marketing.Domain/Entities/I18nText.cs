namespace Publimatik.Marketing.Domain.Entities;

public class I18nText
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = string.Empty; // clé unique pour identifier le texte
    public string Locale { get; set; } = string.Empty; // Code de langue (référence vers SupportedLanguages)
    public string Value { get; set; } = string.Empty; // valUS traduite
    public string? Context { get; set; } // contexte (ui, email, notifications, etc.)
    public string? Category { get; set; } // catégorie (buttons, messages, labels, etc.)
    public bool IsHtml { get; set; } = false; // si le contenu contient du HTML
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public SupportedLanguage Language { get; set; } = null!;
}