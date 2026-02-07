# PowerShell script to start the Publimatik API with Docker Compose

Write-Host "?? Starting Publimatik API with Docker Compose..." -ForegroundColor Green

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

# Check if SSL certificates exist, generate if they don't
if (!(Test-Path "nginx/ssl/publimatik.crt") -or !(Test-Path "nginx/ssl/publimatik.key")) {
    Write-Host "?? SSL certificates not found, generating..." -ForegroundColor Yellow
    & ".\scripts\generate-ssl-cert.ps1"
}

# Create logs directory if it doesn't exist
if (!(Test-Path "logs")) {
    New-Item -ItemType Directory -Path "logs" -Force | Out-Null
}

# Stop any existing containers
Write-Host "?? Stopping any existing containers..." -ForegroundColor Yellow
docker-compose down

# Pull latest images
Write-Host "?? Pulling latest images..." -ForegroundColor Cyan
docker-compose pull

# Start containers
Write-Host "?? Starting containers..." -ForegroundColor Green
docker-compose up -d

# Wait for services to start
Write-Host "? Waiting for services to start..." -ForegroundColor Yellow
Start-Sleep -Seconds 5

# Check health of services
Write-Host "?? Checking health of services..." -ForegroundColor Cyan
docker-compose ps

# Check if the API is running
Write-Host "?? Checking API health..." -ForegroundColor Cyan
try {
    Invoke-WebRequest -Uri "http://localhost:5000/health" -Method Head -UseBasicParsing -TimeoutSec 2 | Out-Null
    Write-Host "? API is running and healthy" -ForegroundColor Green
} catch {
    Write-Host "?? API may not be running yet, please check the logs with 'docker-compose logs publimatik-api'" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "?? Publimatik API is now running with the following services:" -ForegroundColor Cyan
Write-Host "   • API:              http://localhost:5000 and https://localhost:5001" -ForegroundColor White
Write-Host "   • API Health:       http://localhost:5000/health" -ForegroundColor White
Write-Host "   • Swagger UI:       http://localhost:5000" -ForegroundColor White
Write-Host "   • PostgreSQL:       localhost:5432" -ForegroundColor White
Write-Host "   • Redis:            localhost:6379" -ForegroundColor White
Write-Host "   • Prometheus:       http://localhost:9090" -ForegroundColor White
Write-Host "   • Grafana:          http://localhost:3001 (admin/admin123)" -ForegroundColor White
Write-Host "   • Mailhog:          http://localhost:8025" -ForegroundColor White
Write-Host ""
Write-Host "?? To view logs: docker-compose logs -f [service_name]" -ForegroundColor Yellow
Write-Host "?? To stop: docker-compose down" -ForegroundColor Yellow
Write-Host ""