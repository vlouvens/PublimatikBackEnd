#!/bin/bash

# ================================================================
# PUBLIMATIK API - SCRIPT DE MIGRATION AVANCÉ
# ================================================================
# Gestion intelligente des migrations Entity Framework Core
# Support SQLite et PostgreSQL avec rollback automatique
# ================================================================

set -euo pipefail

# 🎨 STYLING
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
NC='\033[0m'

SUCCESS="✅"
ERROR="❌"
WARNING="⚠️"
INFO="ℹ️"
DATABASE="🗃️"

# Configuration
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DOCKER_COMPOSE_FILE="docker-compose.secure.yml"
API_CONTAINER="publimatik-api"
BACKUP_DIR="${SCRIPT_DIR}/database-backups"
LOG_FILE="${SCRIPT_DIR}/logs/migrations-$(date +%Y%m%d-%H%M%S).log"

# Créer les répertoires nécessaires
mkdir -p "$BACKUP_DIR" "${SCRIPT_DIR}/logs"

# ================================================================
# UTILITY FUNCTIONS
# ================================================================

log() {
    echo -e "$(date '+%Y-%m-%d %H:%M:%S') $*" | tee -a "$LOG_FILE"
}

print_header() {
    echo -e "\n${CYAN}================================================${NC}"
    echo -e "${WHITE}$1${NC}"
    echo -e "${CYAN}================================================${NC}\n"
}

print_step() {
    echo -e "\n${BLUE}🔄 $1${NC}"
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
    echo -e "${CYAN}${INFO} $1${NC}"
}

# ================================================================
# DATABASE FUNCTIONS
# ================================================================

# Détection du type de base de données
detect_database_type() {
    local db_type=""
    
    # Vérifier les variables d'environnement
    if [ -f ".env.development" ]; then
        db_type=$(grep "^DB_TYPE=" .env.development 2>/dev/null | cut -d'=' -f2 | tr -d '"' || echo "")
    fi
    
    # Fallback vers SQLite si non défini
    if [ -z "$db_type" ]; then
        db_type="sqlite"
    fi
    
    echo "$db_type"
}

# Sauvegarde de la base de données
backup_database() {
    local db_type=$1
    local backup_name="backup-$(date +%Y%m%d-%H%M%S)"
    
    print_step "Sauvegarde de la base de données ($db_type)"
    
    case "$db_type" in
        "sqlite")
            local db_path="${SCRIPT_DIR}/data/publimatik_dev.db"
            if [ -f "$db_path" ]; then
                cp "$db_path" "${BACKUP_DIR}/${backup_name}.db"
                print_success "Sauvegarde SQLite créée: ${backup_name}.db"
                echo "$backup_name" > "${BACKUP_DIR}/latest_backup.txt"
                return 0
            else
                print_warning "Base SQLite non trouvée à: $db_path"
                return 1
            fi
            ;;
        "postgresql")
            # Sauvegarde PostgreSQL via Docker
            if docker ps --filter "name=postgres" --format "{{.Names}}" | grep -q postgres; then
                docker exec postgres pg_dump -U postgres publimatik_dev > "${BACKUP_DIR}/${backup_name}.sql"
                print_success "Sauvegarde PostgreSQL créée: ${backup_name}.sql"
                echo "$backup_name" > "${BACKUP_DIR}/latest_backup.txt"
                return 0
            else
                print_warning "Conteneur PostgreSQL non trouvé"
                return 1
            fi
            ;;
        *)
            print_warning "Type de base de données non supporté pour la sauvegarde: $db_type"
            return 1
            ;;
    esac
}

# Restauration de la base de données
restore_database() {
    local db_type=$1
    local backup_name=${2:-$(cat "${BACKUP_DIR}/latest_backup.txt" 2>/dev/null || echo "")}
    
    if [ -z "$backup_name" ]; then
        print_error "Aucune sauvegarde spécifiée ou trouvée"
        return 1
    fi
    
    print_step "Restauration de la base de données depuis: $backup_name"
    
    case "$db_type" in
        "sqlite")
            local backup_file="${BACKUP_DIR}/${backup_name}.db"
            local db_path="${SCRIPT_DIR}/data/publimatik_dev.db"
            
            if [ -f "$backup_file" ]; then
                cp "$backup_file" "$db_path"
                print_success "Base SQLite restaurée"
                return 0
            else
                print_error "Fichier de sauvegarde non trouvé: $backup_file"
                return 1
            fi
            ;;
        "postgresql")
            local backup_file="${BACKUP_DIR}/${backup_name}.sql"
            
            if [ -f "$backup_file" ] && docker ps --filter "name=postgres" --format "{{.Names}}" | grep -q postgres; then
                docker exec -i postgres psql -U postgres -c "DROP DATABASE IF EXISTS publimatik_dev;"
                docker exec -i postgres psql -U postgres -c "CREATE DATABASE publimatik_dev;"
                docker exec -i postgres psql -U postgres publimatik_dev < "$backup_file"
                print_success "Base PostgreSQL restaurée"
                return 0
            else
                print_error "Fichier de sauvegarde non trouvé ou PostgreSQL indisponible"
                return 1
            fi
            ;;
        *)
            print_error "Type de base de données non supporté pour la restauration: $db_type"
            return 1
            ;;
    esac
}

