#!/bin/bash

# =============================================================================
# PUBLIMATIK DEPLOYMENT SCRIPT - Multi-OS Support
# =============================================================================
# Description: Script automatisé pour déployer et lancer l'application Publimatik
# Auteur: Équipe Publimatik
# Version: 1.0.0
# Date: 2025-01-06
# =============================================================================

set -e  # Arrêter le script en cas d'erreur

# Configuration des couleurs pour l'affichage
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
PURPLE='\033[0;35m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Configuration des chemins
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/../../../" && pwd)"
API_DIR="$ROOT_DIR/Publimatik.GestionMarketing.Api"
INFRASTRUCTURE_DIR="$ROOT_DIR/ManagementEndPoint/Publimatik.Marketing.Infrastructure"

# Configuration par défaut
DEFAULT_ENVIRONMENT="Development"
DEFAULT_MODE="debug"

# Fonction d'affichage avec couleurs
print_header() {
    echo -e "${CYAN}"
    echo "============================================================================="
    echo "  ?? PUBLIMATIK DEPLOYMENT SCRIPT v1.0.0"
    echo "============================================================================="
    echo -e "${NC}"
}

print_step() {
    echo -e "${BLUE}?? $1${NC}"
}

print_success() {
    echo -e "${GREEN}? $1${NC}"
}

print_warning() {
    echo -e "${YELLOW}??  $1${NC}"
}

print_error() {
    echo -e "${RED}? $1${NC}"
}

print_info() {
    echo -e "${PURPLE}??  $1${NC}"
}

# Fonction de détection de l'OS
detect_os() {
    case "$(uname -s)" in
        Linux*)     OS=Linux;;
        Darwin*)    OS=Mac;;
        CYGWIN*)    OS=Cygwin;;
        MINGW*)     OS=MinGw;;
        MSYS*)      OS=Git;;
        *)          OS="UNKNOWN:$(uname -s)"
    esac
    print_info "Système détecté: $OS"
}

# Fonction de vérification des prérequis
check_prerequisites() {
    print_step "Vérification des prérequis..."
    
    # Vérifier .NET
    if ! command -v dotnet &> /dev/null; then
        print_error ".NET SDK n'est pas installé. Veuillez l'installer depuis https://dotnet.microsoft.com/"
        exit 1
    fi
    
    DOTNET_VERSION=$(dotnet --version)
    print_success ".NET SDK installé: $DOTNET_VERSION"
    
    # Vérifier Docker (optionnel)
    if command -v docker &> /dev/null; then
        DOCKER_VERSION=$(docker --version)
        print_success "Docker installé: $DOCKER_VERSION"
        DOCKER_AVAILABLE=true
    else
        print_warning "Docker non disponible. Les services containerisés ne pourront pas être lancés."
        DOCKER_AVAILABLE=false
    fi
    
    # Vérifier Docker Compose (optionnel)
    if command -v docker-compose &> /dev/null; then
        COMPOSE_VERSION=$(docker-compose --version)
        print_success "Docker Compose installé: $COMPOSE_VERSION"
        COMPOSE_AVAILABLE=true
    else
        print_warning "Docker Compose non disponible."
        COMPOSE_AVAILABLE=false
    fi
}

# Fonction de migration EF Core
run_migrations() {
    print_step "Exécution des migrations Entity Framework..."
    
    cd "$INFRASTRUCTURE_DIR"
    
    # Vérifier si des migrations existent
    if [ ! -d "Migrations" ]; then
        print_warning "Aucun dossier Migrations trouvé. Création de la première migration..."
        dotnet ef migrations add InitialMigration --startup-project "$API_DIR"
    fi
    
    # Appliquer les migrations
    print_info "Application des migrations à la base de données..."
    dotnet ef database update --startup-project "$API_DIR"
    
    if [ $? -eq 0 ]; then
        print_success "Migrations appliquées avec succès"
    else
        print_error "Échec de l'application des migrations"
        exit 1
    fi
}

