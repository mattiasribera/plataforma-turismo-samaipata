#!/usr/bin/env bash
# ════════════════════════════════════════════════════════════════
# SamaipataTurismo — Docker Disk Cleanup
# ════════════════════════════════════════════════════════════════
# Previene que Docker llene el disco en el VPS.
# Ejecutar semanalmente vía cron o systemd timer.
#
# Uso:
#   ./scripts/docker-cleanup.sh          → Limpieza normal
#   ./scripts/docker-cleanup.sh --aggressive → Limpieza profunda
# ════════════════════════════════════════════════════════════════
set -euo pipefail

echo "=== Docker Disk Usage (antes) ==="
docker system df

echo ""
echo "🧹 Limpiando contenedores detenidos..."
docker container prune -f

echo "🧹 Limpiando imágenes huérfanas (dangling)..."
docker image prune -f

echo "🧹 Limpiando volúmenes no usados..."
docker volume prune -f

echo "🧹 Limpiando redes no usadas..."
docker network prune -f

if [ "${1:-}" = "--aggressive" ]; then
    echo ""
    echo "⚠️  Limpieza agresiva: eliminando build cache..."
    docker builder prune -a -f

    echo "⚠️  Eliminando imágenes no usadas por contenedores activos..."
    docker image prune -a -f
fi

echo ""
echo "=== Docker Disk Usage (después) ==="
docker system df

echo ""
echo "✅ Limpieza completada: $(date)"
