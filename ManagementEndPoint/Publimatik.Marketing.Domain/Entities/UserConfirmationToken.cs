using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

public class UserConfirmationToken : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }

    // Type de token (email_confirmation, password_reset, etc.) requis par mapping
    public string Type { get; set; } = "email_confirmation";

    [Required]
    [StringLength(500)]
    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string TokenType { get; set; } = string.Empty; // email_verification, password_reset, phone_verification

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public bool IsActive { get; set; } = true;

    [StringLength(250)]
    public string? AdditionalData { get; set; } // JSON for extra info

    // Navigation properties
    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;
}
