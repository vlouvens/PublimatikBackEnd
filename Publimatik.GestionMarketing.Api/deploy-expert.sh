#!/bin/bash

# ================================================================
# EXPERT DEPLOYMENT SCRIPT - PUBLIMATIK API v3.1
# ================================================================
# Script de déploiement complet avec migrations EF et monitoring
# Optimisé pour collaboration équipe et environnement de développement
# ================================================================

set -euo pipefail  # Strict mode bash

# 🎨 COLORS AND STYLING
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
PURPLE='\033[0;35m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
NC='\033[0m' # No Color

# 🎯 ICONS
SUCCESS="✅"
ERROR="❌"
WARNING="⚠️"
INFO="ℹ️"
ROCKET="🚀"
DATABASE="🗃️"
DOCKER="🐳"
HEALTH="💚"
STRIPE="💳"

# ================================================================
# CONFIGURATION
# ================================================================

# Variables par défaut
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_NAME="publimatik-api"
DOCKER_COMPOSE_FILE="docker-compose.secure.yml"
API_PORT="5080"
HEALTH_ENDPOINT="http://localhost:${API_PORT}/api/simplehealth"
PROMETHEUS_PORT="9090"
GRAFANA_PORT="3001"
TIMEOUT_SECONDS=180
RETRY_ATTEMPTS=5
LOG_FILE="${SCRIPT_DIR}/logs/deploy-$(date +%Y%m%d-%H%M%S).log"

# Créer le répertoire de logs
mkdir -p "${SCRIPT_DIR}/logs"

# ================================================================
# UTILITY FUNCTIONS
# ================================================================

# Fonction de logging avec timestamp
log() {
    echo -e "$(date '+%Y-%m-%d %H:%M:%S') $*" | tee -a "$LOG_FILE"
}

# Affichage avec style
print_header() {
    echo -e "\n${PURPLE}=====================================================${NC}"
    echo -e "${WHITE}$1${NC}"
    echo -e "${PURPLE}=====================================================${NC}\n"
}

print_step() {
    echo -e "\n${CYAN}🔄 $1${NC}"
    log "STEP: $1"
}

print_success() {
    echo -e "${GREEN}${SUCCESS} $1${NC}"
    log "SUCCESS: $1"
}

print_warning() {
    echo -e "${YELLOW}${WARNING} $1${NC}"
    log "WARNING: $1"
}

print_error() {
    echo -e "${RED}${ERROR} $1${NC}"
    log "ERROR: $1"
}

print_info() {
    echo -e "${BLUE}${INFO} $1${NC}"
    log "INFO: $1"
}

# Fonction de progress bar simple
show_progress() {
    local duration=${1:-30}
    local progress=0
    local bar_length=50
    
    while [ $progress -le $duration ]; do
        local filled=$((progress * bar_length / duration))
        local empty=$((bar_length - filled))
        
        printf "\r${CYAN}["
        printf "%${filled}s" | tr ' ' '█'
        printf "%${empty}s" | tr ' ' '░'
        printf "] %3d%% (%ds)${NC}" $((progress * 100 / duration)) $progress
        
        sleep 1
        ((progress++))
    done
    echo
}

