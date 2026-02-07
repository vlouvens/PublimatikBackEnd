# ?? Guide de Lancement Publimatik API Enhanced v2.0

## ?? état de l'Application

L'application **Publimatik API Enhanced v2.0** est complétement développée et préte au déploiement avec des fonctionnalités avancées de nouvelle génération :

### ??? Architecture Enhanced Compléte
- ? **Clean Architecture** avec séparation des couches optimisée
- ? **.NET 9** derniére version avec C# 13
- ? **Entity Framework Core** avec support SQLite/PostgreSQL
- ? **JWT Authentication Enhanced** sécurisé avec refresh tokens
- ? **Serilog** logging structuré avec rotation et corrélation

### ?? Fonctionnalités Advanced Nouvelles (v2.0)
- ?? **Rate Limiting Intelligent** - Gestion sophistiquée des quotas API par plateforme
- ?? **Retry Policies Avancées** - Backoff exponentiel avec jitter et récupération d'échecs
- ?? **Upload Médias par Chunks** - Support fichiers jusqu'é 500MB avec progression temps réel
- ?? **Traitement Asynchrone** - Processing médias en arriére-plan (vignettes, compression)
- ?? **Monitoring Enhanced** - Métriques Prometheus et dashboards Grafana préconfigurés

### ??? Module SuperAdmin Complet
- ? **Gestion avancée des utilisatUSs** avec audit trails complets
- ? **Statistiques business** (MRR, churn rate, KPIs) temps réel
- ? **Paramétres systéme globaux** avec configuration centralisée
- ? **Logs d'audit** détaillés avec recherche et filtrage
- ? **Sécurité renforcée** (IP whitelist, 2FA, sessions sécurisées)
- ? **Usurpation d'identité sécurisée** pour debugging avancé

### ?? Publication Sociale Enhanced
- ? **Authentification & autorisation** JWT avec refresh automatique
- ? **Gestion des utilisatUSs** CRUD complet avec réles
- ? **Abonnements Stripe** intégrés avec webhook processing
- ? **CRUD Posts** avec planification et retry automatique
- ? **Calendrier marketing** avec export ICS et synchronisation
- ? **Génération d'idées IA** (OpenAI) avec cache intelligent
- ? **Cache Redis** pour performances optimales
- ?? **Publication multi-plateformes** avec rate limiting intelligent
- ?? **Worker automatique** avec récupération d'échecs et monitoring

---

## ?? Comment Lancer l'Application

### Option 1 : Visual Studio (Recommandé pour Développement)1. Ouvrir Publimatik.Core.Api.sln dans Visual Studio
2. Définir Publimatik.Core.Api comme projet de démarrage
3. Appuyer sur F5 ou cliquer sur ?? Démarrer
### Option 2 : Ligne de Commande (.NET CLI)# Dans le répertoire Publimatik.Core.Api
dotnet run --launch-profile https

# Ou avec configuration spécifique
dotnet run --environment Development --urls="https://localhost:5001"
### Option 3 : Scripts Automatisés (Recommandé pour Production)# Linux/macOS
chmod +x launch-api.sh
./launch-api.sh

# Windows PowerShell
.\launch-api.ps1

# Windows Batch
.\launch-api.bat
### Option 4 : Docker Compose (Recommandé pour Production)# Lancement complet avec tous les services
docker-compose up -d

# Vérifier le statut
docker-compose ps

# Voir les logs
docker-compose logs -f publimatik-api
---

## ?? URLs d'Accés Enhanced

Une fois l'application démarrée, tous les services sont disponibles :

| Service | URL | Description |
|---------|-----|-------------|
| ?? **API Principale** | https://localhost:5001 | Swagger UI (page d'accueil) |
| ?? **Documentation Interactive** | https://localhost:5001/swagger | Interface Swagger compléte |
| ?? **Health Check** | https://localhost:5001/health | Santé de l'application et dépendances |
| ??? **SuperAdmin Panel** | https://localhost:5001/api/superadmin | Endpoints administration avancés |
| ?? **Social Media API** | https://localhost:5001/api/socialmedia | Publication multi-plateformes |
| ?? **Media Upload API** | https://localhost:5001/api/media | Upload et traitement de médias |

### Services Infrastructure (Docker)

