#!/bin/bash
# Script to start the Publimatik API with Docker Compose

echo "?? Starting Publimatik API with Docker Compose..."

# Check if Docker is installed and running
if ! command -v docker &> /dev/null; then
    echo "? Docker is not installed or not in PATH"
    exit 1
fi

# Check if Docker Compose is installed
if ! command -v docker-compose &> /dev/null; then
    echo "? Docker Compose is not installed or not in PATH"
    exit 1
fi

# Check if Docker is running
if ! docker info &> /dev/null; then
    echo "? Docker daemon is not running"
    exit 1
fi

echo "? Docker and Docker Compose are available"

# Check if SSL certificates exist, generate if they don't
if [ ! -f "nginx/ssl/publimatik.crt" ] || [ ! -f "nginx/ssl/publimatik.key" ]; then
    echo "?? SSL certificates not found, generating..."
    chmod +x scripts/generate-ssl-cert.sh
    ./scripts/generate-ssl-cert.sh
fi

# Create logs directory if it doesn't exist
mkdir -p logs

# Stop any existing containers
echo "?? Stopping any existing containers..."
docker-compose down

# Pull latest images
echo "?? Pulling latest images..."
docker-compose pull

# Start containers
echo "?? Starting containers..."
docker-compose up -d

# Wait for services to start
echo "? Waiting for services to start..."
sleep 5

# Check health of services
echo "?? Checking health of services..."
docker-compose ps

# Check if the API is running
echo "?? Checking API health..."
if curl -s http://localhost:5000/health &> /dev/null; then
    echo "? API is running and healthy"
else
    echo "?? API may not be running yet, please check the logs with 'docker-compose logs publimatik-api'"
fi

echo ""
echo "?? Publimatik API is now running with the following services:"
echo "   • API:              http://localhost:5000 and https://localhost:5001"
echo "   • API Health:       http://localhost:5000/health"
echo "   • Swagger UI:       http://localhost:5000"
echo "   • PostgreSQL:       localhost:5432"
echo "   • Redis:            localhost:6379"
echo "   • Prometheus:       http://localhost:9090"
echo "   • Grafana:          http://localhost:3001 (admin/admin123)"
echo "   • Mailhog:          http://localhost:8025"
echo ""
echo "?? To view logs: docker-compose logs -f [service_name]"
echo "?? To stop: docker-compose down"
echo ""