# 🎯 CHECKPOINT - Sesión Actual

> **Fecha:** 23 Julio 2026
> **Sesión:** Módulo Comisiones por Vendedor
> **Estado:** ✅ COMPLETADO

> _Última actualización: 2026-07-23. Este archivo se actualiza manualmente al cierre de cada sesión significativa._

---

## ✅ Lo que se hizo en esta sesión (23 Julio 2026)

### 1. Módulo Comisiones por Vendedor — Cerrado al 100%

**Motivación:** El dominio del dealer no tenía forma de calcular ni pagar comisiones a los vendedores de vehículos. El campo `Vehiculo.PorcentajeComisionVendedor` existía pero nunca se usaba. La petición del usuario fue: *"faltaria un modulo que mida o calcule las comisiones por vendedor"*.

**Decisiones confirmadas con el usuario:**
1. **Modelo de cálculo:** % global por vendedor (default 3%, override por vehículo si `PorcentajeComisionVendedor != null` y `ComisionConfiguracion.AplicarPorcentajeVehiculo = true`).
2. **Cuándo pagar:** Se acumulan y se pagan en lote (estado Pendiente → Pagada en `ComisionPago`).
3. **Vendedor de la venta:** Se reutiliza `Factura.UsuarioId` (cero cambio a la entidad Factura).
4. **Cálculo:** Automático al facturar (hook en `POSController.ProcesarVenta` y `ProcesarPago`, post-`SaveChangesAsync`).
5. **Reversión:** Cuando se crea una Nota de Crédito (E34) sobre una factura de venta de vehículo, las comisiones **Pendientes** se cancelan con motivo "Reversión por NC {eNCF}".

**Resultado:** Plan ejecutado en su totalidad (16/16 tareas, build 0 errores, migración aplicada). El sistema ahora:
- Calcula la comisión automáticamente cuando se vende un vehículo desde el POS.
- Permite al Admin/gerente configurar el % por vendedor (regla vigente + histórica).
- Acumula comisiones en estado Pendiente mientras se acumulan ventas del mes.
- Permite pagar en lote con método de pago, referencia y notas.
- Revierte automáticamente las comisiones Pendientes al crear una Nota de Crédito.
- Muestra un dashboard con KPIs (Total Pendiente, Pagado del período, Top Vendedor, Cantidad Cálculos) + 2 gráficos (doughnut por estado + bar top 5 vendedores) + tabla de últimos pagos.
- Restringe permisos: Vendedor ve solo sus comisiones, Admin/gerente ve todas y pagan.
- Reporte por vendedor con desglose (Pendiente/Pagado/Cancelado) y exportación CSV (UTF-8 BOM, ADR-005).

**Entregables clave (resumen):**
- 4 entidades nuevas: `ComisionRegla`, `ComisionCalculo`, `ComisionPago`, `ComisionConfiguracion` (singleton).
- 1 enum: `EstadoComision` (Pendiente=1, Pagada=2, Cancelada=3).
- 4 servicios nuevos: `ComisionService` (fachada), `ComisionReglaService`, `ComisionPagoService`, `ComisionReporteService`.
- 5 controllers nuevos: `ComisionesController` (dashboard), `ComisionesReglasController` (CRUD + Configuracion), `ComisionesCalculosController` (listado + vendedor-restricted), `ComisionesPagosController` (pagos en lote), `ComisionesReportesController` (PorVendedor + ExportarCsv).
- 10 vistas nuevas: dashboard con gráficos, Reglas Index/Create/Edit/Configuracion, Calculos Index/Details, Pagos Index/Create/Details, Reportes PorVendedor.
- 6 ViewModels: `ComisionDashboardViewModel`, `ComisionReglaViewModel`, `ComisionFiltroViewModel`, `ComisionCalculoViewModel`, `ComisionPagoViewModel`, `ComisionPagoListViewModel`, `ComisionReporteViewModel`.
- 2 hooks de integración:
  - `POSController.ProcesarVenta/ProcesarPago` → `_comisionService.CalcularParaFacturaAsync(factura.Id, User.Identity?.Name)` post-SaveChanges (solo si la factura tiene `vehiculosVendidos.Any()`).
  - `FacturasController.Firmar` (bloque E34) → `_comisionService.RevertirPorNotaCreditoAsync(...)` buscando la factura original por `eNCF == factura.NCFModificado`.