| Service | URL | Credentials | Description |
|---------|-----|-------------|-------------|
| ?? **PostgreSQL** | localhost:5432 | `publimatik`/`publimatik123` | Base de données principale |
| ?? **Redis** | localhost:6379 | - | Cache distribué et sessions |
| ?? **MailHog** | http://localhost:8025 | - | Interface test emails |
| ?? **Prometheus** | http://localhost:9090 | - | Métriques et monitoring |
| ?? **Grafana** | http://localhost:3001 | `admin`/`admin123` | Dashboards et visualisation |
| ?? **Seq** | http://localhost:5341 | - | Logs structurés et recherche |

---

## ?? Configuration par Défaut Enhanced

### Variables d'Environnement Principales
# Configuration API
ASPNETCORE_ENVIRONMENT=Development
ASPNETCORE_URLS=https://localhost:5001;http://localhost:5000

# Base de données
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=publimatik_dev;Username=publimatik;Password=publimatik123
ConnectionStrings__Redis=localhost:6379

# Authentification JWT
Jwt__SecretKey=PublimatikSecureKey2024Enhanced123456789
Jwt__Issuer=Publimatik
Jwt__Audience=PublimatikApi
Jwt__ExpirationMinutes=60

# APIs Sociales (é configurer avec vos vraies clés)
SocialMedia__Facebook__AppId=your_facebook_app_id
SocialMedia__Facebook__AppSecret=your_facebook_app_secret
SocialMedia__Instagram__ClientId=your_instagram_client_id
SocialMedia__Instagram__ClientSecret=your_instagram_client_secret

# Upload de médias
MediaUpload__MaxFileSize=524288000
MediaUpload__ChunkSize=1048576
MediaUpload__StoragePath=media
MediaUpload__TempPath=temp/uploads

# Stripe (Mode démo par défaut)
Stripe__SecretKey=sk_test_demo_key_for_development
Stripe__PublishableKey=pk_test_demo_key_for_development

# OpenAI (Optionnel)
OpenAI__ApiKey=your_openai_api_key_here
### Configuration appsettings.json Minimal
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=publimatik.db;",
    "Redis": "localhost:6379"
  },
  "Jwt": {
    "SecretKey": "PublimatikSecureKey2024Enhanced123456789",
    "Issuer": "Publimatik",
    "Audience": "PublimatikApi",
    "ExpirationMinutes": 60
  },
  "Features": {
    "EnablePostgreSQL": false,
    "EnableRedis": true,
    "EnableSocialMediaPublishing": true,
    "EnableMediaUpload": true,
    "EnableAdvancedMetrics": true
  },
  "SocialMedia": {
    "PublishingSettings": {
      "MaxRetryAttempts": 3,
      "RetryDelayMinutes": 5,
      "QueueProcessingIntervalMinutes": 5
    }
  }
}
---

## ?? Fonctionnalités Enhanced en Action

### ?? Rate Limiting Intelligent

Le systéme surveille automatiquement les quotas API et ajuste les requétes :
# Consultation des métriques de rate limiting
curl https://localhost:5001/metrics | grep rate_limit

# Exemple de sortie
rate_limit_hits_total{platform="facebook",endpoint="posts"} 45
rate_limit_wait_time_seconds{platform="facebook",endpoint="posts"} 2.5
### ?? Retry Policies Sophistiquées

Les échecs sont gérés automatiquement avec backoff intelligent :
# Logs automatiques de retry (visible dans Seq)
2024-01-15 10:30:15 [WRN] Tentative 2/3 échouée pour Facebook publication. 
Nouvelle tentative dans 4000ms. ErrUS: Rate limit exceeded

2024-01-15 10:30:19 [INF] ? Publication Facebook réussie aprés retry. Post ID: 12345
### ?? Upload de Médias Avancé

Support des gros fichiers avec progression temps réel :
// Test d'upload via JavaScript
const file = document.querySelector('input[type="file"]').files[0];
const uploader = new AdvancedMediaUploader('https://localhost:5001', token);

const result = await uploader.uploadFile(file, {
    onProgress: (progress) => console.log(`Upload: ${progress}%`),
    onProcessingProgress: (progress, status) => 
        console.log(`Processing: ${progress}% (${status})`),
    waitForProcessing: true
});

console.log('Media ready:', result.mediaId);
---

## ?? Tests et Validation

### Tests Automatiques de l'API
# Test des endpoints principaux
curl -X GET https://localhost:5001/health
curl -X GET https://localhost:5001/api/posts -H "Authorization: Bearer $JWT_TOKEN"

# Test d'upload simple
curl -X POST https://localhost:5001/api/media/upload/simple \
  -H "Authorization: Bearer $JWT_TOKEN" \
  -F "file=@test-image.jpg"

