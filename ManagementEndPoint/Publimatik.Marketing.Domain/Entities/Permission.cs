using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

[Table("permissions")]
public class Permission : BaseEntity
{
    // Code unique de la permission (utilisé par seed et contrôles d'accès)
    public string Code { get; set; } = string.Empty;

    // Module/famille fonctionnelle de la permission
    public string Module { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    [Required]
    [StringLength(100)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Column("description")]
    public string? Description { get; set; }

    [StringLength(100)]
    [Column("resource")]
    public string Resource { get; set; } = string.Empty;

    [StringLength(50)]
    [Column("action")]
    public string Action { get; set; } = string.Empty;

    [Column("is_system")]
    public bool IsSystem { get; set; } = false;

    // Navigation properties
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
