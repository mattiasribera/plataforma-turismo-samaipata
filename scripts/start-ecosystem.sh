#!/usr/bin/env bash
# ════════════════════════════════════════════════════════════
# SamaipataTurismo — start-ecosystem.sh
# ════════════════════════════════════════════════════════════
# El "Botón Mágico" — levanta todo el ecosistema en 3 minutos
#
# Uso:
#   chmod +x start-ecosystem.sh
#   ./start-ecosystem.sh
# ════════════════════════════════════════════════════════════

set -e

GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

echo -e "${BLUE}╔══════════════════════════════════════════════════════════╗${NC}"
echo -e "${BLUE}║     Samaipata Turismo — Ecosystem Orchestrator          ║${NC}"
echo -e "${BLUE}║     PostgreSQL + API + Web + Admin                      ║${NC}"
echo -e "${BLUE}╚══════════════════════════════════════════════════════════╝${NC}"
echo ""

# ── Paso 1: Verificar Docker ──────────────────────────────
echo -e "${YELLOW}[1/5] Verificando Docker...${NC}"
if ! command -v docker &> /dev/null; then
    echo -e "${RED}✗ Docker no está instalado. Instálalo primero.${NC}"
    exit 1
fi
if ! docker compose version &> /dev/null; then
    echo -e "${RED}✗ Docker Compose no está disponible.${NC}"
    exit 1
fi
echo -e "${GREEN}✓ Docker OK${NC}"

# ── Paso 2: Limpiar contenedores viejos ───────────────────
echo -e "${YELLOW}[2/5] Limpiando contenedores existentes...${NC}"
docker compose down --remove-orphans 2>/dev/null || true
echo -e "${GREEN}✓ Limpieza completada${NC}"

# ── Paso 3: Build + Up ────────────────────────────────────
echo -e "${YELLOW}[3/5] Construyendo y levantando servicios...${NC}"
docker compose up --build -d

# ── Paso 4: Health Checks ─────────────────────────────────
echo -e "${YELLOW}[4/5] Esperando que los servicios estén saludables...${NC}"

MAX_RETRIES=60
INTERVAL=3

check_service() {
    local service=$1
    local url=$2
    local retries=0

    while [ $retries -lt $MAX_RETRIES ]; do
        if curl -sf "$url" > /dev/null 2>&1; then
            echo -e "${GREEN}  ✓ $service está listo${NC}"
            return 0
        fi
        retries=$((retries + 1))
        sleep $INTERVAL
    done

    echo -e "${RED}  ✗ $service no respondió después de $((MAX_RETRIES * INTERVAL))s${NC}"
    return 1
}

echo "  Esperando DB..."
check_service "PostgreSQL" "http://localhost:8080/api/health" || true

echo "  Esperando API..."
check_service "API (.NET 8)" "http://localhost:8080/api/health"

echo "  Esperando Web..."
check_service "Web (Next.js)" "http://localhost:3000"

echo "  Esperando Admin..."
check_service "Admin (Vite)" "http://localhost:5173"

# ── Paso 5: Resumen ──────────────────────────────────────
echo ""
echo -e "${GREEN}╔══════════════════════════════════════════════════════════╗${NC}"
echo -e "${GREEN}║           🎉 ECOSISTEMA LISTO — Samaipata Turismo      ║${NC}"
echo -e "${GREEN}╠══════════════════════════════════════════════════════════╣${NC}"
echo -e "${GREEN}║  🗄️  Base de datos:  postgres://localhost:5432          ║${NC}"
echo -e "${GREEN}║  🔌 API Backend:     http://localhost:8080/api          ║${NC}"
echo -e "${GREEN}║  🌐 Web Turista:     http://localhost:3000              ║${NC}"
echo -e "${GREEN}║  🛡️  Panel Admin:     http://localhost:5173              ║${NC}"
echo -e "${GREEN}╠══════════════════════════════════════════════════════════╣${NC}"
echo -e "${GREEN}║  Swagger:            http://localhost:8080/swagger      ║${NC}"
echo -e "${GREEN}║  Health Check:       http://localhost:8080/api/health   ║${NC}"
echo -e "${GREEN}╚══════════════════════════════════════════════════════════╝${NC}"
echo ""
echo -e "${BLUE}Comandos útiles:${NC}"
echo -e "  docker compose ps              → Ver estado de servicios"
echo -e "  docker compose logs -f api     → Logs de la API"
echo -e "  docker compose logs -f web     → Logs del frontend"
echo -e "  docker compose down            → Parar todo"
echo -e "  docker compose down -v         → Parar y borrar datos"
echo ""