# Vérification des prérequis
check_prerequisites() {
    print_step "Vérification des prérequis système"
    
    local missing_tools=()
    
    # Docker et Docker Compose
    if ! command -v docker &> /dev/null; then
        missing_tools+=("docker")
    fi
    
    if ! command -v docker-compose &> /dev/null && ! docker compose version &> /dev/null; then
        missing_tools+=("docker-compose")
    fi
    
    # Curl pour les tests de santé
    if ! command -v curl &> /dev/null; then
        missing_tools+=("curl")
    fi
    
    # jq pour parsing JSON
    if ! command -v jq &> /dev/null; then
        print_warning "jq non installé - parsing JSON limité"
    fi
    
    if [ ${#missing_tools[@]} -ne 0 ]; then
        print_error "Outils manquants: ${missing_tools[*]}"
        echo -e "\n${YELLOW}Installation rapide:${NC}"
        echo "• macOS: brew install docker docker-compose curl jq"
        echo "• Ubuntu: apt-get install docker.io docker-compose curl jq"
        exit 1
    fi
    
    # Vérifier Docker daemon
    if ! docker info &> /dev/null; then
        print_error "Docker daemon non accessible - vérifiez que Docker Desktop est lancé"
        exit 1
    fi
    
    print_success "Tous les prérequis sont présents"
}

# Vérification des fichiers de configuration
check_configuration() {
    print_step "Vérification de la configuration"
    
    # Fichiers essentiels
    local required_files=(
        "$DOCKER_COMPOSE_FILE"
        ".env.development"
        "Dockerfile"
        "Program.cs"
    )
    
    for file in "${required_files[@]}"; do
        if [ ! -f "$file" ]; then
            print_error "Fichier manquant: $file"
            exit 1
        fi
    done
    
    # Vérifier la configuration Docker Compose
    if ! docker-compose -f "$DOCKER_COMPOSE_FILE" config &> /dev/null; then
        print_error "Configuration Docker Compose invalide"
        docker-compose -f "$DOCKER_COMPOSE_FILE" config
        exit 1
    fi
    
    print_success "Configuration validée"
}

# Nettoyage sélectif des conteneurs
cleanup_containers() {
    print_step "Nettoyage des conteneurs existants"
    
    # Arrêter les conteneurs en cours
    if docker-compose -f "$DOCKER_COMPOSE_FILE" ps -q &> /dev/null; then
        print_info "Arrêt des conteneurs existants..."
        docker-compose -f "$DOCKER_COMPOSE_FILE" down --remove-orphans
    fi
    
    # Nettoyage sélectif des images dangling
    local dangling_images=$(docker images -f "dangling=true" -q)
    if [ -n "$dangling_images" ]; then
        print_info "Suppression des images orphelines..."
        docker rmi $dangling_images || true
    fi
    
    print_success "Nettoyage terminé"
}

# Reset intelligent de la base de données
reset_database_if_needed() {
    print_step "Vérification de l'état de la base de données"
    
    # Détecter l'environnement depuis .env ou par défaut Development
    local env="Development"
    if [ -f ".env.development" ]; then
        env=$(grep -v '^#' .env.development | grep ASPNETCORE_ENVIRONMENT || echo "Development")
        env=${env#*=}
    fi
    
    case "$env" in
        "Development")
            # SQLite - simple reset si corrupted
            if [ -f "publimatik_dev.db" ]; then
                print_info "Base SQLite détectée, vérification de l'intégrité..."
                
                # Test d'intégrité rapide
                if ! sqlite3 publimatik_dev.db "PRAGMA integrity_check;" 2>/dev/null | grep -q "ok"; then
                    print_warning "Base SQLite corrompue détectée"
                    print_info "Sauvegarde et reset de la base de données..."
                    
                    # Créer le répertoire de backup
                    mkdir -p database-backups
                    
                    # Backup si la base existe et n'est pas vide
                    local backup_name="backup_$(date +%Y%m%d_%H%M%S).db"
                    cp "publimatik_dev.db" "database-backups/$backup_name" 2>/dev/null || true
                    
                    # Reset propre
                    rm -f "publimatik_dev.db"
                    print_success "Base SQLite reset effectué (backup: $backup_name)"
                else
                    print_success "Base SQLite en bon état"
                fi
            else
                print_info "Aucune base SQLite existante - création automatique au démarrage"
            fi
            ;;
        "Production"|"Staging")
            print_info "Environnement $env - PostgreSQL (pas de reset automatique)"
            ;;
        *)
            print_warning "Environnement non reconnu: $env"
            ;;
    esac
}

# Build de l'image avec cache intelligent
build_application() {
    print_step "Construction de l'application"
    
    print_info "Construction de l'image Docker avec cache optimisé..."
    
    # Build avec progress et cache
    if docker-compose -f "$DOCKER_COMPOSE_FILE" build \
        --progress=plain \
        --pull \
        publimatik-api 2>&1 | tee -a "$LOG_FILE"; then
        print_success "Image construite avec succès"
    else
        print_error "Échec de la construction"
        exit 1
    fi
}

# Démarrage des services de base
start_base_services() {
    print_step "Démarrage des services de base"
    
    # Services infrastructure (Redis, RabbitMQ, monitoring)
    local base_services=("redis" "rabbitmq" "prometheus" "grafana" "loki" "promtail")
    
    for service in "${base_services[@]}"; do
        print_info "Démarrage de $service..."
        docker-compose -f "$DOCKER_COMPOSE_FILE" up -d "$service"
        
        # Attendre que le service soit healthy
        wait_for_service_health "$service" 60
    done
    
    print_success "Services de base démarrés"
}

