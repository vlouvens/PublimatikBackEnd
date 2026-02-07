namespace Publimatik.Marketing.Domain.Entities
{

    /// <summary>
    /// Entité pour les périodes d'essai
    /// </summary>
    public class Trial
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid PlanId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = string.Empty; // Active, Expired, Cancelled, Converted
        public int DurationDays { get; set; }
        public DateTime? ConvertedAt { get; set; }
        public string? CancellationReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public virtual User? User { get; set; }
        public virtual SubscriptionPlan? Plan { get; set; }
    }


    /// <summary>
    /// Entité pour les fonctionnalités des plans
    /// </summary>
    public class Feature
    {
        public Guid Id { get; set; }
        public string PlanId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string FeatureType { get; set; } = string.Empty; // boolean, limit, unlimited
        public int? LimitValue { get; set; }
        public bool IsEnabled { get; set; } = true;
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public virtual SubscriptionPlan? Plan { get; set; }
    }
}
