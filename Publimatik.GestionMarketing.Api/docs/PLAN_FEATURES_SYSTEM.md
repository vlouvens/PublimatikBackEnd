# ?? Guide du Système de Fonctionnalités par Plan - Publimatik API

Guide complet pour comprendre et utiliser le système de gestion dynamique des fonctionnalités selon les types d'abonnement (Gratuit, Pro, Entreprise).

---

## ?? Table des Matières

1. [??? Architecture du Système](#-architecture-du-système)
2. [?? Types de Plans et Fonctionnalités](#-types-de-plans-et-fonctionnalités)
3. [?? Configuration et Gestion](#-configuration-et-gestion)
4. [?? Utilisation DéveloppUS](#-utilisation-développUS)
5. [?? Administration SuperAdmin](#-administration-superadmin)
6. [?? Monitoring et Analytics](#-monitoring-et-analytics)
7. [??? API Endpoints](#-api-endpoints)
8. [?? Exemples Pratiques](#-exemples-pratiques)

---

## ??? Architecture du Système

### ?? Composants Principaux

```mermaid
graph TD
    A[UtilisatUS] --> B[FeatureAccessMiddleware]
    B --> C[FeatureAccessService]
    C --> D[PlanFeatureService]
    D --> E[PlanFeatureRepository]
    D --> F[FeatureUsageRepository]
    E --> G[Database: PlanFeatures]
    F --> H[Database: FeatureUsages]
    
    I[SuperAdmin] --> J[FeaturesController]
    J --> D
    
    K[Redis Cache] --> C
    L[Background Jobs] --> M[Usage Cleanup]
    M --> F
```

### ?? Entités Clés

#### PlanFeature
```csharp
public class PlanFeature
{
    public Guid Id { get; set; }
    public PlanType PlanType { get; set; }        // Free, Pro, Enterprise
    public string FeatureCode { get; set; }       // Code unique (ex: "ai_content_generation")
    public string FeatureName { get; set; }       // Nom affiché
    public string Description { get; set; }       // Description détaillée
    public FeatureCategory Category { get; set; } // Catégorie (Content, AI, etc.)
    public bool IsEnabled { get; set; }           // Activé/désactivé
    public int Limit { get; set; }               // Limite (-1 = illimité, 0 = désactivé)
    public LimitPeriod LimitPeriod { get; set; }  // Période (Daily, Monthly, etc.)
    public string? Configuration { get; set; }    // Config JSON additionnelle
    public bool IsHighlight { get; set; }         // Fonctionnalité mise en avant
    // ... autres propriétés
}
```

#### FeatureUsage
```csharp
public class FeatureUsage
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FeatureCode { get; set; }
    public int UsageCount { get; set; }         // Nombre d'utilisations
    public DateTime PeriodStart { get; set; }   // Début de période
    public DateTime PeriodEnd { get; set; }     // Fin de période
    public LimitPeriod Period { get; set; }     // Type de période
    public DateTime LastUsed { get; set; }      // Dernière utilisation
}
```

---

## ?? Types de Plans et Fonctionnalités

### ?? Plan Gratuit (Free)

| Fonctionnalité | Limite | Description |
|----------------|--------|-------------|
| **?? Posts basiques** | 5/mois | Publication de contenus simples |
| **? Posts programmés** | 5/mois | Planification de publications |
| **?? Comptes sociaux** | 2 comptes | Connexion réseaux sociaux |
| **?? Stockage médias** | 1 GB | Espace de stockage fichiers |
| **?? Uploads médias** | 10/mois | Téléchargement de fichiers |
| **?? Support email** | Inclus | Support par email |

### ?? Plan Pro

| Fonctionnalité | Limite | Description |
|----------------|--------|-------------|
| **?? Posts basiques** | 50/mois | Publications avancées |
| **? Posts programmés** | 100/mois | Planification illimitée |
| **?? Comptes sociaux** | 10 comptes | Multi-plateformes |
| **?? Génération IA** | 20/mois | Contenu généré par IA |
| **?? Idées IA** | 50/mois | Suggestions automatiques |
| **?? Rapports analytics** | 10/mois | Analyses détaillées |
| **?? Stockage médias** | 10 GB | Espace étendu |
| **?? Accès API** | 1000 req/mois | Intégration API |
| **?? Membres équipe** | 5 membres | Collaboration |

### ?? Plan Entreprise

| Fonctionnalité | Limite | Description |
|----------------|--------|-------------|
| **Toutes fonctionnalités Pro** | **Illimité** | Accès complet |
| **? Approbation contenu** | Illimité | Workflow validation |
| **?? Gestion des rôles** | Illimité | Permissions granulaires |
| **?? Personnalisation marque** | Inclus | Branding personnalisé |
| **?? Support téléphonique** | Inclus | Support prioritaire |
| **??? Marque blanche** | Inclus | White-labeling |
| **?? Automatisation avancée** | Illimité | Workflows complexes |

---

## ?? Configuration et Gestion

### ??? Paramètres Globaux

```json
{
  "PlanPrices": {
    "Free": 0,
    "Pro": 29.99,
    "Enterprise": 99.99
  },
  "FeatureAccessCacheMinutes": 15,
  "UsageCleanupDays": 90,
  "AlertThresholds": {
    "Warning": 80,
    "Critical": 95
  }
}
```

### ?? Périodes de Limitation

```csharp
public enum LimitPeriod
{
    Daily = 0,    // Quotas journaliers
    Weekly = 1,   // Quotas hebdomadaires
    Monthly = 2,  // Quotas mensuels (défaut)
    Yearly = 3,   // Quotas annuels
    Total = 4     // Limite à vie
}
```

### ?? Catégories de Fonctionnalités

```csharp
public enum FeatureCategory
{
    Content = 0,        // ?? Gestion de contenu
    SocialMedia = 1,    // ?? Réseaux sociaux
    Analytics = 2,      // ?? Statistiques
    AI = 3,            // ?? Intelligence artificielle
    Storage = 4,       // ?? Stockage et médias
    API = 5,           // ?? Accès API
    Support = 6,       // ?? Support client
    Collaboration = 7, // ?? Collaboration équipe
    Advanced = 8       // ?? Fonctionnalités avancées
}
```

---

## ?? Utilisation DéveloppUS

### ?? Vérification d'Accès Automatique

#### Middleware Global
```csharp
// Le middleware vérifie automatiquement l'accès selon l'endpoint
// Configuration dans Program.cs
app.UseMiddleware<FeatureAccessMiddleware>();
```

#### Attribut sur Actions
```csharp
[HttpPost]
[RequireFeature("ai_content_generation", consumeQuota: true)]
public async Task<IActionResult> GenerateContent([FromBody] GenerateContentRequest request)
{
    // L'accès est vérifié automatiquement
    // Le quota est consommé si l'utilisatUS a accès
    return Ok(await _aiService.GenerateContentAsync(request));
}
```

### ?? Vérification Manuelle

```csharp
// Dans vos controllers ou services
public class ContentController : ControllerBase
{
    private readonly IFeatureAccessService _featureAccess;
    
    [HttpPost("generate")]
    public async Task<IActionResult> GenerateContent()
    {
        var userId = GetUserId();
        
        // Vérification simple
        if (!await _featureAccess.HasAccessAsync(userId, "ai_content_generation"))
        {
            return Forbid("Fonctionnalité non disponible dans votre plan");
        }
        
        // Consommation avec vérification
        if (!await _featureAccess.ConsumeFeatureAsync(userId, "ai_content_generation"))
        {
            return StatusCode(429, "Limite d'utilisation atteinte");
        }
        
        // Logique métier...
        return Ok();
    }
}
```

### ?? Utilisation dans le Frontend

```javascript
// Vérifier l'accès à une fonctionnalité
const checkAccess = async (featureCode) => {
  const response = await fetch(`/api/features/access/${featureCode}`, {
    headers: { 'Authorization': `Bearer ${token}` }
  });
  
  const access = await response.json();
  return access;
};

// Exemple d'utilisation
const aiAccess = await checkAccess('ai_content_generation');
if (aiAccess.hasAccess) {
  console.log(`Quota restant: ${aiAccess.remainingUsage}`);
  // Activer la fonctionnalité
} else {
  console.log(`Accès refusé: ${aiAccess.reason}`);
  // Proposer upgrade
}
```

---

## ?? Administration SuperAdmin

### ??? Gestion des Fonctionnalités

```bash
# Récupérer les fonctionnalités d'un plan
GET /api/features/plans/Pro/features

# Créer une nouvelle fonctionnalité
POST /api/features/plans/features
{
  "planType": "Pro",
  "featureCode": "advanced_scheduling",
  "featureName": "Planification avancée",
  "description": "Planification avec récurrence",
  "category": "Content",
  "isEnabled": true,
  "limit": 50,
  "limitPeriod": "Monthly"
}

# Configuration en masse
POST /api/features/plans/Pro/features/bulk-config
{
  "ai_content_generation": {
    "isEnabled": true,
    "limit": 30,
    "limitPeriod": "Monthly"
  },
  "analytics_reports": {
    "isEnabled": true,
    "limit": 15,
    "limitPeriod": "Monthly"
  }
}
```

### ?? Statistiques Globales

```bash
# Stats d'utilisation globales
GET /api/features/stats/global?fromDate=2024-01-01&toDate=2024-01-31

# Alertes de limite
GET /api/features/alerts/global?severity=Critical

# UtilisatUSs dépassant lUSs limites
GET /api/features/alerts/global?featureCode=ai_content_generation
```

### ?? Gestion des Plans

```bash
# Dupliquer un plan
POST /api/features/plans/duplicate
{
  "sourcePlan": "Pro",
  "targetPlan": "Enterprise",
  "overrides": {
    "ai_content_generation": {
      "limit": -1,  // Illimité
      "isEnabled": true
    }
  }
}

# Initialiser fonctionnalités par défaut
POST /api/features/initialize-defaults
```

---

## ?? Monitoring et Analytics

### ?? Alertes Automatiques

Le système génère automatiquement des alertes selon les seuils :

- **?? Info (50%)** : Utilisation modérée
- **?? Warning (80%)** : Approche de la limite
- **?? Critical (95%+)** : Limite atteinte

### ?? Métriques Exposées

```csharp
// Métriques Prometheus automatiques
feature_usage_total{user_id, feature_code, plan_type}
feature_limit_hits_total{feature_code, plan_type}
feature_access_denied_total{feature_code, plan_type}
plan_upgrade_recommendations_total{from_plan, to_plan}
```

### ?? Dashboard UtilisatUS

```json
{
  "currentPlan": "Pro",
  "featureUsages": [
    {
      "featureCode": "ai_content_generation",
      "featureName": "Génération IA",
      "usageCount": 15,
      "limit": 20,
      "usagePercentage": 75,
      "isLimitReached": false,
      "nextReset": "2024-02-01T00:00:00Z"
    }
  ],
  "usageByCategory": {
    "AI": 15,
    "Content": 32,
    "Storage": 156
  },
  "limitWarnings": [
    "Génération IA: 15/20 (75%)",
    "Posts programmés: 89/100 (89%)"
  ]
}
```

---

## ??? API Endpoints

### ?? Endpoints UtilisatUS

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/features/dashboard` | GET | Tableau de bord personnel |
| `/api/features/plans/compare` | GET | Comparaison des plans |
| `/api/features/my-features` | GET | Fonctionnalités de mon plan |
| `/api/features/access/{code}` | GET | Vérifier accès fonctionnalité |
| `/api/features/usage` | POST | Enregistrer utilisation |
| `/api/features/usage` | GET | Historique utilisation |
| `/api/features/alerts` | GET | Mes alertes de limite |
| `/api/features/recommend-plan` | GET | Recommandation de plan |

### ?? Endpoints SuperAdmin

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/features/plans/{planType}/features` | GET | Fonctionnalités d'un plan |
| `/api/features/plans/features` | POST | Créer fonctionnalité |
| `/api/features/features/{id}` | PUT/DELETE | Modifier/Supprimer |
| `/api/features/plans/{planType}/features/bulk-config` | POST | Config en masse |
| `/api/features/plans/duplicate` | POST | Dupliquer plan |
| `/api/features/initialize-defaults` | POST | Init par défaut |
| `/api/features/stats/global` | GET | Stats globales |
| `/api/features/alerts/global` | GET | Alertes globales |
| `/api/features/features/{code}/limits/global` | PUT | Maj limites globales |

---

## ?? Exemples Pratiques

### ?? Interface Comparaison de Plans

```jsx
const PlanComparison = () => {
  const [plans, setPlans] = useState([]);
  
  useEffect(() => {
    fetch('/api/features/plans/compare')
      .then(res => res.json())
      .then(setPlans);
  }, []);

  return (
    <div className="plan-comparison">
      {plans.map(plan => (
        <div key={plan.planType} className={`plan-card ${plan.isCurrentPlan ? 'current' : ''} ${plan.isPopular ? 'popular' : ''}`}>
          <h3>{plan.planName}</h3>
          <div className="price">{plan.price}€/mois</div>
          
          <div className="features">
            {plan.features.map(feature => (
              <div key={feature.featureCode} className="feature">
                <span className="icon">{feature.icon}</span>
                <span className="name">{feature.featureName}</span>
                <span className="limit">
                  {feature.limit === -1 ? 'Illimité' : 
                   feature.limit === 0 ? '?' : feature.limit}
                </span>
                {feature.isHighlight && <span className="highlight">?</span>}
              </div>
            ))}
          </div>
          
          {!plan.isCurrentPlan && (
            <button onClick={() => upgradeToPlan(plan.planType)}>
              {plan.price > 0 ? 'Upgrader' : 'Commencer'}
            </button>
          )}
        </div>
      ))}
    </div>
  );
};
```

### ?? Widget Utilisation

```jsx
const UsageWidget = ({ featureCode }) => {
  const [access, setAccess] = useState(null);
  
  useEffect(() => {
    fetch(`/api/features/access/${featureCode}`)
      .then(res => res.json())
      .then(setAccess);
  }, [featureCode]);

  if (!access) return <div>Chargement...</div>;

  const percentage = access.remainingUsage !== null 
    ? ((access.totalLimit - access.remainingUsage) / access.totalLimit) * 100
    : 0;

  return (
    <div className="usage-widget">
      <h4>Génération de Contenu IA</h4>
      {access.hasAccess ? (
        <>
          <div className="progress-bar">
            <div 
              className="progress-fill" 
              style={{ 
                width: `${percentage}%`,
                backgroundColor: percentage > 90 ? '#f56565' : percentage > 70 ? '#ed8936' : '#48bb78'
              }}
            />
          </div>
          <div className="usage-info">
            {access.remainingUsage !== null ? (
              <span>{access.remainingUsage} restant ce mois</span>
            ) : (
              <span>Utilisation illimitée</span>
            )}
          </div>
        </>
      ) : (
        <div className="no-access">
          <p>Non disponible dans votre plan</p>
          <button onClick={() => showUpgrade(access.requiredPlan)}>
            Upgrader vers {access.requiredPlan}
          </button>
        </div>
      )}
    </div>
  );
};
```

### ?? Configuration SuperAdmin

```jsx
const FeatureManager = () => {
  const [selectedPlan, setSelectedPlan] = useState('Pro');
  const [features, setFeatures] = useState([]);

  const updateFeatureLimit = async (featureId, newLimit) => {
    await fetch(`/api/features/features/${featureId}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ limit: newLimit })
    });
    
    // Recharger les fonctionnalités
    loadFeatures();
  };

  return (
    <div className="feature-manager">
      <select value={selectedPlan} onChange={e => setSelectedPlan(e.target.value)}>
        <option value="Free">Gratuit</option>
        <option value="Pro">Pro</option>
        <option value="Enterprise">Entreprise</option>
      </select>

      <div className="features-grid">
        {features.map(feature => (
          <div key={feature.id} className="feature-card">
            <h4>{feature.featureName}</h4>
            <p>{feature.description}</p>
            
            <div className="controls">
              <label>
                <input
                  type="checkbox"
                  checked={feature.isEnabled}
                  onChange={e => updateFeature(feature.id, { isEnabled: e.target.checked })}
                />
                Activé
              </label>
              
              <div className="limit-control">
                <label>Limite:</label>
                <input
                  type="number"
                  value={feature.limit}
                  onChange={e => updateFeatureLimit(feature.id, parseInt(e.target.value))}
                  min="-1"
                />
                <small>(-1 = illimité, 0 = désactivé)</small>
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
};
```

---

## ?? Stratégies de Monétisation

### ?? Freemium Efficace

- **?? Plan gratuit attractif** : Fonctionnalités de base pour accrocher
- **?? ValUS claire du Pro** : Fonctionnalités IA et analytics
- **?? Entreprise premium** : Collaboration et personnalisation

### ?? Incitation à l'Upgrade

```javascript
// Logique de recommandation automatique
const getUpgradeRecommendation = (usage, currentPlan) => {
  const limitHits = usage.filter(u => u.isLimitReached).length;
  const highUsage = usage.filter(u => u.usagePercentage > 80).length;
  
  if (limitHits >= 2 || highUsage >= 3) {
    return currentPlan === 'Free' ? 'Pro' : 'Enterprise';
  }
  
  return null;
};
```

### ?? Trial et Conversion

- **?? Trial Pro 14 jours** : Accès temporaire aux fonctionnalités premium
- **?? Tracking d'utilisation** : Identifier les features qui convertissent
- **?? Emails ciblés** : Notifications basées sur l'usage

---

## ? Bonnes Pratiques

### ?? Sécurité
- ? Validation côté servUS systématique
- ? Rate limiting par utilisatUS ET par fonctionnalité
- ? Audit trail complet des modifications
- ? Cache avec expiration courte

### ?? Performance
- ? Cache Redis pour les vérifications fréquentes
- ? Index optimisés sur les tables de features
- ? Requêtes SQL optimisées avec EF Core
- ? Nettoyage automatique des anciennes données

### ?? UX/UI
- ? Feedback immédiat sur les limites
- ? Proposition d'upgrade contextuelle
- ? Progression visuelle claire
- ? Messages d'errUS explicites

### ?? Maintenabilité
- ? Configuration par base de données
- ? Features flags dynamiques
- ? Logs structurés détaillés
- ? Tests automatisés complets

---

## ?? Conclusion

Ce système de fonctionnalités par plan offre :

- **?? Flexibilité totale** : Configuration 100% dynamique via interface admin
- **?? Scalabilité** : Architecture pensée pour des milliers d'utilisatUSs
- **?? Monétisation** : Freemium optimisé pour la conversion
- **?? Visibilité** : Analytics complètes et alerting automatique
- **??? Fiabilité** : Sécurité et performance intégrées

Le système permet de **dynamiser l'application à 95%** avec une administration centralisée, rendant les changements de plans et fonctionnalités instantanés sans redéploiement !

---

**?? Développé avec passion pour maximiser la croissance de Publimatik !**