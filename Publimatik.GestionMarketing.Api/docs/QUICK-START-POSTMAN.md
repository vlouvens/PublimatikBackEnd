# ?? Quick Start Guide - Publimatik API v3.1

## ? Démarrage Rapide (5 minutes)

### 1. ?? Import dans Postman

#### Télécharger les Fichiers
- **Collection** : [Publimatik-API-Complete-v3.1.json](postman/Publimatik-API-Complete-v3.1.json)
- **Environnement** : [Publimatik-API-Environment-v3.1.json](postman/Publimatik-API-Environment-v3.1.json)

#### Import Step-by-Step
1. **Ouvrir Postman**
2. **Import** ? **File** ? Sélectionner les 2 fichiers JSON
3. **Sélectionner l'environnement** "?? Publimatik API v3.1 Environment"
4. **C'est prêt !** ?

### 2. ?? Configuration Rapide

#### Variables Essentielles (dans l'environnement)
```json
{
  "api_base_url": "http://localhost:5000",          // URL de l'API
  "auto_login_email": "user@test.com",              // Email de test
  "auto_login_password": "TestPassword123!",        // Mot de passe
  "admin_email": "admin@publimatik.com",            // Admin email
  "admin_password": "SecurePassword123!"            // Admin password
}
```

#### ?? Personnalisation
Modifiez les variables selon votre environnement :
- **Production** : Changez `api_base_url` vers `https://api.publimatik.com`
- **Staging** : Utilisez votre URL de staging
- **Local** : Gardez `http://localhost:5000`

### 3. ? Test de Connexion

#### Première Requête
1. **System & Health** ? **Health Check**
2. **Cliquer "Send"**
3. **Vérifier** le statut 200 ?

#### Connexion Automatique
1. **Authentication & Users** ? **Login User**
2. **Send** ? Le token sera sauvegardé automatiquement ??
3. **Toutes les requêtes suivantes** utiliseront ce token

---

## ?? Workflow Recommandé

### ?? Scénario 1 : Test Complet API

```mermaid
graph LR
    A[Health Check] --> B[Login User]
    B --> C[Create Post]
    C --> D[Upload Media]
    D --> E[Create Social Post]
    E --> F[Analytics Dashboard]
```

**Ordre des Requêtes :**
1. ?? **System & Health** ? **Health Check**
2. ?? **Authentication & Users** ? **Login User**
3. ?? **Posts Management** ? **Create New Post**
4. ??? **Media Management** ? **Simple Upload**
5. ?? **Social Media** ? **Create Social Media Post**
6. ?? **Analytics** ? **Get Analytics Dashboard**

### ?? Scénario 2 : Test Admin

```mermaid
graph LR
    A[Login Admin] --> B[Get All Users]
    B --> C[Global Settings]
    C --> D[Audit Logs]
```

**Prérequis :** Compte admin configuré

1. ?? **Login** avec `admin_email`
2. ?? **SuperAdmin** ? **Get All Users**
3. ?? **SuperAdmin** ? **Get Global Settings**
4. ?? **SuperAdmin** ? **Get Audit Logs**

### ?? Scénario 3 : Test Stripe

```mermaid
graph LR
    A[Get Plans] --> B[Create Subscription]
    B --> C[Get Status]
    C --> D[Change Plan]
```

1. ?? **Subscription** ? **Get Available Plans**
2. ?? **Subscription** ? **Create Subscription**
3. ?? **Subscription** ? **Get Subscription Status**
4. ?? **Subscription** ? **Change Plan**

---

## ?? URLs et Endpoints Clés

### ?? URLs Principales

| Service | URL | Description |
|---------|-----|-------------|
| **API** | `http://localhost:5000` | API principale |
| **Swagger** | `http://localhost:5000/swagger` | Documentation interactive |
| **Health** | `http://localhost:5000/health` | Status de l'API |
| **Metrics** | `http://localhost:5000/metrics` | Métriques Prometheus |

### ?? Endpoints Essentiels

| Catégorie | Endpoint | Méthode | Description |
|-----------|----------|---------|-------------|
| **Auth** | `/api/auth/login` | POST | Connexion utilisateur |
| **Auth** | `/api/auth/register` | POST | Création compte |
| **Posts** | `/api/posts` | GET/POST | Gestion posts |
| **Social** | `/api/socialmedia/posts` | POST | Publication sociale |
| **Media** | `/api/media/upload/simple` | POST | Upload fichier |
| **Subscription** | `/api/subscriptions/status` | GET | Statut abonnement |
| **Analytics** | `/api/analytics/dashboard` | GET | Dashboard metrics |

---

## ?? Sécurité et Authentification

### ?? Flow JWT Automatique

La collection gère automatiquement :

```javascript
// Auto-login si token expiré
if (!token || isExpired(token)) {
    // Connexion automatique avec les credentials de l'environnement
    await autoLogin();
}

// Ajout automatique du Bearer token
Authorization: Bearer {{jwt_token}}
```

### ??? Fonctionnalités Sécurisées

- ? **Auto-refresh** des tokens expirés
- ? **Gestion automatique** des erreurs 401/403
- ? **Logging sécurisé** des requêtes
- ? **Détection d'anomalies** côté client
- ? **Headers de sécurité** configurés

### ?? Variables Sensibles

Les variables marquées comme `secret` sont automatiquement masquées :
- `admin_password` ??
- `auto_login_password` ??
- `jwt_token` ??
- `refresh_token` ??
- `facebook_test_token` ??

---

