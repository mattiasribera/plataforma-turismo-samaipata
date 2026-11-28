#!/usr/bin/env bash
# ════════════════════════════════════════════════════════════════════
# SamaipataTurismo — Playwright Test Runner
# ════════════════════════════════════════════════════════════════════
# Ejecuta tests E2E con diferentes configuraciones
#
# Uso:
#   ./scripts/test-runner.sh              → Todos los tests (lento)
#   ./scripts/test-runner.sh fast          → Solo tests públicos
#   ./scripts/test-runner.sh admin         → Solo tests de admin
#   ./scripts/test-runner.sh integration   → Solo tests de integración
#   ./scripts/test-runner.sh single <file> → Un archivo específico
#   ./scripts/test-runner.sh headed        → Con UI visual
#   ./scripts/test-runner.sh ui            → Abrir report HTML
#   ./scripts/test-runner.sh setup         → Solo auth setup
# ════════════════════════════════════════════════════════════════════

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"
WEB_DIR="$PROJECT_ROOT/samaipata-web"
TEST_DIR="$WEB_DIR/tests/e2e"

GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

export BASE_URL="${BASE_URL:-http://localhost:3000}"
export ADMIN_URL="${ADMIN_URL:-http://localhost:5173}"
export API_URL="${API_URL:-http://localhost:50629}"

cd "$WEB_DIR"

show_help() {
    echo -e "${BLUE}╔══════════════════════════════════════════════════════════╗${NC}"
    echo -e "${BLUE}║     SamaipataTurismo — Test Runner                     ║${NC}"
    echo -e "${BLUE}╚══════════════════════════════════════════════════════════╝${NC}"
    echo ""
    echo "Uso: ./scripts/test-runner.sh <comando>"
    echo ""
    echo "Comandos:"
    echo "  all          → Todos los tests (lento, ~5-10 min)"
    echo "  fast         → Tests públicos rápidos (~2 min)"
    echo "  admin        → Tests del panel admin (~3 min)"
    echo "  integration  → Tests de integración SignalR (~2 min)"
    echo "  single <f>   → Un archivo específico"
    echo "  headed       → Tests con UI visual (headed mode)"
    echo "  ui           → Abrir último report HTML"
    echo "  setup        → Solo ejecutar setup de autenticación"
    echo "  db-reset     → Resetear base de datos antes de tests"
    echo "  list         → Listar todos los tests disponibles"
    echo ""
    echo "Variables de entorno:"
    echo "  BASE_URL=<url>       URL del portal (default: localhost:3000)"
    echo "  ADMIN_URL=<url>       URL del admin (default: localhost:5173)"
    echo "  API_URL=<url>         URL del API (default: localhost:50629)"
    echo ""
    echo "Ejemplos:"
    echo "  BASE_URL=http://preview.vercel.app ./scripts/test-runner.sh fast"
    echo "  ./scripts/test-runner.sh single 10-mapa.spec.ts"
}

# Ensure dependencies are installed
ensure_deps() {
    if [ ! -d "node_modules" ]; then
        echo -e "${YELLOW}[setup] Instalando dependencias...${NC}"
        npm ci
    fi
    if [ ! -d "node_modules/@playwright" ]; then
        echo -e "${YELLOW}[setup] Instalando Playwright browsers...${NC}"
        npx playwright install --with-deps chromium
    fi
}

# Wait for services to be healthy
wait_for_services() {
    echo -e "${YELLOW}[health] Verificando servicios...${NC}"
    
    local max_retries=30
    local retry=0
    
    while [ $retry -lt $max_retries ]; do
        if curl -sf "$API_URL/api/health" > /dev/null 2>&1; then
            echo -e "${GREEN}  ✓ API respondiendo${NC}"
            break
        fi
        retry=$((retry + 1))
        sleep 2
    done
    
    if [ $retry -eq $max_retries ]; then
        echo -e "${RED}  ✗ API no responde en $((max_retries * 2))s. Asegúrate de que el ecosistema esté corriendo.${NC}"
        echo -e "${YELLOW}  Hint: docker compose -f docker-compose.dev.yml up -d${NC}"
        return 1
    fi
    
    echo -e "${GREEN}  ✓ Servicios listos${NC}"
}

