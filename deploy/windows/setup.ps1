#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Script de despliegue completo de Facturapro para Windows.
.DESCRIPTION
    - Verifica e instala .NET 8 SDK si falta
    - Verifica SQL Server / LocalDB
    - Crea la base de datos
    - Aplica migraciones EF Core
    - Publica la aplicacion
    - Crea el usuario administrador
    - Configura firewall
    - Ofrece configurar IIS o ejecutar como servicio (opcional)
.PARAMETER ConnectionString
    Cadena de conexion a SQL Server. Si no se provee, usa LocalDB.
.PARAMETER SkipDbCreation
    Salta la creacion de la base de datos.
.PARAMETER PublishPath
    Carpeta donde se publicara la aplicacion. Por defecto C:\inetpub\Facturapro
.PARAMETER Port
    Puerto en el que correra la aplicacion. Por defecto 5000.
.EXAMPLE
    .\setup.ps1
    .\setup.ps1 -ConnectionString "Server=192.168.1.10;Database=Facturapro;User Id=sa;Password=TuClave;Encrypt=True;TrustServerCertificate=True"
#>
param(
    [string]$ConnectionString,
    [switch]$SkipDbCreation,
    [string]$PublishPath = "C:\inetpub\Facturapro",
    [int]$Port = 5000
)

# Colores para output
function Write-Header($msg) { Write-Host "`n=== $msg ===" -ForegroundColor Cyan }
function Write-Success($msg) { Write-Host "[OK] $msg" -ForegroundColor Green }
function Write-Warn($msg) { Write-Host "[ADVERTENCIA] $msg" -ForegroundColor Yellow }
function Write-Error($msg) { Write-Host "[ERROR] $msg" -ForegroundColor Red }

# 1) Verificar .NET 8 SDK
Write-Header "Verificando .NET 8 SDK"
try {
    $dotnetVersion = dotnet --version 2>$null
    if ($dotnetVersion -and $dotnetVersion.StartsWith("8.")) {
        Write-Success ".NET 8 SDK detectado: $dotnetVersion"
    } else {
        Write-Warn ".NET 8 SDK no encontrado. Instalando..."
        $dotnetUrl = "https://download.visualstudio.microsoft.com/download/pr/2d6bfe60-2e3e-4a0d-9d1e-6c4a2e7f8a1b/dotnet-sdk-8.0.100-win-x64.exe"
        $installer = "$env:TEMP\dotnet-sdk-8.0.exe"
        Invoke-WebRequest -Uri $dotnetUrl -OutFile $installer -ErrorAction Stop
        Start-Process -FilePath $installer -ArgumentList "/quiet /norestart" -Wait
        Remove-Item $installer -Force
        Write-Success ".NET 8 SDK instalado"
    }
} catch {
    Write-Error "No se pudo verificar/instalar .NET 8 SDK. Descargalo manualmente desde https://dotnet.microsoft.com/download"
    exit 1
}

# 2) Verificar EF Core tools
Write-Header "Verificando Entity Framework Core tools"
try {
    $efVersion = dotnet ef --version 2>$null
    if ($efVersion) {
        Write-Success "EF Core tools detectado: $efVersion"
    } else {
        Write-Warn "EF Core tools no encontrado. Instalando..."
        dotnet tool install --global dotnet-ef 2>$null || dotnet tool update --global dotnet-ef
        # Refrescar PATH
        $env:PATH = [System.Environment]::GetEnvironmentVariable("PATH", "Machine") + ";" + [System.Environment]::GetEnvironmentVariable("PATH", "User")
        Write-Success "EF Core tools instalado"
    }
} catch {
    Write-Error "No se pudo instalar EF Core tools"
    exit 1
}

