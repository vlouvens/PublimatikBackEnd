using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Traductions pour métadonnées d'affichage d'un AppSetting (label, description) par locale.
/// </summary>
public class AppSettingTranslation
{
	[Key]
	public Guid Id { get; set; } = Guid.NewGuid();

	[Required]
	[StringLength(100)]
	public string SettingKey { get; set; } = string.Empty;

	[Required]
	[StringLength(10)]
	public string Locale { get; set; } = "en"; // fr, en, es...

	[Required]
	[StringLength(200)]
	public string Label { get; set; } = string.Empty;

	[StringLength(1000)]
	public string? Description { get; set; }

	/// <summary>
	/// Aide contextuelle additionnelle (markdown / texte)
	/// </summary>
	[Column(TypeName = "TEXT")]
	public string? HelpText { get; set; }

	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;

	// Navigation
	public virtual AppSetting AppSetting { get; set; } = null!;
}
