# ? Démarrage Rapide SuperAdmin

Ce guide vous permet de configurer et tester les fonctionnalités SuperAdmin en moins de 5 minutes.

## ?? étape 1 : Démarrer l'API

```bash
# Démarrer l'API Publimatik
dotnet run --project Publimatik.Core.Api.csproj --environment Development
```

**? Vérification :** L'API doit étre accessible sur http://localhost:5000

## ?? étape 2 : Créer le Premier SuperAdmin

### Option A : Script Automatique (Recommandé)

```bash
# Linux/macOS
chmod +x scripts/create-superadmin.sh
./scripts/create-superadmin.sh admin@publimatik.com "Super Admin" "SecurePassword123!"

# Windows PowerShell
.\scripts\create-superadmin.ps1 -Email "admin@publimatik.com" -Name "Super Admin" -Password "SecurePassword123!"
```

### Option B : Manuel

1. **Créer le compte utilisatUS**
```bash
curl -X POST "http://localhost:5000/api/auth/register" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Super Admin",
    "email": "admin@publimatik.com", 
    "password": "SecurePassword123!"
  }'
```

2. **Promouvoir en SuperAdmin** (nécessite l'accés é la base de données)
```sql
-- SQLite (développement)
UPDATE Users SET Role = 'SuperAdmin' WHERE Email = 'admin@publimatik.com';

-- PostgreSQL (production)
UPDATE "Users" SET "Role" = 'SuperAdmin' WHERE "Email" = 'admin@publimatik.com';
```

## ?? étape 3 : Test de Connexion

```bash
# Test de connexion SuperAdmin
curl -X POST "http://localhost:5000/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{
    "email": "admin@publimatik.com",
    "password": "SecurePassword123!"
  }'
```

**Réponse attendue :**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
    "name": "Super Admin",
    "email": "admin@publimatik.com"
  }
}
```

## ?? étape 4 : Test des Endpoints SuperAdmin

### Option A : Script de Test Automatique
```bash
chmod +x scripts/test-superadmin-endpoints.sh
./scripts/test-superadmin-endpoints.sh
```

### Option B : Test Manuel
```bash
# 1. Récupérer le token JWT (remplacer YOUR_TOKEN)
export JWT_TOKEN="eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."

# 2. Tester la liste des utilisatUSs
curl -X GET "http://localhost:5000/api/superadmin/users?pageSize=5" \
  -H "Authorization: Bearer $JWT_TOKEN"

# 3. Tester les statistiques
curl -X GET "http://localhost:5000/api/superadmin/subscriptions/stats" \
  -H "Authorization: Bearer $JWT_TOKEN"

# 4. Tester les paramétres globaux
curl -X GET "http://localhost:5000/api/superadmin/settings/global" \
  -H "Authorization: Bearer $JWT_TOKEN"
```

## ?? étape 5 : Utiliser Postman

1. **Importer la collection**
   - Ouvrir Postman
   - Importer le fichier `postman/Publimatik-SuperAdmin-Collection.json`

2. **Configurer l'environnement**
   - Créer un nouvel environnement Postman
   - Variables requises :
     ```
     api_base_url: http://localhost:5000
     admin_email: admin@publimatik.com
     admin_password: SecurePassword123!
     ```

3. **Tester**
   - La collection s'authentifie automatiquement
   - Exécuter les requétes dans l'ordre souhaité

## ?? étape 6 : Configuration de Sécurité (Optionnel)

### IP Whitelisting
```json
// Dans appsettings.json
{
  "SuperAdmin": {
    "WhitelistedIPs": [
      "127.0.0.1",
      "192.168.1.0/24",
      "YOUR_VPN_IP"
    ]
  }
}
```

### Authentification 2FA
```sql
-- Activer 2FA pour le SuperAdmin
UPDATE "Users" SET "IsTwoFactorEnabled" = true WHERE "Email" = 'admin@publimatik.com';
```

## ?? Vérification Finale

### ? Checklist de Validation

- [ ] API démarrée et accessible
- [ ] Compte SuperAdmin créé et promu
- [ ] Connexion SuperAdmin fonctionnelle
- [ ] Token JWT récupéré avec succés
- [ ] Endpoints SuperAdmin accessibles
- [ ] Tests automatiques passent
- [ ] Collection Postman importée et fonctionnelle

### ?? Troubleshooting

| Probléme | Solution |
|----------|----------|
| API non accessible | Vérifier que `dotnet run` a démarré sans errUS |
| Connexion refusée | Vérifier email/mot de passe et réle SuperAdmin |
| "Unauthorized" | Vérifier que le token JWT est bien inclus dans l'header |
| "IP non autorisée" | Désactiver IP whitelisting ou ajouter votre IP |
| ErrUS base de données | Vérifier la chaéne de connexion dans appsettings.json |

## ?? Prochaines étapes

Une fois la configuration terminée :

1. **Explorez la documentation compléte** : `docs/SUPERADMIN_USAGE.md`
2. **Consultez les logs d'audit** pour voir l'activité
3. **Configurez la sécurité** selon vos besoins
4. **Testez les fonctionnalités critiques** (impersonation, suppression)

---

**?? Important :** Cette configuration est pour le développement. En production :
- Utilisez des mots de passe complexes
- Configurez HTTPS
- Activez IP whitelisting
- Activez l'authentification 2FA