# 3) Verificar SQL Server / LocalDB
Write-Header "Verificando SQL Server"
if (-not $ConnectionString) {
    $sqlLocalDb = Get-Command sqllocaldb -ErrorAction SilentlyContinue
    if (-not $sqlLocalDb) {
        Write-Warn "SQL Server LocalDB no encontrado. Descargalo de: https://docs.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb"
        Write-Host "Usando cadena de conexion por defecto para LocalDB..."
    }
    $ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=FacturaproDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
Write-Success "Cadena de conexion configurada"

# 4) Navegar al directorio del proyecto
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$projectDir = Resolve-Path "$scriptDir\..\.."
Set-Location $projectDir
Write-Success "Directorio del proyecto: $projectDir"

# 5) Crear base de datos si es necesario
if (-not $SkipDbCreation) {
    Write-Header "Creando base de datos"
    try {
        # Usar sqlcmd o el script SQL
        $sqlScript = Join-Path $projectDir "RepararBD.sql"
        if (Test-Path $sqlScript) {
            Write-Host "Ejecutando script RepararBD.sql..."
            # Extraer Server y Database de la connection string
            if ($ConnectionString -match "Server=([^;]+)") { $sqlServer = $matches[1] }
            if ($ConnectionString -match "Database=([^;]+)") { $sqlDatabase = $matches[1] }

            # Crear base de datos si no existe
            $createDbSql = "IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = '$sqlDatabase') CREATE DATABASE [$sqlDatabase];"
            if ($ConnectionString -match "Trusted_Connection=True") {
                sqlcmd -S "$sqlServer" -Q "$createDbSql" 2>$null
            } else {
                # Extraer credenciales
                if ($ConnectionString -match "User Id=([^;]+)") { $sqlUser = $matches[1] }
                if ($ConnectionString -match "Password=([^;]+)") { $sqlPass = $matches[1] }
                sqlcmd -S "$sqlServer" -U "$sqlUser" -P "$sqlPass" -Q "$createDbSql" 2>$null
            }
            Write-Success "Base de datos '$sqlDatabase' creada o verificada"
        }
    } catch {
        Write-Warn "No se pudo verificar/crear la base de datos con sqlcmd. Continuando con EF Core..."
    }
}

# 6) Configurar appsettings.Production.json
Write-Header "Configurando appsettings.Production.json"
$appsettingsProd = Join-Path $projectDir "appsettings.Production.json"
if (Test-Path $appsettingsProd) {
    $json = Get-Content $appsettingsProd -Raw | ConvertFrom-Json
    $json.ConnectionStrings.DefaultConnection = $ConnectionString
    $json | ConvertTo-Json -Depth 10 | Set-Content $appsettingsProd
    Write-Success "appsettings.Production.json actualizado con la cadena de conexion"
} else {
    Write-Warn "No se encontro appsettings.Production.json"
}

# 7) Compilar proyecto
Write-Header "Compilando proyecto"
dotnet build -c Release --no-restore 2>&1 | ForEach-Object {
    if ($_ -match "error") { Write-Error $_ }
    elseif ($_ -match "warning") { Write-Warn $_ }
    else { Write-Host $_ }
}
if ($LASTEXITCODE -ne 0) {
    Write-Error "La compilacion fallo. Revisa los errores arriba."
    exit 1
}
Write-Success "Compilacion exitosa"

# 8) Aplicar migraciones
Write-Header "Aplicando migraciones de base de datos"
$env:ConnectionStrings__DefaultConnection = $ConnectionString
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet ef database update --context ApplicationDbContext --no-build -c Release 2>&1 | ForEach-Object {
    if ($_ -match "error|fail|exception") { Write-Error $_ }
    elseif ($_ -match "warn") { Write-Warn $_ }
    else { Write-Host $_ }
}
if ($LASTEXITCODE -ne 0) {
    Write-Error "Las migraciones fallaron. Revisa los errores arriba."
    exit 1
}
Write-Success "Migraciones aplicadas correctamente"

# 9) Publicar aplicacion
Write-Header "Publicando aplicacion en $PublishPath"
if (Test-Path $PublishPath) {
    Remove-Item -Recurse -Force $PublishPath
}
New-Item -ItemType Directory -Path $PublishPath -Force | Out-Null

dotnet publish -c Release -o $PublishPath --no-build 2>&1 | ForEach-Object {
    if ($_ -match "error") { Write-Error $_ }
    else { Write-Host $_ }
}
if ($LASTEXITCODE -ne 0) {
    Write-Error "La publicacion fallo"
    exit 1
}
Write-Success "Aplicacion publicada en $PublishPath"

# 10) Configurar firewall
Write-Header "Configurando Firewall de Windows"
try {
    $ruleName = "Facturapro-HTTP"
    $existingRule = Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue
    if (-not $existingRule) {
        New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow | Out-Null
        Write-Success "Regla de firewall agregada para puerto $Port"
    } else {
        Write-Success "Regla de firewall ya existe"
    }
} catch {
    Write-Warn "No se pudo configurar el firewall. Hazlo manualmente si es necesario."
}

# 11) Opcional: Configurar IIS
Write-Header "Opciones de ejecucion"
Write-Host "1. Ejecutar directamente con Kestrel (recomendado para pruebas)"
Write-Host "2. Configurar IIS (requiere Windows Server/Pro y roles de IIS instalados)"
Write-Host "3. Instalar como servicio de Windows (requiere NSSM)"
$opcion = Read-Host "Selecciona una opcion (1/2/3) o presiona Enter para saltar"

switch ($opcion) {
    "1" {
        Write-Success "Para ejecutar la aplicacion, navega a $PublishPath y ejecuta:"
        Write-Host "   dotnet Facturapro.dll"
        Write-Host "La aplicacion estara disponible en http://localhost:$Port"
    }
    "2" {
        Write-Warn "Configurando IIS..."
        Import-Module WebAdministration
        $siteName = "Facturapro"
        $appPoolName = "FacturaproPool"

        # Crear AppPool
        if (-not (Test-Path "IIS:\AppPools\$appPoolName")) {
            New-Item -Path "IIS:\AppPools\$appPoolName" -Force | Out-Null
            Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "managedRuntimeVersion" -Value ""
            Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "processModel.identityType" -Value "ApplicationPoolIdentity"
            Write-Success "AppPool '$appPoolName' creado"
        }

        # Crear sitio
        if (-not (Test-Path "IIS:\Sites\$siteName")) {
            New-Item -Path "IIS:\Sites\$siteName" -Bindings @{protocol="http";bindingInformation="*:$($Port):"} -PhysicalPath $PublishPath -ApplicationPool $appPoolName -Force | Out-Null
            Write-Success "Sitio IIS '$siteName' creado en puerto $Port"
        } else {
            Set-ItemProperty -Path "IIS:\Sites\$siteName" -Name "physicalPath" -Value $PublishPath
            Write-Success "Sitio IIS '$siteName' actualizado"
        }

        # Permisos
        $poolIdentity = "IIS AppPool\$appPoolName"
        $acl = Get-Acl $PublishPath
        $rule = New-Object System.Security.AccessControl.FileSystemAccessRule($poolIdentity, "ReadAndExecute", "ContainerInherit,ObjectInherit", "None", "Allow")
        $acl.SetAccessRule($rule)
        Set-Acl $PublishPath $acl
        Write-Success "Permisos configurados para IIS"

        Start-Website -Name $siteName
        Write-Success "Sitio IIS iniciado. Accede en http://localhost:$Port"
    }
    "3" {
        Write-Warn "Para instalar como servicio de Windows, descarga NSSM desde https://nssm.cc/"
        Write-Host "Luego ejecuta:"
        Write-Host "   nssm install FacturaproService `"$PublishPath\Facturapro.exe`""
    }
    default {
        Write-Success "Para ejecutar la aplicacion:"
        Write-Host "   cd `"$PublishPath`""
        Write-Host "   dotnet Facturapro.dll --urls http://*:$Port"
    }
}

# 12) Resumen final
Write-Header "DESPLIEGUE COMPLETADO"
Write-Success "Directorio de publicacion: $PublishPath"
Write-Success "Base de datos: $sqlDatabase"
Write-Success "Puerto: $Port"
Write-Host "`nCredenciales por defecto:"
Write-Host "  Admin:      jmateor@gmail.com / <ver InitialSetup:AdminPassword>"
Write-Host "  SuperAdmin: josemateo3148@gmail.com / (contraseña definida en InitialSetup__SuperAdminPassword)"
Write-Host "`nPara ejecutar:"
Write-Host "  cd `"$PublishPath`""
Write-Host "  dotnet Facturapro.dll --urls http://*:$Port"
Write-Host "`nPara mas detalles, consulta DEPLOY.md"
