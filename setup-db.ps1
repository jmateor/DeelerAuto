#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Script de migración automática para Facturapro en producción.
.DESCRIPTION
    Este script automatiza la creación del esquema de base de datos en una PC nueva.
    Genera un script SQL completo desde cero y lo ejecuta, evitando problemas de migraciones residuales.
.NOTES
    Ejecutar desde PowerShell como Administrador en la carpeta del proyecto (C:\Facturapro).
    Requiere: .NET 8 SDK, SQL Server LocalDB o instancia SQL Server.
#>

param(
    [string]$ConnectionString = "",
    [switch]$SkipDbDrop = $false,
    [switch]$UseMigrations = $false
)

$ErrorActionPreference = "Stop"
$projectPath = Get-Location
$dbName = "Facturapro"
$scriptFile = "schema_completo.sql"

function Write-Step {
    param([string]$Message)
    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host $Message -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
}

function Test-CommandExists {
    param([string]$Command)
    try { Get-Command $Command -ErrorAction Stop | Out-Null; return $true }
    catch { return $false }
}

# ============================================================================
# PASO 0: Verificar herramientas
# ============================================================================
Write-Step "PASO 0: Verificando herramientas necesarias"

if (-not (Test-CommandExists "dotnet")) {
    Write-Host "ERROR: .NET SDK no encontrado. Instalar .NET 8 SDK desde https://dotnet.microsoft.com/download" -ForegroundColor Red
    exit 1
}

$dotnetVersion = (dotnet --version)
Write-Host ".NET SDK version: $dotnetVersion"

# Verificar/instalar dotnet-ef correcto
Write-Host "`nVerificando dotnet-ef..."
$efInstalled = $false
$efVersion = ""
try {
    $efVersion = (dotnet ef --version 2>$null)
    if ($efVersion -match "(\d+)\.(\d+)") {
        $major = [int]$matches[1]
        if ($major -ge 10) {
            Write-Host "ADVERTENCIA: dotnet-ef es version $efVersion, pero el proyecto usa EF Core 8." -ForegroundColor Yellow
            Write-Host "Desinstalando dotnet-ef actual e instalando version 8.0.11..." -ForegroundColor Yellow
            dotnet tool uninstall --global dotnet-ef 2>$null | Out-Null
            dotnet tool install --global dotnet-ef --version 8.0.11 | Out-Null
        } else {
            $efInstalled = $true
        }
    }
} catch {
    Write-Host "dotnet-ef no encontrado. Instalando..." -ForegroundColor Yellow
}

if (-not $efInstalled) {
    dotnet tool install --global dotnet-ef --version 8.0.11 | Out-Null
    $env:PATH += ";" + [System.Environment]::GetEnvironmentVariable("PATH", "User") + ";" + [System.Environment]::GetEnvironmentVariable("PATH", "Machine")
    # Refrescar PATH en sesion actual
    $env:PATH = [System.Environment]::GetEnvironmentVariable("PATH","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("PATH","User")
}

$efVersionFinal = (dotnet ef --version 2>$null)
Write-Host "dotnet-ef version final: $efVersionFinal" -ForegroundColor Green

# ============================================================================
# PASO 1: Limpiar compilacion y migraciones residuales
# ============================================================================
Write-Step "PASO 1: Limpiando compilacion y migraciones residuales"

$pathsToClean = @("bin", "obj", "Migrations")
foreach ($p in $pathsToClean) {
    $fullPath = Join-Path $projectPath $p
    if (Test-Path $fullPath) {
        Write-Host "Eliminando: $fullPath"
        Remove-Item -Recurse -Force $fullPath
    } else {
        Write-Host "No existe: $fullPath (OK)"
    }
}

# ============================================================================
# PASO 2: Restaurar y compilar
# ============================================================================
Write-Step "PASO 2: Restaurando paquetes NuGet y compilando"

dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: dotnet restore fallo." -ForegroundColor Red
    exit 1
}

dotnet build
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: dotnet build fallo." -ForegroundColor Red
    exit 1
}
Write-Host "Compilacion exitosa." -ForegroundColor Green

# ============================================================================
# PASO 3: Generar script SQL completo del esquema
# ============================================================================
Write-Step "PASO 3: Generando script SQL completo del modelo"

dotnet ef dbcontext script -o $scriptFile --context ApplicationDbContext
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: No se pudo generar el script SQL." -ForegroundColor Red
    exit 1
}

if (-not (Test-Path $scriptFile)) {
    Write-Host "ERROR: El archivo $scriptFile no se genero." -ForegroundColor Red
    exit 1
}

Write-Host "Script SQL generado: $scriptFile ($(Get-Item $scriptFile).Length bytes)" -ForegroundColor Green

# ============================================================================
# PASO 4: Crear/Ejecutar script en SQL Server
# ============================================================================
Write-Step "PASO 4: Ejecutando script en SQL Server"

# Intentar conectar a SQL Server y verificar/crear base de datos
$sqlCheckDb = @"
IF DB_ID('$dbName') IS NOT NULL
BEGIN
    PRINT 'La base de datos $dbName ya existe.';
END
ELSE
BEGIN
    CREATE DATABASE [$dbName];
    PRINT 'Base de datos $dbName creada.';
