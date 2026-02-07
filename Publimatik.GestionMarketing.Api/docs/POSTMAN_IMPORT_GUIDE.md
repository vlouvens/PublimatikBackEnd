# ?? Guide d'Importation et d'Utilisation de la Collection Postman

## ?? Collection Mise à Jour
La collection **Publimatik API Complete Collection v2.0** contient maintenant **tous les endpoints** de votre API :

### ? Nouveaux Endpoints Ajoutés
- ?? **Social Media Management** : Connexion comptes, publication multi-plateforme
- ?? **Media Management** : Upload de fichiers volumineux par chunks
- ??? **Features Management** : Vérification des fonctionnalités par plan
- ?? **Calendar Management** : Visualisation du planning de publication
- ?? **Content Ideas** : Génération d'idées de contenu IA
- ?? **System Health** : Monitoring et diagnostics

---

## ?? Instructions d'Importation dans Postman

### Méthode 1 : Import Direct depuis le Fichier

1. **Ouvrir Postman**
   ```
   Lancez l'application Postman Desktop ou Web
   ```

2. **Importer la Collection**
   - Cliquez sur **"Import"** en haut à gauche
   - Sélectionnez **"Upload Files"**
   - Naviguez vers : `postman/Publimatik-Complete-API-Collection.json`
   - Cliquez **"Import"**

3. **Vérifier l'Importation**
   - La collection **"Publimatik API Complete Collection"** apparaît dans le sidebar
   - Vérifiez la présence de **8 dossiers principaux** :
     - ?? Authentication & Users
     - ?? Posts Management  
     - ?? Social Media Management
     - ?? Media Management
     - ?? Subscription Management
     - ?? Calendar Management
     - ?? Content Ideas
     - ?? SuperAdmin (Admin Only)
     - ?? System & Health

### Méthode 2 : Import depuis URL (si hébergé)

1. Dans Postman ? **"Import"**
2. Sélectionnez **"Link"**
3. Collez l'URL du fichier JSON
4. Cliquez **"Continue"** puis **"Import"**

---

## ?? Configuration de l'Environnement

### 1. Créer un Nouvel Environnement

1. **Créer l'Environnement**
   - Dans Postman, cliquez sur **"Environments"** (icône engrenage)
   - Cliquez **"Add"** ou **"Create Environment"**
   - Nommez-le : **"Publimatik Development"**

2. **Configurer les Variables**
   ```json
   {
     "api_base_url": "http://localhost:5000",
     "admin_email": "admin@publimatik.com",
     "admin_password": "SecurePassword123!",
     "user_email": "user@example.com",
     "user_password": "UserPassword123!",
     "jwt_token": "",
     "refresh_token": "",
     "current_user_id": "",
     "post_id": "",
     "social_post_id": "",
     "social_account_id": "",
     "upload_session_id": "",
     "media_id": "",
     "user_id_to_delete": "",
     "user_id_to_impersonate": ""
   }
   ```

3. **Sauvegarder l'Environnement**
   - Cliquez **"Save"** pour enregistrer les variables

### 2. Activer l'Environnement

1. Dans le menu déroulant en haut à droite de Postman
2. Sélectionnez **"Publimatik Development"**
3. L'environnement est maintenant actif (vous verrez son nom affiché)

---

## ?? Authentification Automatique

### Connexion Automatique Intégrée

La collection inclut un **script de pré-requête automatique** qui :

? **Vérifie le token JWT** avant chaque requête  
? **Se connecte automatiquement** si le token est expiré  
? **Sauvegarde les tokens** dans l'environnement  
? **Gère le rafraîchissement** des tokens  

### Comment Ça Marche

1. **Premier Lancement** : Le script détecte l'absence de token
2. **Connexion Auto** : Utilise `admin_email` et `admin_password`
3. **Sauvegarde** : Stocke `jwt_token`, `refresh_token`, `user_id`
4. **Réutilisation** : Les requêtes suivantes utilisent le token sauvegardé

### Configuration Manuelle (Optionnelle)

Si vous préférez vous connecter manuellement :

1. **Exécutez** ? ?? Authentication & Users ? **"Login User"**
2. Le token sera automatiquement sauvegardé dans l'environnement
3. Toutes les autres requêtes utiliseront ce token

---

## ?? Guide d'Utilisation par Module

### ?? Module Authentication & Users

**Ordre recommandé :**
1. `Register New User` (pour créer un compte de test)
2. `Login User` (pour obtenir un token)
3. `Get Current User Profile` (pour vérifier les infos)
4. `Update User Profile` (pour modifier le profil)

### ?? Module Posts Management

**Workflow typique :**
1. `Get All Posts` (voir les posts existants)
2. `Create New Post` (créer un nouveau post)
3. `Get Post by ID` (vérifier le post créé)
4. `Update Post` (modifier le post)
5. `Delete Post` (supprimer si nécessaire)

### ?? Module Social Media Management

