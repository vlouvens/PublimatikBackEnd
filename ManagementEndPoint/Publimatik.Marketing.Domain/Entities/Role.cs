using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

public class Role : BaseEntity
{
    // Code unique fonctionnel du rôle (utilisé par le seed et la sécurité)
    public string Code { get; set; } = string.Empty;

    // Indique si le rôle est actif (seed l'utilise)
    public bool IsActive { get; set; } = true;
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsSystem { get; set; } = false;

    public bool IsDefault { get; set; } = false;

    // Navigation properties
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
