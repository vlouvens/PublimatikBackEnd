# ?? Guide Frontend Developer - Publimatik API

Guide complet pour intégrer facilement les APIs Publimatik dans vos applications frontend (React, Vue, Angular, etc.)

---

## ?? Table des Matières

1. [?? Configuration Initiale](#-configuration-initiale)
2. [?? Authentification](#-authentification)
3. [?? Gestion des UtilisatUSs](#-gestion-des-utilisatUSs)
4. [?? Gestion des Posts](#-gestion-des-posts)
5. [?? Médias Sociaux](#-médias-sociaux)
6. [?? Upload de Médias](#-upload-de-médias)
7. [?? Abonnements](#-abonnements)
8. [?? Calendrier](#-calendrier)
9. [?? Idées de Contenu](#-idées-de-contenu)
10. [??? SuperAdmin](#-superadmin)
11. [?? Helpers JavaScript](#-helpers-javascript)
12. [?? Exemples React](#-exemples-react)
13. [?? Gestion d'ErrUSs](#-gestion-derrUSs)
14. [?? Gestion des Fonctionnalités par Plan](#-gestion-des-fonctionnalités-par-plan)

---

## ?? Configuration Initiale

### Base URL et Headers
// Configuration de base
const API_CONFIG = {
  basUSL: 'https://localhost:5001', // URL de votre API
  timeout: 30000, // 30 secondes
  headers: {
    'Content-Type': 'application/json',
    'Accept': 'application/json'
  }
};

// Headers avec authentification
const getAuthHeaders = (token) => ({
  ...API_CONFIG.headers,
  'Authorization': `Bearer ${token}`
});
### Service API de Base
class PublimatikAPI {
  constructor(basUSL = 'https://localhost:5001') {
    this.basUSL = basUSL;
    this.token = localStorage.getItem('publimatik_token');
  }

  // Helper pour les requêtes HTTP
  async request(endpoint, options = {}) {
    const url = `${this.basUSL}${endpoint}`;
    
    const config = {
      ...options,
      headers: {
        'Content-Type': 'application/json',
        ...(this.token && { 'Authorization': `Bearer ${this.token}` }),
        ...options.headers,
      },
    };

    try {
      const response = await fetch(url, config);
      
      if (!response.ok) {
        const errorData = await response.json().catch(() => ({}));
        throw new APIError(response.status, errorData.message || response.statusText, errorData);
      }

      return await response.json();
    } catch (error) {
      if (error instanceof APIError) throw error;
      throw new APIError(0, 'ErrUS réseau', { originalError: error.message });
    }
  }

  // Setters pour le token
  setToken(token) {
    this.token = token;
    localStorage.setItem('publimatik_token', token);
  }

  clearToken() {
    this.token = null;
    localStorage.removeItem('publimatik_token');
  }
}

// Classe d'errUS personnalisée
class APIError extends Error {
  constructor(status, message, data = {}) {
    super(message);
    this.name = 'APIError';
    this.status = status;
    this.data = data;
  }
}
---

## ?? Authentification

### Endpoints d'Authentification

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/auth/register` | POST | Inscription utilisatUS |
| `/api/auth/login` | POST | Connexion |
| `/api/auth/refresh-token` | POST | Rafraîchir le token |
| `/api/auth/logout` | POST | Déconnexion |

### Service d'Authentification
class AuthService extends PublimatikAPI {
  
  // Inscription
  async register(userData) {
    const response = await this.request('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({
        email: userData.email,
        password: userData.password,
        name: userData.name,
        company: userData.company || null
      })
    });

    this.setToken(response.accessToken);
    return response;
  }

  // Connexion
  async login(email, password) {
    const response = await this.request('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password })
    });

    this.setToken(response.accessToken);
    localStorage.setItem('refresh_token', response.refreshToken);
    return response;
  }

  // Rafraîchir le token
  async refreshToken() {
    const refreshToken = localStorage.getItem('refresh_token');
    if (!refreshToken) {
      throw new Error('No refresh token available');
    }

    const response = await this.request('/api/auth/refresh-token', {
      method: 'POST',
      body: JSON.stringify({ refreshToken })
    });

    this.setToken(response.accessToken);
    localStorage.setItem('refresh_token', response.refreshToken);
    return response;
  }

  // Déconnexion
  async logout() {
    const refreshToken = localStorage.getItem('refresh_token');
    
    if (refreshToken) {
      try {
        await this.request('/api/auth/logout', {
          method: 'POST',
          body: JSON.stringify({ refreshToken })
        });
      } catch (error) {
        console.warn('Logout API call failed:', error);
      }
    }

    this.clearToken();
    localStorage.removeItem('refresh_token');
  }

  // Vérifier si l'utilisatUS est connecté
  isAuthenticated() {
    return !!this.token;
  }
}

// Usage
const authService = new AuthService();

// Exemple d'inscription
try {
  const user = await authService.register({
    email: 'user@example.com',
    password: 'SecurePassword123!',
    name: 'John Doe',
    company: 'Acme Corp'
  });
  console.log('Inscription réussie:', user);
} catch (error) {
  console.error('ErrUS inscription:', error.message);
}
### Gestion Automatique du Token
// InterceptUS pour refresh automatique du token
class AuthenticatedAPI extends PublimatikAPI {
  async request(endpoint, options = {}) {
    try {
      return await super.request(endpoint, options);
    } catch (error) {
      // Si token expiré, essayer de le rafraîchir
      if (error.status === 401 && this.token) {
        try {
          await this.refreshToken();
          // Retry la requête avec le nouveau token
          return await super.request(endpoint, options);
        } catch (refreshError) {
          // Échec du refresh, rediriger vers login
          this.clearToken();
          window.location.href = '/login';
          throw refreshError;
        }
      }
      throw error;
    }
  }

  async refreshToken() {
    const authService = new AuthService();
    return await authService.refreshToken();
  }
}
---

## ?? Gestion des UtilisatUSs

### Endpoints UtilisatUS

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/users/me` | GET | Profil utilisatUS |
| `/api/users/update` | PUT | Mettre à jour profil |

### Service UtilisatUS
class UserService extends AuthenticatedAPI {
  
  // Récupérer le profil utilisatUS
  async getProfile() {
    return await this.request('/api/users/me');
  }

  // Mettre à jour le profil
  async updateProfile(userData) {
    return await this.request('/api/users/update', {
      method: 'PUT',
      body: JSON.stringify(userData)
    });
  }
}

// Usage
const userService = new UserService();

// Récupérer profil
const profile = await userService.getProfile();
console.log('Profil utilisatUS:', profile);

// Mettre à jour profil
const updatedProfile = await userService.updateProfile({
  name: 'Nouveau Nom',
  email: 'nouveau@email.com',
  company: 'Nouvelle Société'
});
---

## ?? Gestion des Posts

### Endpoints Posts

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/posts` | GET | Lister les posts (avec pagination) |
| `/api/posts/{id}` | GET | Récupérer un post |
| `/api/posts` | POST | Créer un post |
| `/api/posts/{id}` | PUT | Mettre à jour un post |
| `/api/posts/{id}` | DELETE | Supprimer un post |

### Service Posts
class PostService extends AuthenticatedAPI {
  
  // Lister les posts avec pagination
  async getPosts(page = 1, pageSize = 10) {
    const params = new URLSearchParams({ page, pageSize });
    return await this.request(`/api/posts?${params}`);
  }

  // Récupérer un post par ID
  async getPost(id) {
    return await this.request(`/api/posts/${id}`);
  }

  // Créer un nouveau post
  async createPost(postData) {
    return await this.request('/api/posts', {
      method: 'POST',
      body: JSON.stringify({
        title: postData.title,
        content: postData.content,
        scheduledDate: postData.scheduledDate,
        tags: postData.tags || [],
        ImageUrl: postData.ImageUrl || null
      })
    });
  }

  // Mettre à jour un post
  async updatePost(id, postData) {
    return await this.request(`/api/posts/${id}`, {
      method: 'PUT',
      body: JSON.stringify(postData)
    });
  }

  // Supprimer un post
  async deletePost(id) {
    await this.request(`/api/posts/${id}`, {
      method: 'DELETE'
    });
    return true;
  }
}

// Usage
const postService = new PostService();

// Créer un post
const newPost = await postService.createPost({
  title: 'Mon nouveau post',
  content: 'Contenu du post avec du marketing digital !',
  scheduledDate: '2024-02-15T14:30:00Z',
  tags: ['marketing', 'digital'],
  ImageUrl: 'https://example.com/image.jpg'
});

// Lister les posts
const { posts, totalCount, currentPage } = await postService.getPosts(1, 10);
console.log(`${posts.length} posts sur ${totalCount}`);
---

## ?? Médias Sociaux

### Endpoints Médias Sociaux

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/socialmedia/platforms` | GET | Plateformes supportées |
| `/api/socialmedia/accounts/connect` | POST | Connecter un compte |
| `/api/socialmedia/accounts` | GET | Comptes connectés |
| `/api/socialmedia/accounts/{id}` | DELETE | Déconnecter un compte |
| `/api/socialmedia/posts` | POST | Créer post multi-plateforme |
| `/api/socialmedia/posts` | GET | Lister posts sociaux |
| `/api/socialmedia/posts/{id}/publish` | POST | Publier manuellement |
| `/api/socialmedia/posts/{id}/retry` | POST | Relancer publication |
| `/api/socialmedia/stats` | GET | Statistiques |

### Service Médias Sociaux
class SocialMediaService extends AuthenticatedAPI {
  
  // Récupérer les plateformes supportées
  async getSupportedPlatforms() {
    return await this.request('/api/socialmedia/platforms');
  }

  // Connecter un compte social
  async connectAccount(accountData) {
    return await this.request('/api/socialmedia/accounts/connect', {
      method: 'POST',
      body: JSON.stringify({
        platform: accountData.platform,
        accessToken: accountData.accessToken,
        accountId: accountData.accountId,
        accountName: accountData.accountName
      })
    });
  }

  // Récupérer les comptes connectés
  async getConnectedAccounts() {
    return await this.request('/api/socialmedia/accounts');
  }

  // Déconnecter un compte
  async disconnectAccount(accountId) {
    await this.request(`/api/socialmedia/accounts/${accountId}`, {
      method: 'DELETE'
    });
    return true;
  }

  // Créer un post multi-plateforme
  async createSocialMediaPost(postData) {
    return await this.request('/api/socialmedia/posts', {
      method: 'POST',
      body: JSON.stringify({
        title: postData.title,
        content: postData.content,
        scheduledDate: postData.scheduledDate,
        targetPlatforms: postData.targetPlatforms,
        ImageUrl: postData.ImageUrl || null,
        maxRetryAttempts: postData.maxRetryAttempts || 3
      })
    });
  }

  // Lister les posts sociaux
  async getSocialMediaPosts(page = 1, pageSize = 10, status = null) {
    const params = new URLSearchParams({ page, pageSize });
    if (status) params.append('status', status);
    return await this.request(`/api/socialmedia/posts?${params}`);
  }

  // Publier manuellement un post
  async publishPost(postId, platform = null) {
    const params = platform ? `?platform=${platform}` : '';
    return await this.request(`/api/socialmedia/posts/${postId}/publish${params}`, {
      method: 'POST'
    });
  }

  // Relancer une publication échouée
  async retryFailedPost(postId, platform = null) {
    const params = platform ? `?platform=${platform}` : '';
    return await this.request(`/api/socialmedia/posts/${postId}/retry${params}`, {
      method: 'POST'
    });
  }

  // Récupérer les statistiques de publication
  async getPublishingStats(fromDate = null, toDate = null) {
    const params = new URLSearchParams();
    if (fromDate) params.append('fromDate', fromDate);
    if (toDate) params.append('toDate', toDate);
    
    return await this.request(`/api/socialmedia/stats?${params}`);
  }
}

// Usage
const socialMediaService = new SocialMediaService();

// Récupérer plateformes supportées
const { platforms } = await socialMediaService.getSupportedPlatforms();
console.log('Plateformes:', platforms);

// Créer post multi-plateforme
const socialPost = await socialMediaService.createSocialMediaPost({
  title: 'Nouveau produit !',
  content: 'Découvrez notre dernière innovation ! ?? #innovation #startup',
  scheduledDate: '2024-02-20T18:00:00Z',
  targetPlatforms: ['facebook', 'linkedin', 'instagram'],
  ImageUrl: 'https://example.com/product-image.jpg'
});
---

## ?? Upload de Médias

### Endpoints Upload

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/media/upload/simple` | POST | Upload simple (< 10MB) |
| `/api/media/upload/initiate` | POST | Initier upload par chunks |
| `/api/media/upload/chunk` | POST | Envoyer un chunk |
| `/api/media/upload/complete` | POST | Finaliser upload |
| `/api/media/upload/cancel` | POST | Annuler upload |
| `/api/media/status/{id}` | GET | Statut upload/traitement |
| `/api/media/download/{id}` | GET | Télécharger média |

### Service Upload de Médias
class MediaUploadService extends AuthenticatedAPI {
  
  // Upload simple pour petits fichiers
  async uploadSimple(file) {
    const formData = new FormData();
    formData.append('file', file);

    return await this.request('/api/media/upload/simple', {
      method: 'POST',
      headers: {}, // Remove Content-Type pour FormData
      body: formData
    });
  }

  // Upload par chunks pour gros fichiers
  async uploadChunked(file, onProgress = null, chunkSize = 1024 * 1024) {
    try {
      // 1. Initier l'upload
      const initResponse = await this.request('/api/media/upload/initiate', {
        method: 'POST',
        body: JSON.stringify({
          fileName: file.name,
          contentType: file.type,
          fileSize: file.size
        })
      });

      const { sessionId } = initResponse;
      const totalChunks = Math.ceil(file.size / chunkSize);

      // 2. Upload chunks
      for (let chunkIndex = 0; chunkIndex < totalChunks; chunkIndex++) {
        const start = chunkIndex * chunkSize;
        const end = Math.min(start + chunkSize, file.size);
        const chunk = file.slice(start, end);

        const formData = new FormData();
        formData.append('sessionId', sessionId);
        formData.append('chunkIndex', chunkIndex.toString());
        formData.append('chunkFile', chunk);

        await this.request('/api/media/upload/chunk', {
          method: 'POST',
          headers: {}, // Remove Content-Type pour FormData
          body: formData
        });

        // Callback de progression
        const progress = Math.round(((chunkIndex + 1) / totalChunks) * 100);
        onProgress?.(progress);
      }

      // 3. Finaliser l'upload
      const completeResponse = await this.request('/api/media/upload/complete', {
        method: 'POST',
        body: JSON.stringify({ sessionId })
      });

      return completeResponse;
    } catch (error) {
      console.error('ErrUS upload chunked:', error);
      throw error;
    }
  }

  // Vérifier le statut d'un upload
  async getUploadStatus(sessionIdOrMediaId) {
    return await this.request(`/api/media/status/${sessionIdOrMediaId}`);
  }

  // Annuler un upload
  async cancelUpload(sessionId) {
    return await this.request('/api/media/upload/cancel', {
      method: 'POST',
      body: JSON.stringify({ sessionId })
    });
  }

  // Surveiller le traitement d'un média
  async waitForProcessing(mediaId, onProgress = null) {
    const pollInterval = 2000; // 2 secondes

    while (true) {
      const status = await this.getUploadStatus(mediaId);
      
      onProgress?.(status.progress, status.status);

      if (status.status === 'Completed') {
        return status;
      }

      if (status.status === 'Failed') {
        throw new Error(`Processing failed: ${status.errorMessage}`);
      }

      await new Promise(resolve => setTimeout(resolve, pollInterval));
    }
  }
}

// Usage
const mediaService = new MediaUploadService();

// Upload simple
const simpleResult = await mediaService.uploadSimple(smallFile);
console.log('Upload simple terminé:', simpleResult);

// Upload par chunks avec progression
const chunkedResult = await mediaService.uploadChunked(largeFile, (progress) => {
  console.log(`Upload: ${progress}%`);
  updateProgressBar(progress);
});

// Surveiller le traitement
await mediaService.waitForProcessing(chunkedResult.mediaId, (progress, status) => {
  console.log(`Traitement: ${progress}% (${status})`);
});
---

## ?? Abonnements

### Endpoints Abonnements

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/subscriptions/plans` | GET | Plans disponibles |
| `/api/subscriptions/current` | GET | Abonnement actuel |
| `/api/subscriptions/subscribe/{planId}` | POST | S'abonner |
| `/api/subscriptions/cancel` | POST | Annuler abonnement |
| `/api/subscriptions/usage` | GET | Utilisation actuelle |

### Service Abonnements
class SubscriptionService extends AuthenticatedAPI {
  
  // Récupérer les plans disponibles
  async getAvailablePlans() {
    return await this.request('/api/subscriptions/plans');
  }

  // Récupérer l'abonnement actuel
  async getCurrentSubscription() {
    return await this.request('/api/subscriptions/current');
  }

  // S'abonner à un plan
  async subscribe(planId, paymentMethodId) {
    return await this.request(`/api/subscriptions/subscribe/${planId}`, {
      method: 'POST',
      body: JSON.stringify({ paymentMethodId })
    });
  }

  // Annuler l'abonnement
  async cancelSubscription() {
    return await this.request('/api/subscriptions/cancel', {
      method: 'POST'
    });
  }

  // Récupérer l'utilisation actuelle
  async getUsage() {
    return await this.request('/api/subscriptions/usage');
  }
}

// Usage
const subscriptionService = new SubscriptionService();

// Récupérer plans
const plans = await subscriptionService.getAvailablePlans();
console.log('Plans disponibles:', plans);

// Vérifier abonnement actuel
const currentSub = await subscriptionService.getCurrentSubscription();
console.log('Abonnement actuel:', currentSub);
---

## ?? Calendrier

### Endpoints Calendrier

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/calendar/events` | GET | Événements du calendrier |
| `/api/calendar/export/ics` | GET | Export ICS |
| `/api/calendar/stats` | GET | Statistiques calendrier |

### Service Calendrier
class CalendarService extends AuthenticatedAPI {
  
  // Récupérer les événements du calendrier
  async getCalendarEvents(startDate, endDate, view = 'month') {
    const params = new URLSearchParams({ startDate, endDate, view });
    return await this.request(`/api/calendar/events?${params}`);
  }

  // Exporter en format ICS
  async exportICS(startDate, endDate) {
    const params = new URLSearchParams({ startDate, endDate });
    return await this.request(`/api/calendar/export/ics?${params}`);
  }

  // Récupérer les statistiques du calendrier
  async getCalendarStats(month, year) {
    const params = new URLSearchParams({ month, year });
    return await this.request(`/api/calendar/stats?${params}`);
  }
}
---

## ?? Idées de Contenu

### Endpoints Idées

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/ideas` | GET | Lister les idées |
| `/api/ideas/generate` | POST | Générer nouvelles idées |
| `/api/ideas/{id}` | PUT | Mettre à jour idée |
| `/api/ideas/{id}` | DELETE | Supprimer idée |

### Service Idées de Contenu
class ContentIdeaService extends AuthenticatedAPI {
  
  // Lister les idées
  async getIdeas(page = 1, pageSize = 10, status = null) {
    const params = new URLSearchParams({ page, pageSize });
    if (status) params.append('status', status);
    return await this.request(`/api/ideas?${params}`);
  }

  // Générer de nouvelles idées avec IA
  async generateIdeas(topic, count = 5) {
    return await this.request('/api/ideas/generate', {
      method: 'POST',
      body: JSON.stringify({ topic, count })
    });
  }

  // Mettre à jour une idée
  async updateIdea(id, ideaData) {
    return await this.request(`/api/ideas/${id}`, {
      method: 'PUT',
      body: JSON.stringify(ideaData)
    });
  }

  // Supprimer une idée
  async deleteIdea(id) {
    await this.request(`/api/ideas/${id}`, {
      method: 'DELETE'
    });
    return true;
  }
}

// Usage
const ideaService = new ContentIdeaService();

// Générer idées
const ideas = await ideaService.generateIdeas('marketing digital', 5);
console.log('Nouvelles idées:', ideas);
---

## ??? SuperAdmin

### Endpoints SuperAdmin

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/superadmin/users` | GET | Lister utilisatUSs |
| `/api/superadmin/users/{id}` | DELETE | Supprimer utilisatUS |
| `/api/superadmin/users/impersonate` | POST | Usurper identité |
| `/api/superadmin/subscriptions/stats` | GET | Stats business |
| `/api/superadmin/logs/audit` | GET | Logs d'audit |
| `/api/superadmin/settings/global` | GET/POST | Paramètres globaux |

### Service SuperAdmin
class SuperAdminService extends AuthenticatedAPI {
  
  // Lister les utilisatUSs
  async getUsers(page = 1, pageSize = 20, search = null) {
    const params = new URLSearchParams({ page, pageSize });
    if (search) params.append('search', search);
    return await this.request(`/api/superadmin/users?${params}`);
  }

  // Supprimer un utilisatUS
  async deleteUser(userId) {
    await this.request(`/api/superadmin/users/${userId}`, {
      method: 'DELETE'
    });
    return true;
  }

  // Usurper l'identité d'un utilisatUS
  async impersonateUser(userId, reason) {
    return await this.request('/api/superadmin/users/impersonate', {
      method: 'POST',
      body: JSON.stringify({ userId, reason })
    });
  }

  // Récupérer les statistiques business
  async getBusinessStats() {
    return await this.request('/api/superadmin/subscriptions/stats');
  }

  // Récupérer les logs d'audit
  async getAuditLogs(page = 1, pageSize = 50) {
    const params = new URLSearchParams({ page, pageSize });
    return await this.request(`/api/superadmin/logs/audit?${params}`);
  }

  // Récupérer les paramètres globaux
  async getGlobalSettings() {
    return await this.request('/api/superadmin/settings/global');
  }

  // Mettre à jour les paramètres globaux
  async updateGlobalSettings(settings) {
    return await this.request('/api/superadmin/settings/global', {
      method: 'POST',
      body: JSON.stringify(settings)
    });
  }
}

// Usage (réservé aux SuperAdmins)
const superAdminService = new SuperAdminService();

// Statistiques business
const businessStats = await superAdminService.getBusinessStats();
console.log('Stats business:', businessStats);
---

## ?? Helpers JavaScript

### Gestion des Dates
// Utilitaires pour les dates
const DateUtils = {
  // Formater une date pour l'API
  formatForAPI(date) {
    return new Date(date).toISOString();
  },

  // Formater pour affichage
  formatForDisplay(dateString, locale = 'fr-FR') {
    return new Date(dateString).toLocaleString(locale);
  },

  // Vérifier si une date est dans le futur
  isFuture(dateString) {
    return new Date(dateString) > new Date();
  },

  // Calculer la différence en jours
  daysDifference(date1, date2) {
    const diffTime = Math.abs(new Date(date2) - new Date(date1));
    return Math.ceil(diffTime / (1000 * 60 * 60 * 24));
  }
};
### Validation des Données
// ValidatUSs
const Validators = {
  email(email) {
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return emailRegex.test(email);
  },

  password(password) {
    // Au moins 8 caractères, une majuscule, une minuscule, un chiffre
    const passwordRegex = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)[a-zA-Z\d@$!%*?&]{8,}$/;
    return passwordRegex.test(password);
  },

  url(url) {
    try {
      new URL(url);
      return true;
    } catch {
      return false;
    }
  },

  fileSize(file, maxSizeMB) {
    return file.size <= maxSizeMB * 1024 * 1024;
  },

  fileType(file, allowedTypes) {
    return allowedTypes.includes(file.type);
  }
};
### Gestion du Cache
// Cache simple en localStorage
class CacheManager {
  constructor(prefix = 'publimatik_cache') {
    this.prefix = prefix;
  }

  set(key, data, expirationMinutes = 60) {
    const item = {
      data,
      timestamp: Date.now(),
      expiration: Date.now() + (expirationMinutes * 60 * 1000)
    };
    
    localStorage.setItem(`${this.prefix}_${key}`, JSON.stringify(item));
  }

  get(key) {
    const itemStr = localStorage.getItem(`${this.prefix}_${key}`);
    if (!itemStr) return null;

    const item = JSON.parse(itemStr);
    
    if (Date.now() > item.expiration) {
      this.remove(key);
      return null;
    }

    return item.data;
  }

  remove(key) {
    localStorage.removeItem(`${this.prefix}_${key}`);
  }

  clear() {
    Object.keys(localStorage)
      .filter(key => key.startsWith(this.prefix))
      .forEach(key => localStorage.removeItem(key));
  }
}

// Usage
const cache = new CacheManager();

// Mettre en cache
cache.set('user_profile', userProfile, 30); // 30 minutes

// Récupérer du cache
const cachedProfile = cache.get('user_profile');
if (cachedProfile) {
  console.log('Profil depuis le cache:', cachedProfile);
}
---

## ?? Exemples React

### Hook d'Authentification
// hooks/useAuth.js
import { useState, useEffect, createContext, useContext } from 'react';
import { AuthService } from '../services/AuthService';

const AuthContext = createContext();

export const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);
  const authService = new AuthService();

  useEffect(() => {
    const checkAuth = async () => {
      if (authService.isAuthenticated()) {
        try {
          const userService = new UserService();
          const profile = await userService.getProfile();
          setUser(profile);
        } catch (error) {
          console.error('ErrUS récupération profil:', error);
          authService.clearToken();
        }
      }
      setLoading(false);
    };

    checkAuth();
  }, []);

  const login = async (email, password) => {
    const response = await authService.login(email, password);
    const userService = new UserService();
    const profile = await userService.getProfile();
    setUser(profile);
    return response;
  };

  const logout = async () => {
    await authService.logout();
    setUser(null);
  };

  const register = async (userData) => {
    const response = await authService.register(userData);
    const userService = new UserService();
    const profile = await userService.getProfile();
    setUser(profile);
    return response;
  };

  return (
    <AuthContext.Provider value={{ user, loading, login, logout, register }}>
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
### Composant d'Upload avec Progression
// components/MediaUploader.jsx
import { useState, useCallback } from 'react';
import { MediaUploadService } from '../services/MediaUploadService';

const MediaUploader = ({ onUploadComplete, onError }) => {
  const [uploading, setUploading] = useState(false);
  const [progress, setProgress] = useState(0);
  const [processingProgress, setProcessingProgress] = useState(0);
  const [status, setStatus] = useState('idle');

  const mediaService = new MediaUploadService();

  const handleFileSelect = useCallback(async (file) => {
    if (!file) return;

    // Validation
    const maxSize = 500 * 1024 * 1024; // 500MB
    const allowedTypes = [
      'image/jpeg', 'image/png', 'image/gif',
      'video/mp4', 'video/avi', 'video/mov',
      'audio/mp3', 'audio/wav'
    ];

    if (file.size > maxSize) {
      onError?.('Fichier trop volumineux (max 500MB)');
      return;
    }

    if (!allowedTypes.includes(file.type)) {
      onError?.('Type de fichier non supporté');
      return;
    }

    setUploading(true);
    setProgress(0);
    setProcessingProgress(0);
    setStatus('uploading');

    try {
      let result;

      if (file.size < 10 * 1024 * 1024) {
        // Upload simple pour petits fichiers
        result = await mediaService.uploadSimple(file);
        setProgress(100);
      } else {
        // Upload par chunks pour gros fichiers
        result = await mediaService.uploadChunked(file, (uploadProgress) => {
          setProgress(uploadProgress);
        });
      }

      // Surveiller le traitement
      setStatus('processing');
      await mediaService.waitForProcessing(result.mediaId, (progress, currentStatus) => {
        setProcessingProgress(progress);
        setStatus(currentStatus.toLowerCase());
      });

      setStatus('completed');
      onUploadComplete?.(result);

    } catch (error) {
      setStatus('failed');
      onError?.(error.message);
    } finally {
      setUploading(false);
    }
  }, [onUploadComplete, onError]);

  return (
    <div className="media-uploader">
      <div className="upload-zone">
        <input
          type="file"
          onChange={(e) => handleFileSelect(e.target.files[0])}
          disabled={uploading}
          accept="image/*,video/*,audio/*"
        />
        
        {uploading && (
          <div className="upload-progress">
            {status === 'uploading' && (
              <div>
                <div className="progress-bar">
                  <div 
                    className="progress-fill" 
                    style={{ width: `${progress}%` }}
                  />
                </div>
                <span>Upload: {progress}%</span>
              </div>
            )}
            
            {status === 'processing' && (
              <div>
                <div className="progress-bar">
                  <div 
                    className="progress-fill processing" 
                    style={{ width: `${processingProgress}%` }}
                  />
                </div>
                <span>Traitement: {processingProgress}%</span>
              </div>
            )}
            
            {status === 'completed' && (
              <span className="success">? Upload terminé !</span>
            )}
            
            {status === 'failed' && (
              <span className="error">? Échec de l'upload</span>
            )}
          </div>
        )}
      </div>
    </div>
  );
};

export default MediaUploader;
### Composant Liste de Posts
// components/PostList.jsx
import { useState, useEffect } from 'react';
import { PostService } from '../services/PostService';

const PostList = () => {
  const [posts, setPosts] = useState([]);
  const [loading, setLoading] = useState(true);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  const postService = new PostService();
  const pageSize = 10;

  useEffect(() => {
    loadPosts();
  }, [page]);

  const loadPosts = async () => {
    setLoading(true);
    try {
      const response = await postService.getPosts(page, pageSize);
      setPosts(response.posts);
      setTotalCount(response.totalCount);
    } catch (error) {
      console.error('ErrUS chargement posts:', error);
    } finally {
      setLoading(false);
    }
  };

  const handleDeletePost = async (postId) => {
    if (window.confirm('Supprimer ce post ?')) {
      try {
        await postService.deletePost(postId);
        await loadPosts(); // Recharger la liste
      } catch (error) {
        console.error('ErrUS suppression:', error);
      }
    }
  };

  const totalPages = Math.ceil(totalCount / pageSize);

  if (loading) {
    return <div className="loading">Chargement...</div>;
  }

  return (
    <div className="post-list">
      <h2>Mes Posts ({totalCount})</h2>
      
      {posts.length === 0 ? (
        <p>Aucun post trouvé.</p>
      ) : (
        <>
          <div className="posts">
            {posts.map(post => (
              <div key={post.id} className="post-card">
                <h3>{post.title}</h3>
                <p>{post.content.substring(0, 150)}...</p>
                <div className="post-meta">
                  <span>?? {new Date(post.scheduledDate).toLocaleString()}</span>
                  <span>??? {post.tags.join(', ')}</span>
                </div>
                <div className="post-actions">
                  <button onClick={() => handleEditPost(post.id)}>
                    ?? Modifier
                  </button>
                  <button 
                    onClick={() => handleDeletePost(post.id)}
                    className="danger"
                  >
                    ??? Supprimer
                  </button>
                </div>
              </div>
            ))}
          </div>
          
          {totalPages > 1 && (
            <div className="pagination">
              <button 
                onClick={() => setPage(page - 1)}
                disabled={page <= 1}
              >
                Précédent
              </button>
              
              <span>Page {page} sur {totalPages}</span>
              
              <button 
                onClick={() => setPage(page + 1)}
                disabled={page >= totalPages}
              >
                Suivant
              </button>
            </div>
          )}
        </>
      )}
    </div>
  );
};

export default PostList;
---

## ?? Gestion d'ErrUSs

### Types d'ErrUSs Common
// Types d'errUSs à gérer
const ERROR_TYPES = {
  NETWORK_ERROR: 'NETWORK_ERROR',
  AUTH_ERROR: 'AUTH_ERROR',
  VALIDATION_ERROR: 'VALIDATION_ERROR',
  SERVER_ERROR: 'SERVER_ERROR',
  RATE_LIMIT_ERROR: 'RATE_LIMIT_ERROR'
};

// Gestionnaire d'errUSs centralisé
class ErrorHandler {
  static handle(error, context = '') {
    console.error(`[${context}]`, error);

    switch (error.status) {
      case 400:
        return { type: ERROR_TYPES.VALIDATION_ERROR, message: error.message };
      case 401:
        return { type: ERROR_TYPES.AUTH_ERROR, message: 'Session expirée' };
      case 403:
        return { type: ERROR_TYPES.AUTH_ERROR, message: 'Accès interdit' };
      case 404:
        return { type: ERROR_TYPES.VALIDATION_ERROR, message: 'Ressource introuvable' };
      case 429:
        return { type: ERROR_TYPES.RATE_LIMIT_ERROR, message: 'Trop de requêtes, veuillez patienter' };
      case 500:
        return { type: ERROR_TYPES.SERVER_ERROR, message: 'ErrUS servUS interne' };
      default:
        if (error.status === 0) {
          return { type: ERROR_TYPES.NETWORK_ERROR, message: 'ErrUS de connexion' };
        }
        return { type: ERROR_TYPES.SERVER_ERROR, message: error.message || 'ErrUS inconnue' };
    }
  }

  static getErrorMessage(error) {
    const handled = this.handle(error);
    return handled.message;
  }
}
### Hook React pour Gestion d'ErrUSs
// hooks/useErrorHandler.js
import { useState } from 'react';
import { ErrorHandler } from '../utils/ErrorHandler';

export const useErrorHandler = () => {
  const [error, setError] = useState(null);

  const handleError = (error, context = '') => {
    const handledError = ErrorHandler.handle(error, context);
    setError(handledError);
    
    // Auto-clear après 5 secondes
    setTimeout(() => setError(null), 5000);
    
    return handledError;
  };

  const clearError = () => setError(null);

  return { error, handleError, clearError };
};

// Composant d'affichage d'errUS
export const ErrorDisplay = ({ error, onClose }) => {
  if (!error) return null;

  const getErrorColor = (type) => {
    switch (type) {
      case 'NETWORK_ERROR': return 'red';
      case 'AUTH_ERROR': return 'orange';
      case 'VALIDATION_ERROR': return 'yellow';
      case 'RATE_LIMIT_ERROR': return 'blue';
      default: return 'red';
    }
  };

  return (
    <div 
      className={`error-banner ${getErrorColor(error.type)}`}
      role="alert"
    >
      <span>{error.message}</span>
      <button onClick={onClose}>×</button>
    </div>
  );
};
---

## ?? Gestion des Fonctionnalités par Plan

### Endpoints Fonctionnalités

| Endpoint | Méthode | Description |
|----------|---------|-------------|
| `/api/features/dashboard` | GET | Tableau de bord des fonctionnalités |
| `/api/features/plans/compare` | GET | Comparaison des plans |
| `/api/features/my-features` | GET | Mes fonctionnalités |
| `/api/features/access/{code}` | GET | Vérifier accès fonctionnalité |
| `/api/features/usage` | POST | Enregistrer utilisation |
| `/api/features/alerts` | GET | Alertes de limite |
| `/api/features/recommend-plan` | GET | Recommandation de plan |

### Service Fonctionnalités
class FeatureService extends AuthenticatedAPI {
  
  // Récupérer le tableau de bord des fonctionnalités
  async getDashboard() {
    return await this.request('/api/features/dashboard');
  }

  // Comparer tous les plans disponibles
  async comparePlans() {
    return await this.request('/api/features/plans/compare');
  }

  // Récupérer mes fonctionnalités
  async getMyFeatures() {
    return await this.request('/api/features/my-features');
  }

  // Vérifier l'accès à une fonctionnalité
  async checkAccess(featureCode) {
    return await this.request(`/api/features/access/${featureCode}`);
  }

  // Enregistrer l'utilisation d'une fonctionnalité
  async recordUsage(featureCode, incrementBy = 1) {
    return await this.request('/api/features/usage', {
      method: 'POST',
      body: JSON.stringify({
        featureCode,
        incrementBy,
        metadata: { timestamp: new Date().toISOString() }
      })
    });
  }

  // Récupérer l'historique d'utilisation
  async getUsageHistory(fromDate = null) {
    const params = fromDate ? `?fromDate=${fromDate}` : '';
    return await this.request(`/api/features/usage${params}`);
  }

  // Récupérer les alertes de limite
  async getAlerts() {
    return await this.request('/api/features/alerts');
  }

  // Obtenir une recommandation de plan
  async getRecommendation() {
    return await this.request('/api/features/recommend-plan');
  }

  // Helper pour vérifier rapidement l'accès avec cache local
  async hasAccess(featureCode, useCache = true) {
    const cacheKey = `feature_access_${featureCode}`;
    const cached = useCache ? sessionStorage.getItem(cacheKey) : null;
    
    if (cached) {
      const { hasAccess, timestamp } = JSON.parse(cached);
      // Cache valide pendant 5 minutes
      if (Date.now() - timestamp < 300000) {
        return hasAccess;
      }
    }

    const access = await this.checkAccess(featureCode);
    
    if (useCache) {
      sessionStorage.setItem(cacheKey, JSON.stringify({
        hasAccess: access.hasAccess,
        timestamp: Date.now()
      }));
    }
    
    return access.hasAccess;
  }

  // Consommer une fonctionnalité avec vérification
  async consumeFeature(featureCode, incrementBy = 1) {
    try {
      const hasAccess = await this.hasAccess(featureCode, false); // Sans cache
      if (!hasAccess) {
        throw new FeatureAccessError('Accès refusé à cette fonctionnalité');
      }

      const usage = await this.recordUsage(featureCode, incrementBy);
      
      // Invalider le cache local
      sessionStorage.removeItem(`feature_access_${featureCode}`);
      
      return usage;
    } catch (error) {
      if (error.status === 403) {
        throw new FeatureAccessError('Fonctionnalité non disponible dans votre plan');
      } else if (error.status === 429) {
        throw new FeatureLimitError('Limite d\'utilisation atteinte pour cette fonctionnalité');
      }
      throw error;
    }
  }
}

// Classes d'errUS spécialisées
class FeatureAccessError extends Error {
  constructor(message) {
    super(message);
    this.name = 'FeatureAccessError';
  }
}

class FeatureLimitError extends Error {
  constructor(message) {
    super(message);
    this.name = 'FeatureLimitError';
  }
}

// Usage
const featureService = new FeatureService();

// Vérifier l'accès à la génération IA
const aiAccess = await featureService.checkAccess('ai_content_generation');
if (aiAccess.hasAccess) {
  console.log(`Quota restant: ${aiAccess.remainingUsage}`);
} else {
  console.log(`Plan requis: ${aiAccess.requiredPlan}`);
}

// Consommer une fonctionnalité
try {
  await featureService.consumeFeature('basic_posts');
  // Continuer avec la logique de création de post
} catch (error) {
  if (error instanceof FeatureLimitError) {
    showUpgradeModal('Limite de posts atteinte');
  }
}
---

## ?? Exemples React Avancés

### Hook de Gestion des Fonctionnalités
// hooks/useFeatures.js
import { useState, useEffect, useCallback } from 'react';
import { FeatureService } from '../services/FeatureService';

export const useFeatures = () => {
  const [dashboard, setDashboard] = useState(null);
  const [loading, setLoading] = useState(true);
  const [alerts, setAlerts] = useState([]);

  const featureService = new FeatureService();

  useEffect(() => {
    loadDashboard();
    loadAlerts();
  }, []);

  const loadDashboard = async () => {
    try {
      const data = await featureService.getDashboard();
      setDashboard(data);
    } catch (error) {
      console.error('ErrUS chargement dashboard:', error);
    } finally {
      setLoading(false);
    }
  };

  const loadAlerts = async () => {
    try {
      const data = await featureService.getAlerts();
      setAlerts(data);
    } catch (error) {
      console.error('ErrUS chargement alertes:', error);
    }
  };

  const checkAccess = useCallback(async (featureCode) => {
    return await featureService.checkAccess(featureCode);
  }, []);

  const consumeFeature = useCallback(async (featureCode, incrementBy = 1) => {
    try {
      const usage = await featureService.consumeFeature(featureCode, incrementBy);
      // Recharger le dashboard pour refléter la nouvelle utilisation
      await loadDashboard();
      return usage;
    } catch (error) {
      throw error;
    }
  }, []);

  return {
    dashboard,
    alerts,
    loading,
    checkAccess,
    consumeFeature,
    refetch: loadDashboard
  };
};

// Composant Dashboard des Fonctionnalités
const FeatureDashboard = () => {
  const { dashboard, alerts, loading } = useFeatures();

  if (loading) {
    return <div className="loading">Chargement du dashboard...</div>;
  }

  return (
    <div className="feature-dashboard">
      <div className="plan-info">
        <h2>Plan Actuel: {dashboard.planName}</h2>
        {dashboard.lastUpdated && (
          <p>Mis à jour: {new Date(dashboard.lastUpdated).toLocaleString()}</p>
        )}
      </div>

      {alerts.length > 0 && (
        <div className="alerts">
          <h3>?? Alertes</h3>
          {alerts.map((alert, index) => (
            <div key={index} className={`alert alert-${alert.severity.toLowerCase()}`}>
              <strong>{alert.featureName}</strong>: {alert.currentUsage}/{alert.limit} utilisé ({alert.usagePercentage.toFixed(0)}%)
            </div>
          ))}
        </div>
      )}

      <div className="usage-grid">
        {dashboard.featureUsages.map(usage => (
          <FeatureUsageCard key={usage.featureCode} usage={usage} />
        ))}
      </div>

      <div className="category-stats">
        <h3>Utilisation par Catégorie</h3>
        {Object.entries(dashboard.usageByCategory).map(([category, count]) => (
          <div key={category} className="category-stat">
            <span className="category-name">{category}</span>
            <span className="category-count">{count}</span>
          </div>
        ))}
      </div>
    </div>
  );
};
### Composant de Comparaison de Plans
// components/PlanComparison.jsx
import { useState, useEffect } from 'react';
import { FeatureService } from '../services/FeatureService';

const PlanComparison = ({ onSelectPlan }) => {
  const [plans, setPlans] = useState([]);
  const [loading, setLoading] = useState(true);

  const featureService = new FeatureService();

  useEffect(() => {
    loadPlans();
  }, []);

  const loadPlans = async () => {
    try {
      const comparison = await featureService.comparePlans();
      setPlans(comparison);
    } catch (error) {
      console.error('ErrUS chargement plans:', error);
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return <div className="loading">Chargement des plans...</div>;
  }

  return (
    <div className="plan-comparison">
      <div className="plans-grid">
        {plans.map(plan => (
          <PlanCard 
            key={plan.planType} 
            plan={plan} 
            onSelect={() => onSelectPlan(plan)} 
          />
        ))}
      </div>
    </div>
  );
};

const PlanCard = ({ plan, onSelect }) => {
  const formatLimit = (limit) => {
    if, waiting for approval