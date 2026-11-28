#!/usr/bin/env bash
# ════════════════════════════════════════════════════════════════
# SamaipataTurismo — Full LAN Stack Starter
# ════════════════════════════════════════════════════════════════
# Levanta: API + DB + Redis + Web (Next.js) + Admin (Vite)
# Accesible desde cualquier dispositivo en la LAN.
#
# Uso:
#   ./scripts/start-lan.sh              → Detecta IP y levanta todo
#   ./scripts/start-lan.sh down         → Detiene todo
#   ./scripts/start-lan.sh status       → Muestra estado y URLs
# ════════════════════════════════════════════════════════════════
set -euo pipefail

GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
RED='\033[0;31m'
CYAN='\033[0;36m'
NC='\033[0m'

PROJECT_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$PROJECT_ROOT"

COMPOSE_FILE="docker-compose.lan.yml"
ENV_FILE=".env"

check_prerequisites() {
    if ! docker info >/dev/null 2>&1; then
        echo -e "${RED}❌ Docker no está corriendo.${NC}"
        exit 1
    fi
    if [ ! -f "$ENV_FILE" ] && [ -f .env.vps ]; then
        echo -e "${YELLOW}⚠️  Usando .env.vps como .env${NC}"
        cp .env.vps .env
    fi
}

detect_ip() {
    local ip=""
    # Prioridad 1: Tailscale
    if command -v tailscale &>/dev/null; then
        ip=$(tailscale ip -4 2>/dev/null | head -1 || true)
    fi
    # Prioridad 2: LAN
    if [ -z "$ip" ]; then
        ip=$(hostname -I 2>/dev/null | awk '{print $1}' || true)
    fi
    if [ -z "$ip" ]; then
        ip=$(ip route get 1.1.1.1 2>/dev/null | grep -oP 'src \K[\d.]+' | head -1 || true)
    fi
    echo "$ip"
}

wait_for_service() {
    local url=$1 name=$2 max=${3:-30}
    echo -n "  ⏳ Esperando $name..."
    for i in $(seq 1 $max); do
        if curl -sf "$url" > /dev/null 2>&1; then
            echo -e " ${GREEN}✅${NC}"
            return 0
        fi
        sleep 2
        echo -n "."
    done
    echo -e "\n  ${RED}❌ Timeout ($name)${NC}"
    return 1
}

# ════════════════════════════════════════════════════════════════
echo ""
echo -e "${BLUE}╔═══════════════════════════════════════════════════════════════╗${NC}"
echo -e "${BLUE}║      SamaipataTurismo — Full LAN Stack                       ║${NC}"
echo -e "${BLUE}╚═══════════════════════════════════════════════════════════════╝${NC}"
echo ""

check_prerequisites

