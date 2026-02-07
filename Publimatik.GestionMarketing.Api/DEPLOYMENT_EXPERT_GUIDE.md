# Guide de Déploiement Expert - Publimatik API v3.1

Ce guide décrit l'utilisation des scripts de déploiement expert pour une collaboration d'équipe optimisée.

## 🚀 Scripts de Déploiement

### 1. Script Principal de Déploiement (`deploy-expert.sh`)

Script complet pour déployer l'environnement Publimatik avec monitoring et health checks.

#### Utilisation

```bash
# Déploiement complet (recommandé)
./deploy-expert.sh

# Autres commandes disponibles
./deploy-expert.sh status      # Statut des services
./deploy-expert.sh restart     # Redémarrer l'API
./deploy-expert.sh stop        # Arrêter tous les services
./deploy-expert.sh logs        # Voir les logs de l'API
./deploy-expert.sh health      # Vérifier la santé des services
./deploy-expert.sh clean       # Nettoyage complet
```

#### Fonctionnalités

- ✅ **Vérification des prérequis** : Docker, Docker Compose, curl, jq
- ✅ **Construction intelligente** : Build avec cache optimisé
- ✅ **Démarrage orchestré** : Services de base → Migrations → API
- ✅ **Health checks complets** : Surveillance du démarrage et tests de santé
- ✅ **Monitoring intégré** : Prometheus, Grafana, Loki
- ✅ **Rapport de déploiement** : Génération automatique d'un rapport markdown

### 2. Script de Gestion des Migrations (`migrate-expert.sh`)

Gestion avancée des migrations Entity Framework avec sauvegarde automatique.

#### Utilisation

```bash
# Appliquer les migrations (avec sauvegarde auto)
./migrate-expert.sh update

# Créer une nouvelle migration
./migrate-expert.sh create AddNewFeature

# Voir l'état des migrations
./migrate-expert.sh status

# Rollback vers une migration spécifique
./migrate-expert.sh rollback InitialCreate

# Supprimer la dernière migration
./migrate-expert.sh remove

# Gestion des sauvegardes
./migrate-expert.sh backup
./migrate-expert.sh restore backup-20241201-143022
./migrate-expert.sh list-backups
```

#### Fonctionnalités

- 🗃️ **Sauvegarde automatique** : Avant chaque migration
- 🔄 **Rollback intelligent** : Restauration automatique en cas d'échec
- 📊 **Support multi-DB** : SQLite (dev) et PostgreSQL (prod)
- 🛡️ **Sécurité** : Confirmations pour les opérations destructives
- 📝 **Logging complet** : Traçabilité de toutes les opérations

## 📋 Workflow de Développement Collaboratif

### 1. Premier Déploiement

```bash
# Cloner le projet
git clone <repo-url>
cd PublimatikBackEnd/Publimatik.GestionMarketing.Api

# Déploiement complet
./deploy-expert.sh
```

### 2. Développement Quotidien

```bash
# Vérifier l'état des services
./deploy-expert.sh status

# Appliquer les nouvelles migrations
./migrate-expert.sh update

# Redémarrer après modifications de code
./deploy-expert.sh restart

# Voir les logs en temps réel
./deploy-expert.sh logs
```

### 3. Création de Nouvelles Fonctionnalités

```bash
# 1. Créer une migration pour les changements DB
./migrate-expert.sh create AddNewsletterSubscription

# 2. Modifier le code
# ... développement ...

# 3. Tester le déploiement
./deploy-expert.sh restart
./deploy-expert.sh health

# 4. Commit des changements
git add .
git commit -m "feat: Add newsletter subscription feature"
```

### 4. Gestion des Erreurs

```bash
# En cas de problème de migration
./migrate-expert.sh rollback PreviousMigration

# Nettoyage complet et redémarrage
./deploy-expert.sh clean
./deploy-expert.sh

# Restaurer depuis une sauvegarde
./migrate-expert.sh restore backup-20241201-143022
```

## 🔧 Configuration et Endpoints

### Services Déployés

| Service | Port | URL | Description |
|---------|------|-----|-------------|
| **API Publimatik** | 5080 | http://localhost:5080 | API principale |
| **Swagger** | 5080 | http://localhost:5080/swagger | Documentation API |
| **Health Check** | 5080 | http://localhost:5080/health | Surveillance de santé |
| **Prometheus** | 9090 | http://localhost:9090 | Métriques |
| **Grafana** | 3000 | http://localhost:3000 | Dashboards (admin/admin) |
| **MailHog** | 8025 | http://localhost:8025 | Tests email |

