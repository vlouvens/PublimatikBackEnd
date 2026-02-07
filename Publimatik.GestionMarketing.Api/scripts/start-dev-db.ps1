# PowerShell script to start only the database and Redis containers for development

Write-Host "?? Starting PostgreSQL and Redis for development..." -ForegroundColor Green

# Check if Docker is installed and running
try {
    $docker = Get-Command docker -ErrorAction Stop
} catch {
    Write-Host "? Docker is not installed or not in PATH" -ForegroundColor Red
    exit 1
}

# Check if Docker Compose is installed
try {
    $dockerCompose = Get-Command docker-compose -ErrorAction Stop
} catch {
    Write-Host "? Docker Compose is not installed or not in PATH" -ForegroundColor Red
    exit 1
}

# Check if Docker is running
try {
    docker info | Out-Null
} catch {
    Write-Host "? Docker daemon is not running" -ForegroundColor Red
    exit 1
}

Write-Host "? Docker and Docker Compose are available" -ForegroundColor Green

# Create logs directory if it doesn't exist
if (!(Test-Path "logs")) {
    New-Item -ItemType Directory -Path "logs" -Force | Out-Null
}

# Start only the database and Redis
Write-Host "?? Starting PostgreSQL and Redis..." -ForegroundColor Green
docker-compose up -d postgres redis mailhog

# Wait for services to start
Write-Host "? Waiting for services to start..." -ForegroundColor Yellow
Start-Sleep -Seconds 5

# Check health of services
Write-Host "?? Checking health of services..." -ForegroundColor Cyan
docker-compose ps postgres redis mailhog

Write-Host ""
Write-Host "?? Development services are now running:" -ForegroundColor Cyan
Write-Host "   • PostgreSQL:       localhost:5432 (user: publimatik, password: publimatik123)" -ForegroundColor White
Write-Host "   • Redis:            localhost:6379 (password: publimatik123)" -ForegroundColor White
Write-Host "   • Mailhog:          http://localhost:8025" -ForegroundColor White
Write-Host ""
Write-Host "?? To view logs: docker-compose logs -f [postgres|redis|mailhog]" -ForegroundColor Yellow
Write-Host "?? To stop: docker-compose down" -ForegroundColor Yellow
Write-Host ""
Write-Host "?? You can now run the API locally with:" -ForegroundColor Green
Write-Host "   • ./launch-api.sh (Linux/macOS)" -ForegroundColor White
Write-Host "   • .\launch-api.ps1 (Windows)" -ForegroundColor White
Write-Host ""