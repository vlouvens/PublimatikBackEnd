using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Publimatik.Marketing.Domain.Entities;

public class Theme : BaseEntity
{
    // Code unique (seed attendu)
    public string Code { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(7)]
    public string PrimaryColor { get; set; } = "#000000";

    [StringLength(7)]
    public string SecondaryColor { get; set; } = "#FFFFFF";

    [StringLength(7)]
    public string AccentColor { get; set; } = "#0066CC";

    [StringLength(7)]
    public string BackgroundColor { get; set; } = "#FFFFFF";

    [StringLength(7)]
    public string TextColor { get; set; } = "#000000";

    public string? CssVariables { get; set; } // JSON

    public bool IsDarkMode { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public bool IsDefault { get; set; } = false;

    public int SortOrder { get; set; } = 0;

}