# Test de publication sociale
curl -X POST https://localhost:5001/api/socialmedia/posts \
  -H "Authorization: Bearer $JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"title":"Test","content":"Hello World","targetPlatforms":["facebook"]}'
### Collection Postman

Importez la collection préte é l'emploi :
- **Fichier** : `/postman/Publimatik-Enhanced-Collection.json`
- **Variables d'environnement** : Préconfigurées pour localhost
- **Tests automatiques** : Inclus pour validation

---

## ?? Débogage et Troubleshooting

### Logs Centralisés
# Consultation des logs en temps réel
tail -f logs/publimatik-$(date +%Y%m%d).txt

# Recherche d'errUSs spécifiques
grep -n "ERROR\|FATAL" logs/publimatik-*.txt

# Logs par composant
grep -n "RateLimit\|Retry\|MediaUpload" logs/publimatik-*.txt
### Métriques Prometheus

Consultez `http://localhost:9090` pour les métriques :
# Taux de requétes par endpoint
rate(http_requests_total[5m])

# Latence moyenne des uploads
rate(media_upload_duration_seconds[5m])

# Taux de succés des retry
rate(retry_successes_total[5m]) / rate(retry_attempts_total[5m])
### Dashboards Grafana

Accédez é `http://localhost:3001` avec `admin`/`admin123` pour visualiser :

- **API Overview** - Performance générale
- **Social Media Publishing** - Métriques de publication
- **Media Upload Performance** - Suivi des uploads
- **Rate Limiting Dashboard** - Monitoring des quotas
- **Business Metrics** - KPIs métier

---

## ?? Nouvelles Capacités v2.0

### Upload Médias Intelligent? Support fichiers jusqu'é 500MB
? Upload par chunks avec reprise d'interruption  
? Traitement asynchrone (vignettes, compression)
? Suivi progression temps réel
? Validation sécurisée des types de fichiers
### Publication Sociale Enhanced? Rate limiting intelligent par plateforme
? Retry automatique avec backoff exponentiel
? Monitoring des quotas API en temps réel
? Récupération automatique des échecs
? Support 5 plateformes : Facebook, Instagram, LinkedIn, GMB, TikTok
### Monitoring & Observabilité? Métriques Prometheus exposées
? Dashboards Grafana préconfigurés
? Alerting automatique sur les anomalies
? Logs structurés avec corrélation
? Health checks détaillés pour Kubernetes
---

## ?? Checklist de Validation Post-Démarrage

### ? API Core
- [ ] Swagger UI accessible sur https://localhost:5001
- [ ] Health check retourne status "Healthy"
- [ ] Authentification JWT fonctionnelle
- [ ] Endpoints CRUD de base opérationnels

### ? Fonctionnalités Enhanced
- [ ] Upload de média simple (< 10MB) fonctionne
- [ ] Upload par chunks (> 10MB) avec progression
- [ ] Publication sociale avec retry automatique
- [ ] Rate limiting visible dans les métriques
- [ ] Dashboards Grafana affichent les données

### ? Infrastructure
- [ ] PostgreSQL/SQLite connecté et migrations appliquées
- [ ] Redis cache opérationnel
- [ ] Prometheus collecte les métriques
- [ ] Logs visibles dans /logs/ ou Seq

### ? SuperAdmin
- [ ] Compte SuperAdmin créé et promotionnel
- [ ] Endpoints d'administration accessibles
- [ ] Logs d'audit enregistrés
- [ ] Statistiques business calculées

---

## ?? Prochaines étapes

Une fois l'API démarrée avec succés :

1. **?? Explorer la documentation** : Consultez `/docs/` pour guides détaillés
2. **?? Tester les APIs** : Utilisez Swagger UI ou Postman
3. **?? Configurer le monitoring** : Personnalisez Grafana selon vos besoins
4. **?? Configurer les APIs sociales** : Ajoutez vos vraies clés d'API
5. **?? Déployer en production** : Suivez le guide de déploiement Docker/K8s

---

## ?? Support & Ressources

- **?? Documentation API** : https://localhost:5001/swagger
- **?? Monitoring** : http://localhost:3001 (Grafana)
- **?? Logs** : http://localhost:5341 (Seq) ou `/logs/`
- **?? Métriques** : http://localhost:9090 (Prometheus)
- **?? Tests** : Collection Postman dans `/postman/`
- **?? Guides** : Documentation compléte dans `/docs/`

---

**?? Félicitations ! Publimatik API Enhanced v2.0 est opérationnelle avec toutes ses fonctionnalités avancées !**

**Développé avec ?? par l'équipe Publimatik - Prét pour la production**
