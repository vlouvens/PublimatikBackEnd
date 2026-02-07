# ?? Guide de Sécurité - Publimatik API v3.1

## ?? Table des Matières

1. [??? Vue d'Ensemble Sécuritaire](#?-vue-densemble-sécuritaire)
2. [?? Authentification JWT](#-authentification-jwt)
3. [?? Autorisation & Rôles](#-autorisation--rôles)
4. [?? Sécurité Réseau](#-sécurité-réseau)
5. [?? Sécurité Stripe](#-sécurité-stripe)
6. [?? Validation des Données](#-validation-des-données)
7. [?? Monitoring & Audit](#-monitoring--audit)
8. [?? Bonnes Pratiques](#-bonnes-pratiques)

---

## ??? Vue d'Ensemble Sécuritaire

### ?? Architecture de Sécurité

```mermaid
graph TB
    Frontend[Frontend App] --> WAF[Web Application Firewall]
    WAF --> LB[Load Balancer]
    LB --> API[API Gateway]
    API --> Auth[Auth Service]
    API --> RateLimit[Rate Limiting]
    API --> App[Application Layer]
    App --> DB[(Database)]
    App --> Stripe[Stripe API]
    
    Auth --> JWT[JWT Tokens]
    Auth --> Refresh[Refresh Tokens]
    
    style WAF fill:#ff6b6b
    style Auth fill:#4ecdc4
    style JWT fill:#45b7d1
```

### ?? Niveaux de Sécurité

| Niveau | Description | Implémentation |
|--------|-------------|----------------|
| **Réseau** | Protection périmétrique | HTTPS, WAF, Rate Limiting |
| **Authentification** | Vérification d'identité | JWT, Refresh Tokens, MFA |
| **Autorisation** | Contrôle d'accès | RBAC, Feature Flags |
| **Application** | Validation des données | Input Validation, Sanitization |
| **Données** | Protection des informations | Encryption, Hashing, Anonymization |

---

## ?? Authentification JWT

### ?? Structure des Tokens JWT

```json
{
  "header": {
    "alg": "HS256",
    "typ": "JWT"
  },
  "payload": {
    "sub": "user-uuid-here",
    "email": "user@example.com",
    "role": "User",
    "plan": "pro",
    "features": ["social_media_publishing", "analytics"],
    "iat": 1703980800,
    "exp": 1703984400,
    "jti": "token-unique-id"
  },
  "signature": "HMACSHA256(...)"
}
```

### ?? Gestion des Tokens

#### ? Bonnes Pratiques

```javascript
// ? Stockage sécurisé
const storeTokens = (accessToken, refreshToken, expiresAt) => {
  // Jamais dans localStorage en production sensible
  sessionStorage.setItem('access_token', accessToken);
  
  // Refresh token dans httpOnly cookie (côté serveur)
  // Ou stockage sécurisé avec chiffrement
  const encryptedRefreshToken = encrypt(refreshToken);
  localStorage.setItem('rt', encryptedRefreshToken);
  
  // Expiration
  sessionStorage.setItem('token_exp', expiresAt);
};

// ? Vérification automatique d'expiration
const isTokenValid = () => {
  const token = sessionStorage.getItem('access_token');
  const expiry = sessionStorage.getItem('token_exp');
  
  if (!token || !expiry) return false;
  
  return new Date(expiry) > new Date();
};

// ? Rotation automatique
const refreshTokenIfNeeded = async () => {
  if (isTokenExpiringSoon()) {
    try {
      await refreshAccessToken();
    } catch (error) {
      // Redirection vers login si refresh échoue
      redirectToLogin();
    }
  }
};
```

#### ? Pratiques à Éviter

```javascript
// ? Stockage non sécurisé
localStorage.setItem('jwt_token', token); // Vulnérable aux attaques XSS

// ? Tokens dans l'URL
window.location.href = `/dashboard?token=${token}`;

// ? Pas de vérification d'expiration
const token = localStorage.getItem('token');
// Utiliser directement sans vérifier la validité

// ? Logs de tokens
console.log('Token:', token); // Exposure dans les logs
```

### ?? Implémentation Sécurisée (Frontend)

```javascript
// secureTokenManager.js
class SecureTokenManager {
  constructor() {
    this.accessToken = null;
    this.refreshToken = null;
    this.tokenExpiry = null;
    
    this.loadFromStorage();
  }
  
  // Chargement sécurisé depuis le stockage
  loadFromStorage() {
    try {
      this.accessToken = sessionStorage.getItem('at');
      this.refreshToken = this.decryptFromStorage('rt');
      this.tokenExpiry = sessionStorage.getItem('exp');
      
      // Vérifier la validité au chargement
      if (this.isExpired()) {
        this.clearTokens();
      }
    } catch (error) {
      console.warn('Erreur chargement tokens:', error);
      this.clearTokens();
    }
  }
  
  // Sauvegarde sécurisée
  saveTokens(accessToken, refreshToken, expiresAt) {
    this.accessToken = accessToken;
    this.refreshToken = refreshToken;
    this.tokenExpiry = expiresAt;
    
    sessionStorage.setItem('at', accessToken);
    this.encryptToStorage('rt', refreshToken);
    sessionStorage.setItem('exp', expiresAt);
    
    // Programmer le refresh automatique
    this.scheduleRefresh();
  }
  
  // Vérification d'expiration
  isExpired() {
    if (!this.tokenExpiry) return true;
    return new Date(this.tokenExpiry) <= new Date();
  }
  
  isExpiringSoon(minutesBefore = 5) {
    if (!this.tokenExpiry) return true;
    const expiryTime = new Date(this.tokenExpiry);
    const warningTime = new Date(Date.now() + minutesBefore * 60 * 1000);
    return expiryTime <= warningTime;
  }
  
  // Nettoyage sécurisé
  clearTokens() {
    this.accessToken = null;
    this.refreshToken = null;
    this.tokenExpiry = null;
    
    sessionStorage.removeItem('at');
    localStorage.removeItem('rt');
    sessionStorage.removeItem('exp');
    
    // Nettoyer les cookies côté serveur
    document.cookie = 'rt=; expires=Thu, 01 Jan 1970 00:00:00 UTC; path=/;';
  }
  
  // Chiffrement basique (à améliorer en production)
  encryptToStorage(key, value) {
    try {
      const encrypted = btoa(encodeURIComponent(value));
      localStorage.setItem(key, encrypted);
    } catch (error) {
      console.error('Erreur chiffrement:', error);
    }
  }
  
  decryptFromStorage(key) {
    try {
      const encrypted = localStorage.getItem(key);
      if (!encrypted) return null;
      return decodeURIComponent(atob(encrypted));
    } catch (error) {
      console.error('Erreur déchiffrement:', error);
      return null;
    }
  }
}
```

---

## ?? Autorisation & Rôles

### ?? Système RBAC (Role-Based Access Control)

#### Hiérarchie des Rôles

```javascript
const ROLES = {
  SuperAdmin: {
    level: 100,
    permissions: ['*'], // Toutes les permissions
    description: 'Accès total au système'
  },
  Admin: {
    level: 80,
    permissions: [
      'users.manage',
      'settings.global',
      'audit.view',
      'subscriptions.manage'
    ],
    description: 'Administration générale'
  },
  Moderator: {
    level: 60,
    permissions: [
      'content.moderate',
      'users.view',
      'reports.view'
    ],
    description: 'Modération du contenu'
  },
  PremiumUser: {
    level: 40,
    permissions: [
      'posts.unlimited',
      'analytics.advanced',
      'social.multiple',
      'ai.premium'
    ],
    description: 'Utilisateur premium'
  },
  User: {
    level: 20,
    permissions: [
      'posts.create',
      'posts.edit',
      'social.basic',
      'analytics.basic'
    ],
    description: 'Utilisateur standard'
  },
  TrialUser: {
    level: 10,
    permissions: [
      'posts.limited',
      'social.single',
      'analytics.basic'
    ],
    description: 'Utilisateur en période d\'essai'
  }
};
```

#### Contrôle d'Accès par Fonctionnalité

```javascript
// featureGuard.js
export class FeatureGuard {
  constructor(userRole, userPlan, subscription) {
    this.userRole = userRole;
    this.userPlan = userPlan;
    this.subscription = subscription;
  }
  
  // Vérifier l'accès à une fonctionnalité
  canAccess(feature, requiredLevel = 'User') {
    // Vérification du rôle
    if (!this.hasRole(requiredLevel)) {
      return {
        allowed: false,
        reason: 'INSUFFICIENT_ROLE',
        required: requiredLevel,
        current: this.userRole
      };
    }
    
    // Vérification du plan
    if (!this.hasPlanFeature(feature)) {
      return {
        allowed: false,
        reason: 'PLAN_LIMITATION',
        feature,
        currentPlan: this.userPlan,
        upgradeRequired: true
      };
    }
    
    // Vérification de la limite d'utilisation
    if (!this.withinUsageLimit(feature)) {
      return {
        allowed: false,
        reason: 'USAGE_LIMIT_EXCEEDED',
        feature,
        currentUsage: this.subscription.usage[feature],
        limit: this.subscription.limits[feature]
      };
    }
    
    return { allowed: true };
  }
  
  hasRole(requiredRole) {
    const currentLevel = ROLES[this.userRole]?.level || 0;
    const requiredLevel = ROLES[requiredRole]?.level || 0;
    return currentLevel >= requiredLevel;
  }
  
  hasPlanFeature(feature) {
    const planFeatures = PLAN_FEATURES[this.userPlan] || [];
    return planFeatures.includes(feature);
  }
  
  withinUsageLimit(feature) {
    if (!this.subscription?.limits?.[feature]) return true;
    
    const currentUsage = this.subscription.usage?.[feature] || 0;
    const limit = this.subscription.limits[feature];
    
    return currentUsage < limit;
  }
}

// Plans et limites
const PLAN_FEATURES = {
  free: [
    'posts.basic',
    'social.single',
    'analytics.basic'
  ],
  pro: [
    'posts.advanced',
    'social.multiple',
    'analytics.advanced',
    'ai.content',
    'scheduling.advanced'
  ],
  enterprise: [
    'posts.unlimited',
    'social.unlimited',
    'analytics.premium',
    'ai.premium',
    'whitelabel',
    'api.access'
  ]
};
```

#### Middleware de Protection (Frontend)

```javascript
// ProtectedRoute.js
import React from 'react';
import { Navigate } from 'react-router-dom';
import { useAuth, useSubscription } from '../hooks';
import { FeatureGuard } from '../security/featureGuard';

export const ProtectedRoute = ({ 
  children, 
  requiredRole = 'User',
  requiredFeature = null,
  fallbackComponent = null 
}) => {
  const { user, isAuthenticated } = useAuth();
  const { subscription } = useSubscription();
  
  // Vérification d'authentification
  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }
  
  // Vérification des permissions
  const guard = new FeatureGuard(user.role, user.plan, subscription);
  
  if (requiredFeature) {
    const access = guard.canAccess(requiredFeature, requiredRole);
    
    if (!access.allowed) {
      // Composant de fallback ou redirection
      if (fallbackComponent) {
        return React.createElement(fallbackComponent, { 
          reason: access.reason,
          details: access 
        });
      }
      
      switch (access.reason) {
        case 'INSUFFICIENT_ROLE':
          return <Navigate to="/unauthorized" replace />;
        case 'PLAN_LIMITATION':
          return <Navigate to="/upgrade" replace state={{ feature: requiredFeature }} />;
        case 'USAGE_LIMIT_EXCEEDED':
          return <Navigate to="/usage-exceeded" replace state={{ feature: requiredFeature }} />;
        default:
          return <Navigate to="/access-denied" replace />;
      }
    }
  }
  
  return children;
};

// Utilisation
export const SocialMediaPage = () => (
  <ProtectedRoute 
    requiredFeature="social.multiple"
    fallbackComponent={UpgradePrompt}
  >
    <SocialMediaManager />
  </ProtectedRoute>
);
```

---

## ?? Sécurité Réseau

### ??? Protection HTTPS

```javascript
// Configuration stricte HTTPS
const secureApiConfig = {
  // Force HTTPS en production
  baseURL: process.env.NODE_ENV === 'production' 
    ? 'https://api.publimatik.com'
    : 'http://localhost:5000',
  
  // Timeout sécurisé
  timeout: 15000,
  
  // Headers de sécurité
  headers: {
    'X-Requested-With': 'XMLHttpRequest',
    'X-Content-Type-Options': 'nosniff',
    'X-Frame-Options': 'DENY',
    'X-XSS-Protection': '1; mode=block',
    'Strict-Transport-Security': 'max-age=31536000; includeSubDomains',
    'Content-Security-Policy': "default-src 'self'; img-src 'self' data: https:; script-src 'self'"
  }
};
```

### ?? Protection CSRF

```javascript
// csrfProtection.js
export class CSRFProtection {
  constructor() {
    this.token = null;
    this.loadToken();
  }
  
  async loadToken() {
    try {
      const response = await api.get('/api/security/csrf-token');
      this.token = response.data.token;
      
      // Ajouter le token aux requêtes
      api.defaults.headers.common['X-CSRF-Token'] = this.token;
    } catch (error) {
      console.error('Erreur chargement token CSRF:', error);
    }
  }
  
  getToken() {
    return this.token;
  }
  
  refreshToken() {
    return this.loadToken();
  }
}

// Usage dans les formulaires
export const SecureForm = ({ onSubmit, children }) => {
  const [csrfToken, setCsrfToken] = useState('');
  
  useEffect(() => {
    const protection = new CSRFProtection();
    protection.loadToken().then(() => {
      setCsrfToken(protection.getToken());
    });
  }, []);
  
  const handleSubmit = (formData) => {
    onSubmit({
      ...formData,
      _token: csrfToken
    });
  };
  
  return (
    <form onSubmit={handleSubmit}>
      <input type="hidden" name="_token" value={csrfToken} />
      {children}
    </form>
  );
};
```

### ? Rate Limiting Côté Client

```javascript
// rateLimiter.js
export class ClientRateLimit {
  constructor(maxRequests = 100, timeWindow = 60000) {
    this.maxRequests = maxRequests;
    this.timeWindow = timeWindow;
    this.requests = [];
  }
  
  canMakeRequest() {
    const now = Date.now();
    
    // Nettoyer les anciennes requêtes
    this.requests = this.requests.filter(
      timestamp => now - timestamp < this.timeWindow
    );
    
    // Vérifier la limite
    if (this.requests.length >= this.maxRequests) {
      const oldestRequest = Math.min(...this.requests);
      const waitTime = this.timeWindow - (now - oldestRequest);
      
      return {
        allowed: false,
        waitTime,
        message: `Trop de requêtes. Réessayez dans ${Math.ceil(waitTime/1000)}s`
      };
    }
    
    this.requests.push(now);
    return { allowed: true };
  }
}

// Intercepteur Axios avec rate limiting
const rateLimiter = new ClientRateLimit(50, 60000); // 50 req/min

api.interceptors.request.use((config) => {
  const rateCheck = rateLimiter.canMakeRequest();
  
  if (!rateCheck.allowed) {
    return Promise.reject(new Error(rateCheck.message));
  }
  
  return config;
});
```

---

## ?? Sécurité Stripe

### ?? Gestion Sécurisée des Paiements

```javascript
// stripeSecurityWrapper.js
export class StripeSecurityWrapper {
  constructor(stripePublicKey) {
    this.stripe = null;
    this.elements = null;
    this.init(stripePublicKey);
  }
  
  async init(publicKey) {
    // Vérifier que la clé publique est valide
    if (!publicKey || !publicKey.startsWith('pk_')) {
      throw new Error('Clé Stripe publique invalide');
    }
    
    // Charger Stripe de manière sécurisée
    const stripe = await loadStripe(publicKey, {
      // Options de sécurité
      stripeAccount: null,
      locale: 'fr'
    });
    
    this.stripe = stripe;
  }
  
  createSecurePaymentElement(options = {}) {
    const appearance = {
      theme: 'stripe',
      variables: {
        colorPrimary: '#007acc',
        colorBackground: '#ffffff',
        colorText: '#30313d',
        colorDanger: '#df1b41',
        fontFamily: 'system-ui, sans-serif',
        spacingUnit: '2px',
        borderRadius: '4px'
      }
    };
    
    const secureOptions = {
      mode: 'payment',
      amount: options.amount,
      currency: options.currency || 'eur',
      appearance,
      // Prévention de la fraude
      setup_future_usage: null,
      ...options
    };
    
    this.elements = this.stripe.elements(secureOptions);
    
    return this.elements.create('payment', {
      layout: 'tabs'
    });
  }
  
  async confirmPayment(clientSecret, returnUrl) {
    if (!this.stripe || !clientSecret) {
      throw new Error('Configuration Stripe incomplète');
    }
    
    // Confirmation sécurisée
    const { error, paymentIntent } = await this.stripe.confirmPayment({
      elements: this.elements,
      clientSecret,
      confirmParams: {
        return_url: returnUrl,
        // Métadonnées de sécurité
        receipt_email: null,
        setup_future_usage: 'off_session'
      }
    });
    
    if (error) {
      // Log sécurisé des erreurs (sans exposer de données sensibles)
      console.error('Erreur paiement Stripe:', {
        type: error.type,
        code: error.code,
        message: error.message
      });
      
      throw new Error(this.getSecureErrorMessage(error));
    }
    
    return paymentIntent;
  }
  
  getSecureErrorMessage(error) {
    const secureMessages = {
      'card_declined': 'Votre carte a été déclinée',
      'expired_card': 'Votre carte a expiré',
      'incorrect_cvc': 'Le code CVC est incorrect',
      'processing_error': 'Une erreur de traitement est survenue',
      'insufficient_funds': 'Fonds insuffisants'
    };
    
    return secureMessages[error.code] || 'Erreur de paiement. Veuillez réessayer.';
  }
}

// Composant de paiement sécurisé
export const SecurePaymentForm = ({ amount, onSuccess, onError }) => {
  const [isProcessing, setIsProcessing] = useState(false);
  const [stripeWrapper, setStripeWrapper] = useState(null);
  const [paymentElement, setPaymentElement] = useState(null);
  const paymentElementRef = useRef(null);
  
  useEffect(() => {
    const initStripe = async () => {
      try {
        const wrapper = new StripeSecurityWrapper(
          process.env.REACT_APP_STRIPE_PUBLIC_KEY
        );
        
        const element = wrapper.createSecurePaymentElement({
          amount: amount * 100, // Conversion en centimes
          currency: 'eur'
        });
        
        element.mount(paymentElementRef.current);
        
        setStripeWrapper(wrapper);
        setPaymentElement(element);
      } catch (error) {
        onError('Erreur initialisation paiement');
      }
    };
    
    initStripe();
  }, [amount]);
  
  const handleSubmit = async (event) => {
    event.preventDefault();
    
    if (!stripeWrapper || isProcessing) return;
    
    setIsProcessing(true);
    
    try {
      // Créer le PaymentIntent côté serveur
      const response = await api.post('/api/subscriptions/create-payment-intent', {
        amount: amount * 100,
        currency: 'eur'
      });
      
      const { client_secret } = response.data;
      
      // Confirmer le paiement
      const result = await stripeWrapper.confirmPayment(
        client_secret,
        `${window.location.origin}/payment-success`
      );
      
      onSuccess(result);
      
    } catch (error) {
      onError(error.message);
    } finally {
      setIsProcessing(false);
    }
  };
  
  return (
    <form onSubmit={handleSubmit} className="secure-payment-form">
      <div ref={paymentElementRef} className="payment-element" />
      
      <button 
        type="submit" 
        disabled={isProcessing}
        className="pay-button"
      >
        {isProcessing ? 'Traitement...' : `Payer ${amount}€`}
      </button>
      
      <div className="security-badges">
        <span>?? Paiement sécurisé par Stripe</span>
        <span>??? Données chiffrées SSL</span>
      </div>
    </form>
  );
};
```

---

## ?? Validation des Données

### ??? Validation Côté Client

```javascript
// validators.js
export const validators = {
  email: (value) => {
    const emailRegex = /^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$/;
    if (!emailRegex.test(value)) {
      return 'Format email invalide';
    }
    return null;
  },
  
  password: (value) => {
    const errors = [];
    
    if (value.length < 8) {
      errors.push('Minimum 8 caractères');
    }
    
    if (!/[a-z]/.test(value)) {
      errors.push('Au moins une minuscule');
    }
    
    if (!/[A-Z]/.test(value)) {
      errors.push('Au moins une majuscule');
    }
    
    if (!/\d/.test(value)) {
      errors.push('Au moins un chiffre');
    }
    
    if (!/[!@#$%^&*()_+\-=\[\]{};':"\\|,.<>\/?]/.test(value)) {
      errors.push('Au moins un caractère spécial');
    }
    
    return errors.length > 0 ? errors : null;
  },
  
  postContent: (value) => {
    // Sanitisation basique
    const sanitized = value
      .replace(/<script\b[^<]*(?:(?!<\/script>)<[^<]*)*<\/script>/gi, '')
      .replace(/javascript:/gi, '')
      .replace(/on\w+="[^"]*"/gi, '');
    
    if (sanitized !== value) {
      return 'Contenu potentiellement dangereux détecté';
    }
    
    if (value.length > 2000) {
      return 'Contenu trop long (max 2000 caractères)';
    }
    
    return null;
  },
  
  url: (value) => {
    try {
      new URL(value);
      
      // Vérifier les protocoles autorisés
      if (!value.startsWith('https://') && !value.startsWith('http://')) {
        return 'Seuls HTTP et HTTPS sont autorisés';
      }
      
      return null;
    } catch {
      return 'URL invalide';
    }
  },
  
  fileName: (value) => {
    // Caractères dangereux
    const dangerousChars = /[<>:"/\\|?*\x00-\x1f]/;
    if (dangerousChars.test(value)) {
      return 'Nom de fichier contient des caractères interdits';
    }
    
    // Extensions interdites
    const forbiddenExtensions = /\.(exe|bat|cmd|com|pif|scr|vbs|js|jar|php)$/i;
    if (forbiddenExtensions.test(value)) {
      return 'Type de fichier non autorisé';
    }
    
    return null;
  }
};

// Hook de validation
export const useValidation = (rules) => {
  const [errors, setErrors] = useState({});
  
  const validate = (field, value) => {
    const rule = rules[field];
    if (!rule) return true;
    
    const error = rule(value);
    
    setErrors(prev => ({
      ...prev,
      [field]: error
    }));
    
    return !error;
  };
  
  const validateAll = (data) => {
    const newErrors = {};
    let isValid = true;
    
    Object.keys(rules).forEach(field => {
      const error = rules[field](data[field] || '');
      if (error) {
        newErrors[field] = error;
        isValid = false;
      }
    });
    
    setErrors(newErrors);
    return isValid;
  };
  
  const clearErrors = (field) => {
    if (field) {
      setErrors(prev => ({ ...prev, [field]: null }));
    } else {
      setErrors({});
    }
  };
  
  return {
    errors,
    validate,
    validateAll,
    clearErrors,
    isValid: Object.keys(errors).length === 0
  };
};
```

### ?? Sanitisation des Données

```javascript
// sanitizer.js
export class DataSanitizer {
  static sanitizeHTML(input) {
    // Supprimer les balises dangereuses
    let sanitized = input
      .replace(/<script\b[^<]*(?:(?!<\/script>)<[^<]*)*<\/script>/gi, '')
      .replace(/<iframe\b[^<]*(?:(?!<\/iframe>)<[^<]*)*<\/iframe>/gi, '')
      .replace(/<object\b[^<]*(?:(?!<\/object>)<[^<]*)*<\/object>/gi, '')
      .replace(/<embed\b[^<]*(?:(?!<\/embed>)<[^<]*)*<\/embed>/gi, '')
      .replace(/<link\b[^<]*>/gi, '')
      .replace(/<meta\b[^<]*>/gi, '');
    
    // Supprimer les attributs dangereux
    sanitized = sanitized
      .replace(/on\w+\s*=\s*["'][^"']*["']/gi, '')
      .replace(/javascript:/gi, '')
      .replace(/data:/gi, '');
    
    return sanitized;
  }
  
  static sanitizeInput(input, type = 'text') {
    if (typeof input !== 'string') return input;
    
    switch (type) {
      case 'email':
        return input.toLowerCase().trim();
      
      case 'url':
        return input.trim();
      
      case 'filename':
        return input
          .replace(/[<>:"/\\|?*\x00-\x1f]/g, '')
          .trim();
      
      case 'html':
        return this.sanitizeHTML(input);
      
      case 'text':
      default:
        return input
          .replace(/[<>]/g, '')
          .trim();
    }
  }
  
  static sanitizeObject(obj, rules = {}) {
    const sanitized = {};
    
    Object.keys(obj).forEach(key => {
      const value = obj[key];
      const rule = rules[key] || 'text';
      
      if (Array.isArray(value)) {
        sanitized[key] = value.map(item => 
          typeof item === 'string' ? this.sanitizeInput(item, rule) : item
        );
      } else if (typeof value === 'string') {
        sanitized[key] = this.sanitizeInput(value, rule);
      } else {
        sanitized[key] = value;
      }
    });
    
    return sanitized;
  }
}

// Exemple d'utilisation
const createPost = async (postData) => {
  // Sanitisation avant envoi
  const sanitizedData = DataSanitizer.sanitizeObject(postData, {
    title: 'text',
    content: 'html',
    tags: 'text',
    imageUrl: 'url'
  });
  
  return await api.post('/api/posts', sanitizedData);
};
```

---

## ?? Monitoring & Audit

### ?? Logging Sécurisé

```javascript
// secureLogger.js
export class SecureLogger {
  constructor(level = 'info') {
    this.level = level;
    this.levels = { error: 0, warn: 1, info: 2, debug: 3 };
  }
  
  log(level, message, context = {}) {
    if (this.levels[level] > this.levels[this.level]) return;
    
    const logEntry = {
      timestamp: new Date().toISOString(),
      level: level.toUpperCase(),
      message: this.sanitizeMessage(message),
      context: this.sanitizeContext(context),
      userAgent: navigator.userAgent,
      url: window.location.href,
      userId: this.getCurrentUserId()
    };
    
    // Envoyer au serveur de logs sécurisé
    this.sendToServer(logEntry);
    
    // Log local en développement
    if (process.env.NODE_ENV === 'development') {
      console[level](logEntry);
    }
  }
  
  sanitizeMessage(message) {
    // Supprimer les informations sensibles
    return message
      .replace(/password[=:]\s*\S+/gi, 'password=***')
      .replace(/token[=:]\s*\S+/gi, 'token=***')
      .replace(/key[=:]\s*\S+/gi, 'key=***')
      .replace(/secret[=:]\s*\S+/gi, 'secret=***');
  }
  
  sanitizeContext(context) {
    const sanitized = { ...context };
    
    // Supprimer les champs sensibles
    const sensitiveFields = [
      'password', 'token', 'secret', 'key', 
      'accessToken', 'refreshToken', 'privateKey'
    ];
    
    sensitiveFields.forEach(field => {
      if (sanitized[field]) {
        sanitized[field] = '***';
      }
    });
    
    return sanitized;
  }
  
  getCurrentUserId() {
    try {
      const userData = JSON.parse(localStorage.getItem('user_data') || '{}');
      return userData.id || 'anonymous';
    } catch {
      return 'anonymous';
    }
  }
  
  async sendToServer(logEntry) {
    try {
      await api.post('/api/security/logs', logEntry);
    } catch (error) {
      // Fallback - stocker localement si l'envoi échoue
      this.storeLocally(logEntry);
    }
  }
  
  storeLocally(logEntry) {
    try {
      const logs = JSON.parse(localStorage.getItem('pending_logs') || '[]');
      logs.push(logEntry);
      
      // Garder seulement les 100 derniers logs
      if (logs.length > 100) {
        logs.splice(0, logs.length - 100);
      }
      
      localStorage.setItem('pending_logs', JSON.stringify(logs));
    } catch (error) {
      console.error('Erreur stockage logs local:', error);
    }
  }
  
  // Méthodes utilitaires
  error(message, context) { this.log('error', message, context); }
  warn(message, context) { this.log('warn', message, context); }
  info(message, context) { this.log('info', message, context); }
  debug(message, context) { this.log('debug', message, context); }
}

// Instance globale
export const logger = new SecureLogger('info');
```

### ?? Détection d'Anomalies

```javascript
// anomalyDetector.js
export class AnomalyDetector {
  constructor() {
    this.patterns = new Map();
    this.thresholds = {
      requestRate: 10, // req/min max
      errorRate: 5,    // erreurs/min max
      loginAttempts: 3 // tentatives/5min max
    };
  }
  
  trackRequest(endpoint, status) {
    const now = Date.now();
    const minute = Math.floor(now / 60000);
    
    // Suivre les requêtes par minute
    const requestKey = `requests_${minute}`;
    this.incrementCounter(requestKey);
    
    // Suivre les erreurs
    if (status >= 400) {
      const errorKey = `errors_${minute}`;
      this.incrementCounter(errorKey);
    }
    
    // Détecter les anomalies
    this.detectAnomalies(minute);
  }
  
  trackLoginAttempt(success, userId) {
    const now = Date.now();
    const fiveMinutes = Math.floor(now / 300000);
    
    if (!success) {
      const failKey = `login_fails_${userId}_${fiveMinutes}`;
      this.incrementCounter(failKey);
      
      // Vérifier le seuil
      if (this.getCounter(failKey) > this.thresholds.loginAttempts) {
        this.reportAnomaly('BRUTE_FORCE_LOGIN', {
          userId,
          attempts: this.getCounter(failKey),
          timeWindow: '5 minutes'
        });
      }
    }
  }
  
  incrementCounter(key) {
    this.patterns.set(key, (this.patterns.get(key) || 0) + 1);
  }
  
  getCounter(key) {
    return this.patterns.get(key) || 0;
  }
  
  detectAnomalies(minute) {
    const requestCount = this.getCounter(`requests_${minute}`);
    const errorCount = this.getCounter(`errors_${minute}`);
    
    // Taux de requêtes anormal
    if (requestCount > this.thresholds.requestRate) {
      this.reportAnomaly('HIGH_REQUEST_RATE', {
        rate: requestCount,
        threshold: this.thresholds.requestRate,
        timeWindow: '1 minute'
      });
    }
    
    // Taux d'erreurs anormal
    if (errorCount > this.thresholds.errorRate) {
      this.reportAnomaly('HIGH_ERROR_RATE', {
        rate: errorCount,
        threshold: this.thresholds.errorRate,
        timeWindow: '1 minute'
      });
    }
  }
  
  reportAnomaly(type, details) {
    const anomaly = {
      type,
      timestamp: new Date().toISOString(),
      details,
      userAgent: navigator.userAgent,
      ip: 'client-side', // Sera remplacé côté serveur
      userId: this.getCurrentUserId()
    };
    
    logger.warn('Anomalie détectée', anomaly);
    
    // Envoyer au serveur pour analyse
    this.sendAnomalyReport(anomaly);
  }
  
  async sendAnomalyReport(anomaly) {
    try {
      await api.post('/api/security/anomalies', anomaly);
    } catch (error) {
      console.error('Erreur envoi rapport anomalie:', error);
    }
  }
  
  getCurrentUserId() {
    try {
      const userData = JSON.parse(localStorage.getItem('user_data') || '{}');
      return userData.id || 'anonymous';
    } catch {
      return 'anonymous';
    }
  }
}

// Instance globale
export const anomalyDetector = new AnomalyDetector();

// Intégration avec Axios
api.interceptors.response.use(
  (response) => {
    anomalyDetector.trackRequest(
      response.config.url,
      response.status
    );
    return response;
  },
  (error) => {
    anomalyDetector.trackRequest(
      error.config?.url || 'unknown',
      error.response?.status || 0
    );
    return Promise.reject(error);
  }
);
```

---

## ?? Bonnes Pratiques

### ? Checklist de Sécurité Frontend

#### ?? Authentification
- [ ] JWT stocké de manière sécurisée (pas dans localStorage pour données sensibles)
- [ ] Refresh token avec rotation automatique
- [ ] Expiration des tokens gérée automatiquement
- [ ] Déconnexion automatique après inactivité
- [ ] Validation côté client avant envoi au serveur

#### ??? Protection des Données
- [ ] Sanitisation de toutes les entrées utilisateur
- [ ] Validation stricte des formats (email, URL, etc.)
- [ ] Pas de données sensibles dans les logs
- [ ] Chiffrement des données critiques en localStorage
- [ ] Nettoyage du cache/storage à la déconnexion

#### ?? Réseau
- [ ] HTTPS forcé en production
- [ ] Headers de sécurité configurés
- [ ] Validation des certificats SSL
- [ ] Protection contre CSRF
- [ ] Rate limiting côté client

#### ?? Paiements
- [ ] Intégration Stripe sécurisée (PCI DSS compliant)
- [ ] Jamais de données de carte côté client
- [ ] Validation des montants avant traitement
- [ ] Gestion sécurisée des erreurs de paiement
- [ ] Logs d'audit des transactions

#### ?? Monitoring
- [ ] Logs de sécurité configurés
- [ ] Détection d'anomalies active
- [ ] Alertes en cas d'incidents
- [ ] Audit trail des actions critiques
- [ ] Monitoring des performances

### ?? Réponse aux Incidents

#### Plan d'Action Sécuritaire

```javascript
// incidentResponse.js
export class IncidentResponse {
  static async handleSecurityIncident(incident) {
    const {
      type,
      severity,
      details,
      timestamp = new Date().toISOString()
    } = incident;
    
    // 1. Log immédiat
    logger.error(`Incident sécurité: ${type}`, {
      severity,
      details,
      timestamp
    });
    
    // 2. Actions selon le type
    switch (type) {
      case 'AUTH_COMPROMISE':
        await this.handleAuthCompromise(details);
        break;
      
      case 'DATA_BREACH':
        await this.handleDataBreach(details);
        break;
      
      case 'PAYMENT_FRAUD':
        await this.handlePaymentFraud(details);
        break;
      
      case 'BRUTE_FORCE':
        await this.handleBruteForce(details);
        break;
      
      default:
        await this.handleGenericIncident(incident);
    }
    
    // 3. Notification à l'équipe de sécurité
    await this.notifySecurityTeam(incident);
  }
  
  static async handleAuthCompromise(details) {
    // Déconnexion immédiate
    await authService.logout();
    
    // Invalider tous les tokens
    await api.post('/api/security/invalidate-all-tokens');
    
    // Redirection vers page sécurisée
    window.location.href = '/security-incident';
  }
  
  static async handleDataBreach(details) {
    // Chiffrer les données locales
    this.encryptLocalData();
    
    // Notifier l'utilisateur
    this.showSecurityAlert('Incident de sécurité détecté. Vos données sont protégées.');
  }
  
  static async handlePaymentFraud(details) {
    // Bloquer les paiements
    localStorage.setItem('payment_blocked', 'true');
    
    // Notification urgente
    this.showUrgentAlert('Activité suspecte détectée sur votre compte. Contactez le support.');
  }
  
  static showSecurityAlert(message) {
    // Affichage prioritaire de l'alerte
    const alertDiv = document.createElement('div');
    alertDiv.className = 'security-alert critical';
    alertDiv.innerHTML = `
      <div class="alert-content">
        ?? <strong>Alerte Sécurité</strong>
        <p>${message}</p>
        <button onclick="this.parentElement.parentElement.remove()">OK</button>
      </div>
    `;
    
    document.body.insertBefore(alertDiv, document.body.firstChild);
  }
}
```

### ?? Checklist de Déploiement Sécurisé

#### Production Ready
- [ ] Variables d'environnement sécurisées
- [ ] Pas de clés en dur dans le code
- [ ] Minification et obfuscation activées
- [ ] Source maps désactivées en production
- [ ] Console logs supprimés
- [ ] Headers de sécurité configurés
- [ ] HTTPS avec certificat valide
- [ ] CSP (Content Security Policy) configurée
- [ ] Monitoring de sécurité actif
- [ ] Plan de réponse aux incidents testé

---

## ?? Support Sécurité

### ?? Signalement d'Incident

Si vous détectez un problème de sécurité :

1. **Immédiatement** : security@publimatik.com
2. **Urgence** : +33 1 23 45 67 89
3. **Bug Bounty** : https://security.publimatik.com/bug-bounty

### ?? Ressources

- [OWASP Top 10](https://owasp.org/www-project-top-ten/)
- [Guide Sécurité JavaScript](https://cheatsheetseries.owasp.org/cheatsheets/JavaScript_Security_Cheat_Sheet.html)
- [Sécurité Stripe](https://stripe.com/docs/security)
- [CSP Generator](https://report-uri.com/home/generate)

---

**??? La sécurité est la responsabilité de tous. Restez vigilants !**