#!/bin/bash

# ================================================================
# PUBLIMATIK API - MONITORING HEALTH DASHBOARD (macOS Compatible)
# ================================================================
# Script de surveillance continue de la santé de l'API
# Compatible avec bash 3.2 (macOS par défaut)
# ================================================================

set -euo pipefail

# 🎨 STYLING
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
GRAY='\033[0;37m'
NC='\033[0m'

# 🎯 ICONS
SUCCESS="✅"
ERROR="❌"
WARNING="⚠️"
INFO="ℹ️"
LOADING="🔄"
HEART="💚"

# Configuration
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
API_PORT="5080"
REFRESH_INTERVAL=5
LOG_FILE="${SCRIPT_DIR}/logs/health-monitor-$(date +%Y%m%d).log"

# Créer le répertoire de logs
mkdir -p "${SCRIPT_DIR}/logs"

# ================================================================
# UTILITY FUNCTIONS
# ================================================================

# Effacer l'écran et positionner le curseur
clear_screen() {
    clear
    printf "\033[H"
}

# Logger avec timestamp
log_event() {
    echo "$(date '+%Y-%m-%d %H:%M:%S') - $*" >> "$LOG_FILE"
}

# Tester un endpoint
test_endpoint() {
    local name=$1
    local url=$2
    local start_time=$(date +%s)
    
    if curl -s -f --max-time 10 "$url" > /dev/null 2>&1; then
        local end_time=$(date +%s)
        local response_time=$(( (end_time - start_time) * 1000 ))
        echo "UP|${response_time}ms|$(date '+%H:%M:%S')"
        return 0
    else
        echo "DOWN|TIMEOUT|$(date '+%H:%M:%S')"
        log_event "ALERT: $name is DOWN"
        return 1
    fi
}

# Obtenir la couleur selon le statut
get_status_color() {
    local status=$1
    case $status in
        "UP") echo "$GREEN" ;;
        "DOWN") echo "$RED" ;;
        "UNKNOWN") echo "$YELLOW" ;;
        *) echo "$GRAY" ;;
    esac
}

# Obtenir l'icône selon le statut
get_status_icon() {
    local status=$1
    case $status in
        "UP") echo "$SUCCESS" ;;
        "DOWN") echo "$ERROR" ;;
        "UNKNOWN") echo "$WARNING" ;;
        *) echo "$INFO" ;;
    esac
}

# Afficher l'en-tête du dashboard
show_header() {
    echo -e "${CYAN}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${CYAN}║${NC} ${WHITE}${HEART} PUBLIMATIK API - HEALTH MONITORING DASHBOARD ${HEART}${NC} ${CYAN}║${NC}"
    echo -e "${CYAN}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
    echo -e "${GRAY}Surveillance en temps réel • Actualisation: ${REFRESH_INTERVAL}s • $(date '+%Y-%m-%d %H:%M:%S')${NC}\n"
}

# Afficher le statut d'un service
show_service_status() {
    local name=$1
    local display_name=$2
    local status_info=$3
    
    # Parser le status_info (format: STATUS|RESPONSE_TIME|LAST_CHECK)
    local status=$(echo "$status_info" | cut -d'|' -f1)
    local response_time=$(echo "$status_info" | cut -d'|' -f2)
    local last_check=$(echo "$status_info" | cut -d'|' -f3)
    
    local color=$(get_status_color "$status")
    local icon=$(get_status_icon "$status")
    
    printf "%-20s %s %-8s %s %-10s %s %s\n" \
        "$display_name" \
        "$icon" \
        "$status" \
        "${color}" \
        "$response_time" \
        "${NC}" \
        "$last_check"
}

# Afficher les métriques système
show_system_metrics() {
    echo -e "\n${WHITE}📊 MÉTRIQUES SYSTÈME${NC}"
    echo -e "${CYAN}────────────────────────────────────────────────────────────────────────${NC}"
    
    # Conteneurs Docker
    local container_count=0
    local running_containers=0
    
    if command -v docker &> /dev/null; then
        container_count=$(docker ps --filter "name=publimatik" --format "{{.Names}}" 2>/dev/null | wc -l || echo 0)
        running_containers=$(docker ps --filter "name=publimatik" --filter "status=running" --format "{{.Names}}" 2>/dev/null | wc -l || echo 0)
    fi
    
    printf "%-20s ${GREEN}%s/%s${NC} containers running\n" "Docker:" "$running_containers" "$container_count"
    
    # Espace disque
    local disk_usage=$(df -h . | tail -1 | awk '{print $5}')
    printf "%-20s ${YELLOW}%s${NC} used\n" "Disk Usage:" "$disk_usage"
}

# Afficher les raccourcis clavier
show_shortcuts() {
    echo -e "\n${GRAY}⌨️  RACCOURCIS: [q]uit • [r]efresh • [l]ogs • [s]tatus • [h]elp${NC}"
}

# Afficher l'aide
show_help() {
    clear_screen
    echo -e "${WHITE}AIDE - PUBLIMATIK HEALTH MONITOR${NC}\n"
    echo -e "${CYAN}Touches disponibles:${NC}"
    echo -e "  ${YELLOW}q${NC}  - Quitter le monitoring"
    echo -e "  ${YELLOW}r${NC}  - Actualiser immédiatement"
    echo -e "  ${YELLOW}l${NC}  - Afficher les logs récents"
    echo -e "  ${YELLOW}s${NC}  - Statut détaillé des services"
    echo -e "  ${YELLOW}h${NC}  - Afficher cette aide"
    echo -e "\n${CYAN}Endpoints surveillés:${NC}"
    echo -e "  ${GREEN}API_HEALTH${NC}: http://localhost:${API_PORT}/api/simplehealth"
    echo -e "  ${GREEN}DETAILED_HEALTH${NC}: http://localhost:${API_PORT}/health"
    echo -e "  ${GREEN}METRICS${NC}: http://localhost:${API_PORT}/metrics"
    echo -e "  ${GREEN}PROMETHEUS${NC}: http://localhost:9090/-/healthy"
    echo -e "  ${GREEN}GRAFANA${NC}: http://localhost:3000/api/health"
    echo -e "\n${GRAY}Appuyez sur une touche pour revenir au dashboard...${NC}"
    read -n 1 -s
}