### Volumes de Données

- **Base de données** : `./data/publimatik_dev.db` (SQLite)
- **Logs** : `./logs/` (Application et déploiement)
- **Sauvegardes** : `./database-backups/` (Migrations)
- **Media** : `./media/` (Uploads utilisateurs)

### Variables d'Environnement

Configuration dans `.env.development` :

```env
# Base de données
DB_TYPE=sqlite
DB_CONNECTION_STRING=Data Source=/app/data/publimatik_dev.db

# Services
REDIS_CONNECTION_STRING=redis:6379
RABBITMQ_CONNECTION_STRING=amqp://publimatik:password@rabbitmq:5672/

# Sécurité
JWT_SECRET_KEY=YourSecureJWTKey
STRIPE_SECRET_KEY=sk_test_...
STRIPE_PUBLISHABLE_KEY=pk_test_...
```

## 🚨 Résolution de Problèmes

### Problèmes Courants

#### 1. Port déjà utilisé
```bash
# Changer le port dans docker-compose.secure.yml
ports:
  - "5081:5000"  # Au lieu de 5080:5000
```

#### 2. Erreur de permissions Docker
```bash
# Ajouter l'utilisateur au groupe docker
sudo usermod -aG docker $USER
# Redémarrer la session
```

#### 3. Base de données corrompue
```bash
# Restaurer depuis une sauvegarde
./migrate-expert.sh list-backups
./migrate-expert.sh restore backup-20241201-143022
```

#### 4. Services non accessibles
```bash
# Vérifier les logs
./deploy-expert.sh logs

# Redémarrer tous les services
./deploy-expert.sh stop
./deploy-expert.sh
```

### Commandes de Debug

```bash
# Statut détaillé des conteneurs
docker-compose -f docker-compose.secure.yml ps

# Logs d'un service spécifique
docker logs publimatik-api -f

# Vérifier la configuration Docker Compose
docker-compose -f docker-compose.secure.yml config

# Entrer dans un conteneur pour debug
docker exec -it publimatik-api bash
```

## 📊 Monitoring et Métriques

### Health Checks Automatiques

Les scripts surveillent automatiquement :

- ✅ **API Response** : Endpoint `/api/simplehealth`
- ✅ **Database Connectivity** : Connexion SQLite/PostgreSQL
- ✅ **Redis Cache** : Disponibilité du cache
- ✅ **RabbitMQ** : Queue de messages
- ✅ **Stripe Integration** : API de paiement

### Dashboards Grafana

Accédez à http://localhost:3000 (admin/admin) pour :

- 📈 **Métriques API** : Requêtes, latence, erreurs
- 🗃️ **Base de données** : Connexions, requêtes SQL
- 🐳 **Docker** : Utilisation ressources conteneurs
- 📊 **Business** : Abonnements, paiements Stripe

### Logs Centralisés

- **Loki** : Collecte centralisée des logs
- **Promtail** : Agent de collection
- **Grafana** : Visualisation et recherche

## 🔄 CI/CD et Automatisation

### Intégration GitHub Actions

```yaml
# .github/workflows/deploy.yml
name: Deploy Publimatik API
on:
  push:
    branches: [main]
jobs:
  deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v2
      - name: Deploy with expert script
        run: |
          cd Publimatik.GestionMarketing.Api
          ./deploy-expert.sh
      - name: Run health checks
        run: |
          cd Publimatik.GestionMarketing.Api
          ./deploy-expert.sh health
```

### Scripts d'Automatisation

Les scripts génèrent automatiquement :

- 📄 **Rapports de déploiement** : Markdown avec statuts
- 📝 **Logs horodatés** : Traçabilité complète
- 🔄 **Sauvegardes automatiques** : Avant chaque migration
- 📊 **Métriques de santé** : JSON pour monitoring

## 🤝 Collaboration Équipe

### Bonnes Pratiques

1. **Toujours utiliser les scripts** pour la cohérence
2. **Vérifier la santé** avant de committer
3. **Sauvegarder avant migrations** importantes
4. **Documenter les changements** dans les commits
5. **Partager les rapports** de déploiement

### Standardisation

- Scripts identiques sur tous les environnements
- Configuration via variables d'environnement
- Logs centralisés pour debug collaboratif
- Health checks automatiques pour validation

---

🚀 **Les scripts expert Publimatik garantissent un déploiement fiable et une collaboration d'équipe optimisée !**