# Fonction d'insertion des données de seed
seed_database() {
    print_step "Insertion des données de seed..."
    
    # Données pour les plateformes
    print_info "Insertion des plateformes..."
    
    cd "$API_DIR"
    
    # Créer un script temporaire pour le seed
    cat > temp_seed.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.Marketing.Domain.Entities;

var connectionString = "Data Source=publimatik_dev.db";
var options = new DbContextOptionsBuilder<PublimatikDbContext>()
    .UseSqlite(connectionString)
    .Options;

using var context = new PublimatikDbContext(options);

// Seed Platforms
if (!await context.Platforms.AnyAsync())
{
    var platforms = new[]
    {
        new Platform
        {
            Id = new Guid("10000000-0000-0000-0000-000000000001"),
            Name = "Facebook",
            Description = "Réseau social Facebook pour partager du contenu avec vos amis et followers",
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        },
        new Platform
        {
            Id = new Guid("10000000-0000-0000-0000-000000000002"),
            Name = "Twitter",
            Description = "Plateforme de microblogging Twitter (X) pour des messages courts et engageants",
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        },
        new Platform
        {
            Id = new Guid("10000000-0000-0000-0000-000000000003"),
            Name = "LinkedIn",
            Description = "Réseau social professionnel LinkedIn pour le contenu business et corporate",
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        },
        new Platform
        {
            Id = new Guid("10000000-0000-0000-0000-000000000004"),
            Name = "Instagram",
            Description = "Plateforme visuelle Instagram pour le partage de photos et stories",
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        },
        new Platform
        {
            Id = new Guid("10000000-0000-0000-0000-000000000005"),
            Name = "TikTok",
            Description = "Plateforme de vidéos courtes TikTok pour du contenu viral et engageant",
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        },
        new Platform
        {
            Id = new Guid("10000000-0000-0000-0000-000000000006"),
            Name = "YouTube",
            Description = "Plateforme vidéo YouTube pour du contenu long-format et des chaînes",
            IsActive = true,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        }
    };
    
    context.Platforms.AddRange(platforms);
    await context.SaveChangesAsync();
    Console.WriteLine($"? {platforms.Length} plateformes ajoutées");
}

// Seed SupportedLanguages
if (!await context.SupportedLanguages.AnyAsync())
{
    var languages = new[]
    {
        new SupportedLanguage
        {
            Id = new Guid("20000000-0000-0000-0000-000000000001"),
            Code = "fr",
            Label = "Français",
            NativeName = "Français",
            IsActive = true,
            IsDefault = true,
            Direction = "ltr",
            DisplayOrder = 1,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        },
        new SupportedLanguage
        {
            Id = new Guid("20000000-0000-0000-0000-000000000002"),
            Code = "en",
            Label = "English",
            NativeName = "English",
            IsActive = true,
            IsDefault = false,
            Direction = "ltr",
            DisplayOrder = 2,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        }
    };
    
    context.SupportedLanguages.AddRange(languages);
    await context.SaveChangesAsync();
    Console.WriteLine($"? {languages.Length} langues ajoutées");
}

// Seed GlobalSettings
var settingsToAdd = new[]
{
    new { Key = "DefaultPlatforms", Value = "[\"Facebook\", \"Twitter\", \"LinkedIn\", \"Instagram\", \"TikTok\", \"YouTube\"]", Description = "Liste des plateformes par défaut supportées par l'application", Type = "JSON" },
    new { Key = "DefaultLanguage", Value = "fr", Description = "Code de la langue par défaut de l'application", Type = "String" },
    new { Key = "SupportedLanguages", Value = "[\"fr\", \"en\"]", Description = "Liste des codes de langues supportées par l'application", Type = "JSON" },
    new { Key = "TrialDefaultDuration", Value = "7", Description = "Durée par défaut d'une période d'essai en jours", Type = "Int" },
    new { Key = "TrialAutoConversion", Value = "false", Description = "Indique si les essais doivent être automatiquement convertis en abonnements payants", Type = "Boolean" }
};

var addedSettings = 0;
foreach (var setting in settingsToAdd)
{
    if (!await context.GlobalSettings.AnyAsync(gs => gs.Key == setting.Key))
    {
        context.GlobalSettings.Add(new GlobalSetting
        {
            Key = setting.Key,
            Value = setting.Value,
            Description = setting.Description,
            Type = setting.Type,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        addedSettings++;
    }
}

if (addedSettings > 0)
{
    await context.SaveChangesAsync();
    Console.WriteLine($"? {addedSettings} paramètres globaux ajoutés");
}

Console.WriteLine("?? Seed terminé avec succès !");
EOF

    # Exécuter le script de seed
    dotnet script temp_seed.cs
    
    # Nettoyer le fichier temporaire
    rm -f temp_seed.cs
    
    if [ $? -eq 0 ]; then
        print_success "Données de seed insérées avec succès"
    else
        print_error "Échec de l'insertion des données de seed"
        exit 1
    fi
}

# Fonction de lancement en mode debug
launch_debug() {
    print_step "Lancement de l'application en mode Debug..."
    
    cd "$API_DIR"
    
    print_info "Démarrage de l'API Publimatik..."
    print_info "URL: http://localhost:5001"
    print_info "Swagger: http://localhost:5001/swagger"
    print_info "Environnement: $ENVIRONMENT"
    
    # Lancer l'application
    ASPNETCORE_ENVIRONMENT="$ENVIRONMENT" dotnet run
}

# Fonction de lancement des services Docker
launch_docker() {
    print_step "Lancement des services Docker..."
    
    if [ "$DOCKER_AVAILABLE" != true ]; then
        print_error "Docker n'est pas disponible sur ce système"
        exit 1
    fi
    
    cd "$ROOT_DIR"
    
    # Vérifier si docker-compose.yml existe
    if [ -f "docker-compose.yml" ]; then
        COMPOSE_FILE="docker-compose.yml"
    elif [ -f "docker-compose.secure.yml" ]; then
        COMPOSE_FILE="docker-compose.secure.yml"
    else
        print_error "Aucun fichier docker-compose trouvé"
        exit 1
    fi
    
    print_info "Utilisation du fichier: $COMPOSE_FILE"
    
    # Arrêter les conteneurs existants
    print_info "Arrêt des conteneurs existants..."
    docker-compose -f "$COMPOSE_FILE" down
    
    # Construire et démarrer les services
    print_info "Construction et démarrage des services..."
    docker-compose -f "$COMPOSE_FILE" up --build -d
    
    if [ $? -eq 0 ]; then
        print_success "Services Docker démarrés avec succès"
        print_info "API: http://localhost:5080"
        print_info "Grafana: http://localhost:3002 (admin/admin123)"
        print_info "RabbitMQ: http://localhost:15672 (guest/guest)"
        
        # Afficher l'état des services
        print_step "État des services:"
        docker-compose -f "$COMPOSE_FILE" ps
    else
        print_error "Échec du démarrage des services Docker"
        exit 1
    fi
}

# Fonction de nettoyage
cleanup() {
    print_step "Nettoyage..."
    
    # Supprimer les fichiers temporaires
    cd "$API_DIR"
    rm -f temp_seed.cs
    
    print_success "Nettoyage terminé"
}

# Fonction d'affichage de l'aide
show_help() {
    echo -e "${CYAN}"
    echo "UTILISATION:"
    echo "  $0 [OPTIONS]"
    echo ""
    echo "OPTIONS:"
    echo "  -m, --mode MODE          Mode de lancement (debug|docker) [défaut: debug]"
    echo "  -e, --environment ENV    Environnement (.NET) [défaut: Development]"
    echo "  --skip-migration         Ignorer les migrations EF"
    echo "  --skip-seed             Ignorer l'insertion des données"
    echo "  --clean                 Nettoyer avant de commencer"
    echo "  -h, --help              Afficher cette aide"
    echo ""
    echo "EXEMPLES:"
    echo "  $0                      # Mode debug par défaut"
    echo "  $0 -m docker           # Lancer avec Docker"
    echo "  $0 -e Production       # Environnement Production"
    echo "  $0 --skip-migration    # Ignorer les migrations"
    echo ""
    echo "MODES DISPONIBLES:"
    echo "  debug    Lancer l'application en mode développement local"
    echo "  docker   Lancer avec Docker Compose (services complets)"
    echo -e "${NC}"
}

# Fonction principale
main() {
    # Variables par défaut
    MODE="$DEFAULT_MODE"
    ENVIRONMENT="$DEFAULT_ENVIRONMENT"
    SKIP_MIGRATION=false
    SKIP_SEED=false
    CLEAN=false
    
    # Parser les arguments
    while [[ $# -gt 0 ]]; do
        case $1 in
            -m|--mode)
                MODE="$2"
                shift 2
                ;;
            -e|--environment)
                ENVIRONMENT="$2"
                shift 2
                ;;
            --skip-migration)
                SKIP_MIGRATION=true
                shift
                ;;
            --skip-seed)
                SKIP_SEED=true
                shift
                ;;
            --clean)
                CLEAN=true
                shift
                ;;
            -h|--help)
                show_help
                exit 0
                ;;
            *)
                print_error "Option inconnue: $1"
                show_help
                exit 1
                ;;
        esac
    done
    
    # Validation du mode
    if [[ "$MODE" != "debug" && "$MODE" != "docker" ]]; then
        print_error "Mode invalide: $MODE. Modes disponibles: debug, docker"
        exit 1
    fi
    
    # Démarrer le processus
    print_header
    print_info "Mode: $MODE"
    print_info "Environnement: $ENVIRONMENT"
    print_info "Répertoire racine: $ROOT_DIR"
    
    # Nettoyer si demandé
    if [ "$CLEAN" = true ]; then
        cleanup
    fi
    
    # Détecter l'OS
    detect_os
    
    # Vérifier les prérequis
    check_prerequisites
    
    # Exécuter les migrations
    if [ "$SKIP_MIGRATION" = false ]; then
        run_migrations
    else
        print_warning "Migrations ignorées"
    fi
    
    # Insérer les données de seed
    if [ "$SKIP_SEED" = false ]; then
        seed_database
    else
        print_warning "Données de seed ignorées"
    fi
    
    # Lancer l'application selon le mode
    case "$MODE" in
        debug)
            launch_debug
            ;;
        docker)
            launch_docker
            ;;
    esac
    
    print_success "Script terminé avec succès!"
}

# Gestion des signaux pour nettoyage
trap cleanup EXIT

# Exécuter le script principal
main "$@"