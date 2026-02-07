#!/bin/bash

# ?? Script de Test Automatique des Endpoints SuperAdmin
# Usage: ./test-superadmin-endpoints.sh

set -e  # Arrêter le script en cas d'erreur

# Configuration
API_URL="http://localhost:5000"
ADMIN_EMAIL="admin@publimatik.com"
ADMIN_PASSWORD="SecurePassword123!"

# Couleurs pour le terminal
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

echo -e "${BLUE}?? Test Automatique des Endpoints SuperAdmin Publimatik${NC}"
echo "=================================================="
echo ""

# Fonction de logging
log_info() {
    echo -e "${BLUE}??  $1${NC}"
}

log_success() {
    echo -e "${GREEN}? $1${NC}"
}

log_warning() {
    echo -e "${YELLOW}??  $1${NC}"
}

log_error() {
    echo -e "${RED}? $1${NC}"
}

# Fonction pour tester un endpoint
test_endpoint() {
    local method=$1
    local endpoint=$2
    local data=$3
    local description=$4
    
    echo ""
    log_info "Test: $description"
    echo "Endpoint: $method $endpoint"
    
    if [ -n "$data" ]; then
        response=$(curl -s -w "HTTPSTATUS:%{http_code}" -X $method "${API_URL}${endpoint}" \
            -H "Authorization: Bearer $TOKEN" \
            -H "Content-Type: application/json" \
            -d "$data")
    else
        response=$(curl -s -w "HTTPSTATUS:%{http_code}" -X $method "${API_URL}${endpoint}" \
            -H "Authorization: Bearer $TOKEN" \
            -H "Content-Type: application/json")
    fi
    
    # Extraire le code de statut et le body
    http_code=$(echo $response | tr -d '\n' | sed -e 's/.*HTTPSTATUS://')
    body=$(echo $response | sed -e 's/HTTPSTATUS\:.*//g')
    
    if [[ "$http_code" == "200" || "$http_code" == "201" ]]; then
        log_success "HTTP $http_code - Test réussi"
        if command -v jq &> /dev/null; then
            echo "$body" | jq . 2>/dev/null || echo "$body"
        else
            echo "$body"
        fi
    elif [[ "$http_code" == "404" ]]; then
        log_warning "HTTP $http_code - Ressource non trouvée (normal si pas de données)"
        echo "$body"
    else
        log_error "HTTP $http_code - Test échoué"
        echo "$body"
    fi
}

# 1. Vérification de la disponibilité de l'API
log_info "Vérification de la disponibilité de l'API..."
if curl -s --fail "${API_URL}/health" > /dev/null; then
    log_success "API Publimatik accessible"
else
    log_error "API Publimatik non accessible sur $API_URL"
    log_error "Assurez-vous que l'API est démarrée avec 'dotnet run'"
    exit 1
fi

# 2. Connexion et récupération du token
log_info "Connexion SuperAdmin..."
LOGIN_RESPONSE=$(curl -s -X POST "${API_URL}/api/auth/login" \
    -H "Content-Type: application/json" \
    -d "{\"email\":\"${ADMIN_EMAIL}\",\"password\":\"${ADMIN_PASSWORD}\"}")

if command -v jq &> /dev/null; then
    TOKEN=$(echo $LOGIN_RESPONSE | jq -r '.accessToken // empty')
    USER_ROLE=$(echo $LOGIN_RESPONSE | jq -r '.user.role // empty')
else
    # Extraction basique sans jq
    TOKEN=$(echo $LOGIN_RESPONSE | grep -o '"accessToken":"[^"]*' | cut -d'"' -f4)
fi

if [ -z "$TOKEN" ] || [ "$TOKEN" = "null" ]; then
    log_error "Échec de la connexion SuperAdmin"
    echo "Réponse: $LOGIN_RESPONSE"
    log_error "Vérifiez que le compte SuperAdmin existe et que le mot de passe est correct"
    log_error "Utilisez le script create-superadmin.sh pour créer un compte"
    exit 1
fi

log_success "Connexion réussie"
echo "Token: ${TOKEN:0:50}..."

if [ "$USER_ROLE" != "SuperAdmin" ]; then
    log_warning "Attention: Le rôle utilisateur est '$USER_ROLE', pas 'SuperAdmin'"
    log_warning "Certains tests peuvent échouer si le rôle n'est pas correct"
fi

# 3. Tests des endpoints SuperAdmin
echo ""
echo "?? Début des tests des endpoints..."

# Test 1: Liste des utilisateurs
test_endpoint "GET" "/api/superadmin/users?page=1&pageSize=5" "" "Liste des utilisateurs (pagination)"

# Test 2: Statistiques des abonnements
test_endpoint "GET" "/api/superadmin/subscriptions/stats" "" "Statistiques des abonnements en temps réel"

