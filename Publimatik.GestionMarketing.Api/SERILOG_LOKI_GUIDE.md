# 📊 Guide Configuration Serilog → Loki → Grafana

## 🎯 Vue d'ensemble

Cette configuration permet d'envoyer tous les logs de l'application directement vers **Loki** via **Serilog**, pour ensuite les visualiser dans **Grafana**. 

### Architecture de logging :
```
Application .NET Core
        ↓ (Serilog.Sinks.Grafana.Loki)
      Loki
        ↓ (HTTP API)
     Grafana
        ↓ (Datasource)
  Dashboards & Alertes
```

---

## ✅ Configuration actuelle implementée

### 1. **Package Serilog Loki installé**
```xml
<PackageReference Include="Serilog.Sinks.Grafana.Loki" Version="8.3.1" />
```

### 2. **Configuration Serilog avancée** (`Program.cs`)
```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .Enrich.WithProperty("Application", "publimatik-api")
    .Enrich.WithProperty("Version", "3.2.0")
    .Enrich.WithProperty("Environment", environment)
    .WriteTo.GrafanaLoki(
        uri: lokiUrl,  // Depuis variable d'environnement LOKI_URL
        labels: new List<LokiLabel>
        {
            new() { Key = "app", Value = "publimatik-api" },
            new() { Key = "env", Value = environment.ToLowerInvariant() },
            new() { Key = "version", Value = "3.2.0" },
            new() { Key = "instance", Value = Environment.MachineName.ToLowerInvariant() }
        },
        restrictedToMinimumLevel: LogEventLevel.Information
    )
    .CreateLogger();
```

### 3. **Variables d'environnement configurées**

#### Développement (`.env.development`)
```bash
LOKI_URL=http://localhost:3100
```

#### Staging (`.env.staging`)
```bash
LOKI_URL=http://staging-loki.company.com:3100
```

#### Production (`.env.production`)
```bash
LOKI_URL=http://prod-loki.company.com:3100
```

---

## 🚀 Lancement avec Docker Compose

### 1. **Démarrage de la stack complète**
```bash
# Dans le répertoire de l'API
docker-compose up -d

# Ou pour le monitoring complet
docker-compose -f docker-compose.monitoring.yml up -d
```

### 2. **Services disponibles**
- **Loki** : http://localhost:3100
- **Grafana** : http://localhost:3000 (admin/admin123)
- **Promtail** : Agent collecteur de logs fichiers
- **API** : http://localhost:5000

---

## 📈 Configuration Grafana

### 1. **Datasource Loki automatiquement configuré**
Le fichier `monitoring/grafana/provisioning/datasources/datasources.yml` configure automatiquement :
```yaml
- name: Loki
  type: loki
  uid: loki
  url: http://loki:3100
  access: proxy
  isDefault: false
```

### 2. **Requêtes LogQL essentielles**

#### **Tous les logs de l'application**
```logql
{app="publimatik-api"}
```

#### **Logs par environnement**
```logql
{app="publimatik-api", env="development"}
```

#### **Logs d'erreur uniquement**
```logql
{app="publimatik-api"} |= "ERROR"
```

#### **Logs avec filtrage par niveau**
```logql
{app="publimatik-api"} | json | level="Error"
```

#### **Metrics - Nombre d'erreurs par minute**
```logql
sum(rate({app="publimatik-api"} |= "ERROR" [1m])) by (env)
```

### 3. **Dashboard recommandé**

Créer un nouveau dashboard avec ces panels :

#### **Panel 1 : Logs en temps réel**
- Query : `{app="publimatik-api", env="development"}`
- Visualization : Logs
- Refresh : 5s

#### **Panel 2 : Répartition par niveau de log**
- Query : `sum by (level) (count_over_time({app="publimatik-api"} [5m]))`
- Visualization : Pie Chart

#### **Panel 3 : Erreurs dans le temps**
- Query : `sum(rate({app="publimatik-api"} |= "ERROR" [1m]))`
- Visualization : Time Series

#### **Panel 4 : Top des messages d'erreur**
- Query : `topk(10, sum by (msg) (count_over_time({app="publimatik-api"} |= "ERROR" [1h])))`
- Visualization : Table

---

## 🔧 Labels Loki configurés

Les labels suivants sont automatiquement ajoutés à chaque log :

| Label | Description | Exemple |
|-------|-------------|---------|
| `app` | Nom de l'application | `publimatik-api` |
| `env` | Environnement | `development`, `staging`, `production` |
| `version` | Version de l'application | `3.2.0` |
| `instance` | Machine/conteneur | `macbook-pro`, `api-container-01` |

---

## 📝 Exemples de logs enrichis

### Log d'information
```json
{
  "timestamp": "2025-08-24T10:30:15.123Z",
  "level": "Information",
  "message": "🚀 Démarrage de Publimatik API v3.2 - Intégration Loki Complète",
  "properties": {
    "Application": "publimatik-api",
    "Version": "3.2.0",
    "Environment": "Development",
    "MachineName": "MacBook-Pro"
  }
}
```

### Log d'erreur avec contexte
```json
{
  "timestamp": "2025-08-24T10:35:22.456Z",
  "level": "Error",
  "message": "❌ Erreur lors de la connexion à la base de données",
  "exception": "Npgsql.NpgsqlException: Connection failed...",
  "properties": {
    "Application": "publimatik-api",
    "Database": "publimatik_dev",
    "ConnectionAttempt": 3
  }
}
```

---

## 🎯 Alertes Grafana recommandées

### 1. **Alerte Erreurs Critiques**
```logql
sum(rate({app="publimatik-api"} |= "FATAL" [5m])) > 0
```

### 2. **Alerte Pic d'erreurs**
```logql
sum(rate({app="publimatik-api"} |= "ERROR" [5m])) > 1
```

### 3. **Alerte Application indisponible**
```logql
count(count_over_time({app="publimatik-api"} [5m])) == 0
```

---

## 🚨 Dépannage

### **Problème : Logs n'apparaissent pas dans Loki**

1. **Vérifier la connectivité**
```bash
curl http://localhost:3100/ready
```

2. **Vérifier les logs de l'application**
```bash
docker-compose logs publimatik-api
```

3. **Vérifier les logs Loki**
```bash
docker-compose logs publimatik-loki
```

### **Problème : Grafana ne trouve pas Loki**

1. **Vérifier la configuration du datasource**
```bash
curl -u admin:admin123 http://localhost:3000/api/datasources
```

2. **Tester la connexion depuis Grafana**
- Aller dans Configuration → Data Sources → Loki
- Cliquer sur "Test" 

### **Problème : Performance dégradée**

1. **Ajuster les paramètres de batch**
```csharp
.WriteTo.GrafanaLoki(
    // ...
    batchPostingLimit: 500,  // Réduire si trop de logs
    period: TimeSpan.FromSeconds(5)  // Augmenter pour moins de fréquence
)
```

2. **Filtrer les logs moins importants**
```csharp
.MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
```

---

## 🎉 Résultat

Avec cette configuration, vous obtenez :

✅ **Logs centralisés** : Tous les logs de l'application dans Loki  
✅ **Recherche avancée** : LogQL pour requêtes complexes  
✅ **Visualisation** : Dashboards Grafana en temps réel  
✅ **Alertes** : Notifications automatiques sur erreurs  
✅ **Performance** : Logs asynchrones sans impact sur l'API  
✅ **Multi-environnement** : Configuration adaptée par environnement  

Votre application .NET Core est maintenant parfaitement intégrée à la stack observabilité Loki/Grafana ! 🚀
