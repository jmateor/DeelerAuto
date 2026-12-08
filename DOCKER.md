# Guía: Dockerizar Facturapro (ASP.NET Core 8 + SQL Server)

> **Última actualización:** 2026-05-09  
> **Propósito:** Ejecutar Facturapro en contenedores Docker para desarrollo, pruebas o producción.

---

## 1. Prerrequisitos

| Herramienta | Versión mínima | Descarga |
|-------------|----------------|----------|
| Docker Desktop | 4.25+ | https://www.docker.com/products/docker-desktop |
| Docker Compose | v2.20+ | Incluido en Docker Desktop |
| .NET 8 SDK | 8.0.100+ | https://dotnet.microsoft.com/download |
| Git | 2.40+ | https://git-scm.com/downloads |

**Nota para Windows:** Docker Desktop requiere WSL 2 (Windows Subsystem for Linux). Si no lo tienes habilitado, Docker Desktop te guiará durante la instalación.

---

## 2. Archivos Docker necesarios

### 2.1 `Dockerfile` (raíz del proyecto)

```dockerfile
# ========================================
# Etapa 1: Build
# ========================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar csproj primero (layer caching)
COPY Facturapro.csproj ./
RUN dotnet restore Facturapro.csproj

# Copiar todo el código fuente
COPY . ./

# Publicar en modo Release
RUN dotnet publish Facturapro.csproj -c Release -o /app/publish --no-restore

# ========================================
# Etapa 2: Runtime
# ========================================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Crear usuario no-root (seguridad)
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

# Copiar los archivos publicados
COPY --from=build /app/publish .

# Puerto expuesto por la aplicación
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "Facturapro.dll"]
```

### 2.2 `.dockerignore` (raíz del proyecto)

```
# Carpetas de build
bin/
obj/
out/
publish/

# IDE
.vs/
.vscode/
.idea/
*.user
*.suo

# Git
.git/
.gitignore

# Docker
Dockerfile*
docker-compose*.yml
.dockerignore

# Logs
*.log
logs/

# Dependencias locales
node_modules/

# Migraciones (opcional: si prefieres generarlas fuera del contenedor)
# Migrations/

# Archivos temporales
*.tmp
*.temp
```

### 2.3 `docker-compose.yml` (raíz del proyecto)

```yaml
version: '3.9'

services:
  # ========================================
  # SQL Server
  # ========================================
  db:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: facturapro-db
    environment:
      SA_PASSWORD: "YourStrong@Passw0rd"  # <-- CAMBIAR en producción
      ACCEPT_EULA: "Y"
      MSSQL_PID: "Developer"
    ports:
      - "1433:1433"
    volumes:
      - facturapro-sql-data:/var/opt/mssql
    networks:
      - facturapro-network
    healthcheck:
      test: ["CMD-SHELL", "/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P \"$SA_PASSWORD\" -Q \"SELECT 1\" || exit 1"]
      interval: 10s
      timeout: 5s
      retries: 10
      start_period: 30s

  # ========================================
  # Aplicación Facturapro
  # ========================================
  app:
    build:
      context: .
      dockerfile: Dockerfile
    container_name: facturapro-app
    environment:
      # Connection String apuntando al contenedor SQL
      ConnectionStrings__DefaultConnection: "Server=db,1433;Database=FacturaproDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;"
      ASPNETCORE_ENVIRONMENT: "Development"
      ASPNETCORE_URLS: "http://+:8080"
    ports:
      - "5000:8080"
    depends_on:
      db:
        condition: service_healthy
    networks:
      - facturapro-network
    volumes:
      # Persistir archivos subidos (si aplica en el futuro)
      - facturapro-uploads:/app/wwwroot/uploads
    restart: unless-stopped

  # ========================================
  # Adminer (opcional - UI para SQL Server)
  # ========================================
  adminer:
    image: adminer:latest
    container_name: facturapro-adminer
    ports:
      - "8080:8080"
    networks:
      - facturapro-network
    depends_on:
      - db

volumes:
  facturapro-sql-data:
    driver: local
  facturapro-uploads:
    driver: local

networks:
  facturapro-network:
    driver: bridge
```

### 2.4 `docker-compose.prod.yml` (producción)

