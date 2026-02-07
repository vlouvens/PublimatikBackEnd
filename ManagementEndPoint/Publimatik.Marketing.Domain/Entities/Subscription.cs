namespace Publimatik.Marketing.Domain.Entities;

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Plan { get; set; } = string.Empty; // Basic, Premium, etc.
    public string Status { get; set; } = string.Empty; // Active, Inactive, Cancelled
    public string? StripeSubscriptionId { get; set; }
    public string? StripeCustomerId { get; set; } // Ajout de la propri�t� manquante
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime? EndDate { get; set; }
    public decimal? Amount { get; set; } // Chang� en nullable pour coh�rence
    public string Currency { get; set; } = "USD"; // Corrig� de "US" vers "USD"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow; // Chang� en nullable
    
    // Navigation properties
    public User User { get; set; } = null!;
    public ICollection<SubscriptionHistory> History { get; set; } = new List<SubscriptionHistory>(); // Ajout relation avec l'historique
    public string? PaymentMethodId { get; set; }
    public string? PromoCode { get; set; }
    public decimal? DiscountAmount { get; set; }
}