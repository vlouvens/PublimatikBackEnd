# ??? Guide d'Utilisation des Endpoints SuperAdmin

## ?? Table des Matières
1. [Prérequis](#-prérequis)
2. [Authentification](#-authentification)
3. [Gestion des UtilisatUSs](#-gestion-des-utilisatUSs)
4. [Gestion des Abonnements](#-gestion-des-abonnements)
5. [Paramètres Système](#?-paramètres-système)
6. [Audit et Logs](#-audit-et-logs)
7. [Outils de Support](#?-outils-de-support)
8. [Exemples avec cURL](#-exemples-avec-curl)
9. [Postman Collection](#-postman-collection)
10. [Codes d'ErrUS](#-codes-derrUS)

## ?? Prérequis

### 1. Configuration Minimale
- API Publimatik démarrée sur `http://localhost:5000`
- Compte utilisatUS avec rôle `SuperAdmin`
- Token JWT valide

### 2. Variables d'Environnement
```bash
export API_BASE_URL="http://localhost:5000"
export ADMIN_EMAIL="admin@publimatik.com"
export ADMIN_PASSWORD="SecurePassword123!"
```

### 3. Headers Requis
```http
Content-Type: application/json
Authorization: Bearer YOUR_JWT_TOKEN
```

## ?? Authentification

### Étape 1 : Connexion et Récupération du Token
```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "admin@publimatik.com",
  "password": "SecurePassword123!"
}
```

**Réponse :**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "ZGY4NjA3NzgtNjlmYy00YjY5LWJh...",
  "expiresAt": "2024-01-01T13:00:00Z",
  "user": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "Super Admin",
    "email": "admin@publimatik.com",
    "createdAt": "2024-01-01T12:00:00Z"
  }
}
```

### Étape 2 : Utilisation du Token
```bash
# Stockage du token pour usage ultériUS
export JWT_TOKEN="eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

## ?? Gestion des UtilisatUSs

### ?? Lister Tous les UtilisatUSs

```http
GET /api/superadmin/users?page=1&pageSize=20&emailFilter=john&role=User
Authorization: Bearer YOUR_JWT_TOKEN
```

**Paramètres de requête :**
- `page` : Numéro de page (défaut: 1)
- `pageSize` : Éléments par page (défaut: 20)
- `emailFilter` : Filtrer par email (optionnel)
- `fromDate` : Date de début (format ISO 8601)
- `toDate` : Date de fin (format ISO 8601) 
- `role` : Filtrer par rôle (`User`, `Admin`, `SuperAdmin`)

**Exemple de réponse :**
```json
{
  "users": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "name": "John Doe",
      "email": "john@example.com",
      "role": "User",
      "isDeleted": false,
      "createdAt": "2024-01-01T10:00:00Z",
      "lastLoginAt": "2024-01-15T14:30:00Z",
      "subscription": {
        "id": "sub-123",
        "plan": "Premium",
        "status": "Active",
        "startDate": "2024-01-01T00:00:00Z",
        "endDate": "2024-02-01T00:00:00Z",
        "amount": 49.00,
        "currency": "US"
      }
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 20
}
```

### ??? Supprimer un UtilisatUS (Soft Delete)

```http
DELETE /api/superadmin/users/3fa85f64-5717-4562-b3fc-2c963f66afa6
Content-Type: application/json
Authorization: Bearer YOUR_JWT_TOKEN

"Violation des conditions d'utilisation - Spam détecté"
```

**?? Important :** La raison de suppression est obligatoire et sera enregistrée dans les logs d'audit.

### ?? Usurpation d'Identité (Debug)

```http
POST /api/superadmin/users/impersonate
Content-Type: application/json
Authorization: Bearer YOUR_JWT_TOKEN

{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "reason": "Debug problème de synchronisation des posts",
  "twoFactorCode": "123456"
}
```

**Réponse :**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "John Doe",
    "email": "john@example.com",
    "role": "User"
  },
  "expiresAt": "2024-01-01T15:00:00Z"
}
```

**? Note :** Le token d'usurpation expire automatiquement en 1 hUSe.

## ?? Gestion des Abonnements

### ?? Statistiques Business en Temps Réel

```http
GET /api/superadmin/subscriptions/stats
Authorization: Bearer YOUR_JWT_TOKEN
```

**Réponse :**
```json
{
  "monthlyRecurringRevenue": 15750.00,
  "activeSubscriptions": 342,
  "trialSubscriptions": 89,
  "churnRate": 0.05,
  "newSignupsThisMonth": 45,
  "cancellationsThisMonth": 12
}
```

### ?? Prolonger un Abonnement Manuellement

```http
PUT /api/superadmin/subscriptions/3fa85f64-5717-4562-b3fc-2c963f66afa6/extend
Content-Type: application/json
Authorization: Bearer YOUR_JWT_TOKEN

{
  "newEndDate": "2024-12-31T23:59:59Z",
  "reason": "Compensation pour interruption de service du 15-20 janvier"
}
```

## ?? Paramètres Système

### ?? Consulter les Paramètres Globaux

```http
GET /api/superadmin/settings/global
Authorization: Bearer YOUR_JWT_TOKEN
```

**Réponse :**
```json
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
  },
  {
    "key": "EnableTwoFactorAuth",
    "value": "false",
    "description": "Active l'authentification à deux factUSs",
    "type": "Bool"
  }
]
```

### ?? Modifier les Paramètres Système

```http
POST /api/superadmin/settings/global
Content-Type: application/json
Authorization: Bearer YOUR_JWT_TOKEN

{
  "settings": {
    "TrialDurationDays": "21",
    "MaxLoginAttempts": "3",
    "EnableTwoFactorAuth": "true"
  }
}
```

**?? Attention :** Les modifications des paramètres globaux affectent tous les utilisatUSs.

## ?? Audit et Logs

### ?? Consulter les Logs d'Audit

```http
GET /api/superadmin/logs/audit?page=1&pageSize=50&userId=3fa85f64-5717-4562-b3fc-2c963f66afa6&action=UserDeletion&fromDate=2024-01-01T00:00:00Z
Authorization: Bearer YOUR_JWT_TOKEN
```

**Paramètres disponibles :**
- `page`, `pageSize` : Pagination
- `userId` : Filtrer par utilisatUS
- `action` : Filtrer par type d'action
- `fromDate`, `toDate` : Filtrer par période

**Réponse :**
```json
{
  "auditLogs": [
    {
      "id": "audit-123",
      "userId": "admin-456",
      "userName": "Super Admin",
      "action": "UserDeletion",
      "targetEntityType": "User",
      "targetEntityId": "user-789",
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

## ??? Outils de Support

### ?? Forcer la Synchronisation d'un UtilisatUS

```http
POST /api/superadmin/support/force-sync
Content-Type: application/json
Authorization: Bearer YOUR_JWT_TOKEN

{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "channels": ["Facebook", "LinkedIn", "Twitter"],
  "reason": "Client signale des posts manquants sur Facebook"
}
```

### ?? Contexte Complet d'un UtilisatUS (Debug)

```http
GET /api/superadmin/support/user-context/3fa85f64-5717-4562-b3fc-2c963f66afa6
Authorization: Bearer YOUR_JWT_TOKEN
```

**Réponse complète :**
```json
{
  "user": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "John Doe",
    "email": "john@example.com",
    "role": "User",
    "isDeleted": false,
    "createdAt": "2024-01-01T10:00:00Z",
    "lastLoginAt": "2024-01-15T14:30:00Z"
  },
  "subscription": {
    "plan": "Premium",
    "status": "Active",
    "endDate": "2024-02-01T00:00:00Z"
  },
  "recentPosts": [
    {
      "id": "post-123",
      "title": "Mon nouveau post",
      "channel": "Facebook",
      "status": "Published",
      "createdAt": "2024-01-15T10:00:00Z"
    }
  ],
  "recentAuditLogs": [
    {
      "action": "PostCreated",
      "createdAt": "2024-01-15T10:00:00Z",
      "ipAddress": "192.168.1.50"
    }
  ],
  "systemInfo": {
    "totalPosts": 142,
    "failedLoginAttempts": 0,
    "lastLoginIp": "192.168.1.50",
    "isTwoFactorEnabled": false,
    "isLockedOut": false
  }
}
```

## ?? Exemples avec cURL

### Script de Connexion et Test Complet

```bash
#!/bin/bash

# Configuration
API_URL="http://localhost:5000"
ADMIN_EMAIL="admin@publimatik.com"
ADMIN_PASSWORD="SecurePassword123!"

echo "?? Connexion SuperAdmin..."

# 1. Connexion et récupération du token
LOGIN_RESPONSE=$(curl -s -X POST "${API_URL}/api/auth/login" \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"${ADMIN_EMAIL}\",\"password\":\"${ADMIN_PASSWORD}\"}")

TOKEN=$(echo $LOGIN_RESPONSE | jq -r '.accessToken')

if [ "$TOKEN" = "null" ] || [ -z "$TOKEN" ]; then
    echo "? Échec de la connexion"
    echo $LOGIN_RESPONSE
    exit 1
fi

echo "? Connexion réussie"
echo "Token: ${TOKEN:0:50}..."

# 2. Lister les utilisatUSs
echo "?? Récupération de la liste des utilisatUSs..."
curl -s -X GET "${API_URL}/api/superadmin/users?page=1&pageSize=5" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" | jq

# 3. Statistiques des abonnements
echo "?? Récupération des statistiques..."
curl -s -X GET "${API_URL}/api/superadmin/subscriptions/stats" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" | jq

# 4. Paramètres globaux
echo "?? Paramètres système..."
curl -s -X GET "${API_URL}/api/superadmin/settings/global" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" | jq

# 5. Logs d'audit (dernières 10 entrées)
echo "?? Derniers logs d'audit..."
curl -s -X GET "${API_URL}/api/superadmin/logs/audit?pageSize=10" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" | jq

echo "? Tests terminés avec succès"
```

### Test d'Usurpation d'Identité

```bash
# Remplacer USER_ID par un ID utilisatUS réel
USER_ID="3fa85f64-5717-4562-b3fc-2c963f66afa6"

echo "?? Test d'usurpation d'identité..."
curl -X POST "${API_URL}/api/superadmin/users/impersonate" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{
    \"userId\": \"${USER_ID}\",
    \"reason\": \"Test de fonctionnalité pour debugging\",
    \"twoFactorCode\": \"\"
  }" | jq

# Le token retourné peut être utilisé pour agir comme l'utilisatUS
```

## ?? Postman Collection

### Variables d'Environnement Postman
```json
{
  "api_base_url": "http://localhost:5000",
  "admin_email": "admin@publimatik.com",
  "admin_password": "SecurePassword123!",
  "jwt_token": "{{jwt_token}}"
}
```

### Pre-request Script (Connexion Automatique)
```javascript
// Script à ajouter dans la collection Postman
pm.sendRequest({
    url: pm.environment.get("api_base_url") + "/api/auth/login",
    method: 'POST',
    header: {
        'Content-Type': 'application/json'
    },
    body: {
        mode: 'raw',
        raw: JSON.stringify({
            email: pm.environment.get("admin_email"),
            password: pm.environment.get("admin_password")
        })
    }
}, function (err, res) {
    if (err) {
        console.log(err);
    } else {
        const responseJson = res.json();
        pm.environment.set("jwt_token", responseJson.accessToken);
        console.log("Token JWT mis à jour: " + responseJson.accessToken.substring(0, 50) + "...");
    }
});
```

## ? Codes d'ErrUS

### ErrUSs d'Authentification
| Code | Message | Description |
|------|---------|-------------|
| 401 | `Unauthorized` | Token JWT manquant ou invalide |
| 403 | `Forbidden` | Rôle SuperAdmin requis |
| 403 | `IP non autorisée pour les opérations SuperAdmin` | IP pas dans la whitelist |

### ErrUSs de Validation
| Code | Message | Description |
|------|---------|-------------|
| 400 | `Raison de suppression requise` | Champ reason manquant pour suppression |
| 400 | `Raison d'usurpation requise` | Champ reason manquant pour impersonation |
| 400 | `Code 2FA requis` | 2FA activé mais code non fourni |

### ErrUSs Fonctionnelles
| Code | Message | Description |
|------|---------|-------------|
| 404 | `UtilisatUS introuvable` | ID utilisatUS invalide |
| 404 | `Abonnement introuvable` | Aucun abonnement pour cet utilisatUS |
| 500 | `ErrUS interne du servUS` | ErrUS système inattendue |

## ?? Bonnes Pratiques de Sécurité

### 1. Gestion des Tokens
- ? Les tokens d'usurpation expirent en 1h
- ?? Renouvelez régulièrement votre token d'authentification
- ?? Ne stockez jamais les tokens en clair dans vos scripts

### 2. Audit et Traçabilité
- ?? Documentez toujours la raison de vos actions
- ?? Consultez régulièrement les logs d'audit
- ?? Surveillez les statistiques avant les modifications importantes

### 3. Configuration IP
```json
{
  "SuperAdmin": {
    "WhitelistedIPs": [
      "YOUR_VPN_IP/32",
      "192.168.1.0/24",
      "10.0.0.0/8"
    ]
  }
}
```

### 4. Actions Critiques
- ?? **Suppression d'utilisatUS** : Vérifiez les données avant suppression
- ?? **Modification d'abonnement** : Coordonnez avec l'équipe billing
- ?? **Paramètres globaux** : Testez d'abord en environnement de dev

## ?? Support

En cas de problème avec les endpoints SuperAdmin :

1. **Logs applicatifs** : Consultez `logs/publimatik-*.txt`
2. **Documentation complète** : `docs/SUPERADMIN.md`
3. **Base de données** : Table `AuditLogs` pour l'historique complet
4. **Support technique** : Contactez l'équipe avec les détails de l'errUS

---

**? Conseil :** Utilisez ce guide avec la documentation Swagger disponible sur `http://localhost:5000` pour une expérience optimale.