```yaml
version: '3.9'

services:
  db:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: facturapro-db-prod
    environment:
      SA_PASSWORD: "${DB_SA_PASSWORD}"  # Desde variable de entorno o .env
      ACCEPT_EULA: "Y"
      MSSQL_PID: "Standard"
    ports:
      - "1433:1433"
    volumes:
      - facturapro-sql-prod:/var/opt/mssql
    networks:
      - facturapro-prod
    healthcheck:
      test: ["CMD-SHELL", "/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P \"$SA_PASSWORD\" -Q \"SELECT 1\" || exit 1"]
      interval: 10s
      timeout: 5s
      retries: 10
      start_period: 30s
    restart: always

  app:
    build:
      context: .
      dockerfile: Dockerfile
    container_name: facturapro-app-prod
    environment:
      ConnectionStrings__DefaultConnection: "${DB_CONNECTION_STRING}"
      ASPNETCORE_ENVIRONMENT: "Production"
      ASPNETCORE_URLS: "http://+:8080"
    ports:
      - "80:8080"
    depends_on:
      db:
        condition: service_healthy
    networks:
      - facturapro-prod
    restart: always

volumes:
  facturapro-sql-prod:
    driver: local

networks:
  facturapro-prod:
    driver: bridge
```

---

## 3. Archivo `.env` (producción)

```bash
# ========================================
# Variables de entorno para producción
# ========================================
DB_SA_PASSWORD=YourUltraStrong@Passw0rd123
DB_CONNECTION_STRING=Server=db,1433;Database=FacturaproDb;User Id=sa;Password=YourUltraStrong@Passw0rd123;TrustServerCertificate=True;
```

**Importante:** Agrega `.env` a tu `.gitignore` para no subir contraseñas al repositorio.

---

## 4. Adaptaciones en el código

### 4.1 `Program.cs` - Connection String flexible

Asegúrate de que `Program.cs` lea la connection string desde configuración (ya debería estar así):

```csharp
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
```

No necesitas cambiar nada aquí. Docker Compose inyecta la variable `ConnectionStrings__DefaultConnection` que ASP.NET Core mapea automáticamente a `GetConnectionString("DefaultConnection")`.

### 4.2 `Program.cs` - Cookie SecurePolicy para Docker

Si vas a ejecutar sin HTTPS (común en Docker local), cambia temporalmente:

```csharp
// Para desarrollo en Docker (sin HTTPS)
options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
```

Para producción con reverse proxy (Nginx/Traefik) y HTTPS, vuelve a `Always`.

### 4.3 Health Checks ya configurados

El `docker-compose.yml` usa el endpoint `/health` que ya está configurado en tu `Program.cs`:

```csharp
app.MapHealthChecks("/health");
```

---

## 5. Pasos para ejecutar

### 5.1 Construir y levantar (desarrollo)

```bash
# Navegar a la carpeta del proyecto
cd D:\Facturapro

# Construir imágenes y levantar contenedores
docker-compose up --build -d

# Ver logs
docker-compose logs -f app

# Ver estado de todos los servicios
docker-compose ps
```

**Acceso:**
- Aplicación: http://localhost:5000
- Adminer (SQL UI): http://localhost:8080
  - Sistema: `SQL Server`
  - Servidor: `db`
  - Usuario: `sa`
  - Contraseña: `YourStrong@Passw0rd`

### 5.2 Ejecutar migraciones de EF Core

```bash
# Opción A: Desde tu máquina host (requiere .NET SDK)
dotnet ef database update --context ApplicationDbContext
# Cuando te pregunte la connection string, usa:
# Server=localhost,1433;Database=FacturaproDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;

# Opción B: Desde dentro del contenedor de la app
docker-compose exec app dotnet ef database update --context ApplicationDbContext

# Opción C: Ejecutar migraciones automáticamente al iniciar (ver sección 6)
```

### 5.3 Detener y limpiar

```bash
# Detener contenedores
docker-compose down

# Detener y eliminar volúmenes (⚠️ borra la base de datos)
docker-compose down -v

# Reconstruir desde cero
docker-compose up --build --force-recreate -d
```

---

## 6. Migraciones automáticas al inicio (opcional)

Para que la base de datos se actualice sola al iniciar el contenedor, agrega al final de `Program.cs` (después de `app.Run()` o antes):

```csharp
// Auto-migraciones al inicio (solo desarrollo)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    context.Database.Migrate();
}
```

**Advertencia:** En producción, ejecuta las migraciones manualmente o usa un job de Kubernetes/CI-CD. No uses `Migrate()` automático en producción.

---

## 7. Solución de problemas comunes

### 7.1 "El contenedor de SQL Server se reinicia constantemente"

**Causa:** La contraseña no cumple los requisitos de complejidad de SQL Server.  
**Solución:** Usa mínimo 8 caracteres con mayúsculas, minúsculas, números y símbolos.