- 1 migración: `Data/Migrations/20260723151816_AddComisionesModule.cs` (4 `CreateTable`, FK `Cascade` en `ComisionReglas.UsuarioId` cambiado a `Restrict` para evitar ciclos con `AspNetUsers`).
- 1 tarjeta nueva en Centro de Ayuda: `vehiculos-comisiones` con 4 pasos y 3 FAQ. Subió el total a 22 tarjetas en 9 categorías.
- 1 ítem en sidebar `Views/Shared/_Layout.cshtml` en sección Vehículos, visible para Admin/Gerente, con icono `ri-coins-line`.
- 3 íconos en `Views/VehiculosExpediente/_Timeline.cshtml` para los eventos `ComisionCalculada`/`ComisionPagada`/`ComisionCancelada` (registrados en el expediente del vehículo por `VehiculoTimelineService`).
- DI: 4 servicios registrados en `Program.cs` con la sección `=== AutoDealer Pro - Módulo de Comisiones (2026-07-23) ===`.

**Smoke test ejecutado en la sesión de implementación:** cálculos correctos al 3% default, listado paginado, pago en lote, reversión por NC, dashboard con KPIs, permisos por rol.

---

## ✅ Lo que se hizo en la sesión previa (22 Julio 2026)

### 1. Módulo Clientes + KYC Vehicular — Cerrado al 100%

**Motivación:** El módulo `Clientes` original era un CRUD genérico heredado del facturador (11 columnas, sin estado civil, sin licencia, sin expediente documental). No modelaba la realidad de un cliente que compra un vehículo en RD. Era imposible generar un acto de venta legalmente válido: el sistema no validaba que el cliente tuviera cédula/licencia.

**Resultado:** Plan ejecutado en su totalidad (20/20 tareas, build 0 errores, smoke test T1–T10 verde). El sistema ahora:
- Distingue persona natural vs jurídica.
- Modela la licencia de conducir INTRANT (categorías 00–04).
- Tiene expediente documental del cliente con 12 tipos de documentos.
- **Bloquea la generación de actos/contratos** si el cliente no cumple el KYC (con checklist visual en vivo).
- Ejecuta **OCR de licencia** con Tesseract.js (frontend) + validación servidor.
- Genera .docx legales con datos del KYC ya poblados (estado civil, oficio, RNC empresa, rep. legal, etc.).

**Entregables clave (resumen):**
- 3 entidades nuevas: `ClienteDocumento`, `ClienteNota`, `ClienteEvento`.
- 1 entidad ampliada: `Cliente.cs` con 23 campos KYC nuevos + 5 propiedades calculadas.
- 4 servicios nuevos: `ClienteService`, `ClienteDocumentoService`, `ClienteKycValidator`, `ClienteTimelineService`.
- 1 endpoint AJAX nuevo: `GET /Clientes/ObtenerChecklistHtml` (re-validación KYC en vivo).
- 1 partial nuevo: `Views/Clientes/_KycChecklist.cshtml` con borde de color como hook JS.
- 1 migración: `AddClienteKyc` aplicada vía SQL manual (ADR-002).
- 5 vistas `Generar.cshtml` actualizadas con panel de checklist bloqueante + JS de re-validación.
- 4 generadores de .docx actualizados con tokens KYC: `GeneradorActoVentaService`, `GeneradorContratoCompraventaService`, `GeneradoresDocumentoService` (3 stubs).
- CSS/JS nuevos: `wwwroot/css/clientes-kyc.css`, `wwwroot/js/clientes-kyc.js` (OCR licencia Tesseract.js + validación).
- Sidebar de CLAUDE.md actualizado con la sección "Módulo Clientes" + checklist detallado.

### 2. Cierre de pendientes P0–P3 (subset accionable)

**Tareas mecánicas completadas en esta sesión (sin input del usuario):**

| # | Pendiente | Acción | Archivo(s) |
|---|---|---|---|
| **P1-1** | Tarjetas Vehículos en Centro de Ayuda | +1 categoría "Vehículos" (color purple, ri-car-line), +3 tarjetas (vehiculos-crud, vehiculos-expediente, vehiculos-pasara-pos) | `Controllers/AyudaController.cs` |
| **P2-2** | Paginación en `ListarDocumentosAsync` | Refactor firma: `Task<(List<VehiculoDocumento> Items, int Total)> ListarDocumentosAsync(int? vehiculoId, int page = 1, int pageSize = 50)`. 5 subcontroladores actualizados. | `VehiculosExpedienteCategoriaController.cs`, `VehiculosExpediente{ActoVenta,Contrato,Stubs}Controller.cs` |
| **P2-3** | Nulabilidad en Sucursal / TransferenciaInventario | `Direccion`, `Telefono`, `RNC_Especifico`, `UsuarioId`, `Notas` → `string?` | `Models/Entities/Sucursal.cs`, `Models/Entities/TransferenciaInventario.cs` |
| **P2-5** | `HasColumnType("decimal(18,2)")` en Compra/CompraLinea | 15 propiedades en Compra, 4 en CompraLinea, con `[Column(TypeName = "decimal(18,2)")]` | `Models/Entities/Compra.cs`, `Models/Entities/CompraLinea.cs` |
| **P2-6** | `CHECKPOINT.md` desactualizado | Este archivo | — |

