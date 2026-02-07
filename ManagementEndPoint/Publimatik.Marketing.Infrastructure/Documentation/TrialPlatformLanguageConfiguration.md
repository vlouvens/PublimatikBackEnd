# Configuration des Entités Trial, Platform et SupportedLanguage

## Résumé des changements

Ce document décrit les modifications apportées au système pour configurer correctement l'entité Trial et ajouter les données initiales pour les tables Platform et SupportedLanguages.

## 1. Configuration de l'entité Trial

### Propriétés configurées :
- **Id** : Clé primaire (Guid)
- **UserId** : Référence vers l'utilisateur (obligatoire)
- **PlanId** : Référence vers le plan d'abonnement (obligatoire)
- **StartDate** : Date de début de l'essai (obligatoire)
- **EndDate** : Date de fin de l'essai (obligatoire)
- **Status** : Statut de l'essai (Active, Expired, Cancelled, Converted) - défaut: "Active"
- **DurationDays** : Durée en jours (défaut: 7 jours)
- **ConvertedAt** : Date de conversion en abonnement payant (optionnel)
- **CancellationReason** : Raison d'annulation (optionnel, max 500 caractères)
- **CreatedAt** : Date de création (obligatoire)
- **UpdatedAt** : Date de dernière mise à jour (optionnel)

### Relations configurées :
- **User** : Relation Many-to-One avec User (cascade)
- **Plan** : Relation Many-to-One avec SubscriptionPlan (restrict)

### Index créés pour les performances :
- `IX_Trials_UserId`
- `IX_Trials_PlanId`
- `IX_Trials_Status`
- `IX_Trials_StartDate`
- `IX_Trials_EndDate`
- `IX_Trials_UserId_Status` (index composite)
- `IX_Trials_Status_EndDate` (index composite)

## 2. Données initiales pour Platform

Les plateformes suivantes ont été ajoutées :

| ID | Nom | Description |
|---|---|---|
| 10000000-0000-0000-0000-000000000001 | Facebook | Réseau social Facebook pour partager du contenu avec vos amis et followers |
| 10000000-0000-0000-0000-000000000002 | Twitter | Plateforme de microblogging Twitter (X) pour des messages courts et engageants |
| 10000000-0000-0000-0000-000000000003 | LinkedIn | Réseau social professionnel LinkedIn pour le contenu business et corporate |
| 10000000-0000-0000-0000-000000000004 | Instagram | Plateforme visuelle Instagram pour le partage de photos et stories |
| 10000000-0000-0000-0000-000000000005 | TikTok | Plateforme de vidéos courtes TikTok pour du contenu viral et engageant |
| 10000000-0000-0000-0000-000000000006 | YouTube | Plateforme vidéo YouTube pour du contenu long-format et des chaînes |

## 3. Données initiales pour SupportedLanguage

Les langues suivantes ont été ajoutées :

| Code | Label | Native Name | Défaut | Actif |
|---|---|---|---|---|
| fr | Français | Français | ? | ? |
| en | English | English | ? | ? |

## 4. Configuration globale ajoutée

Les paramètres globaux suivants ont été ajoutés :

- **DefaultPlatforms** : Liste JSON des plateformes par défaut
- **DefaultLanguage** : Code de la langue par défaut ("fr")
- **SupportedLanguages** : Liste JSON des codes de langues supportées
- **TrialDefaultDuration** : Durée par défaut d'un essai (7 jours)
- **TrialAutoConversion** : Configuration de conversion automatique (false)

## 5. Relation User-Trial

La propriété de navigation `Trials` a été ajoutée à l'entité User :

```csharp
public ICollection<Trial> Trials { get; set; } = new List<Trial>();
```

## 6. Scripts SQL fournis

Deux scripts SQL ont été créés :

1. **SeedPlatformsAndLanguages.sql** : Insertion des données initiales
2. **UpdateTrialsTable.sql** : Mise à jour/création de la table Trials

## 7. Bonnes pratiques respectées

- ? Configuration EF Core complète avec toutes les contraintes
- ? Index optimisés pour les requêtes courantes
- ? Relations Foreign Key appropriées
- ? Valeurs par défaut sensées
- ? Seed data avec des GUID fixes pour la cohérence
- ? Gestion des conflicts dans les scripts SQL
- ? Documentation complète des changements

## 8. Prochaines étapes recommandées

1. Exécuter les scripts SQL sur la base de données
2. Créer une migration EF Core pour documenter les changements
3. Tester les fonctionnalités Trial dans l'application
4. Ajouter des tests unitaires pour les nouvelles entités

## 9. Utilisation

### Création d'un nouvel essai :
```csharp
var trial = new Trial
{
    UserId = userId,
    PlanId = planId,
    StartDate = DateTime.UtcNow,
    EndDate = DateTime.UtcNow.AddDays(7),
    Status = "Active",
    DurationDays = 7,
    CreatedAt = DateTime.UtcNow
};
```

### Récupération des plateformes actives :
```csharp
var activePlatforms = await context.Platforms
    .Where(p => p.IsActive)
    .OrderBy(p => p.Name)
    .ToListAsync();
```

### Récupération des langues supportées :
```csharp
var supportedLanguages = await context.SupportedLanguages
    .Where(l => l.IsActive)
    .OrderBy(l => l.DisplayOrder)
    .ToListAsync();
```