```bash
# Ver logs del contenedor de SQL
docker-compose logs db
```

### 7.2 "Login failed for user 'sa'"

**Causa:** La base de datos aún no está lista cuando la app intenta conectarse.  
**Solución:** El `docker-compose.yml` ya tiene `depends_on` con `condition: service_healthy`. Si persiste, espera 30 segundos después de levantar SQL antes de levantar la app.

### 7.3 "No se pueden cargar los archivos estáticos (CSS/JS)"

**Causa:** Los archivos `wwwroot` no se copiaron correctamente.  
**Solución:** Verifica que el `Dockerfile` copie todo el contenido antes de `dotnet publish`. El `COPY . ./` ya debería incluir `wwwroot/`.

### 7.4 "La app no responde después de cambiar código"

**Causa:** Docker usa cache de capas.  
**Solución:** Reconstruye forzando sin cache:

```bash
docker-compose build --no-cache
docker-compose up -d
```

### 7.5 Puerto 1433 ya está en uso

**Causa:** Tienes SQL Server local instalado.  
**Solución:** Cambia el puerto mapeado en `docker-compose.yml`:

```yaml
ports:
  - "1434:1433"  # Usa 1434 en tu máquina, 1433 dentro del contenedor
```

---

## 8. Docker para producción (checklist)

- [ ] Cambiar `ASPNETCORE_ENVIRONMENT` a `Production`
- [ ] Usar `docker-compose.prod.yml` con variables `.env`
- [ ] Contraseña de SQL Server fuerte y en `.env` (nunca en el repo)
- [ ] Reverse proxy (Nginx/Traefik/Caddy) con HTTPS
- [ ] Volumen persistente para SQL Server (`facturapro-sql-prod`)
- [ ] Backups automáticos de la base de datos
- [ ] Límites de recursos (CPU/RAM) en los contenedores
- [ ] Logs centralizados (Docker logging driver)
- [ ] No usar `Migrate()` automático; ejecutar migraciones via CI/CD

### Ejemplo: limitar recursos

```yaml
services:
  app:
    deploy:
      resources:
        limits:
          cpus: '1.0'
          memory: 512M
        reservations:
          cpus: '0.25'
          memory: 256M
  db:
    deploy:
      resources:
        limits:
          cpus: '2.0'
          memory: 2G
```

---

## 9. Comandos útiles de Docker

```bash
# Ver contenedores en ejecución
docker ps

# Ver logs en tiempo real
docker-compose logs -f app

# Entrar al contenedor de la app
docker-compose exec app /bin/sh

# Entrar al contenedor de SQL Server
docker-compose exec db /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'YourStrong@Passw0rd'

# Backup de la base de datos
docker-compose exec db /opt/mssql-tools/bin/sqlcmd \
  -S localhost -U sa -P 'YourStrong@Passw0rd' \
  -Q "BACKUP DATABASE [FacturaproDb] TO DISK = '/var/opt/mssql/backup.bak'"

# Copiar backup fuera del contenedor
docker cp facturapro-db:/var/opt/mssql/backup.bak ./backup.bak

# Reiniciar un servicio específico
docker-compose restart app

# Escalar la app (si usas Docker Swarm)
docker-compose up --scale app=3 -d
```

---

## 10. Resumen de archivos a crear/modificar

```
D:\Facturapro\
├── Dockerfile                    ← NUEVO
├── .dockerignore                 ← NUEVO
├── docker-compose.yml            ← NUEVO
├── docker-compose.prod.yml       ← NUEVO
├── .env                          ← NUEVO (gitignore)
├── Program.cs                    ← MODIFICAR (CookieSecurePolicy, Migrate opcional)
└── Facturapro.csproj             ← SIN CAMBIOS
```

---

## 11. Flujo rápido (copiar y pegar)

```bash
# 1. Crear los archivos Dockerfile, .dockerignore, docker-compose.yml

# 2. Modificar Program.cs si es necesario

# 3. Construir y levantar
docker-compose up --build -d

# 4. Esperar 30-60 segundos a que SQL Server arranque

# 5. Ejecutar migraciones
dotnet ef database update --context ApplicationDbContext

# 6. Abrir navegador en http://localhost:5000
```

---

> **Nota final:** Si necesitas ayuda adicional con algún paso específico (como configurar Nginx como reverse proxy, SSL con Let's Encrypt, o despliegue en un VPS), indícame y amplío la guía.