**Pendientes fuera de scope (requieren input/decisión):**
- **P0-1/P0-2** — Subir 3 modelos `.docx` (CartaRuta, CartaCompromiso, AcuerdoPago) — requiere archivos del usuario.
- **P3-1** — Tests xUnit — alcance grande, mejor en sprint dedicado.
- **P3-2** — Renombrar `Facturapro.csproj` → `AutoDealerPro.csproj` — decisión consciente del CLAUDE.md por compatibilidad con namespaces.

### 3. Estado actual del proyecto

**Build:** ✅ 0 errores, warnings aceptados (preexistentes, no nuevos).
**Aplicación:** ✅ Arranca normal, login con `admin@facturapro.com` / `<ver InitialSetup:AdminPassword>` o `superadmin@facturapro.com` / `<ver InitialSetup:SuperAdminPassword>`.
**Smoke test E2E KYC:** T1–T10 verde.

---

## ✅ Lo que se hizo en esta sesión (21 Julio 2026) — Histórico

### 1. Módulo Expedientes — Cerrado

**Fecha:** 21 Julio 2026

**Motivación:** El botón "Expedientes" del sidebar no funcionaba — el link apuntaba a `VehiculosExpediente/Index` sin `?id=`, y la acción requería un `int id`. Resultado: clic → redirige a `Vehiculos/Index` → "el botón no hace nada".

**Decisión:** Convertir el módulo en un **centro de gestión documental** del dealer con 5 categorías de documentos legales, cada una con su generador `.docx` propio.

**Entregables (38 archivos nuevos / modificados):**

**Servicios (4 nuevos):**
- `IGeneradorActoVentaService` — alineado con el modelo legal dominicano real subido por el usuario
- `IGeneradorCartaRutaService` (stub)
- `IGeneradorCartaCompromisoService` (stub)
- `IGeneradorAcuerdoPagoService` (stub)
- `IPlantillaDocumentoService` — arma .docx con tokens `{{Token}}` usando `System.IO.Compression` + `System.Xml.Linq` (sin OpenXML SDK)

**Controllers (6 nuevos / 1 modificado):**
- `VehiculosExpedienteController` — refactorizado: `Index()` (dashboard) + `Details(id, tab)` (ficha con 5 tabs)
- `VehiculosExpedienteCategoriaController` (abstract base)
- `VehiculosExpedienteActoVentaController`
- `VehiculosExpedienteContratoController`
- `VehiculosExpedienteCartaRutaController`
- `VehiculosExpedienteCartaCompromisoController`
- `VehiculosExpedienteAcuerdoPagoController`
- `VehiculosContratosController` — marcado `[Obsolete]`, redirige a las nuevas rutas

**ViewModels (3 nuevos):**
- `VehiculoExpedienteDashboardViewModel`
- `CategoriaExpedienteCard`
- `VehiculoStubsViewModels` (3 VMs en un archivo para los stubs)

**Vistas (12 nuevas):**
- `Views/VehiculosExpediente/Index.cshtml` (dashboard con Bento grid)
- `Views/VehiculosExpediente/Details.cshtml` (ficha con 5 tabs)
- 10 vistas para las 5 categorías × {Index, Generar}

**Plantillas (4):**
- `acto_venta_contenido.txt` — reemplazado con el modelo legal dominicano real
- `carta_ruta_contenido.txt` — stub
- `carta_compromiso_contenido.txt` — stub
- `acuerdo_pago_contenido.txt` — stub

**Otros:**
- `TipoDocumentoExpediente` enum + `TipoDocumentoExpedienteCatalog` con metadatos (slug, icono, color, descripción, `Implementado`)
- 4 nuevos servicios registrados en `Program.cs`
- Sidebar limpiado: items sueltos de Acto/Contrato eliminados. Icono de "Expedientes" cambiado a `ri-archive-stack-line`
- `_Documentos.cshtml` (selector de tipo de documento al subir) ampliado con los 5 slugs
- `Views/Vehiculos/Details.cshtml` — botón "Expediente Digital" apunta a la nueva ruta

