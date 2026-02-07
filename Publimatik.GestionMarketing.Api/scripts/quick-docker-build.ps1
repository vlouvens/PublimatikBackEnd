# Quick Docker Build and Launch Script for Publimatik (PowerShell)

Write-Host "?? Publimatik Docker Build and Launch" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Green

# Check Docker installation
try {
    docker --version | Out-Null
} catch {
    Write-Host "? Docker is not installed. Please install Docker Desktop first." -ForegroundColor Red
    Write-Host "   Download: https://www.docker.com/products/docker-desktop/" -ForegroundColor Yellow
    exit 1
}

# Check Docker Compose
try {
    docker-compose --version | Out-Null
} catch {
    Write-Host "? Docker Compose is not installed." -ForegroundColor Red
    exit 1
}

# Check if Docker is running
try {
    docker info | Out-Null
} catch {
    Write-Host "? Docker daemon is not running. Please start Docker Desktop." -ForegroundColor Red
    exit 1
}

Write-Host "? Docker environment is ready" -ForegroundColor Green

# Create necessary directories
Write-Host "?? Creating necessary directories..." -ForegroundColor Cyan
New-Item -ItemType Directory -Path "logs" -Force | Out-Null
New-Item -ItemType Directory -Path "nginx\ssl" -Force | Out-Null
New-Item -ItemType Directory -Path "monitoring" -Force | Out-Null

# Generate SSL certificates if they don't exist
if (!(Test-Path "nginx\ssl\publimatik.crt")) {
    Write-Host "?? Generating SSL certificates..." -ForegroundColor Yellow
    try {
        openssl req -x509 -nodes -days 365 -newkey rsa:2048 `
            -keyout "nginx\ssl\publimatik.key" `
            -out "nginx\ssl\publimatik.crt" `
            -subj "/C=FR/ST=Ile-de-France/L=Paris/O=Publimatik/OU=Development/CN=localhost" `
            -addext "subjectAltName=DNS:localhost,DNS:publimatik.local,IP:127.0.0.1"
        Write-Host "? SSL certificates generated" -ForegroundColor Green
    } catch {
        Write-Host "??  OpenSSL not found. SSL certificates will use default nginx config." -ForegroundColor Yellow
    }
}

# Stop any existing containers
Write-Host "?? Stopping existing containers..." -ForegroundColor Yellow
docker-compose down 2>$null

# Build and start services
Write-Host "?? Building and starting services..." -ForegroundColor Green
docker-compose up -d --build

# Wait for services to be ready
Write-Host "? Waiting for services to start..." -ForegroundColor Yellow
Start-Sleep -Seconds 10

# Check service status
Write-Host "?? Checking service status..." -ForegroundColor Cyan
docker-compose ps

# Test API health
Write-Host "?? Testing API health..." -ForegroundColor Cyan
for ($i = 1; $i -le 30; $i++) {
    try {
        Invoke-WebRequest -Uri "http://localhost:5000/health" -Method Head -UseBasicParsing -TimeoutSec 2 | Out-Null
        Write-Host "? API is healthy and responding" -ForegroundColor Green
        break
    } catch {
        if ($i -eq 30) {
            Write-Host "??  API health check timeout. Check logs with: docker-compose logs publimatik-api" -ForegroundColor Yellow
        } else {
            Write-Host "   Waiting for API... ($i/30)" -ForegroundColor Gray
            Start-Sleep -Seconds 2
        }
    }
}

Write-Host ""
Write-Host "?? Publimatik is now running!" -ForegroundColor Magenta
Write-Host ""
Write-Host "?? Access URLs:" -ForegroundColor Cyan
Write-Host "   • API Swagger:      http://localhost:5000" -ForegroundColor White
Write-Host "   • API Health:       http://localhost:5000/health" -ForegroundColor White
Write-Host "   • API HTTPS:        https://localhost:5001" -ForegroundColor White
Write-Host "   • PostgreSQL:       localhost:5432 (publimatik/publimatik123)" -ForegroundColor White
Write-Host "   • Redis:            localhost:6379" -ForegroundColor White
Write-Host "   • Grafana:          http://localhost:3001 (admin/admin123)" -ForegroundColor White
Write-Host "   • Prometheus:       http://localhost:9090" -ForegroundColor White
Write-Host "   • Mailhog:          http://localhost:8025" -ForegroundColor White
Write-Host ""
Write-Host "?? Your SocialMediaPublishLog entity is ready!" -ForegroundColor Green
Write-Host ""
Write-Host "?? Useful commands:" -ForegroundColor Yellow
Write-Host "   • View logs:        docker-compose logs -f publimatik-api" -ForegroundColor White
Write-Host "   • Stop services:    docker-compose down" -ForegroundColor White
Write-Host "   • Restart API:      docker-compose restart publimatik-api" -ForegroundColor White
Write-Host ""