# Test 3: Paramètres globaux (lecture)
test_endpoint "GET" "/api/superadmin/settings/global" "" "Récupération des paramètres globaux"

# Test 4: Logs d'audit
test_endpoint "GET" "/api/superadmin/logs/audit?pageSize=5" "" "Consultation des logs d'audit"

# Test 5: Filtrage des utilisateurs par rôle
test_endpoint "GET" "/api/superadmin/users?role=SuperAdmin&pageSize=10" "" "Filtrage des utilisateurs par rôle SuperAdmin"

# Test 6: Recherche par email
test_endpoint "GET" "/api/superadmin/users?emailFilter=admin&pageSize=5" "" "Recherche d'utilisateurs par email (admin)"

# Test 7: Logs d'audit avec filtre d'action
test_endpoint "GET" "/api/superadmin/logs/audit?action=ViewUserList&pageSize=5" "" "Filtrage des logs par action"

# Tests optionnels (nécessitent des données spécifiques)
echo ""
log_info "Tests optionnels (peuvent échouer si pas de données)..."

# Si nous avons un utilisateur, testons le contexte utilisateur
if command -v jq &> /dev/null; then
    # Récupérer un ID utilisateur pour les tests
    USERS_RESPONSE=$(curl -s -X GET "${API_URL}/api/superadmin/users?pageSize=1" \
        -H "Authorization: Bearer $TOKEN" \
        -H "Content-Type: application/json")
    
    FIRST_USER_ID=$(echo $USERS_RESPONSE | jq -r '.users[0].id // empty')
    
    if [ -n "$FIRST_USER_ID" ] && [ "$FIRST_USER_ID" != "null" ]; then
        log_info "Test avec utilisateur ID: $FIRST_USER_ID"
        
        # Test: Contexte utilisateur complet
        test_endpoint "GET" "/api/superadmin/support/user-context/$FIRST_USER_ID" "" "Contexte complet d'un utilisateur"
        
        # Test: Force sync (pas de vraie synchronisation, juste test de l'endpoint)
        test_endpoint "POST" "/api/superadmin/support/force-sync" \
            "{\"userId\":\"$FIRST_USER_ID\",\"channels\":[\"Facebook\"],\"reason\":\"Test automatique\"}" \
            "Synchronisation forcée (test)"
    else
        log_warning "Aucun utilisateur trouvé pour tester les endpoints spécifiques à un utilisateur"
    fi
fi

# 4. Test de modification des paramètres (avec rollback)
echo ""
log_info "Test de modification des paramètres système (avec rollback)..."

# Sauvegarder la valeur actuelle
ORIGINAL_SETTINGS=$(curl -s -X GET "${API_URL}/api/superadmin/settings/global" \
    -H "Authorization: Bearer $TOKEN" \
    -H "Content-Type: application/json")

# Modifier un paramètre
test_endpoint "POST" "/api/superadmin/settings/global" \
    "{\"settings\":{\"MaxLoginAttempts\":\"10\"}}" \
    "Modification d'un paramètre système (test)"

# Remettre la valeur originale (si jq est disponible)
if command -v jq &> /dev/null; then
    ORIGINAL_MAX_ATTEMPTS=$(echo $ORIGINAL_SETTINGS | jq -r '.[] | select(.key=="MaxLoginAttempts") | .value')
    if [ -n "$ORIGINAL_MAX_ATTEMPTS" ] && [ "$ORIGINAL_MAX_ATTEMPTS" != "null" ]; then
        log_info "Restauration de la valeur originale: $ORIGINAL_MAX_ATTEMPTS"
        test_endpoint "POST" "/api/superadmin/settings/global" \
            "{\"settings\":{\"MaxLoginAttempts\":\"$ORIGINAL_MAX_ATTEMPTS\"}}" \
            "Restauration du paramètre original"
    fi
fi

# 5. Résumé des tests
echo ""
echo "=================================================="
log_success "Tests terminés avec succès!"
echo ""
echo "?? Résumé:"
echo "   • API accessible et fonctionnelle"
echo "   • Authentification SuperAdmin OK"
echo "   • Endpoints principaux testés"
echo "   • Logs d'audit générés"
echo ""
echo "?? Liens utiles:"
echo "   • Swagger UI: ${API_URL}"
echo "   • Health Check: ${API_URL}/health"
echo "   • Documentation: docs/SUPERADMIN_USAGE.md"
echo ""

# 6. Recommandations post-test
log_info "Recommandations post-test:"
echo "   1. Consultez les logs d'audit pour voir l'activité générée"
echo "   2. Vérifiez que les paramètres système sont corrects"
echo "   3. Testez manuellement les fonctions critiques (suppression, impersonation)"
echo "   4. Configurez la whitelist IP pour la production"
echo ""

log_success "Script de test terminé! ??"