case "${1:-up}" in
    up)
        # ── Detectar IP ─────────────────────────────────────
        LAN_IP="${2:-$(detect_ip)}"
        if [ -z "$LAN_IP" ]; then
            echo -e "${RED}❌ No se pudo detectar IP. Pásala como argumento:${NC}"
            echo -e "   ./scripts/start-lan.sh up 192.168.1.100"
            exit 1
        fi
        export LAN_IP
        echo -e "${GREEN}  📍 IP detectada: ${LAN_IP}${NC}"
        echo ""

        # ── Bajar stack anterior si existe ─────────────────
        echo -e "${YELLOW}🛑 Deteniendo stack anterior...${NC}"
        docker compose -f "$COMPOSE_FILE" down --remove-orphans --timeout 15 2>/dev/null || true
        docker container prune -f >/dev/null 2>&1 || true

        # ── Generar api-config.json runtime ────────────────
        echo -e "${YELLOW}📝 Generando configuración LAN...${NC}"
        mkdir -p samaipata-web/public/config
        cat > samaipata-web/public/config/api-config.json << JSONEOF
{
  "api": {
    "baseUrl": "http://${LAN_IP}:8080/api",
    "signalR": { "baseUrl": "http://${LAN_IP}:8080/hubs" }
  }
}
JSONEOF
        mkdir -p Samaipata.Admin/public/config
        cat > Samaipata.Admin/public/config/api-config.json << JSONEOF
{
  "api": {
    "baseUrl": "http://${LAN_IP}:8080/api",
    "signalR": {
      "carretera": "http://${LAN_IP}:8080/hubs/carretera",
      "live": "http://${LAN_IP}:8080/hubs/live"
    }
  }
}
JSONEOF
        echo -e "${GREEN}   ✅ Config generada${NC}"
        echo ""

        # ── Build + Up ─────────────────────────────────────
        echo -e "${YELLOW}🚀 Construyendo e iniciando servicios...${NC}"
        echo -e "    (esto puede tomar varios minutos la primera vez)"
        echo ""
        LAN_IP="$LAN_IP" docker compose -f "$COMPOSE_FILE" up -d --build
        echo -e "${GREEN}   ✅ Servicios iniciados${NC}"
        echo ""

        # ── Health checks ──────────────────────────────────
        echo -e "${YELLOW}⏳ Verificando estado...${NC}"
        wait_for_service "http://localhost:8080/api/health" "API .NET" 45
        wait_for_service "http://localhost:3000" "Next.js Web"
        wait_for_service "http://localhost:5173" "Vite Admin"

        # ── Limpieza ───────────────────────────────────────
        docker image prune -f >/dev/null 2>&1 || true

        # ── Resumen ────────────────────────────────────────
        echo ""
        echo -e "${GREEN}══════════════════════════════════════════════════════════════${NC}"
        echo -e "${GREEN}  🎉 ECOSISTEMA COMPLETO EN LAN                              ${NC}"
        echo -e "${GREEN}══════════════════════════════════════════════════════════════${NC}"
        echo ""
        echo -e "  ${CYAN}🌐 Portal Web:     http://${LAN_IP}:3000${NC}"
        echo -e "  ${CYAN}🛡️  Panel Admin:   http://${LAN_IP}:5173${NC}"
        echo -e "  ${CYAN}🔌 API .NET:       http://${LAN_IP}:8080${NC}"
        echo -e "  ${CYAN}📚 Swagger:        http://${LAN_IP}:8080/swagger${NC}"
        echo -e "  ${CYAN}❤️  Health:        http://${LAN_IP}:8080/api/health${NC}"
        echo ""
        echo -e "  ${YELLOW}💡 Abre cualquiera de esas URLs desde tu teléfono${NC}"
        echo -e "  ${YELLOW}   o cualquier dispositivo en la misma red WiFi.${NC}"
        echo ""
        ;;

    down)
        echo -e "${YELLOW}🛑 Deteniendo servicios...${NC}"
        docker compose -f "$COMPOSE_FILE" down --timeout 30
        docker container prune -f >/dev/null 2>&1 || true
        echo -e "${GREEN}✅ Stack detenido${NC}"
        ;;

    status)
        echo -e "${YELLOW}📊 Estado:${NC}"
        echo ""
        docker compose -f "$COMPOSE_FILE" ps --format "table {{.Name}}\t{{.Status}}"
        echo ""
        local ip=$(detect_ip)
        if [ -n "$ip" ]; then
            echo -e "  ${CYAN}📡 IP:${NC} $ip"
            echo -e "  ${CYAN}🌐 Web:${NC}  http://$ip:3000"
            echo -e "  ${CYAN}🛡️  Admin:${NC} http://$ip:5173"
            echo -e "  ${CYAN}🔌 API:${NC}  http://$ip:8080"
        fi
        ;;

    *)
        echo -e "${YELLOW}💡 Uso:${NC}"
        echo -e "  ${CYAN}./scripts/start-lan.sh${NC}              → Levantar todo (IP auto)"
        echo -e "  ${CYAN}./scripts/start-lan.sh up 192.168.1.X${NC} → Con IP manual"
        echo -e "  ${CYAN}./scripts/start-lan.sh down${NC}         → Detener todo"
        echo -e "  ${CYAN}./scripts/start-lan.sh status${NC}       → Mostrar estado"
        ;;
esac
