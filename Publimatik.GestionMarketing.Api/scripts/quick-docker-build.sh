#!/bin/bash
# Quick Docker Build and Launch Script for Publimatik

echo "?? Publimatik Docker Build and Launch"
echo "====================================="

# Check Docker installation
if ! command -v docker &> /dev/null; then
    echo "? Docker is not installed. Please install Docker Desktop first."
    echo "   Download: https://www.docker.com/products/docker-desktop/"
    exit 1
fi

# Check Docker Compose
if ! command -v docker-compose &> /dev/null; then
    echo "? Docker Compose is not installed."
    exit 1
fi

# Check if Docker is running
if ! docker info &> /dev/null; then
    echo "? Docker daemon is not running. Please start Docker Desktop."
    exit 1
fi

echo "? Docker environment is ready"

# Create necessary directories
echo "?? Creating necessary directories..."
mkdir -p logs nginx/ssl monitoring

# Generate SSL certificates if they don't exist
if [ ! -f "nginx/ssl/publimatik.crt" ]; then
    echo "?? Generating SSL certificates..."
    if command -v openssl &> /dev/null; then
        openssl req -x509 -nodes -days 365 -newkey rsa:2048 \
            -keyout "nginx/ssl/publimatik.key" \
            -out "nginx/ssl/publimatik.crt" \
            -subj "/C=FR/ST=Ile-de-France/L=Paris/O=Publimatik/OU=Development/CN=localhost" \
            -addext "subjectAltName=DNS:localhost,DNS:publimatik.local,IP:127.0.0.1"
        echo "? SSL certificates generated"
    else
        echo "??  OpenSSL not found. SSL certificates will use default nginx config."
    fi
fi

# Stop any existing containers
echo "?? Stopping existing containers..."
docker-compose down 2>/dev/null || true

# Build and start services
echo "?? Building and starting services..."
docker-compose up -d --build

# Wait for services to be ready
echo "? Waiting for services to start..."
sleep 10

# Check service status
echo "?? Checking service status..."
docker-compose ps

# Test API health
echo "?? Testing API health..."
for i in {1..30}; do
    if curl -s http://localhost:5000/health &> /dev/null; then
        echo "? API is healthy and responding"
        break
    fi
    if [ $i -eq 30 ]; then
        echo "??  API health check timeout. Check logs with: docker-compose logs publimatik-api"
    else
        echo "   Waiting for API... ($i/30)"
        sleep 2
    fi
done

echo ""
echo "?? Publimatik is now running!"
echo ""
echo "?? Access URLs:"
echo "   • API Swagger:      http://localhost:5000"
echo "   • API Health:       http://localhost:5000/health"
echo "   • API HTTPS:        https://localhost:5001"
echo "   • PostgreSQL:       localhost:5432 (publimatik/publimatik123)"
echo "   • Redis:            localhost:6379"
echo "   • Grafana:          http://localhost:3001 (admin/admin123)"
echo "   • Prometheus:       http://localhost:9090"
echo "   • Mailhog:          http://localhost:8025"
echo ""
echo "?? Your SocialMediaPublishLog entity is ready!"
echo ""
echo "?? Useful commands:"
echo "   • View logs:        docker-compose logs -f publimatik-api"
echo "   • Stop services:    docker-compose down"
echo "   • Restart API:      docker-compose restart publimatik-api"
echo ""