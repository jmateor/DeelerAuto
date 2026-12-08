# Facturapro - Inicio Rapido

> **Nota:** Para instrucciones detalladas de produccion, consulta [DEPLOY.md](DEPLOY.md).

---

## Opcion 1: Docker (Recomendada - Funciona en cualquier sistema)

```bash
# 1. Clonar o copiar el proyecto
git clone https://github.com/tu-repo/Facturapro.git
cd Facturapro

# 2. Ejecutar el script de despliegue
chmod +x deploy/docker/setup.sh
./deploy/docker/setup.sh

# 3. Abrir navegador en http://localhost:8080
```

**Credenciales por defecto:**
- Admin: `jmateor@gmail.com` / `<ver InitialSetup:AdminPassword>`
- SuperAdmin: `josemateo3148@gmail.com` / `<ver InitialSetup:SuperAdminPassword>`

---

## Opcion 2: Windows (PowerShell)

```powershell
# 1. Requisitos: .NET 8 SDK, SQL Server Express
# 2. Copiar carpeta del proyecto

# 3. Ejecutar script como Administrador
powershell -ExecutionPolicy Bypass -File deploy\windows\setup.ps1

# 4. Acceder en http://localhost:5000
```

---

## Opcion 3: Desarrollo (Visual Studio / VS Code)

```bash
# Restaurar paquetes
dotnet restore

# Aplicar migraciones
dotnet ef database update --context ApplicationDbContext

# Ejecutar
dotnet run
```

---

## Arquitectura

| Componente | Tecnologia |
|------------|------------|
| Framework | ASP.NET Core 8.0 |
| Base de datos | SQL Server |
| ORM | Entity Framework Core 8.0 |
| UI | Bootstrap 5 + Razor Views |
| Contenedor | Docker + Docker Compose |

---

## Comandos Utiles

```bash
# Compilar
dotnet build

# Migraciones
dotnet ef migrations add NombreMigracion --context ApplicationDbContext
dotnet ef database update --context ApplicationDbContext

# Publicar
dotnet publish -c Release -o ./publish

# Docker
docker compose -f deploy/docker/docker-compose.yml up -d
docker compose -f deploy/docker/docker-compose.yml logs -f app
```
