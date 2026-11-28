#!/bin/bash
# ════════════════════════════════════════════════════════════
# SamaipataTurismo — Development Environment Manager
# ════════════════════════════════════════════════════════════
# Usage:
#   ./scripts/dev.sh up        → Start all services
#   ./scripts/dev.sh down      → Stop all services
#   ./scripts/dev.sh logs      → Tail logs (exit with Ctrl+C)
#   ./scripts/dev.sh rebuild   → Rebuild images + start
#   ./scripts/dev.sh status    → Container status
#   ./scripts/dev.sh prune     → Clean volumes/data
# ════════════════════════════════════════════════════════════

set -euo pipefail
cd "$(git rev-parse --show-toplevel 2>/dev/null || echo "$(dirname "$0")/..")"

COMPOSE_FILE="docker-compose.dev.yml"
HOST_IP="${HOST_LAN_IP:-$(tailscale ip -4 2>/dev/null || echo 'localhost')}"

# ── Colors ──────────────────────────────────────────────
RED='\033[0;31m'; GREEN='\033[0;32m'; YELLOW='\033[1;33m'
CYAN='\033[0;36m'; NC='\033[0m'

info()  { echo -e "${CYAN}[dev]${NC} $1"; }
ok()    { echo -e "${GREEN}[✓]${NC} $1"; }
warn()  { echo -e "${YELLOW}[!]${NC} $1"; }
err()   { echo -e "${RED}[✗]${NC} $1"; }

# ── Generate api-config.json for runtime ───────────────
gen_config() {
  info "Generando api-config.json para HOST_IP=${HOST_IP}..."
  mkdir -p samaipata-web/public/config
  mkdir -p Samaipata.Admin/public/config

  cat > samaipata-web/public/config/api-config.json << EOF
{
  "api": {
    "baseUrl": "http://${HOST_IP}:50629/api",
    "signalR": { "baseUrl": "http://${HOST_IP}:50629/hubs" }
  }
}
EOF

  cat > Samaipata.Admin/public/config/api-config.json << EOF
{
  "api": {
    "baseUrl": "http://${HOST_IP}:50629/api",
    "signalR": {
      "carretera": "http://${HOST_IP}:50629/hubs/carretera",
      "live": "http://${HOST_IP}:50629/hubs/live"
    },
    "grafana": ""
  }
}
EOF
  ok "api-config.json generado (IP: ${HOST_IP})"
}

# ── Build / Start ───────────────────────────────────────
up() {
  gen_config
  info "Levantando servicios..."
  docker compose -f "${COMPOSE_FILE}" up -d --build 2>&1 | grep -E "Container|Started|Warning|Error" || true
  echo ""
  status
}

down() {
  info "Deteniendo servicios..."
  docker compose -f "${COMPOSE_FILE}" down --timeout 30
  ok "Todo detenido"
}

rebuild() {
  warn "Reconstruyendo imágenes desde cero..."
  docker compose -f "${COMPOSE_FILE}" build --no-cache 2>&1 | tail -5
  up
}

logs() {
  exec docker compose -f "${COMPOSE_FILE}" logs -f
}

status() {
  echo -e "${CYAN}═══════════════════════════════════════${NC}"
  echo -e "${CYAN}  SamaipataTurismo — Dev Environment${NC}"
  echo -e "${CYAN}═══════════════════════════════════════${NC}"
  echo ""
  echo -e "  ${GREEN}Web:${NC}    http://${HOST_IP}:3000"
  echo -e "  ${GREEN}Admin:${NC}  http://${HOST_IP}:5173"
  echo -e "  ${GREEN}API:${NC}    http://${HOST_IP}:50629"
  echo -e "  ${GREEN}DB:${NC}     ${HOST_IP}:5432"
  echo -e "  ${GREEN}pgAdmin:${NC} http://${HOST_IP}:5050 (admin@samaipata.gob.bo / admin)"
  echo ""
  docker compose -f "${COMPOSE_FILE}" ps --format "table {{.Name}}\t{{.Status}}\t{{.Ports}}" 2>/dev/null || true
  echo ""
}

prune() {
  warn "⚠️  Esto borra TODOS los datos (DB, volúmenes)"
  warn "    Presiona Ctrl+C para cancelar..."
  sleep 3
  down
  docker compose -f "${COMPOSE_FILE}" down -v --remove-orphans
  docker system prune -f --volumes
  ok "Limpieza completa"
}

# ── Main ─────────────────────────────────────────────────
case "${1:-help}" in
  up)       up ;;
  down)     down ;;
  rebuild)  rebuild ;;
  logs)     logs ;;
  status)   status ;;
  prune)    prune ;;
  *)
    echo "Uso: $0 {up|down|logs|rebuild|status|prune}"
    echo ""
    echo "  up        → Inicia todo con hot-reload"
    echo "  down      → Detiene todo"
    echo "  rebuild   → Reconstruye imágenes + up"
    echo "  logs      → Logs en vivo (Ctrl+C para salir)"
    echo "  status    → Estado de servicios"
    echo "  prune     → Borra datos y volúmenes"
    ;;
esac
