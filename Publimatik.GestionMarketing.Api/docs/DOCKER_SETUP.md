# ?? Publimatik API - Documentation Docker

## ?? Configuration Docker

### Prérequis

- [Docker](https://www.docker.com/get-started)
- [Docker Compose](https://docs.docker.com/compose/install/)

### Composants

L'architecture Docker de Publimatik API comprend les services suivants :

| Service | Description | Port |
|---------|-------------|------|
| **publimatik-api** | API .NET 9 principale | 5000 (HTTP), 5001 (HTTPS) |
| **postgres** | Base de données PostgreSQL | 5432 |
| **redis** | Cache Redis | 6379 |
| **nginx** | Reverse proxy et load balancer | 80 (HTTP), 443 (HTTPS) |
| **prometheus** | Monitoring des métriques | 9090 |
| **grafana** | Visualisation des métriques et logs | 3001 |
| **loki** | Agrégation des logs | 3100 |
| **promtail** | CollectUS de logs | - |
| **mailhog** | ServUS mail pour développement | 1025 (SMTP), 8025 (UI) |

### Scripts de démarrage

Pour faciliter le démarrage de l'environnement Docker, nous fournissons des scripts prêts à l'emploi :

#### Linux/macOS

```bash
# Rendre le script exécutable
chmod +x scripts/start-docker.sh

# Démarrer l'environnement Docker
./scripts/start-docker.sh
```

#### Windows

```powershell
# Démarrer l'environnement Docker
.\scripts\start-docker.ps1
```

### Commandes Docker utiles

```bash
# Démarrer tous les services
docker-compose up -d

# Arrêter tous les services
docker-compose down

# Voir les logs d'un service
docker-compose logs -f publimatik-api

# Reconstruire un service
docker-compose build publimatik-api

# Redémarrer un service
docker-compose restart publimatik-api

# Voir l'état des services
docker-compose ps
```

### Structure des certificats SSL

Pour le développement, nous utilisons des certificats SSL auto-signés. Vous pouvez les générer avec :

```bash
# Linux/macOS
chmod +x scripts/generate-ssl-cert.sh
./scripts/generate-ssl-cert.sh

# Windows
.\scripts\generate-ssl-cert.ps1
```

Les certificats sont stockés dans le dossier `nginx/ssl/`.

### Persistance des données

Les données sont persistées dans des volumes Docker :

- `postgres_data` : Données PostgreSQL
- `redis_data` : Données Redis
- `prometheus_data` : Métriques Prometheus
- `grafana_data` : Configuration et dashboards Grafana
- `loki_data` : Données de logs Loki

### Configuration de l'environnement

Les variables d'environnement sont définies dans le fichier `docker-compose.yml`. Vous pouvez les modifier selon vos besoins.

### Accès aux services

Une fois l'environnement démarré, vous pouvez accéder aux services suivants :

- API Publimatik : http://localhost:5000 et https://localhost:5001
- Swagger UI : http://localhost:5000
- Health Check : http://localhost:5000/health
- PostgreSQL : localhost:5432 (user: publimatik, password: publimatik123)
- Redis : localhost:6379 (password: publimatik123)
- Prometheus : http://localhost:9090
- Grafana : http://localhost:3001 (user: admin, password: admin123)
- Mailhog : http://localhost:8025

### Monitoring et Logging

L'environnement Docker inclut une stack complète de monitoring et logging :

- **Prometheus** : Collecte et stockage des métriques
- **Grafana** : Visualisation des métriques et logs
- **Loki** : Agrégation des logs
- **Promtail** : Collecte des logs

Vous pouvez accéder aux dashboards Grafana prédéfinis à l'adresse http://localhost:3001.

### Résolution des problèmes

Si vous rencontrez des problèmes avec l'environnement Docker, vérifiez les points suivants :

1. Assurez-vous que Docker est en cours d'exécution
2. Vérifiez les logs des services : `docker-compose logs -f [service]`
3. Redémarrez l'environnement : `docker-compose down && docker-compose up -d`
4. Assurez-vous que les ports ne sont pas déjà utilisés par d'autres applications