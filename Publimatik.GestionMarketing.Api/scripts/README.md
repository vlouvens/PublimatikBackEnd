# ?? Scripts de Déploiement Publimatik

Ce répertoire contient les scripts automatisés pour déployer et lancer l'application Publimatik sur différentes plateformes.

## ?? Vue d'ensemble

Les scripts automatisent les tâches suivantes :
1. **Migrations EF Core** : Application des migrations de base de données
2. **Seed des données** : Insertion des plateformes et langues supportées
3. **Lancement de l'application** : Mode debug ou Docker selon vos besoins

## ?? Scripts disponibles

| Script | Plateforme | Description |
|--------|------------|-------------|
| `deploy-publimatik.sh` | Linux/macOS | Script Bash pour systèmes Unix |
| `deploy-publimatik.bat` | Windows | Script Batch pour Windows |
| `deploy-publimatik.ps1` | Multi-OS | Script PowerShell Core (recommandé) |

## ? Installation rapide

### Windows (Recommandé - PowerShell)
```powershell
# Naviguer vers le dossier de scripts
cd ManagementEndPoint\Publimatik.Marketing.Infrastructure\Scripts

# Exécuter le script PowerShell
.\deploy-publimatik.ps1
```

### Windows (Batch)
```cmd
# Naviguer vers le dossier de scripts
cd ManagementEndPoint\Publimatik.Marketing.Infrastructure\Scripts

# Exécuter le script Batch
deploy-publimatik.bat
```

### Linux/macOS
```bash
# Naviguer vers le dossier de scripts
cd ManagementEndPoint/Publimatik.Marketing.Infrastructure/Scripts

# Rendre le script exécutable
chmod +x deploy-publimatik.sh

# Exécuter le script
./deploy-publimatik.sh
```

## ?? Options disponibles

### Modes de lancement

| Mode | Description | URL d'accès |
|------|-------------|-------------|
| `debug` | Développement local avec .NET CLI | http://localhost:5001 |
| `docker` | Services containerisés complets | http://localhost:5080 |

### Environnements

| Environnement | Base de données | Usage |
|---------------|----------------|-------|
| `Development` | SQLite | Développement local |
| `Staging` | PostgreSQL | Tests pré-production |
| `Production` | PostgreSQL | Production |

## ?? Guide d'utilisation

### ?? Démarrage rapide (Mode Debug)

```bash
# Linux/macOS
./deploy-publimatik.sh

# Windows (PowerShell)
.\deploy-publimatik.ps1

# Windows (Batch)
deploy-publimatik.bat
```

**Résultat :**
- ? Migrations appliquées
- ? Données de seed insérées
- ?? API accessible sur http://localhost:5001
- ?? Documentation Swagger sur http://localhost:5001/swagger

### ?? Lancement avec Docker

```bash
# Linux/macOS
./deploy-publimatik.sh -m docker

# Windows (PowerShell)
.\deploy-publimatik.ps1 -Mode docker

# Windows (Batch)
deploy-publimatik.bat -m docker
```

**Services disponibles :**
- ?? **API Publimatik** : http://localhost:5080
- ?? **Grafana** : http://localhost:3002 (admin/admin123)
- ?? **RabbitMQ** : http://localhost:15672 (guest/guest)
- ?? **PostgreSQL** : localhost:5432
- ?? **Redis** : localhost:6379

### ?? Options avancées

#### Ignorer les migrations
```bash
# Linux/macOS
./deploy-publimatik.sh --skip-migration

# Windows (PowerShell)
.\deploy-publimatik.ps1 -SkipMigration

# Windows (Batch)
deploy-publimatik.bat --skip-migration
```

#### Environnement spécifique
```bash
# Linux/macOS
./deploy-publimatik.sh -e Production

# Windows (PowerShell)
.\deploy-publimatik.ps1 -Environment Production

# Windows (Batch)
deploy-publimatik.bat -e Production
```

#### Nettoyage avant démarrage
```bash
# Linux/macOS
./deploy-publimatik.sh --clean

# Windows (PowerShell)
.\deploy-publimatik.ps1 -Clean

# Windows (Batch)
deploy-publimatik.bat --clean
```

## ?? Aide et documentation

### Afficher l'aide complète

```bash
# Linux/macOS
./deploy-publimatik.sh --help

# Windows (PowerShell)
Get-Help .\deploy-publimatik.ps1 -Detailed

# Windows (Batch)
deploy-publimatik.bat --help
```

### Exemples d'utilisation

#### 1. Développement standard
```bash
./deploy-publimatik.sh
```
- Mode debug par défaut
- Environnement Development
- Migrations et seed automatiques