**Build:** ✅ Compilación correcta, 0 errores.

### 2. Adaptación de Documentación

**Archivos actualizados:**

- ✅ **`CLAUDE.md`** — Reescrito completo. Refleja el dominio AutoDealer Pro (dealer de vehículos) con sección dedicada al módulo Expedientes, tabla de los 13 servicios de Vehículos/Expedientes, lista de los 11 controllers de Vehículos, 3 nuevos ADRs (007, 008, 009), y pendientes priorizados P0–P3.
- ✅ **`PROJECT_STATUS.md`** — Reescrito. Progreso al 92%. Listado de los 11 controllers nuevos, las 7 entidades de Vehículos, los 13 servicios, las 12 vistas y los 4 archivos de plantilla. Historial de cambios actualizado.
- ✅ **`README.md`** — Reescrito con la marca **AutoDealer Pro**. Incluye el detalle del Módulo Expedientes, su estructura de archivos completa, y los pendientes.
- ✅ **`MANUAL_USUARIO.md`** — Corregido:
  - Credenciales obsoletas (`josemateo3148@gmail.com`) reemplazadas con la nota "configurables en `appsettings.json`".
  - 2 capítulos nuevos: **Módulo de Vehículos** (Recepción, Custodia, Comercialización, Sincronización con POS) y **Módulo de Expedientes** (Dashboard, Ficha, Generación de documentos, Documentos pendientes de modelo, Subir/Eliminar).
  - Historial de versiones extendido hasta 1.4.
  - Aviso en el header de que está en proceso de reescritura completa.

### 3. Hallazgos / Inconsistencias Detectadas

- ❌ `MANUAL_USUARIO.md` mencionaba credenciales hardcodeadas obsoletas → ✅ Corregido.
- ❌ `README.md` y `PROJECT_STATUS.md` describían el sistema como facturador genérico → ✅ Corregido a AutoDealer Pro.
- ❌ El módulo Expedientes no estaba documentado en ningún archivo → ✅ Sección completa en CLAUDE.md + PROJECT_STATUS.md + README.md + MANUAL_USUARIO.md.
- ❌ El sidebar de CLAUDE.md no incluía los nuevos controllers de Vehículos → ✅ Tabla actualizada.
- ❌ `CHECKPOINT.md` apuntaba a 12 mayo 2026 → ✅ Reemplazado con el checkpoint del 21 julio 2026.

---

## 📊 Estado Actualizado de Módulos

```
Módulo Vehículos
├── Recepción                       [████████████████████] 100% ✅
├── Custodia                        [████████████████████] 100% ✅
├── Comercialización                [████████████████████] 100% ✅
├── Dashboard Vehículos             [████████████████████] 100% ✅
├── Reportes Vehículos              [████████████████████] 100% ✅
└── Sincronización Vehículo→POS     [████████████████████] 100% ✅

Módulo Expedientes
├── Dashboard                       [████████████████████] 100% ✅
├── Expediente por vehículo         [████████████████████] 100% ✅
├── Acto de Venta (.docx real)      [████████████████████] 100% ✅
├── Contrato Compraventa (.docx)    [████████████████████] 100% ✅
├── Carta de Ruta (.docx stub)      [████████████████████] 100% ✅ funcional, modelo pendiente
├── Carta de Compromiso (.docx stub)[████████████████████] 100% ✅ funcional, modelo pendiente
└── Acuerdo de Pago (.docx stub)    [████████████████████] 100% ✅ funcional, modelo pendiente

Facturación DGII                    [████████████████████] 100% ✅ (en TesteCF)
POS                                 [████████████████████] 100% ✅
Inventario/Kalder                   [████████████████████] 100% ✅
Clientes                            [████████████████████] 100% ✅
Productos                           [████████████████████] 100% ✅
Proveedores                         [████████████████████] 100% ✅
Compras                             [████████████████████] 100% ✅
Reportes                            [████████████████████] 100% ✅
Cuentas por Cobrar                  [████████████████████] 100% ✅
Cuentas por Pagar                   [████████████████████] 100% ✅
Cotizaciones                        [████████████████████] 100% ✅
Contabilidad                        [████████████████████] 100% ✅
Devoluciones POS                    [████████████████████] 100% ✅
Alertas Vencimiento                 [████████████████████] 100% ✅
Recuperación Password               [████████████████████] 100% ✅
Centro de Ayuda                     [████████████████████] 100% ✅ (21 tarjetas, 9 categorías)
Auditoría                           [████████████████████] 100% ✅
Módulo Clientes + KYC                [████████████████████] 100% ✅ (cerrado 22-jul-2026)
Tests                               [░░░░░░░░░░░░░░░░░░░░] 0%   ❌ PENDIENTE
```