## ?? Monitoring et Debug

### ?? Mode Debug

Activé automatiquement avec `debug_mode: true`

**Logs disponibles :**
- ?? Données de requête
- ?? Réponses complètes
- ?? Temps de réponse
- ?? Erreurs détaillées

### ?? Métriques de Performance

```javascript
// Exemple de monitoring automatique
console.log('?? API Call: POST /api/posts');
console.log('?? Request Data:', postData);
console.log('?? Response:', response);
console.log('?? Duration: 150ms');

if (duration > 2000) {
    console.warn('?? Requête lente détectée');
}
```

---

## ??? Personnalisation Avancée

### ?? Customiser la Collection

#### Ajouter des Tests Automatiques

```javascript
// Dans l'onglet "Tests" d'une requête
pm.test("Status code is 200", function () {
    pm.response.to.have.status(200);
});

pm.test("Response has user data", function () {
    const jsonData = pm.response.json();
    pm.expect(jsonData).to.have.property('user');
    pm.expect(jsonData.user).to.have.property('email');
});

// Sauvegarder des données pour les requêtes suivantes
if (pm.response.code === 200) {
    const responseJson = pm.response.json();
    pm.environment.set('created_post_id', responseJson.id);
}
```

#### Scripts Pré-Requête

```javascript
// Dans l'onglet "Pre-request Script"
// Générer des données dynamiques
pm.environment.set('random_email', 
    'user-' + Date.now() + '@test.com'
);

pm.environment.set('current_timestamp', 
    new Date().toISOString()
);

// Validation avant envoi
const email = pm.environment.get('auto_login_email');
if (!email || !email.includes('@')) {
    throw new Error('Email invalide configuré');
}
```

### ?? Variables Dynamiques

```javascript
// Variables calculées automatiquement
{
  "scheduled_date": "{{$isoTimestamp}}", // Date actuelle ISO
  "random_name": "User {{$randomInt}}",  // Nom aléatoire
  "test_email": "test{{$timestamp}}@example.com" // Email unique
}
```

---

## ? Résolution des Problèmes

### ?? Erreurs Fréquentes

#### 1. **Erreur 401 - Non autorisé**
```bash
? "Unauthorized - Invalid token"
```

**Solutions :**
- ? Exécuter **Authentication & Users** ? **Login User**
- ? Vérifier que l'environnement est sélectionné
- ? Vérifier `auto_login_email` et `auto_login_password`

#### 2. **Erreur de Connexion**
```bash
? "Could not get any response"
```

**Solutions :**
- ? Vérifier que l'API est démarrée (`http://localhost:5000`)
- ? Tester **System & Health** ? **Health Check** d'abord
- ? Vérifier `api_base_url` dans l'environnement

#### 3. **Erreur 403 - Forbidden**
```bash
? "Access denied - Insufficient permissions"
```

**Solutions :**
- ? Vérifier le rôle de l'utilisateur connecté
- ? Utiliser un compte admin pour les endpoints **SuperAdmin**
- ? Vérifier le plan d'abonnement pour les fonctionnalités premium

#### 4. **Erreur 429 - Rate Limit**
```bash
? "Too Many Requests - Rate limit exceeded"
```

**Solutions :**
- ? Attendre quelques secondes entre les requêtes
- ? Réduire la fréquence des tests automatiques
- ? Vérifier `rate_limit_per_minute` dans l'environnement

### ?? Diagnostic Rapide

#### Test de Connectivité
```bash
curl -X GET "http://localhost:5000/health" \
  -H "Accept: application/json"
```

**Réponse attendue :**
```json
{
  "status": "Healthy",
  "timestamp": "2024-12-05T10:00:00Z",
  "checks": [...]
}
```

#### Vérification Token JWT
```javascript
// Dans Postman Console (F12)
console.log('Token:', pm.environment.get('jwt_token'));
console.log('Expires:', pm.environment.get('token_expires_at'));
console.log('User ID:', pm.environment.get('current_user_id'));
```

---

## ?? Support

### ?? Aide Rapide

- **Documentation complète** : [FRONTEND-DEVELOPER-GUIDE.md](docs/FRONTEND-DEVELOPER-GUIDE.md)
- **Sécurité** : [SECURITY-GUIDE.md](docs/SECURITY-GUIDE.md)
- **Swagger Live** : `http://localhost:5000/swagger`

### ?? Contact

- **Support technique** : support@publimatik.com
- **Bug reports** : https://github.com/publimatik/api/issues
- **Sécurité** : security@publimatik.com

### ?? Ressources Utiles

- **Postman Documentation** : https://learning.postman.com/
- **JWT Debugger** : https://jwt.io/
- **Stripe Testing** : https://stripe.com/docs/testing
- **HTTP Status Codes** : https://httpstatuses.com/

---

## ? Checklist de Démarrage

- [ ] ? **Postman installé** et mis à jour
- [ ] ?? **Collection importée** (Publimatik-API-Complete-v3.1.json)
- [ ] ?? **Environnement importé** (Publimatik-API-Environment-v3.1.json)
- [ ] ?? **Variables configurées** (URLs, credentials)
- [ ] ????? **API démarrée** (localhost:5000)
- [ ] ?? **Health Check** réussi
- [ ] ?? **Login automatique** testé
- [ ] ?? **Première requête** de création réussie
- [ ] ?? **Workflow complet** testé

---

**?? Félicitations ! Vous êtes prêt à utiliser l'API Publimatik !**

*Temps total de setup : ~5 minutes* ??