# ================================================================
# MIGRATION FUNCTIONS
# ================================================================

# Vérifier l'état des migrations
check_migration_status() {
    print_step "Vérification de l'état des migrations"
    
    # Exécuter via conteneur Docker
    if docker ps --filter "name=$API_CONTAINER" --format "{{.Names}}" | grep -q "$API_CONTAINER"; then
        local migration_list=$(docker exec "$API_CONTAINER" dotnet ef migrations list --no-build 2>/dev/null || echo "")
        
        if [ -n "$migration_list" ]; then
            print_info "Migrations disponibles:"
            echo "$migration_list" | sed 's/^/  /'
        else
            print_warning "Impossible de lister les migrations"
        fi
    else
        print_warning "Conteneur API non démarré - utilisation d'un conteneur temporaire"
        
        docker-compose -f "$DOCKER_COMPOSE_FILE" run --rm "$API_CONTAINER" \
            dotnet ef migrations list --no-build 2>/dev/null || \
            print_warning "Impossible de lister les migrations"
    fi
}

# Exécuter les migrations
run_migrations() {
    local force_update=${1:-false}
    
    print_step "Application des migrations Entity Framework"
    
    # Vérifier si le conteneur API est en cours
    local api_running=false
    if docker ps --filter "name=$API_CONTAINER" --format "{{.Names}}" | grep -q "$API_CONTAINER"; then
        api_running=true
        print_info "Conteneur API détecté - arrêt temporaire pour les migrations"
        docker-compose -f "$DOCKER_COMPOSE_FILE" stop "$API_CONTAINER"
    fi
    
    # Exécuter les migrations
    print_info "Application des migrations..."
    
    local migration_result=0
    if docker-compose -f "$DOCKER_COMPOSE_FILE" run --rm \
        -v "${SCRIPT_DIR}/data:/app/data:rw" \
        "$API_CONTAINER" \
        dotnet ef database update --no-build 2>&1 | tee -a "$LOG_FILE"; then
        print_success "Migrations appliquées avec succès"
    else
        print_error "Échec de l'application des migrations"
        migration_result=1
    fi
    
    # Redémarrer l'API si elle était en cours
    if [ "$api_running" = true ]; then
        print_info "Redémarrage du conteneur API..."
        docker-compose -f "$DOCKER_COMPOSE_FILE" start "$API_CONTAINER"
    fi
    
    return $migration_result
}

# Créer une nouvelle migration
create_migration() {
    local migration_name=$1
    
    if [ -z "$migration_name" ]; then
        print_error "Nom de migration requis"
        echo "Usage: $0 create <nom_migration>"
        return 1
    fi
    
    print_step "Création de la migration: $migration_name"
    
    # Vérifier que le projet peut être construit
    print_info "Construction du projet..."
    if ! docker-compose -f "$DOCKER_COMPOSE_FILE" build "$API_CONTAINER"; then
        print_error "Échec de la construction - impossible de créer la migration"
        return 1
    fi
    
    # Créer la migration
    if docker-compose -f "$DOCKER_COMPOSE_FILE" run --rm \
        -v "${SCRIPT_DIR}:/app/source:rw" \
        "$API_CONTAINER" \
        dotnet ef migrations add "$migration_name" --no-build 2>&1 | tee -a "$LOG_FILE"; then
        print_success "Migration créée: $migration_name"
        
        # Lister les fichiers de migration créés
        print_info "Fichiers de migration générés:"
        find "./Migrations" -name "*${migration_name}*" 2>/dev/null | sed 's/^/  /' || \
            print_warning "Impossible de lister les fichiers de migration"
        
        return 0
    else
        print_error "Échec de la création de la migration"
        return 1
    fi
}

# Rollback vers une migration spécifique
rollback_migration() {
    local target_migration=${1:-"0"}
    
    print_step "Rollback vers la migration: $target_migration"
    
    # Confirmer l'action
    if [ "$target_migration" = "0" ]; then
        print_warning "ATTENTION: Rollback complet - toutes les migrations seront annulées"
    else
        print_warning "ATTENTION: Rollback vers $target_migration"
    fi
    
    read -p "Continuer? (y/N): " -n 1 -r
    echo
    if [[ ! $REPLY =~ ^[Yy]$ ]]; then
        print_info "Rollback annulé"
        return 1
    fi
    
    # Exécuter le rollback
    if docker-compose -f "$DOCKER_COMPOSE_FILE" run --rm \
        -v "${SCRIPT_DIR}/data:/app/data:rw" \
        "$API_CONTAINER" \
        dotnet ef database update "$target_migration" --no-build 2>&1 | tee -a "$LOG_FILE"; then
        print_success "Rollback effectué vers: $target_migration"
        return 0
    else
        print_error "Échec du rollback"
        return 1
    fi
}

