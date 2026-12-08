# 📊 REPORTE DE AUDITORÍA — Facturapro

> **Fecha:** 2026-07-14
> **Stack:** ASP.NET Core 8.0 + EF Core 8.0 + SQL Server
> **Alcance:** Sistema completo (26 controllers, 15 services, 31 entities, ~24,500 LOC)
> **Estado:** 1/5 agentes completados, 4 pendientes
> **Actualizado:** Se agregó el Centro de Ayuda y el fix de sincronización POS

---

## 📈 Métricas del Proyecto

| Métrica | Valor |
|---------|-------|
| Líneas de código C# | ~24,497 |
| Controllers | 26 |
| Services | 15 |
| Entidades | 31 |
| Migraciones EF | 1 (InitialCreate) |
| Tests automatizados | **0** |
| Archivos basura en raíz | 2 (`1`, `EOF`) |
| Archivos huérfanos | 1 (`DGIIService.cs` raíz) |
| `ExecuteSqlRaw` en runtime | 20+ |
| Build warnings | 1 (CS8602) |
| Build errors | 0 |

---

## 🔴 HALLAZGOS CRÍTICOS (P0)

### C1. Email personal hardcodeado en MaintenanceController ⚠️ PENDIENTE
**Archivo:** `Controllers/MaintenanceController.cs:53`
```csharp
var superAdminEmail = "josemateo3148@gmail.com";
```
**Riesgo:** Si el repo se filtra, expone email personal del super admin.
**Fix:** Usar `IConfiguration["InitialSetup:SuperAdminEmail"]`.

### C2. ResetDatabase sin protección real ⚠️ PENDIENTE
**Archivo:** `Controllers/MaintenanceController.cs:37-150` (151 líneas, 22 DELETE)
**Riesgo:** Borrado masivo con solo confirmación textual "ELIMINAR TODO". Sin MFA, sin backup, sin auditoría previa.
**Fix:** Requerir segundo factor, crear backup automático antes, registrar en `LogAuditoria`.

### C3. CS8602 - Null reference en POSController ⚠️ PENDIENTE
**Archivo:** `Controllers/POSController.cs:598`
```csharp
if (totalCarrito > configValidacion.MontoCreditoMaximo)  // ⚠️ puede ser null
```
**Fix:** `configValidacion?.MontoCreditoMaximo ?? 0` con guard temprano.

### C4. Registros DI duplicados en Program.cs ⚠️ PENDIENTE
**Archivo:** `Program.cs:87 y 125` (PdfService), `114-115` (ExchangeRateService)
**Riesgo:** Comportamiento indefinido, segundo registro anula el primero.
**Fix:** Eliminar duplicados.

### C5. ~~Productos no aparecen en POS si no están en StocksAlmacen~~ ✅ RESUELTO (2026-07-14)
**Archivo:** `Controllers/ProductosController.cs`
**Causa raíz:** `Create` y `Edit` no sincronizaban con `StocksAlmacen`.
**Fix aplicado:** Helper `SincronizarStockAlmacenAsync()` ejecutado en cada Create/Edit. Endpoint `SincronizarStocksFaltantes` (Admin) para reparar datos pre-existentes.
**Verificación:** 3 productos reparados en BD, todos visibles en POS.

---

## 🟠 HALLAZGOS ALTOS (P1)

### A1. 0 tests automatizados
- No existe proyecto `Facturapro.Tests`
- No hay xUnit/nUnit/MSTest
- Cobertura: 0%
- **Riesgo:** Cualquier refactor es de alto riesgo.

### A2. Controllers demasiado grandes (deberían delegar a servicios)
| Controller | Líneas | Acción recomendada |
|------------|--------|---------------------|
| `ReportesController` | 1,692 | Extraer a `ReporteService` |
| `POSController` | 1,135 | Extraer a `VentaService` |
| `ConfiguracionController` | 901 | Partir en varios |
| `FacturasController` | 800 | Usar `FacturacionElectronicaAPIService` |
| `ProductosController` | 640 | Extraer a `ProductoService` |
| `PdfService` | 729 | OK pero dividir por responsabilidad |

### A3. Métodos > 100 líneas
| Método | Líneas |
|--------|--------|
| `POSController.ProcesarPago` | 281 |
| `POSController.ProcesarVenta` | 165 |
| `MaintenanceController.ResetDatabase` | 151 |
| `ProductosController` (importación) | 114 |
| `ReportesController.Inventario` | 101 |

### A4. JS inline masivo en vistas
- `Views/POS/Index.cshtml`: ~830 líneas de JS dentro de la vista
- `Views/Clientes/Create.cshtml`: 252 líneas JS
- `Views/Compras/Create.cshtml`: 190 líneas JS
- `Views/Productos/Create.cshtml`: 188 líneas JS
- **Total:** 20+ vistas con >50 líneas de JS inline

### A5. 33 ocurrencias de `_context.ConfiguracionEmpresas.FirstOrDefaultAsync()`
Distribuidas en 9 archivos. No hay `IConfiguracionService` que centralice.
**Fix:** Crear `IConfiguracionService.GetAsync()` cacheado.

