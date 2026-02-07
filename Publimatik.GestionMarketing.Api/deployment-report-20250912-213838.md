# Rapport de Déploiement Publimatik API

**Date:** Fri Sep 12 21:38:38 EDT 2025
**Version:** 3.1.0
**Environnement:** Development avec Docker

## Services Déployés

NAME                    STATE        PORTS
publimatik-api          running      0.0.0.0:5080->5000/tcp, [::]:5080->5000/tcp
publimatik-grafana      restarting   
publimatik-loki         running      0.0.0.0:3100->3100/tcp, [::]:3100->3100/tcp
publimatik-prometheus   running      0.0.0.0:9090->9090/tcp, [::]:9090->9090/tcp
publimatik-promtail     running      
publimatik-rabbitmq     running      0.0.0.0:5672->5672/tcp, [::]:5672->5672/tcp, 0.0.0.0:15672->15672/tcp, [::]:15672->15672/tcp
publimatik-redis        running      6379/tcp

## Health Checks

### API Principale
- **Endpoint:** http://localhost:5080/api/simplehealth
- **Status:** 200

### Services de Monitoring
- **Prometheus:** http://localhost:9090 (200)
- **Grafana:** http://localhost:3001 (000)(FAILED)

## Configuration

### Base de Données
- **Type:** SQLite (Development)
- **Location:** /Users/SINOUSJimmy/Documents/Publimatik/Entreprise/PublimatikBackEnd/Publimatik.GestionMarketing.Api/data/publimatik_dev.db

### Features Actives
- ✅ Authentification JWT
- ✅ API Documentation (Swagger)
- ✅ Monitoring (Prometheus/Grafana)
- ✅ Logs centralisés (Loki)
- ✅ Cache Redis
- ✅ Message Queue (RabbitMQ)
- ⚠️ Stripe non configuré

## Accès Rapide

- 📖 **Documentation API:** http://localhost:5080/swagger
- 💚 **Health Check:** http://localhost:5080/health
- 📊 **Métriques:** http://localhost:5080/metrics
- 📈 **Prometheus:** http://localhost:9090
- 📊 **Grafana:** http://localhost:3001 (admin/admin)
- 📧 **MailHog:** http://localhost:8025

## Logs et Debugging

```bash
# Logs en temps réel
docker logs publimatik-api -f

# Statut des services
docker-compose -f docker-compose.secure.yml ps

# Redémarrage de l'API
docker-compose -f docker-compose.secure.yml restart publimatik-api
```

---
*Rapport généré automatiquement par deploy-expert.sh*
