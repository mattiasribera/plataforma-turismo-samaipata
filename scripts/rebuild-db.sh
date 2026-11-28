#!/usr/bin/env bash
# ════════════════════════════════════════════════════════════════
# SamaipataTurismo — Rebuild Database from Scratch
# ════════════════════════════════════════════════════════════════
# Uso:
#   ./scripts/rebuild-db.sh              → Reconstruir BD local
#   ./scripts/rebuild-db.sh vps          → Reconstruir BD en VPS
# ════════════════════════════════════════════════════════════════
set -euo pipefail

ENV_FILE="${2:-.env}"
COMPOSE_FILE="docker-compose.vps.yml"

if [ "${1:-}" = "vps" ]; then
    COMPOSE_FILE="docker-compose.vps.yml"
    ENV_FILE="/opt/samaipata/.env"
else
    COMPOSE_FILE="docker-compose.yml"
    ENV_FILE=".env"
fi

echo "⚠️  Esto borrará TODOS los datos de la base de datos."
read -p "¿Continuar? (s/N): " confirm
if [ "$confirm" != "s" ]; then
    echo "Abortado."
    exit 0
fi

echo "🛑 Deteniendo servicios..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" down --timeout 15

echo "🗑️  Borrando volúmenes de BD..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" down -v

echo "🚀 Iniciando solo la base de datos..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" up -d db

echo "⏳ Esperando que PostgreSQL esté listo..."
until docker compose -f "$COMPOSE_FILE" exec -T db pg_isready -U postgres 2>/dev/null; do
    sleep 2
done

echo "✅ Base de datos lista. Ahora levanta todo el stack:"
echo ""
echo "   docker compose -f $COMPOSE_FILE --env-file $ENV_FILE up -d --build"
echo ""
echo "   La API ejecutará las migraciones automáticamente (RUN_MIGRATIONS=true)"
