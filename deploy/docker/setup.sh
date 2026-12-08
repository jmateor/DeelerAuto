#!/bin/bash
# ============================================================
# Script de despliegue completo para Docker (Linux/macOS/WSL)
# ============================================================
# Uso:
#   chmod +x setup.sh
#   ./setup.sh
# ============================================================

set -e  # Salir al primer error

# Colores
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

header() { echo -e "${CYAN}\n=== $1 ===${NC}"; }
success() { echo -e "${GREEN}[OK] $1${NC}"; }
warn() { echo -e "${YELLOW}[ADVERTENCIA] $1${NC}"; }
error() { echo -e "${RED}[ERROR] $1${NC}"; }

# Directorio del script
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "${SCRIPT_DIR}/../.." && pwd)"

# 1) Verificar Docker y Docker Compose
header "Verificando Docker"
if ! command -v docker &> /dev/null; then
    error "Docker no esta instalado. Instalalo desde https://docs.docker.com/get-docker/"
    exit 1
fi
if ! command -v docker-compose &> /dev/null && ! docker compose version &> /dev/null; then
    error "Docker Compose no esta instalado. Instalalo desde https://docs.docker.com/compose/install/"
    exit 1
fi
success "Docker y Docker Compose detectados"

# 2) Verificar .NET SDK (para migraciones locales si se necesitan)
header "Verificando .NET 8 SDK"
if ! command -v dotnet &> /dev/null; then
    warn ".NET SDK no encontrado. Es necesario para aplicar migraciones."
    warn "Instalalo desde: https://dotnet.microsoft.com/download"
    exit 1
fi
DOTNET_VERSION=$(dotnet --version)
if [[ ! $DOTNET_VERSION == 8.* ]]; then
    warn ".NET SDK $DOTNET_VERSION detectado. Se requiere .NET 8.x"
    exit 1
fi
success ".NET 8 SDK detectado: $DOTNET_VERSION"

# 3) Verificar EF Core tools
header "Verificando EF Core tools"
if ! dotnet ef --version &> /dev/null; then
    warn "EF Core tools no encontrado. Instalando..."
    dotnet tool install --global dotnet-ef || dotnet tool update --global dotnet-ef
    export PATH="$PATH:$HOME/.dotnet/tools"
    success "EF Core tools instalado"
else
    success "EF Core tools detectado"
fi

# 4) Iniciar contenedores
header "Iniciando contenedores Docker"
cd "${SCRIPT_DIR}"
docker compose down 2> /dev/null || true
docker compose up -d --build

# Esperar a que SQL Server este listo
header "Esperando a que SQL Server este listo..."
MAX_RETRIES=30
RETRY_COUNT=0
while ! docker exec facturapro-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'FacturaproDB2024!' -Q "SELECT 1" > /dev/null 2>&1; do
    RETRY_COUNT=$((RETRY_COUNT + 1))
    if [ $RETRY_COUNT -ge $MAX_RETRIES ]; then
        error "SQL Server no respondio despues de ${MAX_RETRIES} intentos"
        exit 1
    fi
    echo -n "."
    sleep 2
done
success "SQL Server esta listo"

# 5) Aplicar migraciones (desde el host, apuntando al container)
header "Aplicando migraciones de base de datos"
export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=FacturaproDB;User Id=sa;Password=FacturaproDB2024!;Encrypt=True;TrustServerCertificate=True;"
export ASPNETCORE_ENVIRONMENT=Production

cd "${PROJECT_DIR}"
dotnet ef database update --context ApplicationDbContext --no-build 2>&1 || {
    warn "Compilando primero..."
    dotnet build -c Release
    dotnet ef database update --context ApplicationDbContext -c Release
}
success "Migraciones aplicadas"

# 6) Verificar que la app esta corriendo
header "Verificando aplicacion"
APP_URL="http://localhost:8080"
MAX_APP_RETRIES=20
APP_RETRY=0
while ! curl -s -o /dev/null -w "%{http_code}" "${APP_URL}" | grep -q "200\|302"; do
    APP_RETRY=$((APP_RETRY + 1))
    if [ $APP_RETRY -ge $MAX_APP_RETRIES ]; then
        warn "La aplicacion no responde en ${APP_URL}. Verificando estado..."
        docker compose ps
        docker compose logs app --tail 20
        break
    fi
    echo -n "."
    sleep 2
done
success "Aplicacion verificada"

# 7) Resumen
header "DESPLIEGUE COMPLETADO"
echo ""
echo -e "${GREEN}URLs:${NC}"
echo "  Aplicacion: ${APP_URL}"
echo "  Base de datos: localhost,1433 (sa / FacturaproDB2024!)"
echo ""
echo -e "${GREEN}Credenciales por defecto:${NC}"
echo "  Admin:      jmateor@gmail.com / <ver InitialSetup:AdminPassword>"
echo "  SuperAdmin: josemateo3148@gmail.com / (contraseña definida en InitialSetup__SuperAdminPassword)"
echo ""
echo -e "${GREEN}Comandos utiles:${NC}"
echo "  Ver logs:      docker compose logs -f app"
echo "  Ver logs DB:   docker compose logs -f db"
echo "  Detener:       docker compose down"
echo "  Reiniciar:     docker compose restart"
echo "  Shell DB:      docker exec -it facturapro-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'FacturaproDB2024!'"
echo ""
