using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

public class UserSetting : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(100)]
    public string Key { get; set; } = string.Empty;

    public string? Value { get; set; }

    [StringLength(50)]
    public string DataType { get; set; } = "string"; // string, int, bool, json

    public bool IsEncrypted { get; set; } = false;

    [StringLength(100)]
    public string? Category { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    // Navigation properties
    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;
}