# Supprimer la dernière migration
remove_last_migration() {
    print_step "Suppression de la dernière migration"
    
    # Confirmer l'action
    print_warning "ATTENTION: La dernière migration sera supprimée définitivement"
    read -p "Continuer? (y/N): " -n 1 -r
    echo
    if [[ ! $REPLY =~ ^[Yy]$ ]]; then
        print_info "Suppression annulée"
        return 1
    fi
    
    # Supprimer la migration
    if docker-compose -f "$DOCKER_COMPOSE_FILE" run --rm \
        -v "${SCRIPT_DIR}:/app/source:rw" \
        "$API_CONTAINER" \
        dotnet ef migrations remove --no-build 2>&1 | tee -a "$LOG_FILE"; then
        print_success "Dernière migration supprimée"
        return 0
    else
        print_error "Échec de la suppression de la migration"
        return 1
    fi
}

# ================================================================
# MAIN FUNCTIONS
# ================================================================

# Afficher l'aide
show_help() {
    echo -e "${WHITE}Publimatik Migration Management Tool${NC}"
    echo -e "\n${YELLOW}Usage:${NC}"
    echo -e "  $0 [COMMAND] [OPTIONS]"
    echo -e "\n${YELLOW}Commands:${NC}"
    echo -e "  ${CYAN}status${NC}              Afficher l'état des migrations"
    echo -e "  ${CYAN}update${NC}              Appliquer les migrations en attente"
    echo -e "  ${CYAN}create <name>${NC}       Créer une nouvelle migration"
    echo -e "  ${CYAN}rollback [target]${NC}   Rollback vers une migration (défaut: 0)"
    echo -e "  ${CYAN}remove${NC}              Supprimer la dernière migration"
    echo -e "  ${CYAN}backup${NC}              Sauvegarder la base de données"
    echo -e "  ${CYAN}restore [backup]${NC}    Restaurer depuis une sauvegarde"
    echo -e "  ${CYAN}list-backups${NC}        Lister les sauvegardes disponibles"
    echo -e "  ${CYAN}help${NC}                Afficher cette aide"
    echo -e "\n${YELLOW}Examples:${NC}"
    echo -e "  $0 create AddUserProfiles"
    echo -e "  $0 update"
    echo -e "  $0 rollback InitialCreate"
    echo -e "  $0 backup"
    echo -e "  $0 restore backup-20241201-143022"
}

# Lister les sauvegardes
list_backups() {
    print_step "Sauvegardes disponibles"
    
    if [ -d "$BACKUP_DIR" ] && [ "$(ls -A "$BACKUP_DIR" 2>/dev/null)" ]; then
        echo -e "\n${WHITE}Fichiers de sauvegarde:${NC}"
        ls -la "$BACKUP_DIR" | grep -v "latest_backup.txt" | tail -n +2
        
        if [ -f "${BACKUP_DIR}/latest_backup.txt" ]; then
            local latest=$(cat "${BACKUP_DIR}/latest_backup.txt")
            echo -e "\n${GREEN}Dernière sauvegarde: $latest${NC}"
        fi
    else
        print_info "Aucune sauvegarde trouvée"
    fi
}

# ================================================================
# SCRIPT PRINCIPAL
# ================================================================

main() {
    local command=${1:-help}
    local db_type=$(detect_database_type)
    
    print_header "$DATABASE PUBLIMATIK - GESTION DES MIGRATIONS ($db_type) $DATABASE"
    
    case "$command" in
        "status")
            check_migration_status
            ;;
        "update"|"migrate")
            backup_database "$db_type"
            if ! run_migrations; then
                print_error "Échec des migrations"
                print_info "Restauration automatique de la sauvegarde..."
                restore_database "$db_type"
                exit 1
            fi
            ;;
        "create")
            if [ -z "${2:-}" ]; then
                print_error "Nom de migration requis"
                echo "Usage: $0 create <nom_migration>"
                exit 1
            fi
            create_migration "$2"
            ;;
        "rollback")
            backup_database "$db_type"
            rollback_migration "${2:-0}"
            ;;
        "remove")
            remove_last_migration
            ;;
        "backup")
            backup_database "$db_type"
            ;;
        "restore")
            restore_database "$db_type" "${2:-}"
            ;;
        "list-backups")
            list_backups
            ;;
        "help"|"-h"|"--help")
            show_help
            ;;
        *)
            print_error "Commande inconnue: $command"
            show_help
            exit 1
            ;;
    esac
}

# Exécution du script
main "$@"