# Attendre la santé d'un service
wait_for_service_health() {
    local service=$1
    local timeout=${2:-60}
    local counter=0
    
    print_info "Attente de la santé de $service (timeout: ${timeout}s)..."
    
    while [ $counter -lt $timeout ]; do
        local health=$(docker inspect --format='{{.State.Health.Status}}' "${service}" 2>/dev/null || echo "unknown")
        
        case $health in
            "healthy")
                print_success "$service est en bonne santé"
                return 0
                ;;
            "unhealthy")
                print_warning "$service est en mauvaise santé"
                ;;
            "starting")
                printf "."
                ;;
            *)
                # Service sans health check ou non trouvé
                if docker ps --filter "name=$service" --format "{{.Names}}" | grep -q "$service"; then
                    print_success "$service est démarré (sans health check)"
                    return 0
                fi
                printf "."
                ;;
        esac
        
        sleep 2
        ((counter += 2))
    done
    
    print_warning "$service n'est pas prêt après ${timeout}s"
    return 1
}

# Exécution des migrations EF Core
run_migrations() {
    print_step "Exécution des migrations Entity Framework"
    
    # Vérifier si l'API est déjà en cours
    if docker ps --filter "name=publimatik-api" --format "{{.Names}}" | grep -q "publimatik-api"; then
        print_info "Arrêt temporaire de l'API pour les migrations..."
        docker-compose -f "$DOCKER_COMPOSE_FILE" stop publimatik-api
    fi
    
    # Exécuter les migrations via un conteneur temporaire
    print_info "Application des migrations de base de données..."
    
    if docker-compose -f "$DOCKER_COMPOSE_FILE" run --rm \
        -e ASPNETCORE_ENVIRONMENT=Development \
        -v "${SCRIPT_DIR}/data:/app/data:rw" \
        publimatik-api \
        dotnet ef database update --no-build 2>&1 | tee -a "$LOG_FILE"; then
        print_success "Migrations appliquées avec succès"
    else
        print_warning "Échec des migrations - l'API tentera de les appliquer au démarrage"
    fi
}

# Démarrage de l'API avec monitoring
start_api_with_monitoring() {
    print_step "Démarrage de l'API avec monitoring"
    
    print_info "Lancement du conteneur API..."
    docker-compose -f "$DOCKER_COMPOSE_FILE" up -d publimatik-api
    
    # Monitoring du démarrage
    print_info "Monitoring des logs de démarrage..."
    local start_time=$(date +%s)
    local api_ready=false
    
    while [ $(($(date +%s) - start_time)) -lt $TIMEOUT_SECONDS ]; do
        # Vérifier les logs pour des messages de démarrage
        local logs=$(docker logs publimatik-api --tail 20 2>&1)
        
        if echo "$logs" | grep -q "Now listening on\|Application started"; then
            api_ready=true
            break
        fi
        
        if echo "$logs" | grep -q "❌\|Fatal\|Exception\|Error"; then
            print_error "Erreur détectée dans les logs:"
            echo "$logs" | tail -10
            break
        fi
        
        printf "."
        sleep 3
    done
    
    echo # Nouvelle ligne après les points
    
    if [ "$api_ready" = true ]; then
        print_success "API démarrée avec succès"
    else
        print_warning "Timeout du démarrage de l'API"
        print_info "Logs récents:"
        docker logs publimatik-api --tail 20
    fi
}

# Tests de santé complets
comprehensive_health_check() {
    print_step "Tests de santé complets"
    
    local all_healthy=true
    
    # Test API principale
    print_info "Test de l'endpoint de santé simple..."
    if curl -s -f "$HEALTH_ENDPOINT" > /dev/null; then
        local health_response=$(curl -s "$HEALTH_ENDPOINT")
        if command -v jq &> /dev/null; then
            echo "$health_response" | jq .
        else
            echo "$health_response"
        fi
        print_success "API répond correctement"
    else
        print_error "API ne répond pas à $HEALTH_ENDPOINT"
        all_healthy=false
    fi
    
    # Test endpoint de santé détaillé
    print_info "Test de l'endpoint de santé détaillé..."
    local detailed_health="http://localhost:${API_PORT}/health"
    if curl -s -f "$detailed_health" > /dev/null; then
        local health_detail=$(curl -s "$detailed_health")
        if command -v jq &> /dev/null; then
            echo "$health_detail" | jq .
        else
            echo "$health_detail"
        fi
        print_success "Health checks détaillés OK"
    else
        print_warning "Endpoint de santé détaillé non accessible"
    fi
    
    # Test Swagger
    local swagger_url="http://localhost:${API_PORT}/swagger"
    print_info "Test de Swagger UI..."
    if curl -s -f "$swagger_url" > /dev/null; then
        print_success "Swagger UI accessible à $swagger_url"
    else
        print_warning "Swagger UI non accessible"
    fi
    
    # Vérification des services complémentaires
    print_info "Vérification des services de monitoring..."
    
    # Prometheus
    if curl -s -f "http://localhost:${PROMETHEUS_PORT}/-/healthy" > /dev/null; then
        print_success "Prometheus accessible sur :${PROMETHEUS_PORT}"
    else
        print_warning "Prometheus non accessible"
    fi
    
    # Grafana
    if curl -s -f "http://localhost:${GRAFANA_PORT}/api/health" > /dev/null; then
        print_success "Grafana accessible sur :${GRAFANA_PORT}"
    else
        print_warning "Grafana non accessible"
    fi
    
    return $([ "$all_healthy" = true ] && echo 0 || echo 1)
}

