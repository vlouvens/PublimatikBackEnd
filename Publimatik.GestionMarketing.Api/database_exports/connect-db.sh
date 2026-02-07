#!/bin/bash
# Script de connexion rapide à PostgreSQL

echo "?? Connexion à PostgreSQL Publimatik..."
echo "Choisissez votre environnement:"
echo "1) Local Docker (localhost:5432)"
echo "2) Standalone Database (localhost:5432)" 
echo "3) Production (à configurer)"

read -p "Choix [1-3]: " choice

case $choice in
  1)
    echo "Connexion Docker..."
    docker exec -it publimatik-postgres psql -U postgres -d publimatik
    ;;
  2)
    echo "Connexion Standalone..."
    docker exec -it publimatik-postgres-standalone psql -U postgres -d publimatik
    ;;
  3)
    echo "Connexion Production..."
    psql -h your-prod-host -U publimatik -d publimatik
    ;;
  *)
    echo "Choix invalide"
    ;;
esac
