using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Domain.Entities;

/// <summary>
/// Entit� pour g�rer les fonctionnalit�s disponibles par plan d'abonnement
/// </summary>
public class PlanFeature
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    /// <summary>
    /// Référence au plan (FK) remplaçant l'ancien enum PlanType
    /// </summary>
    public Guid SubscriptionPlanId { get; set; }
    public SubscriptionPlan? SubscriptionPlan { get; set; }
    
    /// <summary>
    /// Code unique de la fonctionnalit� (ex: "social_media_publishing", "ai_content_ideas")
    /// </summary>
    public string FeatureCode { get; set; } = string.Empty;
    
    /// <summary>
    /// Nom affich� de la fonctionnalit�
    /// </summary>
    public string FeatureName { get; set; } = string.Empty;
    
    /// <summary>
    /// Description de la fonctionnalit�
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Cat�gorie de la fonctionnalit� (Content, Social, Analytics, etc.)
    /// </summary>
    public FeatureCategory Category { get; set; }
    
    /// <summary>
    /// Indique si la fonctionnalit� est activ�e pour ce plan
    /// </summary>
    public bool IsEnabled { get; set; } = true;
    
    /// <summary>
    /// Limite num�rique pour cette fonctionnalit� (-1 = illimit�, 0 = d�sactiv�)
    /// </summary>
    public int Limit { get; set; } = -1;
    
    /// <summary>
    /// P�riode de la limite (Daily, Weekly, Monthly, Yearly, Total)
    /// </summary>
    public LimitPeriod LimitPeriod { get; set; } = LimitPeriod.Monthly;
    
    /// <summary>
    /// Configuration JSON additionnelle pour la fonctionnalit�
    /// </summary>
    public string? Configuration { get; set; }
    
    /// <summary>
    /// Ordre d'affichage dans l'interface
    /// </summary>
    public int DisplayOrder { get; set; } = 0;
    
    /// <summary>
    /// Ic�ne ou emoji pour l'affichage
    /// </summary>
    public string? Icon { get; set; }
    
    /// <summary>
    /// Indique si c'est une fonctionnalit� premium mise en avant
    /// </summary>
    public bool IsHighlight { get; set; } = false;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Cr�� ou modifi� par quel SuperAdmin
    /// </summary>
    public string? CreatedByAdmin { get; set; }
}