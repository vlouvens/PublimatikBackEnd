using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Audit des modifications de AppSetting
/// </summary>
public class SettingsAudit
{
	[Key]
	public Guid Id { get; set; } = Guid.NewGuid();

	[Required]
	[StringLength(100)]
	public string SettingKey { get; set; } = string.Empty;

	public string? OldValue { get; set; }

	[Required]
	public string NewValue { get; set; } = string.Empty;

	public Guid? ChangedByUserId { get; set; }

	[StringLength(45)]
	public string? IpAddress { get; set; }

	[StringLength(500)]
	public string? UserAgent { get; set; }

	[StringLength(500)]
	public string? Reason { get; set; }

	[Column(TypeName = "jsonb")]
	public string? Metadata { get; set; }

	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	// Navigations
	public virtual AppSetting AppSetting { get; set; } = null!;
	public virtual User? ChangedByUser { get; set; }
}