# Run specific test groups
run_fast() {
    echo -e "${BLUE}[fast] Ejecutando tests públicos (~2 min)...${NC}"
    npx playwright test \
        --project=chromium \
        --grep "@fast" \
        --reporter=list \
        --timeout=30000
}

run_admin() {
    echo -e "${BLUE}[admin] Ejecutando tests de admin (~3 min)...${NC}"
    npx playwright test \
        --project=admin-auth \
        --reporter=list \
        --timeout=60000
}

run_integration() {
    echo -e "${BLUE}[integration] Ejecutando tests de integración (~2 min)...${NC}"
    npx playwright test \
        30-signalr.spec.ts \
        31-performance.spec.ts \
        --project=chromium \
        --reporter=list \
        --timeout=120000
}

run_all() {
    echo -e "${BLUE}[all] Ejecutando todos los tests (~10 min)...${NC}"
    ensure_deps
    wait_for_services
    npx playwright test \
        --reporter=list \
        --timeout=120000 \
        --trace=on-first-retry
}

run_headed() {
    echo -e "${BLUE}[headed] Ejecutando tests con UI visual...${NC}"
    ensure_deps
    wait_for_services
    npx playwright test \
        --project=chromium \
        --headed \
        --reporter=list
}

run_single() {
    local file="$1"
    if [ -z "$file" ]; then
        echo -e "${RED}Error: Especifica el archivo${NC}"
        echo "Ejemplo: ./scripts/test-runner.sh single 10-mapa.spec.ts"
        exit 1
    fi
    if [ ! -f "$TEST_DIR/$file" ]; then
        echo -e "${RED}Error: $file no existe en $TEST_DIR${NC}"
        exit 1
    fi
    echo -e "${BLUE}[single] Ejecutando $file...${NC}"
    npx playwright test "$TEST_DIR/$file" \
        --project=chromium \
        --headed \
        --reporter=list
}

run_setup() {
    echo -e "${BLUE}[setup] Ejecutando setup de autenticación...${NC}"
    ensure_deps
    wait_for_services
    npx playwright test auth.setup.ts --project=setup --reporter=list
}

list_tests() {
    echo -e "${BLUE}Tests disponibles:${NC}"
    echo ""
    echo "--- Públicos ---"
    ls $TEST_DIR/1*.spec.ts 2>/dev/null | xargs -I{} basename {}
    echo ""
    echo "--- Admin ---"
    ls $TEST_DIR/2*.spec.ts 2>/dev/null | xargs -I{} basename {}
    echo ""
    echo "--- Integración ---"
    ls $TEST_DIR/3*.spec.ts 2>/dev/null | xargs -I{} basename {}
    echo ""
    echo "--- RBAC ---"
    ls $TEST_DIR/0*.spec.ts 2>/dev/null | xargs -I{} basename {}
    echo ""
    echo "Total: $(find $TEST_DIR -name '*.spec.ts' | wc -l) archivos"
}

open_report() {
    if [ -d "playwright-report" ]; then
        npx playwright show-report
    else
        echo -e "${RED}No hay report disponible. Ejecuta tests primero.${NC}"
    fi
}

# Main
COMMAND="${1:-all}"

case "$COMMAND" in
    all)          run_all ;;
    fast)         ensure_deps && wait_for_services && run_fast ;;
    admin)        ensure_deps && wait_for_services && run_admin ;;
    integration)  ensure_deps && wait_for_services && run_integration ;;
    headed)       ensure_deps && wait_for_services && run_headed ;;
    single)       ensure_deps && wait_for_services && run_single "$2" ;;
    setup)        ensure_deps && wait_for_services && run_setup ;;
    list)         list_tests ;;
    ui)           open_report ;;
    -h|--help|help) show_help ;;
    *)
        echo -e "${RED}Comando desconocido: $COMMAND${NC}"
        show_help
        exit 1
        ;;
esac