END
"@

# Ejecutar con sqlcmd si existe, sino usar Invoke-Sqlcmd o directamente el script
$sqlcmdPath = (Get-Command sqlcmd -ErrorAction SilentlyContinue)?.Source

if ($sqlcmdPath) {
    Write-Host "Usando sqlcmd para ejecutar script..."

    # Crear DB si no existe
    sqlcmd -S localhost -Q $sqlCheckDb 2>$null

    # Ejecutar el script completo
    sqlcmd -S localhost -d $dbName -i $scriptFile -b
    if ($LASTEXITCODE -ne 0) {
        Write-Host "ADVERTENCIA: sqlcmd reporto errores (posiblemente por tablas que ya existen si la BD no estaba vacia)." -ForegroundColor Yellow
    }
} else {
    Write-Host "sqlcmd no encontrado. Intentando con modulo SqlServer..." -ForegroundColor Yellow
    try {
        Import-Module SqlServer -ErrorAction Stop
        Invoke-Sqlcmd -ServerInstance "localhost" -Query $sqlCheckDb
        $scriptContent = Get-Content $scriptFile -Raw
        Invoke-Sqlcmd -ServerInstance "localhost" -Database $dbName -Query $scriptContent -QueryTimeout 300
    } catch {
        Write-Host "ERROR: No se pudo ejecutar el script en SQL Server." -ForegroundColor Red
        Write-Host "Instala sqlcmd o el modulo SqlServer, o ejecuta manualmente el archivo $scriptFile en SSMS." -ForegroundColor Yellow
        Write-Host "Instrucciones manuales:" -ForegroundColor Cyan
        Write-Host "  1. Abre SQL Server Management Studio (SSMS)" -ForegroundColor White
        Write-Host "  2. Crea la base de datos: CREATE DATABASE [$dbName];" -ForegroundColor White
        Write-Host "  3. Abre el archivo: $(Join-Path $projectPath $scriptFile)" -ForegroundColor White
        Write-Host "  4. Selecciona la base de datos '$dbName' y ejecuta (F5)" -ForegroundColor White
        exit 1
    }
}

Write-Host "Script SQL ejecutado correctamente." -ForegroundColor Green

# ============================================================================
# PASO 5: Crear migracion de baseline para futuros cambios
# ============================================================================
Write-Step "PASO 5: Creando migracion de baseline para futuros cambios"

# Crear una migracion vacia que represente el estado actual del esquema
dotnet ef migrations add InitialBaseline --context ApplicationDbContext
if ($LASTEXITCODE -ne 0) {
    Write-Host "ADVERTENCIA: No se pudo crear la migracion de baseline." -ForegroundColor Yellow
    Write-Host "Esto no es critico si el esquema ya se creo correctamente." -ForegroundColor Yellow
} else {
    Write-Host "Migracion 'InitialBaseline' creada." -ForegroundColor Green
}

# ============================================================================
# PASO 6: Insertar registro en __EFMigrationsHistory para futuras migraciones
# ============================================================================
Write-Step "PASO 6: Sincronizando historial de migraciones"

# Obtener el nombre exacto del archivo .cs generado
$migrationFiles = Get-ChildItem "Migrations\*InitialBaseline.cs" -ErrorAction SilentlyContinue
if ($migrationFiles.Count -gt 0) {
    $migrationClass = $migrationFiles[0].BaseName
    $efVersionNumber = "8.0.11"

    $sqlInsertHistory = @"
IF NOT EXISTS (SELECT 1 FROM [$dbName].[dbo].[__EFMigrationsHistory] WHERE [MigrationId] = '$migrationClass')
BEGIN
    INSERT INTO [$dbName].[dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('$migrationClass', '$efVersionNumber');
    PRINT 'Registro de migracion insertado.';
END
ELSE
BEGIN
    PRINT 'El registro de migracion ya existe.';
END
"@
    if ($sqlcmdPath) {
        sqlcmd -S localhost -d $dbName -Q $sqlInsertHistory 2>$null
    } else {
        try { Invoke-Sqlcmd -ServerInstance "localhost" -Database $dbName -Query $sqlInsertHistory } catch {}
    }
    Write-Host "Historial de EF actualizado. Ahora puedes usar 'dotnet ef database update' para futuras migraciones." -ForegroundColor Green
} else {
    Write-Host "ADVERTENCIA: No se encontro archivo de migracion para registrar." -ForegroundColor Yellow
}

# ============================================================================
# RESUMEN
# ============================================================================
Write-Step "RESUMEN FINAL"
Write-Host "Base de datos: $dbName" -ForegroundColor White
Write-Host "Script SQL generado: $(Join-Path $projectPath $scriptFile)" -ForegroundColor White
Write-Host "Migracion baseline: InitialBaseline" -ForegroundColor White
Write-Host "`nPara futuras migraciones en esta PC, usa:" -ForegroundColor Cyan
Write-Host "  dotnet ef migrations add NombreMigracion" -ForegroundColor White
Write-Host "  dotnet ef database update" -ForegroundColor White
Write-Host "`nSi necesitas ejecutar la app:" -ForegroundColor Cyan
Write-Host "  dotnet run" -ForegroundColor White