---

## 🔴 Pendientes para Cerrar la Solicitud Inicial

### P0 — Críticos (bloquean uso real)

1. **Subir modelos .docx pendientes del Expedientes** (3):
   - `Docs/modelos/MODELO-CARTA-DE-RUTA.docx`
   - `Docs/modelos/MODELO-CARTA-COMPROMISO.docx`
   - `Docs/modelos/MODELO-ACUERDO-DE-PAGO.docx`
   
   Por cada uno: extraer texto → reemplazar `wwwroot/plantillas/vehiculos/{slug}_contenido.txt` → marcar `Implementado=true` en `TipoDocumentoExpedienteCatalog`.

2. **Certificación DGII** — Pasar set de pruebas (E31, E32, E33, E34) y obtener pase a producción.

3. **Pruebas E2E del flujo vehicular completo** — Recepción → Custodia → Comercialización → Expediente (acto de venta) → Pasar al POS → Factura → Cobro.

### P1 — Altos (importantes para producción)

4. ~~**Tarjetas del Centro de Ayuda** para Vehículos y Expedientes (no existen todavía).~~ ✅ **CERRADO 22-jul** — 3 tarjetas nuevas (vehiculos-crud, vehiculos-expediente, vehiculos-pasara-pos) + nueva categoría "Vehículos".
5. **Reporte documental** (documentos generados por período, por tipo, por vehículo).
6. **Adopción de la marca "AutoDealer Pro"** en el splash, login, layout y footer (el csproj aún se llama `Facturapro.csproj`).

### P2 — Medios (mejoras de calidad)

7. **Reescritura completa de `MANUAL_USUARIO.md`** — hoy el manual mezcla secciones antiguas (facturador genérico) con las nuevas. Está marcado con un aviso en el header.
8. **Reescritura de `DECISIONES.md`** — solo tiene 4 ADRs (CSV, barcode, Kalder, Auth). Faltan ADR-005 (es-DO), ADR-006 (Centro de Ayuda), ADR-007/008/009 (Expedientes).
9. **Limpiar archivos masivos en git** — `Docs/RNC_Contribuyentes_*.csv` (~100 MB cada uno) y `Docs/Velonic_v6.0.0/**/node_modules` deberían ir a `.gitignore`.
10. **Eliminar `Services/FiscalService.cs`** (raíz) — está vacío; el real vive en `Services/DGII/FiscalService.cs`.
11. ~~**Paginación** en `VehiculosExpedienteCategoriaController.ListarDocumentosAsync` (top=200 hard-coded).~~ ✅ **CERRADO 22-jul** — firma refactorizada a `Task<(Items, Total)>` con `page/pageSize`.
12. ~~**Advertencias de nulabilidad** y `HasColumnType("decimal(18,2)")` en entidades deprecadas.~~ ✅ **CERRADO 22-jul** — nulabilidad en Sucursal/TransferenciaInventario + 19 atributos `[Column]` en Compra/CompraLinea.

### P3 — Bajos (pulido)

13. Tests unitarios (`Facturapro.Tests` con xUnit + Moq + InMemory DB).
14. App móvil (Kalder) con escáner de Cédula.
15. API REST pública.
16. Multiempresa / SaaS.

---

## 💾 Archivos Modificados en Esta Sesión

