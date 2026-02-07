# ?? Publimatik API v3.1 - Documentation Développeur Frontend

![Publimatik API](https://img.shields.io/badge/API-v3.1.0-blue?style=for-the-badge&logo=api)
![Postman](https://img.shields.io/badge/Postman-Collection-orange?style=for-the-badge&logo=postman)
![Security](https://img.shields.io/badge/Security-JWT%20%2B%20Stripe-green?style=for-the-badge&logo=security)
![TypeScript](https://img.shields.io/badge/TypeScript-Ready-blue?style=for-the-badge&logo=typescript)

## ?? Vue d'Ensemble

Cette documentation complète fournit tout ce dont vous avez besoin pour intégrer l'API Publimatik dans votre application frontend. L'API v3.1 offre une plateforme complète de marketing SaaS avec intégration Stripe, système multilingue, et fonctionnalités avancées.

### ?? Nouveautés v3.1

- ?? **Intégration Stripe complète** avec gestion des abonnements
- ?? **Changement de plans dynamique** avec proration
- ?? **Notifications email automatiques**
- ?? **Support des codes promo**
- ?? **Système multilangue** (FR, EN, ES, DE)
- ?? **Blog multilingue avec SEO**
- ?? **Système de contact avancé**
- ?? **Sécurité renforcée** avec JWT et rate limiting

---

## ?? Démarrage Rapide (5 minutes)

### 1. ?? Import Postman

**Téléchargements :**
- ?? **Collection** : [`Publimatik-API-Complete-v3.1.json`](postman/Publimatik-API-Complete-v3.1.json)
- ?? **Environnement** : [`Publimatik-API-Environment-v3.1.json`](postman/Publimatik-API-Environment-v3.1.json)

**Import en 3 clics :**
1. Ouvrir Postman ? **Import**
2. Glisser-déposer les 2 fichiers JSON
3. Sélectionner l'environnement "?? Publimatik API v3.1"

### 2. ? Premier Test

```bash
# Test de connectivité
GET http://localhost:5000/health

# Connexion automatique
POST http://localhost:5000/api/auth/login
```

**?? Guide détaillé** : [QUICK-START-POSTMAN.md](docs/QUICK-START-POSTMAN.md)

---

## ?? Documentation Complète

### ?? Pour les Développeurs Frontend

| Document | Description | Audience |
|----------|-------------|----------|
| **[Frontend Developer Guide](docs/FRONTEND-DEVELOPER-GUIDE.md)** ?? | Guide complet d'intégration | Développeurs Frontend |
| **[Security Guide](docs/SECURITY-GUIDE.md)** ?? | Bonnes pratiques sécurité | Équipes Sécurité |
| **[Quick Start Postman](docs/QUICK-START-POSTMAN.md)** ? | Démarrage rapide | Tous |

### ?? Ressources API

- **Swagger Documentation** : `http://localhost:5000/swagger`
- **Health Check** : `http://localhost:5000/health`
- **API Info** : `http://localhost:5000/`

---

## ?? Authentification & Sécurité

### ?? Flow JWT

```javascript
// Auto-authentification avec refresh automatique
const api = axios.create({
  baseURL: 'http://localhost:5000',
  timeout: 10000
});

// Intercepteur automatique pour JWT
api.interceptors.request.use(config => {
  const token = localStorage.getItem('jwt_token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});
```

### ??? Niveaux de Sécurité

| Niveau | Protection | Implémentation |
|--------|------------|----------------|
| **Réseau** | HTTPS, WAF, Rate Limiting | ? Configuré |
| **Auth** | JWT, Refresh Tokens, MFA | ? Intégré |
| **Autorisation** | RBAC, Feature Flags | ? Actif |
| **Données** | Validation, Sanitisation | ? Appliqué |

---

## ?? Endpoints par Catégorie

### ?? Authentication & Users
```http
POST /api/auth/register     # Création compte
POST /api/auth/login        # Connexion
POST /api/auth/refresh      # Refresh token
GET  /api/users/me          # Profil utilisateur
PUT  /api/users/update      # Mise à jour profil
```

### ?? Posts Management
```http
GET    /api/posts              # Liste des posts
POST   /api/posts              # Créer un post
PUT    /api/posts/{id}         # Modifier un post
DELETE /api/posts/{id}         # Supprimer un post
GET    /api/posts/search       # Recherche avancée
```

### ?? Social Media
```http
GET  /api/socialmedia/platforms        # Plateformes supportées
GET  /api/socialmedia/accounts         # Comptes connectés
POST /api/socialmedia/accounts/connect # Connecter compte
POST /api/socialmedia/posts            # Créer post social
POST /api/socialmedia/posts/{id}/publish # Publier maintenant
```

### ??? Media Management
```http
POST /api/media/upload/simple    # Upload simple (< 10MB)
POST /api/media/upload/initiate  # Initier gros upload
POST /api/media/upload/chunk     # Upload par chunks
POST /api/media/upload/complete  # Finaliser upload
GET  /api/media/status/{id}      # Statut upload
```

### ?? Subscription Management (Stripe)
```http
GET  /api/subscriptions/status        # Statut abonnement
GET  /api/subscriptions/plans         # Plans disponibles
POST /api/subscriptions/create        # Créer abonnement
PUT  /api/subscriptions/change-plan   # Changer de plan
POST /api/subscriptions/cancel        # Annuler abonnement
GET  /api/subscriptions/can-use/{feature} # Vérifier accès
```

### ?? Analytics & Reports
```http
GET /api/analytics/dashboard           # Dashboard principal
GET /api/analytics/posts/performance   # Performance posts
GET /api/analytics/engagement          # Métriques engagement
GET /api/analytics/conversions         # Taux de conversion
```

### ?? Multilingual System
```http
GET /api/multilingual/languages        # Langues supportées
GET /api/multilingual/i18n             # Traductions
GET /api/multilingual/articles         # Articles blog
```

### ?? SuperAdmin (Admin uniquement)
```http
GET  /api/superadmin/dashboard/stats   # Stats système
GET  /api/superadmin/users             # Gestion utilisateurs
GET  /api/superadmin/settings/global   # Paramètres globaux
GET  /api/superadmin/logs/audit        # Logs d'audit
```

---

## ?? Intégration Stripe

### ?? Paiements Sécurisés

```javascript
// Création d'abonnement sécurisé
const subscriptionData = {
  planId: 'price_pro_monthly',
  paymentMethodId: 'pm_card_visa',
  billingInterval: 'month',
  startTrial: true,
  trialDays: 14,
  promoCode: 'WELCOME2024'
};

const subscription = await api.post('/api/subscriptions/create', subscriptionData);
```

### ?? Plans Disponibles

| Plan | Prix | Fonctionnalités | Limits |
|------|------|----------------|--------|
| **Free** | €0/mois | Posts basiques, 1 réseau social | 5 posts/mois |
| **Pro** | €29/mois | Posts illimités, multi-réseaux, IA | 200 posts/mois |
| **Enterprise** | €99/mois | Toutes fonctionnalités, support priority | Illimité |

---

## ?? Support Multilingue

### ?? Langues Supportées

- ???? **Français** (fr) - Langue par défaut
- ???? **Anglais** (en)
- ???? **Espagnol** (es)
- ???? **Allemand** (de)

### ?? Utilisation

```javascript
// Récupération des traductions
const translations = await api.get('/api/multilingual/i18n', {
  params: { locale: 'fr', namespace: 'common' }
});

// Articles multilingues
const articles = await api.get('/api/multilingual/articles', {
  params: { locale: 'fr', category: 'marketing' }
});
```

---

## ?? Exemples d'Intégration

### ? Configuration API (JavaScript)

```javascript
// Configuration sécurisée
import axios from 'axios';

const api = axios.create({
  baseURL: process.env.REACT_APP_API_URL || 'http://localhost:5000',
  timeout: 10000,
  headers: {
    'Content-Type': 'application/json',
    'Accept': 'application/json'
  }
});

// Gestion automatique JWT
api.interceptors.request.use(config => {
  const token = localStorage.getItem('jwt_token');
  if (token && !isTokenExpired(token)) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// Gestion des erreurs
api.interceptors.response.use(
  response => response,
  async error => {
    if (error.response?.status === 401) {
      await refreshTokenOrRedirect();
    }
    return Promise.reject(error);
  }
);
```

### ?? Création de Post

```javascript
const createPost = async (postData) => {
  try {
    // Création du post
    const response = await api.post('/api/posts', {
      title: postData.title,
      content: postData.content,
      scheduledDate: postData.scheduledDate,
      tags: postData.tags,
      status: 'Scheduled'
    });
    
    console.log('? Post créé:', response.data);
    return response.data;
  } catch (error) {
    console.error('? Erreur création post:', error);
    throw error;
  }
};
```

### ?? Publication Sociale

```javascript
const publishToSocial = async (postData) => {
  try {
    const socialPost = await api.post('/api/socialmedia/posts', {
      content: postData.content,
      scheduledDate: postData.scheduledDate,
      targetPlatforms: ['Facebook', 'LinkedIn', 'Twitter'],
      mediaUrls: [postData.imageUrl],
      hashtags: postData.hashtags,
      publishImmediately: false
    });
    
    console.log('?? Post social créé:', socialPost.data);
    return socialPost.data;
  } catch (error) {
    console.error('? Erreur publication sociale:', error);
    throw error;
  }
};
```

### ??? Upload de Média

```javascript
const uploadMedia = async (file, onProgress) => {
  try {
    // Upload simple pour fichiers < 10MB
    if (file.size < 10 * 1024 * 1024) {
      const formData = new FormData();
      formData.append('File', file);
      formData.append('Description', 'Image pour post');
      
      const response = await api.post('/api/media/upload/simple', formData, {
        headers: { 'Content-Type': 'multipart/form-data' }
      });
      
      return response.data;
    }
    
    // Upload par chunks pour gros fichiers
    return await uploadLargeFile(file, onProgress);
  } catch (error) {
    console.error('? Erreur upload:', error);
    throw error;
  }
};
```

---

## ?? Tests et Debug

### ?? Tests Automatisés (Postman)

```javascript
// Test automatique dans Postman
pm.test("Status code is 200", function () {
    pm.response.to.have.status(200);
});

pm.test("Response has correct structure", function () {
    const jsonData = pm.response.json();
    pm.expect(jsonData).to.have.property('success', true);
    pm.expect(jsonData).to.have.property('data');
});

// Sauvegarde automatique des variables
if (pm.response.code === 200) {
    const data = pm.response.json();
    pm.environment.set('post_id', data.id);
    console.log('? Post ID sauvegardé:', data.id);
}
```

### ?? Debug Mode

```javascript
// Activation du mode debug
const debugApi = axios.create({
  baseURL: 'http://localhost:5000',
  transformRequest: [(data, headers) => {
    console.log('?? Request:', { data, headers });
    return JSON.stringify(data);
  }],
  transformResponse: [(data) => {
    console.log('?? Response:', data);
    return JSON.parse(data);
  }]
});
```

---

## ?? Monitoring et Performance

### ?? Métriques Clés

| Métrique | Endpoint | Description |
|----------|----------|-------------|
| **Health** | `/health` | Statut général API |
| **Metrics** | `/metrics` | Métriques Prometheus |
| **Stripe** | `/metrics/stripe` | Métriques spécifiques Stripe |

### ?? Alertes Automatiques

```javascript
// Détection d'anomalies côté client
const monitorPerformance = (response, startTime) => {
  const duration = Date.now() - startTime;
  
  if (duration > 2000) {
    console.warn('?? Requête lente détectée:', {
      endpoint: response.config.url,
      duration: duration + 'ms'
    });
  }
  
  if (response.status >= 400) {
    console.error('?? Erreur API:', {
      status: response.status,
      endpoint: response.config.url,
      error: response.data
    });
  }
};
```

---

## ??? Outils de Développement

### ?? Documentation Interactive

- **Swagger UI** : `http://localhost:5000/swagger`
- **API Explorer** : Interface complète avec tous les endpoints
- **Modèles de données** : Schémas détaillés
- **Exemples de requêtes** : Codes d'exemple générés

### ?? Utilitaires

- **JWT Debugger** : https://jwt.io/
- **Postman Collection Runner** : Tests automatisés
- **Newman CLI** : `npm install -g newman`
- **API Monitoring** : Outils de surveillance intégrés

---

## ? Support et Ressources

### ?? Contact Support

- **?? Support Technique** : support@publimatik.com
- **?? Sécurité** : security@publimatik.com
- **?? Documentation** : https://docs.publimatik.com
- **?? Status Page** : https://status.publimatik.com

### ?? Ressources Utiles

- **Postman Learning** : https://learning.postman.com/
- **Stripe Docs** : https://stripe.com/docs
- **JWT Guide** : https://jwt.io/introduction/
- **HTTP Status** : https://httpstatuses.com/

---

## ?? Prochaines Étapes

### ? Checklist d'Intégration

- [ ] ?? **Collections Postman importées**
- [ ] ?? **Variables d'environnement configurées**
- [ ] ? **Health check réussi**
- [ ] ?? **Authentification testée**
- [ ] ?? **CRUD posts fonctionnel**
- [ ] ?? **Publication sociale opérationnelle**
- [ ] ??? **Upload de médias testé**
- [ ] ?? **Intégration Stripe validée**
- [ ] ?? **Analytics récupérées**
- [ ] ?? **Support multilingue activé**

### ?? Objectifs de Production

1. **Sécurité** : Implémentation complète du guide sécurité
2. **Performance** : Optimisation des requêtes et cache
3. **Monitoring** : Surveillance en temps réel
4. **Tests** : Couverture complète des endpoints
5. **Documentation** : Formation équipe développement

---

## ?? Changelog

### ?? Version 3.1.0 (Actuelle)
- ? Intégration Stripe complète avec webhooks
- ?? Système multilangue (FR, EN, ES, DE)
- ?? Blog multilingue avec CMS
- ?? Système de contact avancé
- ?? Sécurité JWT renforcée
- ?? Analytics en temps réel
- ?? Support des codes promo
- ?? API REST complète (181 endpoints)

### ?? Version 3.2.0 (Prévue)
- ?? IA générative pour contenu
- ?? Rapports personnalisables
- ?? Notifications push
- ?? A/B testing intégré
- ?? CDN pour les médias

---

**?? Prêt à développer avec l'API Publimatik !**

*Pour commencer immédiatement, suivez le [Guide de Démarrage Rapide](docs/QUICK-START-POSTMAN.md)* ?