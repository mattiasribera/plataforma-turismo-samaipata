#!/usr/bin/env bash
# ════════════════════════════════════════════════════════════════
# SamaipataTurismo — LAN Dev Environment + Observability
# ════════════════════════════════════════════════════════════════
# Versión reforzada con health checks, validación de Tailscale,
# safety nets de entorno y verificación de Docker.
#
# Uso:
#   ./scripts/dev-lan.sh              → Detecta IP y muestra status
#   ./scripts/dev-lan.sh up           → Limpia + levanta todo
#   ./scripts/dev-lan.sh down         → Detiene Docker
#   ./scripts/dev-lan.sh status       → Muestra IPs y URLs
# ════════════════════════════════════════════════════════════════
set -euo pipefail
# ── Colores ───────────────────────────────────────────────────
GREEN='\033[0;32m'; YELLOW='\033[1;33m'; BLUE='\033[0;34m'
RED='\033[0;31m'; CYAN='\033[0;36m'; NC='\033[0m'
# ── Safety: proyect root ──────────────────────────────────────
PROJECT_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$PROJECT_ROOT"
# ── Safety: verificar Docker ──────────────────────────────────
check_docker() {
    if ! docker info >/dev/null 2>&1; then
        echo -e "${RED}❌ Docker no está corriendo. Abortando.${NC}"
        exit 1
    fi
}
# ── Safety: verificar Tailscale ───────────────────────────────
check_tailscale() {
    if command -v tailscale &>/dev/null; then
        if tailscale status --json | grep -q '"LoginName"' 2>/dev/null; then
            return 0
        fi
        echo -e "${YELLOW}⚠️  Tailscale CLI detectado pero no conectado. Se usará LAN local.${NC}"
        return 1
    fi
    return 1
}
# ── Safety: verificar .env ────────────────────────────────────
check_env_files() {
    local missing=0
    if [ ! -f .env ]; then
        echo -e "${YELLOW}⚠️  Falta .env (se usan defaults). Crea uno desde .env.example${NC}"
    fi
    if [ ! -f Samaipata.API/.env ]; then
        echo -e "${YELLOW}⚠️  Falta Samaipata.API/.env (CLOUDINARY, OPENWEATHER vacíos)${NC}"
    fi
    if [ ! -f samaipata-web/.env.local ]; then
        echo -e "${YELLOW}⚠️  Falta samaipata-web/.env.local (se usan defaults de composa)${NC}"
    fi
    if [ ! -f Samaipata.Admin/.env ]; then
        echo -e "${YELLOW}⚠️  Falta Samaipata.Admin/.env (usa VITE_API_URL default)${NC}"
    fi
}
# ── Health check mejorado (con timeout y retry exponencial) ──
wait_for_service() {
    local url=$1
    local name=$2
    local max_attempts=30
    local attempt=1
    echo -n "  ⏳ Esperando $name..."
    while [ $attempt -le $max_attempts ]; do
        if curl -sf "$url" > /dev/null 2>&1; then
            echo -e " ${GREEN}✅${NC}"
            return 0
        fi
        sleep $(( attempt > 10 ? 2 : 1 ))
        echo -n "."
        attempt=$((attempt + 1))
    done
    echo -e "\n  ${RED}❌ Timeout esperando $name ($url)${NC}"
    return 1
}
# ── Liberación segura de puertos (solo contenedores Docker) ──
safe_free_ports() {
    for PORT in 3000 50629 5173 5432 5050 6379 9090 3100 9100 9121 9187; do
        local containers
        containers=$(docker ps -q --filter "publish=$PORT" 2>/dev/null || true)
        if [ -n "$containers" ]; then
            echo -e "   ${CYAN}   $PORT →${NC} liberando contenedor(es) Docker"
            echo "$containers" | xargs docker stop 2>/dev/null || true
        fi
    done
}
# ════════════════════════════════════════════════════════════════
echo ""
echo -e "${BLUE}╔═══════════════════════════════════════════════════════════════╗${NC}"
echo -e "${BLUE}║         SamaipataTurismo — LAN + Observability Setup         ║${NC}"
echo -e "${BLUE}╚═══════════════════════════════════════════════════════════════╝${NC}"
echo ""
# ── 1. Detectar IP — Tailscale → LAN ──────────────────────────
echo -e "${YELLOW}🔍 Detectando IP de la máquina host...${NC}"
echo ""
NETWORK_TYPE="desconocida"
HOST_IP=""
# Prioridad 1: Tailscale (solo si realmente conectado)
if check_tailscale; then
    HOST_IP=$(tailscale ip -4 2>/dev/null | grep -v '^$' | head -1 || true)
    if [ -n "$HOST_IP" ]; then
        NETWORK_TYPE="Tailscale"
        echo -e "${BLUE}  🌐 Red: Tailscale VPN${NC}"
    else
        HOST_IP=""
    fi
