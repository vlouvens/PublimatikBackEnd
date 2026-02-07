# ?? Guide Frontend Developer - Contrats API Publimatik

Documentation complète des contrats d'API, sécurité et configurations pour l'intégration frontend de Publimatik API v3.1

---

## ?? Table des Matières

1. [?? Configuration de Base](#?-configuration-de-base)
2. [?? Authentification](#-authentification)
3. [?? Gestion Utilisateurs](#-gestion-utilisateurs)
4. [?? Posts](#-posts)
5. [?? Médias Sociaux](#-médias-sociaux)
6. [?? Abonnements Stripe](#-abonnements-stripe)
7. [??? Upload Médias](#?-upload-médias)
8. [?? Calendrier](#-calendrier)
9. [?? Idées de Contenu](#-idées-de-contenu)
10. [?? SuperAdmin](#-superadmin)
11. [?? Analytics & Reports](#-analytics--reports)
12. [?? Système Multilingue](#-système-multilingue)
13. [?? Notifications](#-notifications)
14. [?? Templates](#?-templates)
15. [?? Webhooks](#-webhooks)
16. [?? Sécurité Avancée](#-sécurité-avancée)

---

## ?? Configuration de Base

### URL de Base et Environnements

```
Développement: https://localhost:5001
Staging:       https://api-staging.publimatik.com
Production:    https://api.publimatik.com
```

### Headers Requis

```http
Content-Type: application/json
Accept: application/json
Authorization: Bearer {JWT_TOKEN}
User-Agent: {YOUR_APP_NAME}/{VERSION}
```

### Configuration d'Environnement

```json
{
  "API_BASE_URL": "https://localhost:5001",
  "API_TIMEOUT": 30000,
  "STRIPE_PUBLISHABLE_KEY": "pk_test_...",
  "SUPPORTED_LOCALES": ["fr", "en", "es", "de"],
  "DEFAULT_LOCALE": "fr",
  "MAX_UPLOAD_SIZE": "50MB",
  "SUPPORTED_FILE_TYPES": ["jpg", "jpeg", "png", "gif", "pdf"]
}
```

---

## ?? Authentification

**Base Route:** `/api/auth`  
**Tag Swagger:** `?? Authentication`

### POST `/api/auth/register` - Inscription

**Sécurité:** `AllowAnonymous`  
**Rate Limiting:** 5 tentatives / 15 minutes par IP

#### Contrat de Requête
```typescript
interface RegisterRequest {
  name: string;          // Requis, 2-255 caractères
  email: string;         // Requis, format email valide
  password: string;      // Requis, 8-128 caractères, complexité requise
  company?: string;      // Optionnel, max 255 caractères
}
```

#### Contrat de Réponse
```typescript
interface AuthResponse {
  success: boolean;
  token?: string;        // JWT access token (expires in 1h)
  refreshToken?: string; // Refresh token (expires in 7d)
  user?: AuthUserDto;
  expiresAt?: string;    // ISO date string
}

interface AuthUserDto {
  id: string;           // UUID
  name: string;
  email: string;
  role: string;         // "User" | "Admin" | "SuperAdmin"
  createdAt: string;    // ISO date
  company?: string;
  updatedAt?: string;
  lastLoginAt?: string;
}
```

#### Codes de Réponse
- `201 Created`: Inscription réussie
- `400 Bad Request`: Données invalides
- `409 Conflict`: Email déjà utilisé
- `429 Too Many Requests`: Rate limit atteint

---

### POST `/api/auth/login` - Connexion

**Sécurité:** `AllowAnonymous`  
**Rate Limiting:** 10 tentatives / 15 minutes par IP
**Protection:** Verrouillage compte après 5 tentatives échouées

#### Contrat de Requête
```typescript
interface LoginRequest {
  email: string;         // Requis, format email
  password: string;      // Requis
}
```

#### Contrat de Réponse
```typescript
interface AuthResponse {
  success: boolean;
  token?: string;        // JWT access token
  refreshToken?: string; // Refresh token
  user?: AuthUserDto;
  expiresAt?: string;
}
```

#### Codes de Réponse
- `200 OK`: Connexion réussie
- `400 Bad Request`: Données invalides
- `401 Unauthorized`: Identifiants incorrects
- `423 Locked`: Compte temporairement verrouillé
- `429 Too Many Requests`: Trop de tentatives

---

### POST `/api/auth/refresh-token` - Rafraîchir Token

**Sécurité:** `AllowAnonymous`

#### Contrat de Requête
```typescript
interface RefreshTokenRequest {
  refreshToken: string;  // Requis
}
```

#### Contrat de Réponse
```typescript
interface AuthResponse {
  success: boolean;
  token: string;         // Nouveau access token
  refreshToken: string;  // Nouveau refresh token
  expiresAt: string;
}
```

#### Codes de Réponse
- `200 OK`: Token rafraîchi
- `400 Bad Request`: Token manquant
- `401 Unauthorized`: Token invalide ou expiré

---

### POST `/api/auth/logout` - Déconnexion

**Sécurité:** `Bearer Token Required`

#### Contrat de Requête
```typescript
interface LogoutRequest {
  refreshToken?: string; // Optionnel
}
```

#### Codes de Réponse
- `200 OK`: Déconnexion réussie
- `401 Unauthorized`: Token invalide

---

## ?? Gestion Utilisateurs

**Base Route:** `/api/users`  
**Tag Swagger:** `?? Users`

### GET `/api/users/profile` - Profil Utilisateur

**Sécurité:** `Bearer Token Required`

#### Contrat de Réponse
```typescript
interface UserProfileResponse {
  id: string;
  name: string;
  email: string;
  company?: string;
  role: string;
  createdAt: string;
  updatedAt?: string;
  lastLoginAt?: string;
  preferences?: UserPreferences;
}

interface UserPreferences {
  language: string;
  timezone: string;
  notifications: NotificationSettings;
}
```

---

## ?? Posts

**Base Route:** `/api/posts`  
**Tag Swagger:** `?? Posts`

### GET `/api/posts` - Liste des Posts

**Sécurité:** `Bearer Token Required`

#### Paramètres de Requête
```typescript
interface PostsQueryParams {
  page?: number;         // Default: 1
  pageSize?: number;     // Default: 10, Max: 100
  status?: "Draft" | "Scheduled" | "Published" | "Failed" | "All";
  sortBy?: "CreatedDate" | "UpdatedDate" | "Title" | "Status";
  sortOrder?: "Asc" | "Desc";
  search?: string;       // Recherche dans titre et contenu
  tags?: string;         // Tags séparés par virgules
  fromDate?: string;     // ISO date
  toDate?: string;       // ISO date
}
```

#### Contrat de Réponse
```typescript
interface PagedPostsResponse {
  items: PostDto[];
  currentPage: number;
  totalItems: number;
  totalPages: number;
  pageSize: number;
  hasNext: boolean;
  hasPrevious: boolean;
}

interface PostDto {
  id: string;
  title: string;
  content: string;
  imageUrl?: string;
  status: string;
  createdAt: string;
  updatedAt?: string;
  scheduledDate?: string;
  publishedAt?: string;
  tags: string[];
  targetPlatforms: string[];
  engagement?: EngagementStats;
}
```

---

### POST `/api/posts` - Créer un Post

**Sécurité:** `Bearer Token Required`  
**Limite de Plan:** Vérification du quota selon l'abonnement

#### Contrat de Requête
```typescript
interface CreatePostRequest {
  title: string;           // Requis, max 500 caractères
  content: string;         // Requis, max 5000 caractères
  imageUrl?: string;       // URL valide
  scheduledDate?: string;  // ISO date, au moins 5 min dans le futur
  tags?: string[];         // Max 10 tags
  targetPlatforms?: string[]; // Plateformes supportées
  status?: "Draft" | "Scheduled"; // Default: "Draft"
}
```

#### Contrat de Réponse
```typescript
interface PostDto {
  id: string;
  title: string;
  content: string;
  imageUrl?: string;
  status: string;
  createdAt: string;
  scheduledDate?: string;
  tags: string[];
  targetPlatforms: string[];
}
```

#### Codes de Réponse
- `201 Created`: Post créé avec succès
- `400 Bad Request`: Données invalides
- `401 Unauthorized`: Token invalide
- `403 Forbidden`: Quota dépassé
- `422 Unprocessable Entity`: Contenu interdit détecté

---

## ?? Abonnements Stripe

**Base Route:** `/api/subscriptions`  
**Tag Swagger:** `?? Subscriptions`

### GET `/api/subscriptions/status` - Statut d'Abonnement

**Sécurité:** `Bearer Token Required`

#### Contrat de Réponse
```typescript
interface SubscriptionStatusResponse {
  userId: string;
  currentSubscription?: SubscriptionDto;
  availablePlans: SubscriptionPlanDto[];
  canUpgrade: boolean;
  canDowngrade: boolean;
  nextBillingDate?: string;
  nextBillingAmount?: number;
  trialInfo?: TrialInfoDto;
}

interface SubscriptionDto {
  id: string;
  planId: string;
  status: "active" | "canceled" | "past_due" | "trialing";
  billingInterval: "month" | "year";
  currentPeriodStart: string;
  currentPeriodEnd: string;
  cancelAtPeriodEnd: boolean;
}
```

---

### POST `/api/subscriptions/create` - Créer Abonnement

**Sécurité:** `Bearer Token Required`  
**Intégration:** Stripe Elements côté client requis

#### Contrat de Requête
```typescript
interface CreateStripeSubscriptionDto {
  planId: string;           // ID du plan Stripe
  paymentMethodId: string;  // Payment Method ID depuis Stripe
  billingInterval?: "month" | "year"; // Default: "month"
  startTrial?: boolean;     // Default: false
  trialDays?: number;       // Default: 14
  promoCode?: string;       // Code promotionnel optionnel
}
```

#### Contrat de Réponse
```typescript
interface StripeSubscriptionDetailsDto {
  subscriptionId: string;
  customerId: string;
  status: string;
  planName: string;
  amount: number;
  currency: string;
  billingInterval: string;
  currentPeriodStart: string;
  currentPeriodEnd: string;
  trialEnd?: string;
  nextInvoice?: InvoiceDto;
  paymentMethod?: PaymentMethodDto;
}
```

#### Codes de Réponse
- `201 Created`: Abonnement créé
- `400 Bad Request`: Données invalides ou erreur Stripe
- `402 Payment Required`: Paiement échoué
- `409 Conflict`: Abonnement existant

---

### GET `/api/subscriptions/can-use/{featureName}` - Vérifier Accès Fonctionnalité

**Sécurité:** `Bearer Token Required`

#### Contrat de Réponse
```typescript
interface FeatureAccessResponse {
  canUse: boolean;
  featureName: string;
  currentUsage: number;
  limit: number;           // -1 pour illimité
  usagePercentage: number;
  resetDate?: string;      // Quand le quota se remet à zéro
  requiredPlan?: string;   // Plan requis si accès refusé
}
```

#### Codes de Réponse
- `200 OK`: Informations d'accès retournées
- `404 Not Found`: Fonctionnalité inconnue

---

## ??? Upload Médias

**Base Route:** `/api/media`  
**Tag Swagger:** `??? Media`

### POST `/api/media/upload/simple` - Upload Simple

**Sécurité:** `Bearer Token Required`  
**Limite:** 10MB par fichier  
**Types:** jpg, jpeg, png, gif, pdf, mp4

#### Contrat de Requête
```typescript
FormData {
  File: File;              // Fichier à uploader
  Description?: string;    // Description optionnelle
  Tags?: string;          // Tags séparés par virgules
  Category?: string;      // Catégorie
}
```

#### Contrat de Réponse
```typescript
interface MediaUploadResponse {
  id: string;
  fileName: string;
  originalFileName: string;
  contentType: string;
  fileSize: number;
  url: string;             // URL publique du fichier
  thumbnailUrl?: string;   // URL miniature pour images
  metadata: MediaMetadata;
  createdAt: string;
}
```

---

### POST `/api/media/upload/initiate` - Upload par Chunks (Gros Fichiers)

**Sécurité:** `Bearer Token Required`  
**Limite:** 50MB par fichier

#### Contrat de Requête
```typescript
interface InitiateUploadRequest {
  fileName: string;
  contentType: string;
  fileSize: number;
  description?: string;
  tags?: string[];
}
```

#### Contrat de Réponse
```typescript
interface InitiateUploadResponse {
  sessionId: string;
  chunkSize: number;      // Taille recommandée des chunks
  totalChunks: number;
  expiresAt: string;
}
```

---

## ?? Analytics & Reports

**Base Route:** `/api/analytics`  
**Tag Swagger:** `?? Analytics`

### GET `/api/analytics/dashboard` - Dashboard Analytics

**Sécurité:** `Bearer Token Required`

#### Paramètres de Requête
```typescript
interface AnalyticsDashboardParams {
  period?: "today" | "week" | "month" | "quarter" | "year";
  startDate?: string;     // ISO date
  endDate?: string;       // ISO date
  platforms?: string[];   // Filtrer par plateformes
}
```

#### Contrat de Réponse
```typescript
interface AnalyticsDashboardDto {
  overview: OverviewMetrics;
  platformMetrics: PlatformMetric[];
  topContent: TopContentItem[];
  engagement: EngagementSummary;
  trends: TrendDataPoint[];
  generatedAt: string;
}

interface OverviewMetrics {
  totalPosts: number;
  publishedPosts: number;
  totalEngagement: number;
  avgEngagementRate: number;
  reachTotal: number;
  impressionsTotal: number;
}
```

---

## ?? Système Multilingue

**Base Route:** `/api/multilingual`  
**Tag Swagger:** `?? Multilingual`

### GET `/api/multilingual/languages` - Langues Supportées

**Sécurité:** `AllowAnonymous`

#### Contrat de Réponse
```typescript
interface SupportedLanguage {
  code: string;           // "fr", "en", "es", "de"
  label: string;          // "Français", "English"
  nativeName: string;     // "Français", "English"
  isActive: boolean;
  isDefault: boolean;
  direction: "ltr" | "rtl";
}
```

---

### GET `/api/multilingual/i18n` - Traductions

**Sécurité:** `Bearer Token Required`

#### Paramètres de Requête
```typescript
interface I18nQueryParams {
  locale: string;         // Code langue (fr, en, es, de)
  namespace?: string;     // "common", "ui", "errors"
  keys?: string[];        // Clés spécifiques
}
```

#### Contrat de Réponse
```typescript
interface I18nTranslations {
  [key: string]: string;  // Clé -> Traduction
}
```

---

## ?? SuperAdmin

**Base Route:** `/api/superadmin`  
**Tag Swagger:** `?? SuperAdmin`  
**Sécurité:** `Role: SuperAdmin Required`

### GET `/api/superadmin/dashboard` - Dashboard SuperAdmin

#### Contrat de Réponse
```typescript
interface SuperAdminDashboardDto {
  totalUsers: number;
  activeUsers: number;
  totalSubscriptions: number;
  monthlyRecurringRevenue: number;
  churnRate: number;
  usersByPlan: { [plan: string]: number };
  recentActivities: RecentActivityDto[];
  systemHealth: SystemHealthDto;
}
```

---

### GET `/api/superadmin/users` - Liste Utilisateurs

#### Paramètres de Requête
```typescript
interface UserListRequest {
  page?: number;
  pageSize?: number;       // Max: 100
  emailFilter?: string;
  role?: "User" | "Admin" | "SuperAdmin";
  fromDate?: string;
  toDate?: string;
  includeDeleted?: boolean;
}
```

---

## ?? Sécurité Avancée

### Authentification JWT

#### Structure du Token
```typescript
interface JWTPayload {
  sub: string;            // User ID
  email: string;
  role: string;
  name: string;
  iat: number;           // Issued at
  exp: number;           // Expires at
  jti: string;           // JWT ID pour révocation
}
```

#### Headers de Sécurité Requis
```http
Authorization: Bearer {JWT_TOKEN}
X-Request-ID: {UUID}          // Pour traçabilité
X-Client-Version: {VERSION}   // Version de votre app
User-Agent: {YOUR_APP}        // Identification client
```

---

### Rate Limiting

#### Limites par Endpoint

| Endpoint | Limite | Fenêtre |
|----------|--------|---------|
| `POST /auth/login` | 10 requêtes | 15 minutes |
| `POST /auth/register` | 5 requêtes | 15 minutes |
| `POST /auth/forgot-password` | 3 requêtes | 60 minutes |
| `GET /posts` | 100 requêtes | 1 minute |
| `POST /posts` | 20 requêtes | 1 minute |
| `POST /media/upload/*` | 10 requêtes | 1 minute |

#### Headers de Rate Limiting
```http
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 95
X-RateLimit-Reset: 1640995200
X-RateLimit-RetryAfter: 60    // Si limite atteinte
```

---

### Validation et Sanitisation

#### Règles de Validation
- **Email**: Format RFC 5322 + vérification domaine
- **Mot de passe**: Min 8 caractères, majuscule, minuscule, chiffre, caractère spécial
- **Texte**: Sanitisation HTML, détection XSS
- **Upload**: Vérification MIME type, scan antivirus
- **URLs**: Validation format + liste blanche domaines

#### Content Security Policy
```http
Content-Security-Policy: default-src 'self'; 
                        script-src 'self' js.stripe.com;
                        style-src 'self' 'unsafe-inline';
                        img-src 'self' data: https:;
                        connect-src 'self' api.stripe.com
```

---

### Gestion d'Erreurs Standards

#### Codes d'Erreur Personnalisés
```typescript
interface ApiError {
  error: {
    code: string;           // Code erreur unique
    message: string;        // Message utilisateur
    details?: string;       // Détails techniques
    field?: string;         // Champ en erreur
    timestamp: string;      // ISO date
    requestId: string;      // ID de traçabilité
  }
}
```

#### Codes d'Erreur Communs
- `AUTH_001`: Token manquant
- `AUTH_002`: Token invalide  
- `AUTH_003`: Token expiré
- `PLAN_001`: Quota dépassé
- `PLAN_002`: Fonctionnalité non disponible
- `FILE_001`: Format non supporté
- `FILE_002`: Fichier trop volumineux

---

### Configuration CORS Production

```javascript
// Configuration recommandée
{
  "origin": ["https://votre-domaine.com", "https://app.votre-domaine.com"],
  "methods": ["GET", "POST", "PUT", "DELETE", "OPTIONS"],
  "allowedHeaders": ["Content-Type", "Authorization", "X-Request-ID"],
  "credentials": true,
  "maxAge": 3600
}
```

---

## ?? Checklist d'Intégration

### ? Configuration Initiale
- [ ] URL de base configurée selon l'environnement
- [ ] Headers de sécurité configurés
- [ ] Gestion des erreurs implémentée
- [ ] Rate limiting côté client implémenté

### ? Authentification
- [ ] Flow JWT complet (login/refresh/logout)
- [ ] Stockage sécurisé des tokens
- [ ] Gestion de l'expiration automatique
- [ ] Redirections d'authentification

### ? Fonctionnalités Métier
- [ ] CRUD Posts avec validation
- [ ] Upload médias (simple + chunks)
- [ ] Vérification quotas par plan
- [ ] Intégration Stripe (si applicable)

### ? Sécurité
- [ ] Validation côté client implémentée
- [ ] Sanitisation des entrées utilisateur
- [ ] Protection CSRF si applicable
- [ ] Logging des erreurs sécurisé

### ? UX/UI
- [ ] Gestion des états de chargement
- [ ] Messages d'erreur utilisateur friendly
- [ ] Pagination et filtres
- [ ] Support multilingue si requis

---

**?? Cette documentation fournit tous les contrats nécessaires pour une intégration frontend robuste et sécurisée avec l'API Publimatik.**