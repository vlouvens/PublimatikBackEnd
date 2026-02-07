using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Publimatik.Marketing.Domain.Entities; // ensure internal references

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Paramètre applicatif clé/valeur avec métadonnées et support multilingue.
/// </summary>
public class AppSetting
{
	/// <summary>
	/// Clé unique du paramètre (PK).
	/// </summary>
	[Key]
	[StringLength(100)]
	public string Key { get; set; } = string.Empty;

	/// <summary>
	/// Valeur brute (string ou JSON selon Type).
	/// </summary>
	public string? Value { get; set; }

	/// <summary>
	/// Type logique (String, Int, Bool, Json, Secret, Url, Email, TimeSpan, Decimal...).
	/// </summary>
	[StringLength(30)]
	public string Type { get; set; } = "String";

	/// <summary>
	/// Catégorie fonctionnelle (General, Security, Email, Subscription, FeatureFlag, Branding...).
	/// </summary>
	[StringLength(50)]
	public string? Category { get; set; }

	/// <summary>
	/// Indique si le paramètre est exposable publiquement (ex: page marketing).
	/// </summary>
	public bool IsPublic { get; set; } = false;

	/// <summary>
	/// Indique si le paramètre est sensible (empêche affichage de la valeur en clair dans l'UI / logs).
	/// </summary>
	public bool IsSensitive { get; set; } = false;

	/// <summary>
	/// Valeur par défaut (pour réinitialisation / fallback) – stockée comme texte.
	/// </summary>
	public string? DefaultValue { get; set; }

	/// <summary>
	/// Contraintes / schéma JSON (ex: validation range) si nécessaire.
	/// </summary>
	[Column(TypeName = "jsonb")]
	public string? Constraints { get; set; }

	/// <summary>
	/// Date de création (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Date de dernière mise à jour (UTC).
	/// </summary>
	public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Utilisateur ayant créé.
	/// </summary>
	public Guid? CreatedByUserId { get; set; }

	/// <summary>
	/// Utilisateur ayant modifié.
	/// </summary>
	public Guid? UpdatedByUserId { get; set; }

	/// <summary>
	/// Tags pour classification/filtrage (stockés JSON array string).
	/// </summary>
	[Column(TypeName = "jsonb")]
	public string? Tags { get; set; }

	/// <summary>
	/// Indique si la valeur est chiffrée au repos.
	/// </summary>
	public bool IsEncrypted { get; set; } = false;

	// Navigations
	public virtual ICollection<AppSettingTranslation> Translations { get; set; } = new List<AppSettingTranslation>();
	public virtual ICollection<Publimatik.Marketing.Domain.Entities.SettingsAudit> Audits { get; set; } = new List<Publimatik.Marketing.Domain.Entities.SettingsAudit>();
}