fi
# Prioridad 2: Tailscale via interfaz
if [ -z "$HOST_IP" ]; then
    TAILSCALE_IFACE_IP=$(ip addr show tailscale0 2>/dev/null | grep -oP 'inet \K[\d.]+' | head -1 || true)
    if [ -n "$TAILSCALE_IFACE_IP" ]; then
        HOST_IP="$TAILSCALE_IFACE_IP"
        NETWORK_TYPE="Tailscale (iface)"
    fi
fi
# Prioridad 3: LAN local
if [ -z "$HOST_IP" ]; then
    LAN_IP=$(hostname -I 2>/dev/null | awk '{print $1}' || true)
    if [ -z "$LAN_IP" ]; then
        LAN_IP=$(ip route get 1.1.1.1 2>/dev/null | grep -oP 'src \K[\d.]+' | head -1 || true)
    fi
    if [ -n "$LAN_IP" ]; then
        HOST_IP="$LAN_IP"
        NETWORK_TYPE="LAN Local"
        echo -e "${BLUE}  🏠 Red: LAN Local${NC}"
    fi
fi
# Fallback: entrada manual
if [ -z "$HOST_IP" ]; then
    echo ""
    echo -e "${RED}❌ No se pudo detectar IP automáticamente.${NC}"
    echo -e "${YELLOW}Ingresa la IP manualmente (ej: 192.168.1.100):${NC}"
    read -r HOST_IP
    if [ -z "$HOST_IP" ]; then
        echo -e "${RED}❌ IP no válida. Abortando.${NC}"
        exit 1
    fi
    NETWORK_TYPE="Manual"
fi
export HOST_IP
export HOST_LAN_IP="$HOST_IP"
echo -e "${GREEN}  📍 IP: ${HOST_IP} (${NETWORK_TYPE})${NC}"
echo ""
# ════════════════════════════════════════════════════════════════
case "${1:-}" in
    up)
        check_docker
        check_env_files
        # ── Limpieza controlada ─────────────────────────────
        echo -e "${YELLOW}🧹 Limpiando contenedores previos...${NC}"
        docker rm -f samaipata-api samaipata-web samaipata-admin samaipata-db-dev \
            samaipata-redis-dev samaipata-pgadmin samaipata-prometheus \
            samaipata-grafana samaipata-node-exporter \
            samaipata-postgres-exporter samaipata-redis-exporter 2>/dev/null || true
        docker container prune -f >/dev/null 2>&1 || true
        docker image prune -f >/dev/null 2>&1 || true
        docker builder prune -f >/dev/null 2>&1 || true
        echo -e "${GREEN}   ✅ Limpieza completada${NC}"
        echo ""
        # ── Detener servicios anteriores ────────────────────
        echo -e "${YELLOW}🛑 Deteniendo servicios Docker previos...${NC}"
        docker compose -f docker-compose.dev.yml --profile dev down --remove-orphans --timeout 10 2>/dev/null || true
        docker compose -f docker-compose.observability.yml down --timeout 10 2>/dev/null || true
        echo -e "${GREEN}   ✅ Servicios detenidos${NC}"
        echo ""
        # ── Liberar puertos de forma segura ────────────────
        echo -e "${YELLOW}🔌 Verificando puertos...${NC}"
        safe_free_ports
        echo -e "${GREEN}   ✅ Puertos verificados${NC}"
        echo ""
        # ── Red Docker ──────────────────────────────────────
        echo -e "${YELLOW}🌐 Verificando red Docker...${NC}"
        if ! docker network inspect samaipata-network >/dev/null 2>&1; then
            docker network create samaipata-network
            echo -e "${GREEN}   ✅ Red 'samaipata-network' creada${NC}"
        else
            echo -e "${GREEN}   ✅ Red existente${NC}"
        fi
        echo ""
        # ── Generar .env.lan desde .env.dev + overrides LAN ──
        echo -e "${YELLOW}📝 Generando configuración LAN (IP: ${HOST_IP})...${NC}"
        if [ -f .env.dev ]; then
            cp .env.dev .env.lan
        else
            cat > .env.lan << 'ENVEOF'
