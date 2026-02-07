# 🔐 Configuration des Variables d'Environnement - Publimatik API

Ce guide explique comment configurer et utiliser les variables d'environnement pour sécuriser votre application Publimatik.

## 📁 Fichiers d'Environnement

L'application supporte trois environnements distincts :

- **`.env.development`** : Environnement de développement local
- **`.env.staging`** : Environnement de pré-production/test
- **`.env.production`** : Environnement de production

## 🚀 Installation et Configuration

### 1. Copier le Fichier Template

```bash
cp .env.template .env.development
```

### 2. Configurer les Variables

Éditez le fichier `.env.development` avec vos valeurs :

```bash
# Base de données PostgreSQL
DB_USER_ID=votre_utilisateur_db
DB_PASSWORD=votre_mot_de_passe_db
DB_SERVER=votre_serveur_db
DB_PORT=5432
DB_NAME=votre_nom_db

# Redis
REDIS_CONNECTION_STRING=localhost:6379

# RabbitMQ
RABBITMQ_CONNECTION_STRING=amqp://user:password@localhost:5672/
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=votre_user_rabbitmq
RABBITMQ_PASSWORD=votre_password_rabbitmq

# JWT
JWT_SECRET_KEY=votre_cle_secrete_jwt_minimum_32_caracteres
JWT_ISSUER=Publimatik
JWT_AUDIENCE=PublimatikApi

# Stripe
STRIPE_PUBLISHABLE_KEY=pk_test_votre_cle_publique
STRIPE_SECRET_KEY=sk_test_votre_cle_secrete
STRIPE_WEBHOOK_SECRET=whsec_votre_secret_webhook

# Plans Stripe
STRIPE_PLAN_FREE_PRICE_ID=price_votre_plan_gratuit
STRIPE_PLAN_BASIC_MONTHLY_PRICE_ID=price_votre_plan_basic_mensuel
# ... autres plans
```

## 🔄 Chargement Automatique

L'application charge automatiquement le bon fichier selon l'environnement :

- `ASPNETCORE_ENVIRONMENT=Development` → `.env.development`
- `ASPNETCORE_ENVIRONMENT=Staging` → `.env.staging`
- `ASPNETCORE_ENVIRONMENT=Production` → `.env.production`

## ✅ Variables Requises

Les variables suivantes sont **obligatoires** pour le démarrage :

### 🗄️ Base de Données
- `DB_USER_ID` : Nom d'utilisateur PostgreSQL
- `DB_PASSWORD` : Mot de passe PostgreSQL
- `DB_SERVER` : Serveur PostgreSQL
- `DB_PORT` : Port PostgreSQL (généralement 5432)
- `DB_NAME` : Nom de la base de données

### 🔄 Services Externes
- `REDIS_CONNECTION_STRING` : Connexion Redis
- `RABBITMQ_CONNECTION_STRING` : Connexion RabbitMQ

### 🔐 Sécurité
- `JWT_SECRET_KEY` : Clé secrète JWT (minimum 32 caractères)

### 💳 Stripe
- `STRIPE_PUBLISHABLE_KEY` : Clé publique Stripe
- `STRIPE_SECRET_KEY` : Clé secrète Stripe

## 🌍 Configuration par Environnement

### 🔧 Développement
```bash
# Configuration locale avec services Docker
REDIS_CONNECTION_STRING=localhost:6379
RABBITMQ_HOST=localhost
# Clés Stripe en mode test
STRIPE_PUBLISHABLE_KEY=pk_test_...
```

### 🧪 Staging
```bash
# Services externes de staging
REDIS_CONNECTION_STRING=staging-redis.example.com:6379
RABBITMQ_HOST=staging-rabbitmq.example.com
# Clés Stripe en mode test
STRIPE_PUBLISHABLE_KEY=pk_test_...
```

### 🚀 Production
```bash
# Services de production sécurisés
REDIS_CONNECTION_STRING=prod-redis-cluster.example.com:6379
RABBITMQ_HOST=prod-rabbitmq.example.com
# Clés Stripe en mode LIVE
STRIPE_PUBLISHABLE_KEY=pk_live_...
```

## 🛡️ Sécurité

### ✅ Bonnes Pratiques

1. **Jamais committer les fichiers .env** (déjà dans `.gitignore`)
2. **Utiliser des mots de passe forts** pour tous les services
3. **Rotation régulière des clés** JWT et Stripe
4. **Chiffrement au repos** pour les secrets sensibles

### 🔐 Génération de Clés JWT

```bash
# Générer une clé JWT sécurisée (64 caractères)
openssl rand -hex 32
```

### 🎯 Plans Stripe

Pour configurer les ID des plans Stripe :

1. Connectez-vous à votre tableau de bord Stripe
2. Allez dans **Produits** → **Vos produits**
3. Copiez les ID de prix (commençant par `price_`)
4. Mettez à jour les variables `STRIPE_PLAN_*_PRICE_ID`

## 🚨 Débogage

### Vérification des Variables

L'application affiche au démarrage :

```
✅ Fichier d'environnement chargé: .env.development
✅ Toutes les variables d'environnement requises sont présentes
```

### Variables Manquantes

Si des variables sont manquantes :

```
❌ Variables d'environnement manquantes:
   - DB_PASSWORD
   - STRIPE_SECRET_KEY
```

## 🔄 Migration depuis appsettings.json

Si vous migrez depuis l'ancien système avec des valeurs hardcodées dans `appsettings.json` :

1. Copiez vos valeurs actuelles dans le fichier `.env` approprié
2. Redémarrez l'application
3. Vérifiez que tout fonctionne correctement
4. Supprimez les valeurs hardcodées d'`appsettings.json`

## 📞 Support

En cas de problème :

1. Vérifiez que le fichier `.env` existe et est bien formaté
2. Assurez-vous que toutes les variables requises sont définies
3. Consultez les logs de l'application au démarrage
4. Utilisez l'environnement de développement pour tester

---

**⚠️ Important** : Ne partagez jamais vos fichiers `.env` ou vos clés secrètes. Utilisez toujours des valeurs différentes entre les environnements.
