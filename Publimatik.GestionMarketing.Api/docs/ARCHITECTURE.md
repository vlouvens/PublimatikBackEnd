# ??? Architecture Publimatik API v2.0 - Enhanced Edition

## ?? Table des Matiéres

1. [?? Vue d'Ensemble](#-vue-densemble)
2. [??? Clean Architecture](#?-clean-architecture)
3. [?? Structure des Namespaces](#-structure-des-namespaces)
4. [?? Injection de Dépendances](#-injection-de-dépendances)
5. [??? Middlewares](#?-middlewares)
6. [?? Monitoring & Observabilité](#-monitoring--observabilité)
7. [?? Déploiement](#-déploiement)

---

## ?? Vue d'Ensemble

L'architecture Publimatik API v2.0 suit les principes de **Clean Architecture** avec une approche Domain-Driven Design (DDD), garantissant une séparation claire des responsabilités et une maintenabilité optimale.

### ?? Principes Architecturaux

- **Séparation des Responsabilités** : Chaque couche a un réle défini
- **Inversion des Dépendances** : Les détails dépendent des abstractions
- **Testabilité** : Architecture facilement testable avec mocking
- **évolutivité** : Ajout de fonctionnalités sans impact sur l'existant
- **Performance** : Optimisations é tous les niveaux

---

## ??? Clean Architecture

```
???????????????????????????????????????????????????????????????
?                        ?? API LAYER                        ?
?  Controllers | Middleware | Filters | Configuration        ?
???????????????????????????????????????????????????????????????
?                   ?? APPLICATION LAYER                     ?
?     Services | DTOs | Interfaces | Use Cases              ?
???????????????????????????????????????????????????????????????
?                    ?? DOMAIN LAYER                         ?
?   Entities | Value Objects | Domain Services | Events     ?
???????????????????????????????????????????????????????????????
?                 ?? INFRASTRUCTURE LAYER                    ?
?  Repositories | External APIs | Database | File System    ?
???????????????????????????????????????????????????????????????
```

### ?? Flux de Données

1. **Requéte HTTP** ? API Layer (Controller)
2. **Validation** ? Application Layer (Service)
3. **Logique Métier** ? Domain Layer (Entity/Service)
4. **Persistance** ? Infrastructure Layer (Repository)

---

## ?? Structure des Namespaces

### ?? Nouvelle Organisation

```csharp
Publimatik.Core
??? ?? Domain                          // Entités et régles métier
?   ??? Entities/
?   ??? ValueObjects/
?   ??? Services/
?   ??? Events/
?
??? ?? Application                      // Logique applicative
?   ??? Services/
?   ??? DTOs/
?   ??? Interfaces/
?   ??? Repositories/                   // Interfaces
?   ??? UseCases/
?
??? ?? Infrastructure                   // Implémentations techniques
?   ??? Data/                          // DbContext, Migrations
?   ??? Repositories/                  // Implémentations
?   ??? Services/                      // Services externes
?   ??? Configuration/                 // Settings
?   ??? DependencyInjection/           // Configuration DI
?
??? ?? Api                             // Couche présentation
    ??? Controllers/
    ??? Middleware/
    ??? Filters/
    ??? Configuration/
```

### ?? Migration des Anciens Namespaces

| Ancien | Nouveau |
|--------|---------|
| `Publimatik.Core.Domain` | `Publimatik.Core.Domain` |
| `Publimatik.Core.Application` | `Publimatik.Core.Application` |
| `Publimatik.Core.Infrastructure` | `Publimatik.Core.Infrastructure` |
| `Publimatik.Core.Api` | `Publimatik.Core.Api` |

---

## ?? Injection de Dépendances

### ?? Configuration Centralisée

```csharp
// Program.cs - Configuration simplifiée
builder.Services
    .AddPublimatikCore(builder.Configuration)        // Services de base
    .AddPublimatikMiddlewares()                     // Middlewares
    .AddPublimatikMonitoring(builder.Configuration) // Monitoring
    .ValidateConfiguration(builder.Configuration);  // Validation
```

### ?? Services Organisés par Modules

#### ??? Module Base de Données
```csharp
private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
{
    // PostgreSQL en production, SQLite en développement
    // Configuration du pooling et retry policies
    // Health checks automatiques
}
```

#### ?? Module Cache
```csharp
private static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
{
    // Redis en production avec fallback mémoire
    // Configuration des TTL par type de données
    // Monitoring des performances du cache
}
```

#### ?? Module Authentification
```csharp
private static IServiceCollection AddAuthentication(this IServiceCollection services, IConfiguration configuration)
{
    // JWT avec refresh tokens
    // Politiques d'autorisation granulaires
    // Support 2FA pour SuperAdmin
}
```

### ??? Repositories Pattern

```csharp
// Generic Repository avec méthodes communes
public interface IGenericRepository<T> where T : class
{
    Task<T> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<T> AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
    IQueryable<T> Query(); // Pour requétes complexes
}

// Repositories spécialisés
public interface IAuditLogRepository : IGenericRepository<AuditLog>
{
    Task<IEnumerable<AuditLog>> GetAuditLogsAsync(...);
    Task<Dictionary<string, int>> GetActionStatisticsAsync(...);
    Task<IEnumerable<AuditLog>> GetRecentCriticalActionsAsync(...);
}
```

---

## ??? Middlewares

### ?? Pipeline de Middlewares

```csharp
app.UseMiddleware<RequestLoggingMiddleware>();      // ?? Logging des requétes
app.UseMiddleware<ExceptionHandlingMiddleware>();   // ?? Gestion d'exceptions
app.UseMiddleware<PerformanceLoggingMiddleware>();  // ?? Mesure des performances
app.UseMiddleware<FeatureAccessMiddleware>();       // ?? Contréle d'accés aux fonctionnalités
```

### ?? Middlewares Avancés

#### ?? Gestion d'Exceptions
```csharp
public class ExceptionHandlingMiddleware
{
    // Logging structuré avec TraceId
    // Réponses JSON standardisées
    // Masquage des détails en production
    // Alerting automatique sur errUSs critiques
}
```

#### ?? Logging des Performances
```csharp
public class PerformanceLoggingMiddleware
{
    // Mesure du temps de réponse
    // Alertes sur requétes lentes (>1s)
    // Headers de performance dans la réponse
    // Métriques Prometheus automatiques
}
```

#### ?? Logging des Requétes
```csharp
public class RequestLoggingMiddleware
{
    // Corrélation avec TraceId unique
    // Enrichissement contextuel (UserId, IP, UserAgent)
    // Masquage des données sensibles
    // Support Serilog avec structured logging
}
```

---

## ?? Monitoring & Observabilité

### ?? Métriques Prometheus

```csharp
public interface IMetricsCollector
{
    void IncrementCounter(string name, string[] labels, double value = 1);
    void RecordHistogram(string name, double value, string[] labels);
    void SetGauge(string name, double value, string[] labels);
}

// Métriques automatiques
- publimatik_requests_total
- publimatik_request_duration_seconds
- publimatik_database_connections_active
- publimatik_cache_hits_total
- publimatik_feature_usage_total
```

### ?? Health Checks Avancés

```json
{
  "status": "Healthy",
  "totalDuration": 45.2,
  "checks": [
    {
      "name": "postgresql",
      "status": "Healthy",
      "duration": 12.3,
      "data": {
        "connectionString": "Host=localhost;Database=publimatik_dev"
      }
    },
    {
      "name": "redis",
      "status": "Healthy", 
      "duration": 8.1
    }
  ],
  "timestamp": "2024-01-20T10:30:00Z",
  "version": "2.0"
}
```

### ?? Logging Structuré

```csharp
// Configuration Serilog enrichie
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "PublimatikAPI")
    .Enrich.WithProperty("Version", "2.0")
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .WriteTo.Console()
    .WriteTo.File("logs/publimatik-.txt", rollingInterval: RollingInterval.Day)
    .WriteTo.Seq("http://localhost:5341") // Si configuré
    .CreateLogger();
```

---

## ?? Déploiement

### ?? Docker Multi-Stage

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore "Publimatik.Core.Api/Publimatik.Core.Api.csproj"
RUN dotnet build -c Release -o /app/build

# Publish stage  
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Publimatik.Core.Api.dll"]
```

### ?? Configuration par Environnement

```json
{
  "Environments": {
    "Development": {
      "Database": "SQLite",
      "Cache": "Memory",
      "Logging": "Debug"
    },
    "Staging": {
      "Database": "PostgreSQL",
      "Cache": "Redis", 
      "Logging": "Information"
    },
    "Production": {
      "Database": "PostgreSQL",
      "Cache": "Redis",
      "Logging": "Warning",
      "SSL": "Required"
    }
  }
}
```

### ?? Kubernetes Ready

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: publimatik-api
spec:
  replicas: 3
  template:
    spec:
      containers:
      - name: api
        image: publimatik/api:2.0
        ports:
        - containerPort: 8080
        livenessProbe:
          httpGet:
            path: /health/live
            port: 8080
          initialDelaySeconds: 30
        readinessProbe:
          httpGet:
            path: /health/ready  
            port: 8080
          initialDelaySeconds: 5
```

---

## ?? Guide de Migration

### ?? Migration depuis v1.x

1. **Mise é jour des Namespaces**
```bash
# Script PowerShell de migration automatique
.\scripts\migrate-namespaces.ps1
```

2. **Mise é jour de Program.cs**
```csharp
// Remplacer la configuration manuelle
builder.Services.AddPublimatikCore(builder.Configuration);
```

3. **Migration des Repositories**
```csharp
// Ancien
services.AddScoped<IUserRepository, UserRepository>();

// Nouveau (automatique avec AddPublimatikCore)
// Pas de changement nécessaire
```

4. **Tests de Validation**
```bash
dotnet test --configuration Release
./scripts/test-api-complete.ps1
```

---

## ?? Avantages de la Nouvelle Architecture

### ? Maintenabilité
- **Séparation claire** des responsabilités
- **Couplage faible** entre les couches  
- **Code plus testable** avec injection de dépendances
- **Documentation automatique** avec les interfaces

### ? Performance
- **Connection pooling** optimisé
- **Cache intelligent** avec Redis
- **Lazy loading** configuré
- **Requétes optimisées** avec LINQ

### ? évolutivité  
- **Ajout facile** de nouvelles fonctionnalités
- **API versioning** intégré
- **Microservices ready** avec interfaces bien définies
- **Monitoring natif** pour identifier les goulots

### ? Sécurité
- **Authentification centralisée** JWT
- **Autorisation granulaire** par réle et fonctionnalité  
- **Audit trail** automatique
- **Headers de sécurité** configurés

---

## ?? Ressources Supplémentaires

- ?? [Clean Architecture Guide](./CLEAN_ARCHITECTURE.md)
- ?? [Configuration Guide](./CONFIGURATION.md) 
- ?? [Testing Strategy](./TESTING.md)
- ?? [Deployment Guide](./DEPLOYMENT.md)
- ?? [Monitoring Setup](./MONITORING.md)

---

**??? Architecture conéue pour la scalabilité et la maintenabilité - Publimatik API v2.0**
