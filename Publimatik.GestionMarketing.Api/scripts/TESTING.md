# ?? Test des Scripts de Déploiement

Ce fichier contient des tests pour vérifier le bon fonctionnement des scripts de déploiement.

## ? Checklist de test

### Prérequis
- [ ] .NET 9 SDK installé
- [ ] Git installé
- [ ] PowerShell Core (optionnel)
- [ ] Docker (optionnel pour mode docker)

### Tests de base

#### 1. Test du script PowerShell (Windows/Linux/macOS)
```powershell
# Test d'affichage de l'aide
.\deploy-publimatik.ps1 -Help

# Test de vérification des prérequis seulement
.\deploy-publimatik.ps1 -SkipMigration -SkipSeed -WhatIf
```

#### 2. Test du script Bash (Linux/macOS)
```bash
# Test d'affichage de l'aide
./deploy-publimatik.sh --help

# Test avec skip migrations
./deploy-publimatik.sh --skip-migration --skip-seed
```

#### 3. Test du script Batch (Windows)
```cmd
# Test d'affichage de l'aide
deploy-publimatik.bat --help

# Test du menu rapide
quick-start.bat
```

### Tests fonctionnels

#### Mode Debug
```bash
# Test complet mode debug
./deploy-publimatik.sh -m debug -e Development

# Vérifications attendues :
# ? Migrations appliquées
# ? Données seed insérées
# ? API démarre sur http://localhost:5001
# ? Swagger accessible sur http://localhost:5001/swagger
```

#### Mode Docker (si Docker disponible)
```bash
# Test complet mode docker
./deploy-publimatik.sh -m docker

# Vérifications attendues :
# ? Conteneurs Docker démarrés
# ? API accessible sur http://localhost:5080
# ? Services annexes disponibles
```

### Validation des données

#### Vérifier les plateformes insérées
```sql
-- Dans SQLite
SELECT * FROM Platforms;
-- Devrait retourner 6 plateformes : Facebook, Twitter, LinkedIn, Instagram, TikTok, YouTube
```

#### Vérifier les langues supportées
```sql
-- Dans SQLite  
SELECT * FROM SupportedLanguages;
-- Devrait retourner 2 langues : fr (défaut), en
```

#### Vérifier les paramètres globaux
```sql
-- Dans SQLite
SELECT * FROM GlobalSettings WHERE Key LIKE 'Trial%' OR Key LIKE 'Default%' OR Key = 'SupportedLanguages';
-- Devrait retourner 5 paramètres de configuration
```

## ?? Tests de cas d'erreur

### Erreurs attendues et solutions

#### 1. .NET non installé
```bash
./deploy-publimatik.sh
# Erreur attendue : "? .NET SDK n'est pas installé"
# Solution : Installer .NET 9 SDK
```

#### 2. Docker non disponible en mode docker
```bash
./deploy-publimatik.sh -m docker
# Erreur attendue : "? Docker n'est pas disponible"
# Solution : Installer Docker ou utiliser mode debug
```

#### 3. Permissions insuffisantes (Linux/macOS)
```bash
./deploy-publimatik.sh
# Erreur attendue : "Permission denied"
# Solution : chmod +x deploy-publimatik.sh
```

## ?? Résultats attendus

### Après exécution réussie

#### En mode Debug
- ? Base de données SQLite créée (`publimatik_dev.db`)
- ? 6 plateformes insérées
- ? 2 langues supportées insérées  
- ? 5 paramètres globaux configurés
- ? API accessible et fonctionnelle
- ? Swagger UI disponible

#### En mode Docker
- ? Tous les éléments du mode Debug
- ? Conteneurs Docker actifs
- ? Services monitoring disponibles
- ? Base PostgreSQL (si configurée)

### URLs de vérification

#### Mode Debug
- API principale : http://localhost:5001
- Swagger UI : http://localhost:5001/swagger
- Health check : http://localhost:5001/health

#### Mode Docker  
- API principale : http://localhost:5080
- Swagger UI : http://localhost:5080/swagger
- Grafana : http://localhost:3002
- RabbitMQ : http://localhost:15672

## ?? Tests de régression

### À exécuter après modifications des scripts

1. **Test multi-OS** : Vérifier sur Windows, Linux et macOS
2. **Test avec/sans Docker** : Valider les deux modes
3. **Test des options** : Tester toutes les combinaisons d'options
4. **Test de nettoyage** : Vérifier que `--clean` fonctionne
5. **Test de skip** : Valider `--skip-migration` et `--skip-seed`

### Performance

- **Temps d'exécution** : < 2 minutes en mode debug
- **Temps d'exécution** : < 5 minutes en mode docker (première fois)
- **Consommation mémoire** : < 512MB en mode debug
- **Taille base SQLite** : < 50MB après seed

## ?? Rapport de test

### Template de rapport

```markdown
## Test du [DATE] - Version [VERSION]

### Environnement
- OS : [Windows/Linux/macOS]
- .NET Version : [version]
- Docker Version : [version si applicable]

### Tests exécutés
- [ ] Script PowerShell
- [ ] Script Bash  
- [ ] Script Batch
- [ ] Mode Debug
- [ ] Mode Docker

### Résultats
- ? Réussi / ? Échoué : [Description]

### Problèmes identifiés
- [Liste des problèmes avec solutions]

### Recommandations
- [Améliorations suggérées]
```

---

**Note** : Ce fichier de test doit être maintenu à jour avec chaque modification des scripts.