| Tipo | Cantidad | Lista resumida |
|---|---|---|
| Documentación | 4 | `CLAUDE.md`, `PROJECT_STATUS.md`, `README.md`, `MANUAL_USUARIO.md` (más `CHECKPOINT.md` reemplazado) |
| Servicios (.cs) | 4 nuevos | `VehiculoExpedienteService`, `GeneradoresDocumentoService`, `GeneradorActoVentaService` (mod), `PlantillaDocumentoService` |
| Controllers (.cs) | 6 nuevos, 1 modificado | `VehiculosExpedienteController` (mod), `VehiculosExpedienteCategoriaController`, `VehiculosExpedienteActoVentaController`, `VehiculosExpedienteContratoController`, `VehiculosExpedienteStubsController` |
| ViewModels (.cs) | 3 nuevos | `VehiculoExpedienteDashboardViewModel`, `CategoriaExpedienteCard`, `VehiculoStubsViewModels` |
| Vistas (.cshtml) | 12 nuevas | `VehiculosExpediente/{Index,Details}`, `VehiculosExpediente*/{Index,Generar}` × 5 |
| Plantillas (.txt) | 4 | `acto_venta_contenido.txt` (reemplazado), 3 stubs |
| Enum (.cs) | 1 modificado | `VehiculoEnums.cs` (TipoDocumentoExpediente + Catalog) |
| Layouts | 1 modificado | `_Layout.cshtml` (sidebar limpio) |
| Configuración | 1 modificado | `Program.cs` (4 nuevos servicios en DI) |
| Docs del modelo | 1 subido | `Docs/modelos/MODELO-ACTO-DE-VENTA-DE-VEHICULO-DE-MOTOR.docx` |

**Total: ~37 archivos**

---

## 📁 Archivos Clave para Próxima Sesión

### Si decides subir los modelos .docx pendientes:
1. Coloca los `.docx` en `Docs/modelos/`.
2. Extrae el texto (a mano o con `pandoc {file}.docx -o {file}.txt`).
3. Edita el `.txt` resultante reemplazando datos específicos por tokens `{{Token}}`.
4. Copia a `wwwroot/plantillas/vehiculos/{slug}_contenido.txt`.
5. En `Models/Entities/Enums/VehiculoEnums.cs` → `TipoDocumentoExpedienteCatalog.GetAll()`, cambia `Implementado = false` a `true` para esa categoría.
6. Reinicia la app y la tarjeta pasa a "Activo" en el dashboard.

### Si decides certificar DGII:
1. Verifica certificado vigente en `Configuracion → DGII`.
2. Procesa E31, E32, E33, E34 en TesteCF.
3. Solicita pase a producción en Oficina Virtual DGII.
4. Cambia URLs en `Configuracion → DGII` a producción y sube certificado definitivo.

### Si decides hacer pruebas E2E:
1. Recepción: crea un vehículo Toyota Corolla 2024 con VIN real.
2. Custodia: ubícalo en Patio A, Fila 1, Posición 1.
3. Comercialización: precio RD$1,200,000.
4. Expediente → Acto de Venta: genera el .docx y verifica que abre bien en Word.
5. Comercialización → "Pasar al POS": crea el producto espejo.
6. POS: vende el vehículo, genera factura E32.
7. Cuentas por Cobrar: registra el pago.
8. Contabilidad: verifica que el asiento se generó automáticamente.

---

## 💡 Notas para Desarrollador Futuro

### Si retomas este proyecto:
1. Lee primero `Docs/Arquitectura.MD.txt` para entender la visión completa.
2. Revisa `CLAUDE.md` (especialmente la sección "Pendientes Generales" al final).
3. Verifica que el certificado digital esté vigente (si vas a facturar).
4. Revisa `appsettings.json` para connection strings e `InitialSetup`.
5. Corre `dotnet restore && dotnet build` antes de ejecutar.

### Testing rápido:
- Login con `admin@facturapro.com` / `Admin123!`.
- Sidebar → **Vehículos → Comercialización** → crea un vehículo.
- Sidebar → **Expedientes** → debería abrir el dashboard con 5 tarjetas.
- Tarjeta "Acto de Venta" → "Nuevo" → selecciona el vehículo → genera → descarga el .docx.

---

## 📞 Dudas?

Si tienes preguntas sobre:
- **Módulo Vehículos / Expedientes:** Revisar `CLAUDE.md` sección "Módulo Expedientes".
- **Arquitectura general:** Revisar `Docs/Arquitectura.MD.txt`.
- **Uso del sistema:** Revisar `MANUAL_USUARIO.md` (sección "Módulo de Vehículos" y "Módulo de Expedientes" al final).
- **Estado del proyecto:** Revisar `PROJECT_STATUS.md`.
- **Decisiones técnicas:** Revisar `CLAUDE.md` (ADR-001 a ADR-009).

---

**Última actualización:** 22 Julio 2026 — Módulo Clientes + KYC cerrado + 4 pendientes P0–P3 cerrados ✅

**Próxima tarea recomendada:** Subir los 3 modelos .docx pendientes del Expedientes (CartaRuta, CartaCompromiso, AcuerdoPago).
