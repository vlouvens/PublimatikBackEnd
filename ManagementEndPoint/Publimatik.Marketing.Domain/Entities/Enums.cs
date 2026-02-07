namespace Publimatik.Marketing.Domain.Entities
{
    /// <summary>
    /// Types de plans d'abonnement
    /// </summary>
    public enum PlanType
    {
        Free = 0,        // Plan gratuit
        Pro = 1,         // Plan Pro
        Enterprise = 2   // Plan Entreprise
    }

    /// <summary>
    /// Catégories de fonctionnalités
    /// </summary>
    public enum FeatureCategory
    {
        Content = 0,        // Gestion de contenu
        SocialMedia = 1,    // Réseaux sociaux
        Analytics = 2,      // Statistiques
        AI = 3,            // Intelligence artificielle
        Storage = 4,       // Stockage et médias
        API = 5,           // Accès API
        Support = 6,       // Support client
        Collaboration = 7, // Collaboration équipe
        Advanced = 8       // Fonctionnalités avancées
    }

    /// <summary>
    /// Période de limitation
    /// </summary>
    public enum LimitPeriod
    {
        Daily = 0,   // Par jour
        Weekly = 1,  // Par semaine
        Monthly = 2, // Par mois
        Yearly = 3,  // Par an
        Total = 4    // Limite totale
    }

    /// <summary>
    /// Niveau de sévérité des alertes
    /// </summary>
    public enum AlertSeverity
    {
        Info = 0,      // 50% de la limite
        Warning = 1,   // 80% de la limite
        Critical = 2   // 95% ou limite atteinte
    }
}