**Configuration initiale :**
1. `Get Supported Platforms` (voir les plateformes disponibles)
2. `Connect Social Media Account` (connecter un compte)
3. `Get Connected Accounts` (vérifier la connexion)

**Gestion des posts :**
1. `Create Social Media Post` (programmer un post multi-plateforme)
2. `Get Social Media Posts` (voir tous les posts)
3. `Publish Post Immediately` (publier maintenant)
4. `Get Publishing Statistics` (voir les stats)

### ?? Module Media Management

**Upload Simple :**
- `Simple Upload (< 10MB)` pour les petits fichiers

**Upload Volumineux :**
1. `Initiate Large Upload` (démarrer l'upload)
2. `Upload Chunk` (répéter pour chaque chunk)
3. `Complete Upload` (finaliser)
4. `Get Upload Status` (vérifier le progrès)

### ?? Module SuperAdmin

?? **Requis** : Compte avec rôle `SuperAdmin`

**Gestion des utilisatUSs :**
1. `Get All Users (Admin)` (lister tous les utilisatUSs)
2. `Delete User (Admin)` (supprimer un utilisatUS)
3. `Impersonate User (Admin)` (prendre l'identité d'un utilisatUS)

**Administration système :**
1. `Get Global Settings (Admin)` (voir la configuration)
2. `Update Global Settings (Admin)` (modifier la configuration)
3. `Get Audit Logs (Admin)` (voir les logs d'audit)

---

## ?? Tests et Validation

### Séquence de Test Complète

1. **Santé du Système**
   ```
   ?? System & Health ? Health Check
   ```

2. **Authentification**
   ```
   ?? Authentication & Users ? Register New User
   ?? Authentication & Users ? Login User
   ```

3. **Gestion du Contenu**
   ```
   ?? Posts Management ? Create New Post
   ?? Social Media Management ? Create Social Media Post
   ```

4. **Upload de Médias**
   ```
   ?? Media Management ? Simple Upload
   ```

5. **Fonctionnalités Avancées**
   ```
   ??? Features Management ? Get User Features
   ?? Calendar Management ? Get Calendar View
   ?? Content Ideas ? Get Content Ideas
   ```

### Variables Automatiques

La collection met automatiquement à jour ces variables :
- `jwt_token` : Token d'authentification
- `refresh_token` : Token de rafraîchissement
- `current_user_id` : ID de l'utilisatUS connecté
- `post_id` : ID du dernier post créé
- `social_post_id` : ID du dernier post social créé
- `media_id` : ID du dernier fichier uploadé

---

## ?? Troubleshooting

### Problème : "Token manquant"

**Solution :**
1. Vérifiez que l'environnement **"Publimatik Development"** est sélectionné
2. Exécutez manuellement **"Login User"**
3. Vérifiez que `jwt_token` est bien rempli dans l'environnement

### Problème : "API Server non accessible"

**Vérifications :**
1. L'API est démarrée sur `http://localhost:5000`
2. La variable `api_base_url` est correcte
3. Testez avec **"Health Check"** (sans authentification)

### Problème : "403 Forbidden" sur SuperAdmin

**Solution :**
1. Assurez-vous d'utiliser un compte avec rôle `SuperAdmin`
2. Créez un SuperAdmin avec le script : `scripts/create-superadmin.ps1`

### Problème : Upload de fichiers

**Solutions :**
1. **Petits fichiers** : Utilisez `Simple Upload (< 10MB)`
2. **Gros fichiers** : Utilisez le workflow `Initiate ? Chunk ? Complete`
3. Vérifiez la taille maximale configurée dans l'API

---

## ?? Fonctionnalités Avancées

### Scripts de Test Automatisés

La collection inclut des **scripts de test** qui :
- Vérifient automatiquement les codes de statut
- Sauvegardent les IDs importants
- Valident la structure des réponses
- Génèrent des logs informatifs

### Variables Dynamiques

Utilisez ces variables dans vos tests personnalisés :
```javascript
// Dans les scripts de test
pm.environment.set('dynamic_variable', responseJson.someValue);
pm.environment.get('saved_variable');

// Génération de dates futures
const futureDate = new Date();
futureDate.setHours(futureDate.getHours() + 24);
pm.environment.set('tomorrow_date', futureDate.toISOString());
```

### Collections Runners

Pour tester automatiquement tout le workflow :
1. **Collection Runner** ? Sélectionnez la collection
2. **Environment** ? Sélectionnez "Publimatik Development"  
3. **Run** ? Exécutez tous les tests séquentiellement

---

## ?? Prochaines Étapes

Après avoir importé la collection :

1. **? Testez la connexion** avec Health Check
2. **? Créez un compte de test** avec Register  
3. **? Explorez chaque module** selon vos besoins
4. **? Personnalisez l'environnement** pour vos données
5. **? Créez vos propres requêtes** basées sur ces modèles

---

**?? Votre collection Postman Publimatik API v2.0 est maintenant prête !**

*Collection complète avec 50+ endpoints, authentification automatique, et tests intégrés.*