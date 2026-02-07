#!/bin/bash
# Script de nettoyage des contenUSs de test

echo "?? Nettoyage des contenUSs Publimatik Database..."

# Arrêter les contenUSs
docker-compose -f docker-compose-database.yml down -v

# Supprimer les volumes
docker volume rm database_exports_postgres_data_standalone database_exports_pgadmin_data 2>/dev/null

# Supprimer les images non utilisées
docker image prune -f

echo "? Nettoyage terminé !"