DATABASE_USER=postgres
DATABASE_PASSWORD=admin
DATABASE_NAME=SamaipataDB
JWT_SECRET_KEY=dev-secret-key-for-local-development-only
JWT_ISSUER=SamaipataAPI
JWT_AUDIENCE=SamaipataWeb
JWT_EXPIRY_HOURS=24
ALLOWED_ORIGINS=http://localhost:3000,http://localhost:5173,http://localhost:50629
ENVEOF
        fi
        cat >> .env.lan << ENVEOF
HOST_IP=${HOST_IP}
HOST_LAN_IP=${HOST_IP}
NEXT_PUBLIC_API_URL=http://${HOST_IP}:50629/api
VITE_API_URL=http://${HOST_IP}:50629/api
VITE_SIGNALR_URL=http://${HOST_IP}:50629/hubs
ALLOWED_ORIGINS=http://localhost:3000,http://localhost:5173,http://localhost:50629,http://${HOST_IP}:3000,http://${HOST_IP}:5173,http://${HOST_IP}:50629,https://samaipata-admin.pages.dev,https://www.visita-samaipata.me
ENVEOF
        mkdir -p samaipata-web/public/config
        cat > samaipata-web/public/config/api-config.json << JSONEOF
{
  "api": {
    "baseUrl": "http://${HOST_IP}:50629/api",
    "signalR": { "baseUrl": "http://${HOST_IP}:50629/hubs" }
  }
}
JSONEOF
        mkdir -p Samaipata.Admin/public/config
        cat > Samaipata.Admin/public/config/api-config.json << JSONEOF
{
  "api": {
    "baseUrl": "http://${HOST_IP}:50629/api",
    "signalR": {
      "carretera": "http://${HOST_IP}:50629/hubs/carretera",
      "live": "http://${HOST_IP}:50629/hubs/live"
    },
    "grafana": "http://${HOST_IP}:3100"
  }
}
JSONEOF
        echo -e "${GREEN}   ✅ Configuración LAN generada${NC}"
        echo ""
        # ── Paso 1: Infraestructura base ────────────────────
        echo -e "${YELLOW}🚀 Levantando PostgreSQL y Redis...${NC}"
        docker compose -f docker-compose.dev.yml --env-file .env.lan up -d db redis
        echo -e "${GREEN}   ✅ DB y Redis iniciados${NC}"
        echo ""
        # ── Health check: PostgreSQL ─────────────────────────
        echo -e "${YELLOW}⏳ Esperando que PostgreSQL esté listo...${NC}"
        for i in {1..30}; do
            if docker exec samaipata-db-dev pg_isready -U postgres >/dev/null 2>&1; then
                echo -e "${GREEN}   ✅ PostgreSQL acepta conexiones${NC}"
                break
            fi
            echo -n "."
            sleep 2
        done
        echo ""
        # ── Step 2: API + Web + Admin + Observabilidad ──────
        echo -e "${YELLOW}🚀 Compilando e iniciando API, Web, Admin + Observabilidad...${NC}"
        docker compose -f docker-compose.dev.yml \
            --env-file .env.lan \
            --profile dev \
            -f docker-compose.observability.yml \
            up --build -d
        # ── Health checks obligatorios (sin || true) ────────
        echo ""
        echo -e "${YELLOW}⏳ Verificando estado de servicios...${NC}"
        local failures=0
        wait_for_service "http://localhost:50629/api/health" "API .NET"      || failures=$((failures + 1))
        wait_for_service "http://localhost:3000"             "Next.js Web"    || failures=$((failures + 1))
        wait_for_service "http://localhost:5173"             "Vite Admin"     || failures=$((failures + 1))
        wait_for_service "http://localhost:9090/-/healthy"   "Prometheus"     || failures=$((failures + 1))
        wait_for_service "http://localhost:3100/api/health"  "Grafana"        || failures=$((failures + 1))
        echo ""
        if [ "$failures" -gt 0 ]; then
            echo -e "${YELLOW}⚠️  $failures servicio(s) no responden. Revisa los logs con:${NC}"
            echo -e "  docker compose -f docker-compose.dev.yml logs -f api"
            echo ""
        fi
        # ── Consola de Mando ─────────────────────────────────
        echo -e "${GREEN}══════════════════════════════════════════════════════════════${NC}"
        echo -e "${GREEN}  🎉 ENTORNO LAN + OBSERVABILIDAD LISTO                      ${NC}"
        echo -e "${GREEN}══════════════════════════════════════════════════════════════${NC}"
        echo ""
        echo -e "  ${CYAN}┌──────────────────────────────────────────────────────────────┐${NC}"
        printf "  ${CYAN}│  🌐 Red: %-21s IP: %-15s  │${NC}\n" "$NETWORK_TYPE" "$HOST_IP"
        echo -e "  ${CYAN}├──────────────────────────────────────────────────────────────┤${NC}"
        echo -e "  ${CYAN}│  🌐 Portal Turístico   → http://${HOST_IP}:3000              │${NC}"
        echo -e "  ${CYAN}│  🛡️  Panel Admin        → http://${HOST_IP}:5173              │${NC}"
        echo -e "  ${CYAN}│  🔌 API .NET           → http://${HOST_IP}:50629              │${NC}"
        echo -e "  ${CYAN}│  📚 Swagger            → http://${HOST_IP}:50629/swagger      │${NC}"
        echo -e "  ${CYAN}├──────────────────────────────────────────────────────────────┤${NC}"
        echo -e "  ${CYAN}│  📊 OBSERVABILIDAD                                         │${NC}"
        echo -e "  ${CYAN}│  📈 Prometheus         → http://localhost:9090               │${NC}"
        echo -e "  ${CYAN}│  📉 Grafana            → http://localhost:3100 (admin/admin) │${NC}"
        echo -e "  ${CYAN}│  🗄️  pgAdmin           → http://localhost:5050 (admin/admin) │${NC}"
        echo -e "  ${CYAN}└──────────────────────────────────────────────────────────────┘${NC}"
        echo ""
        ;;
    down)
        echo -e "${YELLOW}🛑 Deteniendo todos los servicios Docker...${NC}"
        docker compose -f docker-compose.dev.yml --profile dev -f docker-compose.observability.yml \
            down --remove-orphans --timeout 15 2>/dev/null || true
        docker compose -f docker-compose.observability.yml down --timeout 10 2>/dev/null || true
        echo -e "${GREEN}✅ Servicios detenidos${NC}"
        ;;
    status)
        echo -e "${YELLOW}📊 Estado de servicios:${NC}"
        echo ""
        echo -e "${CYAN}── Infraestructura ──${NC}"
        docker compose -f docker-compose.dev.yml --profile dev ps 2>/dev/null || echo "  (sin servicios)"
        echo ""
        echo -e "${CYAN}── Observabilidad ──${NC}"
        docker compose -f docker-compose.observability.yml ps 2>/dev/null || echo "  (sin servicios)"
        echo ""
        echo -e "  ${YELLOW}URLs de acceso:${NC}"
        echo -e "    ${BLUE}http://${HOST_IP}:3000${NC}    (Portal Turista)"
        echo -e "    ${BLUE}http://${HOST_IP}:5173${NC}    (Admin Panel)"
        echo -e "    ${BLUE}http://${HOST_IP}:50629${NC}    (API)"
        echo -e "    ${BLUE}http://localhost:3100${NC}    (Grafana)"
        echo -e "    ${BLUE}http://localhost:9090${NC}    (Prometheus)"
        ;;
    *)
        echo -e "${YELLOW}💡 Uso:${NC}"
        echo -e "  ${BLUE}./scripts/dev-lan.sh up${NC}      → Limpia y levanta todo"
        echo -e "  ${BLUE}./scripts/dev-lan.sh down${NC}    → Detiene servicios"
        echo -e "  ${BLUE}./scripts/dev-lan.sh status${NC} → Muestra estado"
        echo ""
        ;;
esac
