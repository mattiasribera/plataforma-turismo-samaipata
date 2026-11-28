#!/bin/bash
# ════════════════════════════════════════════════════════════
# SamaipataTurismo — Development Environment Startup Script
# ════════════════════════════════════════════════════════════
# Starts: DB + API + Web (optionally Admin)
# Usage: ./scripts/dev-start.sh [services...]
# Examples:
#   ./scripts/dev-start.sh              → Start DB + API + Web
#   ./scripts/dev-start.sh admin        → Start DB + API + Web + Admin
#   ./scripts/dev-start.sh all          → Start everything including pgAdmin
# ════════════════════════════════════════════════════════════

set -e

COMPOSE_FILE="docker-compose.dev.yml"
COMPOSE_CMD="docker compose -f $COMPOSE_FILE"

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

log_info() { echo -e "${BLUE}[INFO]${NC} $1"; }
log_success() { echo -e "${GREEN}[SUCCESS]${NC} $1"; }
log_warning() { echo -e "${YELLOW}[WARNING]${NC} $1"; }
log_error() { echo -e "${RED}[ERROR]${NC} $1"; }

show_help() {
    echo "Usage: $0 [service...]"
    echo ""
    echo "Services:"
    echo "  db       - PostgreSQL + PostGIS (default)"
    echo "  api      - .NET 8 API (default)"
    echo "  web      - Next.js web frontend (default)"
    echo "  admin    - Vite admin frontend"
    echo "  pgadmin  - pgAdmin for database inspection"
    echo "  all      - Start everything"
    echo ""
    echo "Examples:"
    echo "  $0              # Start DB + API + Web"
    echo "  $0 admin        # Start DB + API + Web + Admin"
    echo "  $0 all          # Start all services"
    echo "  $0 api web      # Start only API and Web"
}

# Parse arguments
SERVICES=()
START_ALL=false

if [ $# -eq 0 ]; then
    SERVICES=(db api web)
else
    for arg in "$@"; do
        case $arg in
            -h|--help)
                show_help
                exit 0
                ;;
            all)
                START_ALL=true
                ;;
            db|api|web|admin|pgadmin)
                SERVICES+=("$arg")
                ;;
            *)
                log_error "Unknown service: $arg"
                show_help
                exit 1
                ;;
        esac
    done
fi

# Default services if none specified
if [ ${#SERVICES[@]} -eq 0 ]; then
    SERVICES=(db api web)
fi

if [ "$START_ALL" = true ]; then
    SERVICES=(db api web admin pgadmin)
fi

# Check if docker is running
if ! docker info > /dev/null 2>&1; then
    log_error "Docker is not running. Please start Docker first."
    exit 1
fi

# Check if docker-compose file exists
if [ ! -f "$COMPOSE_FILE" ]; then
    log_error "docker-compose.dev.yml not found in $(pwd)"
    exit 1
fi

log_info "Starting development environment..."
log_info "Services: ${SERVICES[*]}"

# Build images first (needed for first run)
log_info "Building Docker images..."
$COMPOSE_CMD build --parallel ${SERVICES[*]} 2>/dev/null || true

# Start services
log_info "Starting services..."
$COMPOSE_CMD up -d ${SERVICES[*]}

# Wait for DB to be healthy
log_info "Waiting for database to be ready..."
MAX_RETRIES=30
RETRIES=0
until $COMPOSE_CMD exec -T db pg_isready -U postgres -d SamaipataDB > /dev/null 2>&1; do
    RETRIES=$((RETRIES + 1))
    if [ $RETRIES -ge $MAX_RETRIES ]; then
        log_error "Database failed to start after $MAX_RETRIES seconds"
        $COMPOSE_CMD logs db
        exit 1
    fi
    echo -n "."
    sleep 1
done
echo ""
log_success "Database is ready"

# Wait for API to be healthy (if started)
if [[ " ${SERVICES[*]} " =~ " api " ]]; then
    log_info "Waiting for API to be ready..."
    RETRIES=0
    until curl -sf http://localhost:50629/api/health > /dev/null 2>&1; do
        RETRIES=$((RETRIES + 1))
        if [ $RETRIES -ge $MAX_RETRIES ]; then
            log_warning "API health check failed, but it may still be starting..."
            break
        fi
        echo -n "."
        sleep 2
    done
    echo ""
    log_success "API is ready"
fi

# Wait for Web to be ready (if started)
if [[ " ${SERVICES[*]} " =~ " web " ]]; then
    log_info "Waiting for Web frontend to be ready..."
    RETRIES=0
    until curl -sf http://localhost:3000 > /dev/null 2>&1; do
        RETRIES=$((RETRIES + 1))
        if [ $RETRIES -ge $MAX_RETRIES ]; then
            log_warning "Web frontend health check failed, but it may still be starting..."
            break
        fi
        echo -n "."
        sleep 2
    done
    echo ""
    log_success "Web frontend is ready"
fi

# Show status
echo ""
echo "════════════════════════════════════════════════════════════"
echo "  Development Environment Status"
echo "════════════════════════════════════════════════════════════"
$COMPOSE_CMD ps

echo ""
echo "════════════════════════════════════════════════════════════"
echo "  Service URLs"
echo "════════════════════════════════════════════════════════════"
echo -e "${GREEN}Web Frontend${NC}:   http://localhost:3000"
echo -e "${GREEN}API${NC}:           http://localhost:50629"
echo -e "${GREEN}Swagger${NC}:       http://localhost:50629/swagger"
echo -e "${GREEN}Admin${NC}:         http://localhost:5173 (if started)"
echo -e "${GREEN}pgAdmin${NC}:       http://localhost:5050 (if started)"
echo -e "${GREEN}Database${NC}:      localhost:5432"
echo ""

log_success "Development environment is ready!"
echo "To view logs: $COMPOSE_CMD logs -f"
echo "To stop: $COMPOSE_CMD down"