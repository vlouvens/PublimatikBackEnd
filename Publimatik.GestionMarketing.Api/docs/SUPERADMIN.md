# ??? Guide SuperAdmin Publimatik

## ?? Vue d'ensemble

Le module SuperAdmin de Publimatik offre des fonctionnalités avancées d'administration pour la gestion complète de la plateforme SaaS. Il inclut une traçabilité complète des actions, une sécurité renforcée et des outils de support client.

## ?? Démarrage Rapide

### 1. Création du Premier SuperAdmin

```bash
# Linux/macOS
chmod +x scripts/create-superadmin.sh
./scripts/create-superadmin.sh admin@publimatik.com "Admin User" "SecurePassword123!"

# Windows PowerShell
.\scripts\create-superadmin.ps1 -Email "admin@publimatik.com" -Name "Admin User" -Password "SecurePassword123!"
```

### 2. Promotion Manuelle en Base

```sql
-- Connectez-vous à PostgreSQL
psql -h localhost -U publimatik -d publimatik

-- Promouvoir l'utilisatUS
UPDATE "Users" SET "Role" = 'SuperAdmin' WHERE "Email" = 'admin@publimatik.com';

-- Vérifier
SELECT "Id", "Email", "Role", "CreatedAt" FROM "Users" WHERE "Role" = 'SuperAdmin';
```

## ?? Sécurité Renforcée

### Whitelist IP
```json
{
  "SuperAdmin": {
    "WhitelistedIPs": [
      "127.0.0.1",        // localhost
      "192.168.1.100",    // IP spécifique
      "10.0.0.0/8"        // Plage réseau
    ]
  }
}
```

### Authentification 2FA (Optionnelle)
- Activation via `IsTwoFactorEnabled` dans la base utilisatUS
- Code TOTP requis pour les actions critiques
- Intégration Google Authenticator

## ?? Fonctionnalités Principales

### ?? Gestion des Comptes

#### Lister les UtilisatUSs
```http
GET /api/superadmin/users?page=1&pageSize=20&emailFilter=john&role=User

Response:
{
  "users": [
    {
      "id": "guid",
      "name": "John Doe",
      "email": "john@example.com",
      "role": "User",
      "isDeleted": false,
      "createdAt": "2024-01-01T00:00:00Z",
      "lastLoginAt": "2024-01-15T10:30:00Z",
      "subscription": {
        "plan": "Premium",
        "status": "Active"
      }
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 20
}
```

#### Suppression d'UtilisatUS
```http
DELETE /api/superadmin/users/{userId}
Content-Type: application/json

"Violation des conditions d'utilisation"
```

#### Usurpation d'Identité
```http
POST /api/superadmin/users/impersonate
{
  "userId": "user-guid",
  "reason": "Debug problème de synchronisation",
  "twoFactorCode": "123456"
}

Response:
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": { /* UserDto */ },
  "expiresAt": "2024-01-01T11:00:00Z"
}
```

### ?? Gestion des Abonnements

#### Statistiques Temps Réel
```http
GET /api/superadmin/subscriptions/stats

Response:
{
  "monthlyRecurringRevenue": 15750.00,
  "activeSubscriptions": 342,
  "trialSubscriptions": 89,
  "churnRate": 0.05,
  "newSignupsThisMonth": 45,
  "cancellationsThisMonth": 12
}
```

#### Prolongation Manuelle
```http
PUT /api/superadmin/subscriptions/{userId}/extend
{
  "newEndDate": "2024-12-31T23:59:59Z",
  "reason": "Compensation pour interruption de service"
}
```

### ?? Paramètres Système

#### Consultation des Paramètres
```http
GET /api/superadmin/settings/global

Response:
[
  {
    "key": "TrialDurationDays",
    "value": "14",
    "description": "Durée de l'essai gratuit en jours",
    "type": "Int"
  },
  {
    "key": "MaxLoginAttempts",
    "value": "5",
    "description": "Nombre maximum de tentatives de connexion",
    "type": "Int"
  }
]
```

#### Modification des Paramètres
```http
POST /api/superadmin/settings/global
{
  "settings": {
    "TrialDurationDays": "21",
    "MaxLoginAttempts": "3"
  }
}
```

### ?? Logs d'Audit