#### 2. Production avec Docker
```bash
./deploy-publimatik.sh -m docker -e Production
```
- Services Docker complets
- Environnement Production
- Base PostgreSQL

#### 3. Tests sans migrations
```bash
./deploy-publimatik.sh --skip-migration --skip-seed
```
- Lancement rapide
- Ignore migrations et seed
- Idéal pour tests rapides

#### 4. Reset complet
```bash
./deploy-publimatik.sh --clean
```
- Nettoie les fichiers temporaires
- Repart à zéro
- Applique tout depuis le début

## ??? Prérequis

### Obligatoires
- **.NET 9 SDK** : https://dotnet.microsoft.com/
- **Git** : Pour cloner le repository

### Optionnels (pour mode Docker)
- **Docker** : https://docker.com/
- **Docker Compose** : Généralement inclus avec Docker

### Vérification des prérequis
```bash
# Vérifier .NET
dotnet --version

# Vérifier Docker (optionnel)
docker --version
docker-compose --version
```

## ??? Données insérées

### Plateformes (Table: Platforms)
- **Facebook** : Réseau social pour partage de contenu
- **Twitter/X** : Microblogging pour messages courts
- **LinkedIn** : Réseau professionnel business
- **Instagram** : Plateforme visuelle photos/stories
- **TikTok** : Vidéos courtes virales
- **YouTube** : Contenu vidéo long-format

### Langues supportées (Table: SupportedLanguages)
- **Français (fr)** : Langue par défaut
- **Anglais (en)** : Langue secondaire

### Paramètres globaux (Table: GlobalSettings)
- **DefaultPlatforms** : Liste des plateformes actives
- **DefaultLanguage** : Langue par défaut (fr)
- **SupportedLanguages** : Langues disponibles
- **TrialDefaultDuration** : Durée d'essai (7 jours)
- **TrialAutoConversion** : Conversion automatique (false)

## ?? Dépannage

### Problèmes courants

#### 1. Erreur "dotnet command not found"
```bash
# Solution : Installer .NET SDK
# Windows : https://dotnet.microsoft.com/download/dotnet/9.0
# Linux : sudo apt-get install dotnet-sdk-9.0
# macOS : brew install dotnet
```

#### 2. Erreur de permissions (Linux/macOS)
```bash
# Solution : Rendre le script exécutable
chmod +x deploy-publimatik.sh
```

#### 3. Port déjà utilisé
```bash
# Identifier le processus utilisant le port
lsof -i :5001  # Linux/macOS
netstat -ano | findstr :5001  # Windows

# Arrêter l'application existante
# Ou changer le port dans appsettings.json
```

#### 4. Docker non disponible
```bash
# Mode debug fonctionne sans Docker
./deploy-publimatik.sh -m debug

# Ou installer Docker
# https://docs.docker.com/get-docker/
```

#### 5. Erreurs de migration
```bash
# Reset de la base de données (développement uniquement)
rm publimatik_dev.db  # SQLite
./deploy-publimatik.sh
```

### Logs et debugging

#### Activer les logs détaillés
```bash
# Variables d'environnement pour plus de logs
export ASPNETCORE_ENVIRONMENT=Development
export Logging__LogLevel__Default=Debug
```

#### Vérifier l'état des services Docker
```bash
docker-compose ps
docker-compose logs publimatik-api
```

## ?? Workflows recommandés

### ????? Développeur local
```bash
# Première fois
./deploy-publimatik.sh

# Développement quotidien (skip migrations)
./deploy-publimatik.sh --skip-migration --skip-seed
```

### ?? Équipe QA
```bash
# Environnement de test complet
./deploy-publimatik.sh -m docker -e Staging
```

### ?? Déploiement production
```bash
# Avec PostgreSQL et monitoring
./deploy-publimatik.sh -m docker -e Production
```

### ?? CI/CD
```bash
# Script automatisé
./deploy-publimatik.sh -m docker --skip-migration -e $CI_ENVIRONMENT
```

## ?? Contribution

Pour modifier ou améliorer les scripts :

1. **Tester** : Vérifier sur votre plateforme
2. **Documenter** : Mettre à jour ce README
3. **Versionner** : Incrémenter la version dans les scripts

## ?? Support

- **?? Support** : support@publimatik.com
- **?? Documentation** : https://docs.publimatik.com
- **?? Issues** : https://github.com/Publimatik/PublimatikBackEnd/issues

---

**?? Publimatik - Scripts de Déploiement v1.0.0**

*Développé avec ?? par l'équipe Publimatik*