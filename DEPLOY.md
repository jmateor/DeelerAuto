# Guia de Instalacion de Facturapro - Produccion

Esta guia describe como instalar Facturapro en un entorno de produccion. Hay dos metodos: **Windows Server** y **Docker**.

---

## Tabla de Contenidos

- [Requisitos Previos](#requisitos-previos)
- [Metodo 1: Instalacion en Windows Server](#metodo-1-instalacion-en-windows-server)
- [Metodo 2: Instalacion con Docker](#metodo-2-instalacion-con-docker)
- [Post-Instalacion](#post-instalacion)
- [Solucion de Problemas](#solucion-de-problemas)

---

## Requisitos Previos

### Para Windows Server

| Componente | Version Minima | Descargar |
|------------|----------------|-----------|
| Windows | Server 2019 o Windows 10/11 Pro | - |
| .NET 8.0 Runtime | 8.0.100+ | https://dotnet.microsoft.com/download/dotnet/8.0 |
| SQL Server | 2019 Express o superior | https://www.microsoft.com/sql-server/sql-server-downloads |
| IIS | Rol de Servidor Web | Configurar desde Administrador del Servidor |
| EF Core CLI | Global tools | Se instala automaticamente con el script |

### Para Docker

| Componente | Version Minima | Descargar |
|------------|----------------|-----------|
| Docker Desktop | 4.20+ | https://www.docker.com/products/docker-desktop |
| Docker Compose | v2.20+ | Incluido en Docker Desktop |

---

## Metodo 1: Instalacion en Windows Server

### Paso 1: Clonar o copiar el repositorio

```powershell
# Usando git
git clone https://github.com/tu-repo/Facturapro.git

# O simplemente copia la carpeta del proyecto al servidor
```

### Paso 2: Configurar la base de datos

1. Instalar **SQL Server Express** o usar una instancia existente.
2. Asegurate de que el usuario `NT AUTHORITY\NETWORK SERVICE` o la cuenta que usara IIS tenga acceso.
3. (Opcional) Crear un usuario SQL dedicado para la aplicacion.

### Paso 3: Ejecutar el script de despliegue

Abre **PowerShell como Administrador** y ejecuta:

```powershell
# Navegar al directorio del proyecto
cd C:\ruta\a\Facturapro

# Opcion A: Con SQL Server LocalDB (desarrollo/pruebas locales)
.\deploy\windows\setup.ps1

# Opcion B: Con SQL Server remoto o instancia con autenticacion SQL
.\deploy\windows\setup.ps1 `
    -ConnectionString "Server=tu-servidor;Database=FacturaproDB;User Id=facturapro;Password=TuClaveSegura123!;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=true"

# Opcion C: Con Trusted Connection (Windows Authentication)
.\deploy\windows\setup.ps1 `
    -ConnectionString "Server=tu-servidor;Database=FacturaproDB;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

**Parametros disponibles:**

| Parametro | Descripcion | Default |
|-----------|-------------|---------|
| `-ConnectionString` | Cadena de conexion a SQL Server | LocalDB |
| `-PublishPath` | Carpeta donde se publica la app | `C:\inetpub\Facturapro` |
| `-Port` | Puerto HTTP para la app | `5000` |
| `-SkipDbCreation` | Saltar creacion de BD | `$false` |

### Paso 4: Ejecutar la aplicacion

#### Opcion A: Kestrel (standalone)
```powershell
cd C:\inetpub\Facturapro
dotnet Facturapro.dll --urls "http://*:5000"
```
La app estara disponible en `http://tu-servidor:5000`

#### Opcion B: IIS (recomendado para produccion)
El script puede configurar IIS automaticamente (opcion 2). Si prefieres hacerlo manualmente:

1. Abre **IIS Manager**.
2. Crea un nuevo **Application Pool**:
   - Nombre: `FacturaproPool`
   - .NET CLR version: `No Managed Code`
   - Managed pipeline mode: `Integrated`
   - Identity: `ApplicationPoolIdentity`
3. Crea un nuevo **Website**:
   - Nombre: `Facturapro`
   - Physical path: `C:\inetpub\Facturapro`
   - Application pool: `FacturaproPool`
   - Binding: Puerto `80` o `443` (HTTPS)
4. Asigna permisos:
   ```powershell
   $path = "C:\inetpub\Facturapro"
   $user = "IIS AppPool\FacturaproPool"
   icacls $path /grant "${user}:(OI)(CI)RX" /T
   ```
5. (Opcional) Configura HTTPS con un certificado SSL.

### Paso 5: Verificar la instalacion

Abre un navegador y ve a:
- `http://localhost:5000` (si usaste Kestrel)
- `http://localhost` (si usaste IIS en puerto 80)

Deberias ver la pantalla de login.

---

## Metodo 2: Instalacion con Docker

### Paso 1: Instalar Docker

1. Descarga e instala **Docker Desktop** desde https://www.docker.com/products/docker-desktop
2. Asegurate de que Docker Desktop este corriendo.
3. En Windows, habilita **WSL 2** si te lo pide.

### Paso 2: Clonar o copiar el repositorio

```bash
git clone https://github.com/tu-repo/Facturapro.git
cd Facturapro
```

### Paso 3: Ejecutar el script de despliegue

En **Git Bash**, **WSL**, o **Terminal de Linux/macOS**:

```bash
# Dar permisos de ejecucion al script
chmod +x deploy/docker/setup.sh

# Ejecutar el despliegue completo
./deploy/docker/setup.sh
```

**Que hace el script:**
1. Verifica que Docker y Docker Compose esten instalados.
2. Construye la imagen de la aplicacion.
3. Inicia el container de SQL Server.
4. Espera a que SQL Server este listo.
5. Aplica las migraciones de EF Core.
6. Inicia el container de la aplicacion.
7. Verifica que todo funcione.

### Paso 4: Verificar la instalacion

Una vez que el script termine, abre tu navegador:

```
http://localhost:8080
```

### Comandos utiles de Docker

| Comando | Descripcion |
|---------|-------------|
| `docker compose up -d` | Iniciar todos los servicios en segundo plano |
| `docker compose down` | Detener y eliminar contenedores |
| `docker compose logs -f app` | Ver logs de la aplicacion en tiempo real |
| `docker compose logs -f db` | Ver logs de SQL Server |
| `docker compose restart` | Reiniciar todos los servicios |
| `docker exec -it facturapro-app /bin/bash` | Entrar al contenedor de la app |
| `docker exec -it facturapro-db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'FacturaproDB2024!'` | Conectar a la BD |

---

## Post-Instalacion

### 1. Cambiar contrasenas por defecto

**IMPORTANTE:** Las credenciales por defecto son:

| Rol | Email | Contrasena |
|-----|-------|------------|
| Admin | jmateor@gmail.com | <ver InitialSetup:AdminPassword> |
| SuperAdmin | josemateo3148@gmail.com | <ver InitialSetup:SuperAdminPassword> |

**Cambialas inmediatamente** despues del primer login:
1. Entra con el SuperAdmin.
2. Ve a **Configuracion > Usuarios**.
3. Edita los usuarios admin y cambia las contrasenas.

### 2. Configurar la empresa

1. Ve a **Configuracion > Empresa**.
2. Completa los datos de tu negocio.
3. Ve a **Configuracion > DGII** y configura el RNC y el certificado digital.
4. Ve a **Configuracion > Ventas** y ajusta los parametros de venta.

### 3. Configurar backup automatico

**Para Windows (con Task Scheduler):**
```powershell
# Crear tarea programada para backup diario
$action = New-ScheduledTaskAction -Execute "sqlcmd" -Argument "-S tu-servidor -d FacturaproDB -Q \"BACKUP DATABASE [FacturaproDB] TO DISK = 'C:\\Backups\\FacturaproDB_$(Get-Date -Format yyyyMMdd).bak'\""
$trigger = New-ScheduledTaskTrigger -Daily -At 2am
Register-ScheduledTask -TaskName "Facturapro Backup" -Action $action -Trigger $trigger -User "SYSTEM"
```

**Para Docker (volumen):**
Los datos de SQL Server se persisten en el volumen `facturapro-db-data`. Para backup:
```bash
docker exec facturapro-db /opt/mssql-tools/bin/sqlcmd \
    -S localhost -U sa -P 'FacturaproDB2024!' \
    -Q "BACKUP DATABASE [FacturaproDB] TO DISK = '/var/opt/mssql/backup/FacturaproDB_$(date +%Y%m%d).bak'"
```

### 4. Actualizar la aplicacion

**Windows:**
```powershell
cd C:\ruta\a\Facturapro
git pull
.\deploy\windows\setup.ps1 -ConnectionString "tu-cadena-de-conexion"
```

**Docker:**
```bash
cd Facturapro
git pull
docker compose -f deploy/docker/docker-compose.yml up -d --build
```

---

## Solucion de Problemas

### "There is already an object named 'Sucursales' in the database"

**Causa:** La base de datos tiene tablas creadas pero la tabla `__EFMigrationsHistory` no esta registrada.

**Solucion:**
```sql
-- Ejecutar en SQL Server Management Studio
USE [FacturaproDB];
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

DELETE FROM [__EFMigrationsHistory] WHERE MigrationId = '20260518021544_InitialCreate';
INSERT INTO [__EFMigrationsHistory] (MigrationId, ProductVersion)
VALUES ('20260518021544_InitialCreate', '8.0.0');
GO
```

### "Login failed for user..."

**Causa:** Credenciales incorrectas o usuario no existe.

**Solucion:**
```sql
-- Crear usuario SQL Server
CREATE LOGIN [facturapro] WITH PASSWORD = 'TuClaveSegura123!';
CREATE USER [facturapro] FOR LOGIN [facturapro];
ALTER ROLE db_owner ADD MEMBER [facturapro];
```

### "Cannot open database 'FacturaproDB' requested by the login"

**Causa:** La base de datos no existe.

**Solucion:**
```sql
CREATE DATABASE [FacturaproDB];
```

### "Port 5000 is already in use"

**Solucion:**
```powershell
# Windows
netstat -ano | findstr :5000
taskkill /PID <PID> /F

# Docker
docker compose -f deploy/docker/docker-compose.yml down
docker compose -f deploy/docker/docker-compose.yml up -d
```

### No puedo iniciar sesion con las credenciales por defecto

Ejecuta el script `RepararBD.sql` en tu base de datos:
```powershell
sqlcmd -S tu-servidor -d FacturaproDB -i RepararBD.sql
```

---

## Resumen Rapido

| Paso | Windows | Docker |
|------|---------|--------|
| 1. Preparar | Instalar .NET 8, SQL Server, IIS | Instalar Docker Desktop |
| 2. Copiar | Copiar carpeta del proyecto | `git clone` |
| 3. Ejecutar | `powershell -File deploy/windows/setup.ps1` | `chmod +x deploy/docker/setup.sh && ./deploy/docker/setup.sh` |
| 4. Acceder | `http://localhost:5000` | `http://localhost:8080` |
| 5. Login | jmateor@gmail.com / <ver InitialSetup:AdminPassword> | jmateor@gmail.com / <ver InitialSetup:AdminPassword> |

---

## Soporte

Si encuentras problemas durante la instalacion:
1. Revisa los logs de la aplicacion.
2. Verifica que SQL Server este accesible.
3. Comprueba que el firewall permita el puerto configurado.
4. Consulta esta guia en la seccion de Solucion de Problemas.