#### Consultation des Logs
```http
GET /api/superadmin/logs/audit?page=1&userId=user-guid&action=UserDeletion&fromDate=2024-01-01

Response:
{
  "auditLogs": [
    {
      "id": "log-guid",
      "userId": "admin-guid",
      "userName": "Super Admin",
      "action": "UserDeletion",
      "targetEntityType": "User",
      "targetEntityId": "user-guid",
      "details": "User soft deleted. Reason: Policy violation",
      "ipAddress": "192.168.1.100",
      "createdAt": "2024-01-15T14:30:00Z"
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 50
}
```

### ??? Outils de Support

#### Contexte UtilisatUS Complet
```http
GET /api/superadmin/support/user-context/{userId}

Response:
{
  "user": { /* SuperAdminUserDto */ },
  "subscription": { /* SubscriptionDto */ },
  "recentPosts": [ /* PostDto[] */ ],
  "recentAuditLogs": [ /* AuditLogDto[] */ ],
  "systemInfo": {
    "totalPosts": 142,
    "failedLoginAttempts": 0,
    "lastLoginIp": "192.168.1.50",
    "isTwoFactorEnabled": false,
    "isLockedOut": false
  }
}
```

#### Synchronisation Forcée
```http
POST /api/superadmin/support/force-sync
{
  "userId": "user-guid",
  "channels": ["Facebook", "LinkedIn"],
  "reason": "Problème de synchronisation signalé par le client"
}
```

## ?? Actions Auditées

Toutes les actions SuperAdmin sont automatiquement enregistrées :

| Action | Description | Détails Enregistrés |
|--------|-------------|---------------------|
| `ViewUserList` | Consultation liste utilisatUSs | Filtres appliqués, pagination |
| `UserDeletion` | Suppression d'utilisatUS | Raison, ID utilisatUS |
| `Impersonation` | Usurpation d'identité | UtilisatUS cible, raison |
| `SubscriptionExtension` | Prolongation abonnement | Anciennes/nouvelles dates |
| `GlobalSettingUpdate` | Modification paramètres | Anciennes/nouvelles valUSs |
| `ForceSync` | Synchronisation forcée | Canaux, raison |
| `ViewUserContext` | Consultation contexte utilisatUS | ID utilisatUS consulté |
| `ViewAuditLogs` | Consultation logs audit | Filtres appliqués |
| `ViewSubscriptionStats` | Consultation statistiques | Horodatage |

## ? Bonnes Pratiques

### ?? Sécurité
1. **Accès VPN uniquement** : Configurez la whitelist IP pour votre VPN
2. **Sessions courtes** : Les tokens d'usurpation expirent en 1h
3. **2FA obligatoire** : Activez l'authentification à deux factUSs
4. **Logs réguliers** : Consultez les logs d'audit quotidiennement

### ?? Documentation des Actions
1. **Raisons obligatoires** : Toujours documenter le "pourquoi"
2. **Suivi des tickets** : Référencez les tickets support
3. **Communication** : Informez les utilisatUSs des actions importantes

### ?? Actions Critiques
- **Suppression d'utilisatUS** : Vérifiez les données avant suppression
- **Modification d'abonnement** : Validez avec l'équipe billing
- **Paramètres globaux** : Testez en staging d'abord

## ?? Dépannage

### ErrUSs Courantes

#### "IP non autorisée"
```json
{
  "error": "IP non autorisée pour les opérations SuperAdmin"
}
```
**Solution** : Vérifiez la configuration `SuperAdmin:WhitelistedIPs`

#### "Code 2FA requis"
```json
{
  "error": "Code 2FA requis"
}
```
**Solution** : Incluez le `twoFactorCode` dans la requête

#### "Token expiré"
```json
{
  "error": "Token expired"
}
```
**Solution** : Reconnectez-vous et générez un nouveau token

### Support Technique

En cas de problème avec le module SuperAdmin :

1. **Logs applicatifs** : `logs/publimatik-*.txt`
2. **Base de données** : Table `AuditLogs` pour l'historique
3. **Configuration** : Vérifiez `appsettings.json`
4. **Support** : contactez l'équipe dev avec les détails de l'errUS

## ?? Évolutions Futures

- [ ] Interface graphique SuperAdmin
- [ ] Notifications en temps réel des actions critiques  
- [ ] Export des rapports d'audit
- [ ] Intégration Slack pour les alertes
- [ ] Backup automatique avant les actions critiques