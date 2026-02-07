#!/bin/bash

echo "🔧 Configuration de Grafana avec Prometheus..."

# Variables
GRAFANA_URL="http://localhost:3001"
GRAFANA_USER="admin"
GRAFANA_PASS="grafana_admin_secure_password_2024!"
PROMETHEUS_URL="http://publimatik-prometheus:9090"

# Attendre que Grafana soit complètement démarré
echo "⏳ Attente du démarrage complet de Grafana..."
until curl -s -f "$GRAFANA_URL/api/health" > /dev/null; do
    sleep 2
done

echo "✅ Grafana est démarré !"

# Configuration de la datasource Prometheus
echo "📊 Configuration de la datasource Prometheus..."

# Créer la datasource Prometheus
curl -X POST \
  "$GRAFANA_URL/api/datasources" \
  -H "Content-Type: application/json" \
  -u "$GRAFANA_USER:$GRAFANA_PASS" \
  -d '{
    "name": "Prometheus",
    "type": "prometheus",
    "url": "http://localhost:9090",
    "access": "proxy",
    "isDefault": true,
    "jsonData": {
      "httpMethod": "POST",
      "prometheusType": "Prometheus",
      "prometheusVersion": "2.48.0"
    }
  }' 2>/dev/null

echo ""
echo "🌟 CONFIGURATION TERMINÉE !"
echo "=================================="
echo "🔗 Grafana:     http://localhost:3001"
echo "👤 Login:       admin / grafana_admin_secure_password_2024!"
echo "📊 Prometheus:  http://localhost:9090"
echo ""
echo "✅ Vous pouvez maintenant vous connecter à Grafana !"