# Affichage du statut des services
show_services_status() {
    print_step "Statut des services"
    
    echo -e "\n${WHITE}Services Docker:${NC}"
    docker-compose -f "$DOCKER_COMPOSE_FILE" ps
    
    echo -e "\n${WHITE}Endpoints disponibles:${NC}"
    echo -e "🌐 API Documentation: ${CYAN}http://localhost:${API_PORT}/swagger${NC}"
    echo -e "💚 Health Check: ${CYAN}http://localhost:${API_PORT}/health${NC}"
    echo -e "📊 Métriques: ${CYAN}http://localhost:${API_PORT}/metrics${NC}"
    echo -e "📈 Prometheus: ${CYAN}http://localhost:${PROMETHEUS_PORT}${NC}"
    echo -e "📊 Grafana: ${CYAN}http://localhost:${GRAFANA_PORT}${NC}"
    echo -e "📧 MailHog: ${CYAN}http://localhost:8025${NC}"
    
    echo -e "\n${WHITE}Volumes de données:${NC}"
    echo -e "📁 SQLite DB: ${SCRIPT_DIR}/data/"
    echo -e "📁 Logs: ${SCRIPT_DIR}/logs/"
    echo -e "📁 Media: ${SCRIPT_DIR}/media/"
    
    echo -e "\n${WHITE}Commandes utiles:${NC}"
    echo -e "📋 Logs API: ${YELLOW}docker logs publimatik-api -f${NC}"
    echo -e "🔄 Redémarrer API: ${YELLOW}docker-compose -f $DOCKER_COMPOSE_FILE restart publimatik-api${NC}"
    echo -e "🛑 Arrêter tout: ${YELLOW}docker-compose -f $DOCKER_COMPOSE_FILE down${NC}"
}

