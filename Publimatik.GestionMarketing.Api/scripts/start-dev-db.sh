#!/bin/bash
# Script to start only the database and Redis containers for development

echo "?? Starting PostgreSQL and Redis for development..."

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

# Create logs directory if it doesn't exist
mkdir -p logs

# Start only the database and Redis
echo "?? Starting PostgreSQL and Redis..."
docker-compose up -d postgres redis mailhog

# Wait for services to start
echo "? Waiting for services to start..."
sleep 5

# Check health of services
echo "?? Checking health of services..."
docker-compose ps postgres redis mailhog

echo ""
echo "?? Development services are now running:"
echo "   • PostgreSQL:       localhost:5432 (user: publimatik, password: publimatik123)"
echo "   • Redis:            localhost:6379 (password: publimatik123)"
echo "   • Mailhog:          http://localhost:8025"
echo ""
echo "?? To view logs: docker-compose logs -f [postgres|redis|mailhog]"
echo "?? To stop: docker-compose down"
echo ""
echo "?? You can now run the API locally with:"
echo "   • ./launch-api.sh (Linux/macOS)"
echo "   • .\\launch-api.ps1 (Windows)"
echo ""