# Afficher les logs récents
show_recent_logs() {
    clear_screen
    echo -e "${WHITE}📝 LOGS RÉCENTS${NC}\n"
    
    if [ -f "$LOG_FILE" ]; then
        tail -20 "$LOG_FILE"
    else
        echo -e "${YELLOW}Aucun log disponible${NC}"
    fi
    
    echo -e "\n${GRAY}Appuyez sur une touche pour revenir au dashboard...${NC}"
    read -n 1 -s
}

# Statut détaillé des services Docker
show_detailed_status() {
    clear_screen
    echo -e "${WHITE}🐳 STATUT DÉTAILLÉ DES SERVICES${NC}\n"
    
    # Services Docker
    echo -e "${CYAN}Conteneurs Docker:${NC}"
    if command -v docker &> /dev/null; then
        docker ps --filter "name=publimatik" --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}" 2>/dev/null || \
            echo -e "${RED}Erreur: Docker non accessible${NC}"
    else
        echo -e "${RED}Docker non installé${NC}"
    fi
    
    # Espace disque
    echo -e "\n${CYAN}Utilisation disque:${NC}"
    df -h . | tail -1 | awk '{printf "Disponible: %s / %s (%s utilisé)\n", $4, $2, $5}'
    
    echo -e "\n${GRAY}Appuyez sur une touche pour revenir au dashboard...${NC}"
    read -n 1 -s
}

# ================================================================
# MAIN MONITORING LOOP
# ================================================================

# Fonction principale de monitoring
run_monitoring() {
    local quit=false
    
    # Configuration du terminal
    trap 'quit=true' INT TERM
    
    log_event "Health monitoring started"
    
    while [ "$quit" = false ]; do
        # Tests de santé des endpoints
        local api_health_status=$(test_endpoint "API_HEALTH" "http://localhost:${API_PORT}/api/simplehealth")
        local detailed_health_status=$(test_endpoint "DETAILED_HEALTH" "http://localhost:${API_PORT}/health")
        local metrics_status=$(test_endpoint "METRICS" "http://localhost:${API_PORT}/metrics")
        local prometheus_status=$(test_endpoint "PROMETHEUS" "http://localhost:9090/-/healthy")
        local grafana_status=$(test_endpoint "GRAFANA" "http://localhost:3000/api/health")
        
        # Affichage du dashboard
        clear_screen
        show_header
        
        # État des services
        echo -e "${WHITE}🔍 ÉTAT DES SERVICES${NC}"
        echo -e "${CYAN}────────────────────────────────────────────────────────────────────────${NC}"
        printf "%-20s %-10s %-12s %s\n" "SERVICE" "STATUS" "RESPONSE" "LAST CHECK"
        echo -e "${GRAY}────────────────────────────────────────────────────────────────────────${NC}"
        
        show_service_status "API_HEALTH" "API Principal" "$api_health_status"
        show_service_status "DETAILED_HEALTH" "Health Détaillé" "$detailed_health_status"
        show_service_status "METRICS" "Métriques" "$metrics_status"
        show_service_status "PROMETHEUS" "Prometheus" "$prometheus_status"
        show_service_status "GRAFANA" "Grafana" "$grafana_status"
        
        # Métriques système
        show_system_metrics
        
        # Vérifier s'il y a des alertes
        local alert_count=0
        for status in "$api_health_status" "$detailed_health_status" "$metrics_status" "$prometheus_status" "$grafana_status"; do
            if [[ "$status" == DOWN* ]]; then
                ((alert_count++))
            fi
        done
        
        if [ $alert_count -gt 0 ]; then
            echo -e "\n${RED}🚨 ALERTES ACTIVES: $alert_count service(s) indisponible(s)${NC}"
        fi
        
        # Raccourcis
        show_shortcuts
        
        # Attendre avec possibilité d'interaction
        if read -t $REFRESH_INTERVAL -n 1 input 2>/dev/null; then
            case $input in
                'q'|'Q') 
                    quit=true 
                    ;;
                'r'|'R') 
                    continue 
                    ;;
                'l'|'L') 
                    show_recent_logs 
                    ;;
                's'|'S') 
                    show_detailed_status 
                    ;;
                'h'|'H') 
                    show_help 
                    ;;
                'c'|'C') 
                    > "$LOG_FILE"  # Effacer les logs
                    echo -e "${GREEN}${SUCCESS} Logs effacés${NC}"
                    sleep 1
                    ;;
            esac
        fi
    done
    
    # Nettoyage
    clear_screen
    echo -e "${GREEN}${SUCCESS} Health monitoring arrêté${NC}"
    log_event "Health monitoring stopped"
}

# ================================================================
# SCRIPT EXECUTION
# ================================================================

# Vérification des prérequis
if ! command -v curl &> /dev/null; then
    echo -e "${RED}${ERROR} curl requis pour le monitoring${NC}"
    exit 1
fi

# Affichage d'introduction
echo -e "${CYAN}🚀 Démarrage du monitoring Publimatik API...${NC}"
sleep 1

# Lancement du monitoring
run_monitoring