# Script de nettoyage des contenUSs de test

Write-Host "?? Nettoyage des contenUSs Publimatik Database..." -ForegroundColor Cyan

# Arrêter les contenUSs
docker-compose -f docker-compose-database.yml down -v

# Supprimer les volumes
docker volume rm database_exports_postgres_data_standalone database_exports_pgadmin_data 2>$null

# Supprimer les images non utilisées  
docker image prune -f

Write-Host "? Nettoyage terminé !" -ForegroundColor Green