### A6. DDL/DML en runtime (no migraciones)
- `HomeController.cs:119,140` — ALTER TABLE desde un controller
- `MaintenanceController.cs:72-92` — 22 DELETE FROM hardcodeados
- `ConfiguracionController.cs:253` — SQL dinámico
- **Fix:** Mover a migraciones EF o a scripts versionados.

---

## 🟡 HALLAZGOS MEDIOS (P2)

### M1. Archivos basura en raíz
- `1` (0 bytes)
- `EOF` (0 bytes)
- **Fix:** Borrar y añadir a `.gitignore`.

### M2. DGIIService.cs huérfano en raíz
- 62 líneas, namespace `DGII.Api` (no compila)
- **Fix:** Eliminar.

### M3. scratch/FiscalTest.cs con emojis
- 84 líneas, `Console.WriteLine`, código de scratch
- **Fix:** Eliminar o migrar a proyecto de tests.

### M4. Currency bug € en lugar de RD$
**YA CORREGIDO** ✅ (22 vistas con `CultureInfo("es-DO")` añadido)

### M5. Mapeo TipoNcf POS vs DGII
**YA CORREGIDO** ✅ (mapeo `01→31`, `02→32` en `POSController`)

### M6. ViewBag/ViewData en exceso
- 51 ocurrencias `ViewBag` en controllers
- 38 ocurrencias `ViewData[]`
- 38 ocurrencias `ViewBag` en vistas
- **Fix:** ViewModels con binders tipados.

### M7. Falta antiforgery global
- Solo 3/18 POST en POSController tienen antiforgery
- 0/24 en ReportesController
- 5/20 en FacturasController
- **Fix:** Configurar `[AutoValidateAntiforgeryToken]` global.

### M8. Catch blocks silenciosos
- 6+ catches sin log ni rethrow
- `POSController.cs:551, 839, 966` exponen `ex.Message` al usuario
- **Fix:** Loggear con `_logger.LogError(ex, ...)` y devolver mensaje genérico.

---

## 🟢 HALLAZGOS BAJOS (P3)

### B1. Precisión decimal inconsistente
- Múltiples campos `decimal` sin `HasColumnType("decimal(18,2)")` en `OnModelCreating`
- Advertencias EF Core 30000 en log de compilación

### B2. HttpClient recreado en cada request
- `DGIIService` crea `using var httpClient = _httpClientFactory.CreateClient()` en cada método
- **Fix:** Usar `IHttpClientFactory` con `AddHttpClient<>` tipado.

### B3. CSS inline en vistas
- 13 vistas con bloques `<style>` inline
- `Views/POS/Completada.cshtml`: 297 líneas CSS
- `Views/Configuracion/Impresion.cshtml`: 144 líneas

### B4. Parámetros primitivos en ConfiguracionController.GuardarUsuario
- 8 booleanos + strings como parámetros
- **Fix:** `UsuarioViewModel`.

### B5. CarritoItem vive en POSController
- Definido en `POSController.cs:1100`
- **Fix:** Mover a `Models/ViewModels/`.

---

## 📋 RECOMENDACIONES PRIORIZADAS

### P0 (Crítico - aplicar esta semana)
1. ✅ ~~Revertir cambios del Centro de Ayuda (HECHO)~~ Reemplazado por versión mejorada (HECHO 2026-07-14)
2. ⏳ Corregir CS8602 en `POSController.cs:598`
3. ⏳ Quitar email hardcodeado en `MaintenanceController.cs:53`
4. ⏳ Eliminar registros DI duplicados en `Program.cs`
5. ⏳ Borrar archivos basura `1` y `EOF` de la raíz
6. ✅ **Fix bug POS Productos/StocksAlmacen** (HECHO 2026-07-14)

### P1 (Importante - próximo sprint)
6. Crear proyecto `Facturapro.Tests` con xUnit
7. Empezar tests por `ContabilidadService` (lógica más crítica)
8. Crear `IConfiguracionService` y reducir 33 ocurrencias a 1
9. Extraer `ProcesarPago` a `VentaService` (281 líneas → 30)
10. Mover JS de `POS/Index.cshtml` a `pos-app.js`

### P2 (Mejora continua)
11. Convertir `ExecuteSqlRaw` en runtime a migraciones
12. Eliminar `DGIIService.cs` huérfano de la raíz
13. Eliminar `scratch/FiscalTest.cs`
14. Activar `TreatWarningsAsErrors` en `.csproj`
15. Mover `CarritoItem` a `Models/ViewModels/`

### P3 (Backlog)
16. Refactorizar controllers grandes a servicios
17. Tipar `ReportesController` con ViewModels
18. Reducir JS/CSS inline
19. Mejorar precisión decimal en `OnModelCreating`

---

## 🔄 PENDIENTE

- [ ] 4 agentes de auditoría restantes (seguridad, BD, arquitectura, lectura profunda)
- [ ] Compilar reporte final consolidado
- [x] **Centro de Ayuda creado** con 18 guías en 8 categorías (2026-07-14)
- [x] **Fix bug POS**: sincronización automática Productos ↔ StocksAlmacen (2026-07-14)
- [x] **Reparación BD ejecutada**: 3 productos sincronizados correctamente
- [ ] Aplicar correcciones P0 restantes (CS8602, email hardcodeado, DI duplicados, archivos basura)
- [ ] Diseñar arquitectura de tests (xUnit)
