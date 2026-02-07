#!/bin/bash

echo "🚀 Démarrage de Publimatik avec Grafana..."

# 1. Arrêt des services existants
echo "📛 Arrêt des services existants..."
docker-compose -f docker-compose.secure.yml down -v --remove-orphans

# 2. Nettoyage des volumes
echo "🧹 Nettoyage des volumes..."
docker volume prune -f

# 3. Démarrage séquentiel des services de base
echo "🔧 Démarrage des services de base..."
docker-compose -f docker-compose.secure.yml up -d redis rabbitmq

# 4. Attendre que les services soient prêts
echo "⏳ Attente des services de base (30s)..."
sleep 30

# 5. Démarrage des services de monitoring
echo "📊 Démarrage de Prometheus..."
docker-compose -f docker-compose.secure.yml up -d prometheus

echo "⏳ Attente de Prometheus (20s)..."
sleep 20

echo "📈 Démarrage de Grafana..."
docker-compose -f docker-compose.secure.yml up -d grafana

# 6. Démarrage de l'API
echo "🚀 Démarrage de l'API..."
docker-compose -f docker-compose.secure.yml up -d publimatik-api

# 7. Statut final
echo "✅ Vérification du statut..."
sleep 10
docker-compose -f docker-compose.secure.yml ps

echo ""
echo "🌟 SERVICES DISPONIBLES :"
echo "================================"
echo "🔗 API Publimatik:    http://localhost:5080"
echo "📊 Swagger UI:        http://localhost:5080/swagger"
echo "📈 Grafana:           http://localhost:3001 (admin/publimatik123)"
echo "📊 Prometheus:        http://localhost:9090"
echo "📮 RabbitMQ:          http://localhost:15672 (publimatik/publimatik@secure@123!)"
echo ""
echo "✅ Démarrage terminé !"