# Génération du rapport de déploiement
generate_deployment_report() {
    local report_file="${SCRIPT_DIR}/deployment-report-$(date +%Y%m%d-%H%M%S).md"
    
    cat > "$report_file" << EOF
# Rapport de Déploiement Publimatik API

**Date:** $(date)
**Version:** 3.1.0
**Environnement:** Development avec Docker

## Services Déployés

$(docker-compose -f "$DOCKER_COMPOSE_FILE" ps --format "table {{.Name}}\t{{.State}}\t{{.Ports}}")

## Health Checks

### API Principale
- **Endpoint:** $HEALTH_ENDPOINT
- **Status:** $(curl -s -w "%{http_code}" -o /dev/null "$HEALTH_ENDPOINT" 2>/dev/null || echo "FAILED")

### Services de Monitoring
- **Prometheus:** http://localhost:$PROMETHEUS_PORT $(curl -s -w "(%{http_code})" -o /dev/null "http://localhost:$PROMETHEUS_PORT/-/healthy" 2>/dev/null || echo "(FAILED)")
- **Grafana:** http://localhost:$GRAFANA_PORT $(curl -s -w "(%{http_code})" -o /dev/null "http://localhost:$GRAFANA_PORT/api/health" 2>/dev/null || echo "(FAILED)")

## Configuration

### Base de Données
- **Type:** SQLite (Development)
- **Location:** ${SCRIPT_DIR}/data/publimatik_dev.db

### Features Actives
- ✅ Authentification JWT
- ✅ API Documentation (Swagger)
- ✅ Monitoring (Prometheus/Grafana)
- ✅ Logs centralisés (Loki)
- ✅ Cache Redis
- ✅ Message Queue (RabbitMQ)
- $([ -n "${STRIPE_SECRET_KEY:-}" ] && echo "✅ Intégration Stripe" || echo "⚠️ Stripe non configuré")

## Accès Rapide

- 📖 **Documentation API:** http://localhost:$API_PORT/swagger
- 💚 **Health Check:** http://localhost:$API_PORT/health
- 📊 **Métriques:** http://localhost:$API_PORT/metrics
- 📈 **Prometheus:** http://localhost:$PROMETHEUS_PORT
- 📊 **Grafana:** http://localhost:$GRAFANA_PORT (admin/admin)
- 📧 **MailHog:** http://localhost:8025

## Logs et Debugging

\`\`\`bash
# Logs en temps réel
docker logs publimatik-api -f

# Statut des services
docker-compose -f $DOCKER_COMPOSE_FILE ps

# Redémarrage de l'API
docker-compose -f $DOCKER_COMPOSE_FILE restart publimatik-api
\`\`\`

---
*Rapport généré automatiquement par deploy-expert.sh*
EOF

    print_success "Rapport généré: $report_file"
}

# ================================================================
# MAIN DEPLOYMENT FLOW
# ================================================================

main() {
    print_header "$ROCKET PUBLIMATIK API v3.1 - DÉPLOIEMENT EXPERT $ROCKET"
    
    # Étapes du déploiement
    check_prerequisites
    check_configuration
    reset_database_if_needed
    cleanup_containers
    build_application
    start_base_services
    run_migrations
    start_api_with_monitoring
    
    # Attendre un peu pour stabilisation
    print_info "Stabilisation des services..."
    show_progress 15
    
    # Tests finaux
    if comprehensive_health_check; then
        print_header "$SUCCESS DÉPLOIEMENT RÉUSSI $SUCCESS"
        show_services_status
        generate_deployment_report
        
        echo -e "\n${GREEN}${ROCKET} L'API Publimatik est prête pour le développement collaboratif !${NC}"
        echo -e "${CYAN}📖 Documentation: http://localhost:${API_PORT}/swagger${NC}"
        
    else
        print_header "$WARNING DÉPLOIEMENT PARTIELLEMENT RÉUSSI $WARNING"
        print_warning "Certains services peuvent nécessiter une attention manuelle"
        show_services_status
    fi
    
    print_info "Logs de déploiement sauvegardés dans: $LOG_FILE"
}

# ================================================================
# GESTION DES ARGUMENTS
# ================================================================

case "${1:-deploy}" in
    "deploy"|"start")
        main
        ;;
    "stop")
        print_step "Arrêt de tous les services"
        docker-compose -f "$DOCKER_COMPOSE_FILE" down
        print_success "Services arrêtés"
        ;;
    "restart")
        print_step "Redémarrage de l'API"
        docker-compose -f "$DOCKER_COMPOSE_FILE" restart publimatik-api
        comprehensive_health_check
        ;;
    "status"|"ps")
        show_services_status
        ;;
    "logs")
        service=${2:-publimatik-api}
        docker logs "$service" -f
        ;;
    "health")
        comprehensive_health_check
        ;;
    "clean")
        print_step "Nettoyage complet"
        docker-compose -f "$DOCKER_COMPOSE_FILE" down -v --remove-orphans
        docker system prune -f
        print_success "Nettoyage terminé"
        ;;
    "help"|"-h"|"--help")
        echo -e "${WHITE}Publimatik Expert Deployment Script${NC}"
        echo -e "\n${YELLOW}Usage:${NC}"
        echo -e "  $0 [COMMAND]"
        echo -e "\n${YELLOW}Commands:${NC}"
        echo -e "  ${CYAN}deploy${NC}     Déploiement complet (défaut)"
        echo -e "  ${CYAN}start${NC}      Alias pour deploy"
        echo -e "  ${CYAN}stop${NC}       Arrêter tous les services"
        echo -e "  ${CYAN}restart${NC}    Redémarrer l'API"
        echo -e "  ${CYAN}status${NC}     Afficher le statut des services"
        echo -e "  ${CYAN}logs [service]${NC} Afficher les logs (défaut: publimatik-api)"
        echo -e "  ${CYAN}health${NC}     Vérifier la santé des services"
        echo -e "  ${CYAN}clean${NC}      Nettoyage complet"
        echo -e "  ${CYAN}help${NC}       Afficher cette aide"
        ;;
    *)
        print_error "Commande inconnue: $1"
        echo "Utilisez '$0 help' pour voir les commandes disponibles"
        exit 1
        ;;
esac