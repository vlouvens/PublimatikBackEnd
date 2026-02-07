# Script de connexion rapide à PostgreSQL

Write-Host "?? Connexion à PostgreSQL Publimatik..." -ForegroundColor Green
Write-Host "Choisissez votre environnement:"
Write-Host "1) Local Docker (localhost:5432)"
Write-Host "2) Standalone Database (localhost:5432)"
Write-Host "3) Production (à configurer)"

$choice = Read-Host "Choix [1-3]"

switch ($choice) {
    1 {
        Write-Host "Connexion Docker..." -ForegroundColor Cyan
        docker exec -it publimatik-postgres psql -U postgres -d publimatik
    }
    2 {
        Write-Host "Connexion Standalone..." -ForegroundColor Cyan
        docker exec -it publimatik-postgres-standalone psql -U postgres -d publimatik
    }
    3 {
        Write-Host "Connexion Production..." -ForegroundColor Cyan
        # Configurer selon votre environnement de production
        psql -h your-prod-host -U publimatik -d publimatik
    }
    default {
        Write-Host "Choix invalide" -ForegroundColor Red
    }
}
