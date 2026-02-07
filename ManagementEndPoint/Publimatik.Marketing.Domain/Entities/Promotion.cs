using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Domain.Entities
{
    /// <summary>
    /// Entité pour les promotions et codes de réduction
    /// </summary>
    public class Promotion
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();
    
        [Required]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;
    
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;
    
        [MaxLength(1000)]
        public string? Description { get; set; }
    
        [Required]
        public string Type { get; set; } = string.Empty; // percentage, fixed_amount, trial_extension
    
        public decimal Value { get; set; } // Pourcentage ou montant fixe
    
        public int? MaxUses { get; set; } // Nombre maximum d'utilisations
    
        public int CurrentUses { get; set; } = 0; // Nombre d'utilisations actuelles
    
        public DateTime StartDate { get; set; } = DateTime.UtcNow;
    
        public DateTime? EndDate { get; set; }
    
        public bool IsActive { get; set; } = true;
    
        public bool RequiresNewCustomers { get; set; } = false; // Réservé aux nouveaux clients
    
        [MaxLength(500)]
        public string? TargetPlans { get; set; } // Plans éligibles (JSON array)
    
        [MaxLength(100)]
        public string? CreatedBy { get; set; } // ID de l'administrateur qui a créé la promotion
    
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
        public DateTime? UpdatedAt { get; set; }
    
        // Propriétés calculées
        public bool IsExpired => EndDate.HasValue && EndDate.Value < DateTime.UtcNow;
        public bool IsMaxUsesReached => MaxUses.HasValue && CurrentUses >= MaxUses.Value;
        public bool IsValid => IsActive && !IsExpired && !IsMaxUsesReached;
    }
}