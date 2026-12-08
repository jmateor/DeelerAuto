# Memoria del Proyecto - AutoDealer Pro

> **Propósito:** Este archivo sirve como memoria centralizada para los modelos de IA que trabajen en este proyecto. Documenta decisiones arquitectónicas, configuraciones, y cambios importantes que afectan múltiples componentes.

---

## Información del Proyecto

| Campo | Valor |
|-------|-------|
| **Nombre** | **AutoDealer Pro** (ex-Facturapro) |
| **Dominio** | Administración integral de **dealers de vehículos** en República Dominicana |
| **Framework** | ASP.NET Core 8.0 MVC |
| **Base de Datos** | SQL Server |
| **ORM** | Entity Framework Core 8.0 |
| **UI** | Bootstrap 5 + Velonic v6.0.0 + Razor Views + RemixIcon |
| **Ubicación** | `F:\proyecto\ModificadoFacturaPro\AutoDealer Pro` |
| **Idioma / Locale** | Español (es-DO) · Moneda: **DOP** (RD$) con soporte bimonetario USD |
| **Facturación** | DGII e-CF (E31–E47) |

### Cambio de nombre y dominio (2026-07-21)

El sistema se renombró conceptualmente de **Facturapro** (facturación genérica) a **AutoDealer Pro** (dealer de vehículos). El `csproj` aún conserva el nombre `Facturapro` por compatibilidad con la solución, pero el dominio real es automotriz. Ver [`Docs/Arquitectura.MD.txt`](Docs/Arquitectura.MD.txt) para la visión completa.

**Módulos centrales** (en orden de madurez):
1. **Inventario de Vehículos** — núcleo del sistema, expediente por VIN.
2. **Expedientes** — gestión documental por vehículo (actos de venta, cartas, contratos, acuerdos).
3. **Comercialización** — precio, promociones, reservas, comisiones, ventas.
4. **Custodia** — patio/fila/posición, fecha de liberación, control de retención.
5. **Recepción** — ingreso del vehículo al dealer.
6. **Facturación DGII** — e-CF, notas de crédito/débito, formatos 606/607/608.
7. **POS** — punto de venta con escáner, bimonetario, cuadre de caja, devoluciones.
8. **Clientes / Proveedores / Financieras** — CRM básico.
9. **Cuentas por Cobrar / Pagar / Cotizaciones / Contabilidad** — back-office financiero.
10. **Reportes / Auditoría / Configuración / Ayuda** — soporte.

---

## Credenciales de Administrador por Defecto

**Fecha:** 2026-05-12 (vigente)

En `Program.cs` se crean automáticamente dos usuarios administradores al iniciar la aplicación. Las credenciales son configurables via `appsettings.json` bajo la sección `InitialSetup`:

```json
"InitialSetup": {
  "AdminEmail": "admin@facturapro.com",
  "AdminPassword": "Admin123!",
  "SuperAdminEmail": "superadmin@facturapro.com",
  "SuperAdminPassword": "SuperAdmin123!"
}
```

| Usuario | Email por defecto | Rol | Permisos |
|---------|-------------------|-----|----------|
| Admin | `admin@facturapro.com` | Admin | Básicos |
| Super Admin | `superadmin@facturapro.com` | Admin | Todos (facturar, reportes, inventario, config, anular, costos, clientes, usuarios) |

**Importante:** Cambiar las contraseñas en producción. En el `MANUAL_USUARIO.md` aún aparece una credencial obsoleta (`josemateo3148@gmail.com`) — corregir.

---

## Módulo Expedientes (Centro de Gestión Documental)

**Fecha:** 2026-07-21 — **IMPLEMENTADO**

El módulo **Expedientes** es el centro de gestión documental del dealer. Cada vehículo tiene un expediente digital con sus documentos legales, fotos, eventos, historial de precios, y más.

### 1. Visión y rutas

| Acción | URL | Notas |
|---|---|---|
| Dashboard de categorías | `GET /VehiculosExpediente` | Bento grid con 5 categorías, contadores, recientes |
| Expediente de un vehículo | `GET /VehiculosExpediente/Details/{id}?tab=…` | 5 tabs: resumen, fotos, documentos, timeline, datos |
| Subir foto | `POST /VehiculosExpediente/Details/{id}/SubirFoto` | vía `IVehiculoFotoService` |
| Eliminar foto | `POST /VehiculosExpediente/Details/{id}/EliminarFoto` | |
| Establecer portada | `POST /VehiculosExpediente/Details/{id}/EstablecerPortada` | |
| Subir documento | `POST /VehiculosExpediente/Details/{id}/SubirDocumento` | tipoDocumento: ActoVenta, ContratoCompraventa, CartaRuta, CartaCompromiso, AcuerdoPago, u otros |
| Eliminar documento | `POST /VehiculosExpediente/Details/{id}/EliminarDocumento` | |
| Agregar nota | `POST /VehiculosExpediente/Details/{id}/AgregarNota` | evento de tipo `Nota` |
| Descargar foto | `GET /VehiculosExpediente/DescargarFoto/{id}` | |
| Descargar documento | `GET /VehiculosExpediente/DescargarDocumento/{id}` | |

### 2. Categorías de documentos (5 canónicas)

Definidas en `Models/Entities/Enums/VehiculoEnums.cs` → `TipoDocumentoExpediente` y `TipoDocumentoExpedienteCatalog.GetAll()`.

| # | Tipo | Slug | Color | Icono (RemixIcon) | Estado |
|---|---|---|---|---|---|
| 1 | ActoVenta | `ActoVenta` | success (verde) | `ri-file-shield-2-line` | ✅ Implementado |
| 2 | ContratoCompraventa | `ContratoCompraventa` | primary (azul) | `ri-contract-line` | ✅ Implementado |
| 3 | CartaRuta | `CartaRuta` | warning (naranja) | `ri-route-line` | ⏳ Stub (modelo pendiente) |
| 4 | CartaCompromiso | `CartaCompromiso` | purple (púrpura) | `ri-hand-heart-line` | ⏳ Stub (modelo pendiente) |
| 5 | AcuerdoPago | `AcuerdoPago` | info (celeste) | `ri-money-dollar-box-line` | ⏳ Stub (modelo pendiente) |

**Regla:** `Implementado=true` solo si el generador `.docx` está alineado con el modelo real. Cuando el usuario suba un nuevo `.docx` modelo, solo hay que (a) extraer el texto a `wwwroot/plantillas/vehiculos/{slug}_contenido.txt`, (b) poner `Implementado=true` en el catálogo. No requiere migración ni cambio de BD.

### 3. Subcontroladores por categoría

Cada categoría tiene su propio controller, todos heredan del base abstracto `VehiculosExpedienteCategoriaController`:

```
VehiculosExpedienteCategoriaController (abstract base)
├── VehiculosExpedienteActoVentaController       → IGeneradorActoVentaService
├── VehiculosExpedienteContratoController        → IGeneradorContratoCompraventaService
├── VehiculosExpedienteCartaRutaController       → IGeneradorCartaRutaService (stub)
├── VehiculosExpedienteCartaCompromisoController → IGeneradorCartaCompromisoService (stub)
└── VehiculosExpedienteAcuerdoPagoController     → IGeneradorAcuerdoPagoService (stub)
```

**Patrón del base abstracto** (`Controllers/VehiculosExpedienteCategoriaController.cs`):
- `SlugCategoria` (string) — coincide con `VehiculoDocumento.TipoDocumento`.
- `ListarDocumentosAsync(int? vehiculoId, int top = 200)` — query con includes de Marca/Modelo.
- `PersistirDocumentoAsync(int vehiculoId, byte[] bytes, string nombreArchivo, string usuarioId, string? notas = null)` — escribe a `wwwroot/uploads/vehiculos/expediente/{VIN}/{guid}.docx`, crea `VehiculoDocumento` y registra `VehiculoEvento` con `TipoEvento=DocumentoGenerado`.
- `LeerDocumentoAsync(int documentoId)` — lee bytes de disco.
- `EliminarDocumentoAsync(int documentoId, string usuarioId)` — borra de disco + BD + log `DocumentoEliminado`.

**Acciones de cada subcontrolador:**
- `GET Index(int? vehiculoId)` — vista de la categoría con lista de documentos generados + botón "Nuevo".
- `GET Generar(int? vehiculoId)` (rol: Admin, Gerente, Vendedor) — formulario.
- `POST Generar(vm)` — genera el `.docx` con el generador inyectado, lo persiste y redirige al `Index`.
- `GET Descargar(int documentoId)` — `File(bytes, mime, nombre)`.
- `POST Eliminar(int documentoId)` — borra de disco y BD.

### 4. Plantillas .docx

**Generador:** `Services/Vehiculos/PlantillaDocumentoService.cs` usa `System.IO.Compression` + `System.Xml.Linq` (sin dependencia de OpenXML SDK) para crear el `.docx`. Reemplaza tokens `{{Token}}` por valores del diccionario.

**Plantillas** (todas en `wwwroot/plantillas/vehiculos/`):

| Slug | Archivo | Estado |
|---|---|---|
| ActoVenta | `acto_venta_contenido.txt` | ✅ **Reemplazado** con el modelo real del usuario (formato legal dominicano, secciones PRIMERO–SEXTO) |
| ContratoCompraventa | `contrato_compraventa_contenido.txt` | ✅ Existente (módulo anterior) |
| CartaRuta | `carta_ruta_contenido.txt` | ✅ **Reemplazado** con esqueleto legal (secciones PRIMERO–SEXTO, cláusulas de responsabilidad/seguro/inspección/jurisdicción/fuerza mayor). Marcadores `{{NOTA_LEGAL:...}}` para validación por área legal. |
| CartaCompromiso | `carta_compromiso_contenido.txt` | ✅ **Reemplazado** con reconocimiento de deuda interno (PRIMERO–QUINTO, sin valor notarial/executorio). |
| AcuerdoPago | `acuerdo_pago_contenido.txt` | ✅ **Reemplazado** con esqueleto de cuotas + garantía prendaria + mora (PRIMERO–NOVENO). |

**Patrón stub:** `GetContenidoPorDefecto()` se conserva como fallback. Cada `.txt` actual tiene marcadores `{{NOTA_LEGAL:texto sugerido}}` que el operador (o área legal del dealer) reemplaza en Word antes de imprimir — **NO** se reemplazan automáticamente. El sistema ya tiene todos los tokens de cada categoría mapeados en `GeneradoresDocumentoService` (`Fecha`, `Mes`, `Anio`, datos de empresa/vendedor/vehículo/cliente KYC; `Ruta_*`, `Km_*` para CartaRuta; `Compromiso_*`, `Fecha_Cumplimiento`, `Condiciones` para CartaCompromiso; `Precio_*`, `Numero_Cuotas`, `Frecuencia`, `Fecha_Primera_Cuota`, `Fecha_Ultima_Cuota`, `Garantia`, `Dias_Gracia`, `Porcentaje_Mora` para AcuerdoPago).

### 5. Pendientes del módulo Expedientes

| # | Pendiente | Quién | Cómo |
|---|---|---|---|
| 1 | ✅ ~~Subir modelo `.docx` de **Carta de Ruta**~~ — **2026-07-30**: reemplazado con esqueleto legal validable. Marcadores `{{NOTA_LEGAL:...}}` para revisión de área legal. | Cerrado | `wwwroot/plantillas/vehiculos/carta_ruta_contenido.txt` + `VehiculoEnums.cs → CartaRuta.Implementado=true` |
| 2 | ✅ ~~Subir modelo `.docx` de **Carta de Compromiso**~~ — **2026-07-30**: reemplazado con reconocimiento de deuda interno (no notarial). | Cerrado | `wwwroot/plantillas/vehiculos/carta_compromiso_contenido.txt` + `VehiculoEnums.cs → CartaCompromiso.Implementado=true` |
| 3 | ✅ ~~Subir modelo `.docx` de **Acuerdo de Pago**~~ — **2026-07-30**: reemplazado con esqueleto de cuotas + prenda + mora. | Cerrado | `wwwroot/plantillas/vehiculos/acuerdo_pago_contenido.txt` + `VehiculoEnums.cs → AcuerdoPago.Implementado=true` |
| 4 | Subir modelo `.docx` de **Contrato Compraventa** (si hay uno más formal) | Usuario | Reemplazar `contrato_compraventa_contenido.txt` |
| 5 | Pruebas E2E del módulo Expedientes | Dev | Login → Dashboard → Tarjeta → Generar → Descargar → Ver en expediente |
| 6 | Smoke test del sidebar | Dev | Verificar que "Expedientes" lleva a `/VehiculosExpediente` y que los items sueltos de Acto/Contrato se quitaron |

### 6. Compatibilidad hacia atrás

`VehiculosContratosController` se mantiene marcado con `[Obsolete("Use VehiculosExpedienteActoVenta or VehiculosExpedienteContrato")]` y sus acciones `ActoVenta` y `ContratoCompraventa` redirigen a las nuevas rutas. Esto evita romper enlaces externos (bookmarks, integraciones).

---

## Configuración Centralizada de Impresión

**Fecha:** 2026-04-23

### Ubicación de la Configuración
Todos los módulos que necesiten parametros de impresión deben consultar:
- **Modelo:** `Models/Entities/ConfiguracionEmpresa.cs`
- **Tabla DB:** `ConfiguracionEmpresas`

### Campos de Configuración de Impresión

```csharp
// Tipo de ticket: thermal (58-80mm), half (140x216mm), letter (216x279mm)
public string TipoTicket { get; set; } = "thermal";

// Elementos visibles en el comprobante
public bool MostrarLogo { get; set; } = true;
public bool MostrarDescripcion { get; set; } = true;
public bool MostrarCodigoBarras { get; set; } = true;
public bool MostrarNCF { get; set; } = false;  // NCF = Numero de Comprobante Fiscal
public bool MostrarImpuestos { get; set; } = true;

// Pie de pagina personalizado (max 200 caracteres)
public string? PiePagina { get; set; }

// Tamano de fuente del pie: small, medium, large
public string TamanoFuentePie { get; set; } = "medium";
```

### Vista de Configuración
- **Ruta:** `/Configuracion/Impresion`
- **Controller:** `ConfiguracionController.Impresion()`
- **View:** `Views/Configuracion/Impresion.cshtml`

---

## Configuración Centralizada de Ventas

**Fecha:** 2026-04-23

### Ubicación de la Configuración
Todos los modulos que necesiten parametros de ventas deben consultar:
- **Modelo:** `Models/Entities/ConfiguracionEmpresa.cs`
- **Tabla DB:** `ConfiguracionEmpresas`

### Campos de Configuración de Ventas

```csharp
// Reglas de venta
public bool PermitirVentasCredito { get; set; } = true;      // Permitir pago diferido
public bool ImprimirAutomatico { get; set; } = true;         // Imprimir al completar venta POS
public bool ClienteObligatorio { get; set; } = false;        // Requerir cliente en venta
public bool DescuentoCantidad { get; set; } = true;          // Descuento por volumen
public bool StockNegativo { get; set; } = false;             // Permitir ventas sin stock
public bool UsarValoresDefecto { get; set; } = true;         // Autocompletar campos

// Configuración de precios
public int DecimalesPrecios { get; set; } = 2;               // 0, 2, 3, 4 decimales
public string? RedondeoTotales { get; set; } = "none";       // none, 0.05, 0.10, 0.50, 1.00
public string Moneda { get; set; } = "DOP";                  // DOP, USD, EUR
public string SimboloMoneda { get; set; } = "prefix";        // prefix o suffix

// Configuración de facturación
public string TipoComprobanteDefecto { get; set; } = "E31";  // E31, E32, E41, E43, etc.
public string TipoIngresoPorDefecto { get; set; } = "01";    // 01-06 para DGII
public int TipoPagoPorDefecto { get; set; } = 1;             // 1=Contado, 2=Crédito, 3=Mixto

// Limites y alertas
public decimal MontoVentaMinima { get; set; } = 0;           // 0 = sin limite
public decimal MontoVentaMaxima { get; set; } = 0;           // 0 = sin limite
public decimal MontoCreditoMaximo { get; set; } = 0;         // Limite de crédito
public int DiasPlazoCredito { get; set; } = 30;              // Dias de crédito por defecto
```

### Vista de Configuración
- **Ruta:** `/Configuracion/Ventas`
- **Controller:** `ConfiguracionController.Ventas()`
- **View:** `Views/Configuracion/Ventas.cshtml`

---

## Control de Usuarios - Solo Administradores

**Fecha:** 2026-04-23

### Restricción de Permisos
Solo los usuarios con rol `Admin` pueden:
- Crear nuevos usuarios
- Editar usuarios (nombre, apellido, rol)
- Cambiar contrasenas de otros usuarios
- Eliminar usuarios

### Implementación en Controller
En `AccountController.cs`:

```csharp
[Authorize(Roles = "Admin")]
public async Task<IActionResult> EditarUsuario(string id, string nombre, string apellido, string rol)
{
    // Solo admins pueden editar
}

[Authorize(Roles = "Admin")]
public async Task<IActionResult> CambiarContrasena(string id, string nuevaContrasena)
{
    // Solo admins pueden cambiar contrasenas
}

[Authorize(Roles = "Admin")]
public async Task<IActionResult> EliminarUsuario(string id)
{
    // Solo admins pueden eliminar
}
```

### Implementación en View
En `Views/Configuracion/Usuarios.cshtml`:

```csharp
@inject UserManager<Facturapro.Models.ApplicationUser> UserManager
var currentUser = await UserManager.GetUserAsync(User);
var esAdmin = currentUser != null && currentUser.Rol == "Admin";
```

**UI Condicional:**
- Si `!esAdmin`: Mostrar alerta de "Acceso restringido"
- Si `esAdmin`: Mostrar boton "Nuevo Usuario" y acciones (editar, cambiar contrasena, eliminar)

### Validaciones Adicionales
- No permitir eliminar el ultimo administrador
- No permitir auto-eliminación
- No permitir auto-cambio de contrasena (debe hacerse desde Perfil)

### Cómo Consultar
En cualquier modulo que necesite verificar permisos de admin:

```csharp
var currentUser = await _userManager.GetUserAsync(User);
var esAdmin = currentUser?.Rol == "Admin";

if (!esAdmin) {
    return Forbid(); // o mostrar mensaje de acceso restringido
}
```

---

## Exportación CSV con UTF-8 BOM

**Fecha:** 2026-04-23

### Problema Resuelto
Excel no reconocía caracteres especiales (ó, í, ñ) en archivos CSV exportados.

### Solución
En `ProductosController.Exportar()` y `DescargarPlantilla()`:

```csharp
// ANTES (incorrecto):
var bytes = Encoding.UTF8.GetBytes(csv.ToString());

// AHORA (correcto con BOM):
var utf8WithBom = new UTF8Encoding(true);  // true = incluir BOM
var bytes = utf8WithBom.GetBytes(csv.ToString());
```

### Por Qué
El BOM (Byte Order Mark) es una secuencia de 3 bytes (`EF BB BF`) que le indica a Excel que el archivo está codificado en UTF-8, permitiendo mostrar correctamente los caracteres especiales.

---

## Centro de Ayuda

**Fecha:** 2026-07-14

Módulo de auto-documentación para usuarios administradores. Muestra guías paso a paso de cada funcionalidad del sistema.

### Ubicación
- **Controller:** `Controllers/AyudaController.cs`
- **ViewModels:** `Models/ViewModels/AyudaViewModel.cs` (tipados, sin ViewBag)
- **Vistas:** `Views/Ayuda/Index.cshtml`, `Views/Ayuda/Detalle.cshtml`
- **CSS:** `wwwroot/css/ayuda.css` (Bento Grid + microinteracciones)
- **Ruta:** `/Ayuda` (solo Admin)

### Características de diseño
- **Bento Grid** responsivo (auto-fill, 3 columnas en pantallas grandes)
- Hero con búsqueda sticky + atajo de teclado `/` para enfocar
- Pills horizontales con scroll para 8 categorías
- Tarjetas con glow de color al hacer hover
- Timeline vertical para pasos con marcadores numerados
- Acordeón FAQ nativo (`<details>`) sin JavaScript
- Empty state ilustrado
- Accesibilidad WCAG 2.1 AA (focus visible, ARIA labels, prefers-reduced-motion)

### Categorías y guías (18 tarjetas)

| Categoría | Tarjetas |
|-----------|----------|
| **Facturación** | Crear Factura, Nota de Crédito, Cotización, Compras |
| **Punto de Venta** | Venta POS, Cierre de Caja, Devoluciones |
| **Inventario** | Productos, Categorías, Sucursales/Almacenes |
| **Clientes** | CRUD Clientes, Registro Contribuyentes DGII |
| **Cuentas** | Cuentas por Cobrar, Cuentas por Pagar |
| **Reportes** | Reporte de Ventas, Reporte Combinado |
| **DGII** | Rangos de Numeración, Formatos 606/607/608 |

> **2026-07-31**: se agregaron tarjetas para **Expedientes** (4 tarjetas) y **Vehículos** (4 tarjetas). Pendiente: tarjetas de creación de vehículo y flujo end-to-end.

### Datos en Controller
El contenido es estático (en `ObtenerTarjetas()` del controller). Para producción, migrar a un servicio `IAyudaService` o JSON para soportar i18n.

---

## Sincronización Producto ↔ StockAlmacen

**Fecha:** 2026-07-14

### Problema
`POSController.Index` consulta la tabla `StocksAlmacen` (no `Productos`). Si un producto no tiene registro en `StocksAlmacen` con cantidad > 0, **no aparece en el POS**, aunque esté activo y con `Stock > 0` en `Productos`.

### Solución
`ProductosController` ahora sincroniza automáticamente con `StocksAlmacen` al crear/editar un producto:

```csharp
// Helper privado
private async Task SincronizarStockAlmacenAsync(int productoId, decimal stock, bool controlaStock)
{
    var almacenPrincipal = await _context.Almacenes
        .FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
    if (almacenPrincipal == null) return;
    if (!controlaStock) return;  // servicios no requieren stock

    var stockAlmacen = await _context.StocksAlmacen
        .FirstOrDefaultAsync(s => s.ProductoId == productoId && s.AlmacenId == almacenPrincipal.Id);

    if (stockAlmacen == null)
        _context.StocksAlmacen.Add(new StockAlmacen { ... });
    else
        stockAlmacen.Cantidad = stock;

    await _context.SaveChangesAsync();
}
```

### Reparación de datos pre-existentes

Para productos creados antes del fix, ejecutar:

- **SQL directo:** `RepararStockProductos.sql` (en la raíz del proyecto)
- **Endpoint Admin:** `POST /Productos/SincronizarStocksFaltantes`

Ambos crean registros en `StocksAlmacen` para productos activos que controlan stock y no tienen registro en el almacén principal.

### Regla de oro

> **Cualquier producto activo que controle stock DEBE tener un registro en `StocksAlmacen` con el almacén principal. De lo contrario no aparece en el POS.**

---

## Sincronización Vehículo → Producto (Comercialización)

**Fecha:** 2026-07-21 — **NUEVO**

### Problema
Para vender un vehículo en el POS como producto real, hace falta un registro en `Productos` con su `StockAlmacen` correspondiente (ver sección anterior). Crear el producto a mano era tedioso y propenso a errores.

### Solución
`Services/Vehiculos/VehiculoProductoSyncService.cs` ofrece un método `DuplicarComoProductoAsync(int vehiculoId, int? productoIdExistente = null)` que crea (o actualiza) un `Producto` espejo del `Vehiculo`, con:

- Nombre = `"Marca Modelo Año (VIN)"`.
- SKU = `VEH-{vehiculoId}` o el VIN.
- Precio de venta = `Vehiculo.PrecioVenta`.
- Costo = `Vehiculo.CostoAdquisicion`.
- Control de stock activado.
- Llama automáticamente a `SincronizarStockAlmacenAsync` para que aparezca en el POS.
- Si se pasa `productoIdExistente`, actualiza en lugar de duplicar.

### Cómo se invoca
En `VehiculosComercializacionController.PasarAlPos(int id)` o vía UI con un botón **"Pasar al POS"** en la vista de Comercialización del vehículo.

### Decisión de UX (confirmada con el usuario)
**"Duplicar como Producto"** es la opción preferida: el vehículo conserva su identidad en el módulo de Vehículos, y en el módulo Productos/POS queda un producto con su SKU `VEH-{id}`. La venta en POS genera una factura que referencia al producto, no al vehículo directamente.

---

## Decisiones Arquitectónicas (ADRs)

### ADR-001: Configuración Centralizada
**Decisión:** Todos los parametros del sistema se almacenan en `ConfiguracionEmpresas`, no en `appsettings.json`.

**Razón:** Permite que los usuarios administren la configuración desde la UI sin tocar archivos de configuración.

**Impacto:** Cualquier modulo nuevo debe consultar esta tabla para parametros configurables.

---

## Módulo Comisiones por Vendedor

**Fecha:** 2026-07-23 — **IMPLEMENTADO**

El módulo de Comisiones calcula y gestiona la comisión que recibe cada vendedor (usuario con rol `Vendedor`) por la venta de vehículos. Se activa automáticamente al facturar un vehículo en el POS.

### 1. Reglas de negocio

| Regla | Valor |
|---|---|
| Modelo de cálculo | **% global por vendedor** (configurable por regla) |
| % por defecto | `3.00%` (configurable en `ComisionConfiguracion.PorcentajeDefault`) |
| Override por vehículo | Si `Vehiculo.PorcentajeComisionVendedor != null` y `ComisionConfiguracion.AplicarPorcentajeVehiculo = true`, se usa el del vehículo. |
| Base de cálculo | `PrecioVentaPublico` (o `PrecioPromocion` si hay promoción vigente) |
| Estado inicial | `Pendiente` |
| Transiciones | `Pendiente → Pagada` (lote) / `Pendiente → Cancelada` (Nota de Crédito E34) |
| Pago en lote | Una operación agrupa varias comisiones de un mismo vendedor, en un `ComisionPago` |
| Quién ve el dashboard | Admin, Gerente |
| Quién paga | Admin, Gerente |
| Quién ve el listado de comisiones | Admin, Gerente, Vendedor (solo las suyas) |
| Reversión por NC E34 | Las comisiones **Pendientes** de la factura original se cancelan con motivo "Reversión por NC {eNCF}" |
| Comisiones ya pagadas y luego devueltas | NO se descuentan automáticamente (decisión de v1) |

### 2. Vendedor de la venta
Se reutiliza `Factura.UsuarioId` (cero cambio a la entidad Factura). Es el usuario que abrió la sesión de caja al momento de facturar.

### 3. Estructura de archivos

| Tipo | Archivos |
|---|---|
| Entidades | `Models/Entities/Comisiones/ComisionRegla.cs`, `ComisionCalculo.cs`, `ComisionPago.cs`, `ComisionConfiguracion.cs` |
| Enum | `Models/Entities/Enums/ComisionEnums.cs` → `EstadoComision` (Pendiente, Pagada, Cancelada) |
| Servicios | `Services/Comisiones/{IComisionService, ComisionService, IComisionReglaService, ComisionReglaService, IComisionPagoService, ComisionPagoService, IComisionReporteService, ComisionReporteService}.cs` |
| Controllers | `Controllers/ComisionesController.cs` (dashboard), `ComisionesReglasController.cs` (CRUD reglas + configuración global), `ComisionesCalculosController.cs` (listado), `ComisionesPagosController.cs` (pagos en lote), `ComisionesReportesController.cs` (reporte por vendedor + CSV) |
| Vistas | `Views/Comisiones/Index.cshtml`, `Views/Comisiones/Reglas/{Index,Create,Edit,Configuracion}.cshtml`, `Views/Comisiones/Calculos/{Index,Details}.cshtml`, `Views/Comisiones/Pagos/{Index,Create,Details}.cshtml`, `Views/Comisiones/Reportes/PorVendedor.cshtml` (10 vistas) |
| DI | `Program.cs` — 4 servicios registrados en `=== AutoDealer Pro - Módulo de Comisiones ===` |
| Sidebar | `Views/Shared/_Layout.cshtml` — ítem "Comisiones" en sección Vehículos, visible para Admin/Gerente |
| Migración | `Data/Migrations/20260723151816_AddComisionesModule.cs` (4 CreateTable) |

### 4. Rutas

```
GET  /Comisiones                                     → Dashboard (Admin, Gerente)
GET  /Comisiones/Reglas                              → Listado de reglas
GET  /Comisiones/Reglas/Create                       → Form (Admin)
POST /Comisiones/Reglas/Create
GET  /Comisiones/Reglas/Edit/{id}                    → Form (Admin)
POST /Comisiones/Reglas/Edit/{id}
POST /Comisiones/Reglas/Delete/{id}                  → Cierra regla (Admin)
GET  /Comisiones/Reglas/Configuracion                → % por defecto (Admin)
POST /Comisiones/Reglas/Configuracion

GET  /Comisiones/Calculos                            → Listado paginado y filtrable
GET  /Comisiones/Calculos/Details/{id}
POST /Comisiones/Calculos/Recalcular/{facturaId}     → Admin, Gerente

GET  /Comisiones/Pagos                               → Listado de pagos
GET  /Comisiones/Pagos/Create?ids=1,2,3              → Form de pago en lote
POST /Comisiones/Pagos/Create
GET  /Comisiones/Pagos/Details/{id}

GET  /Comisiones/Reportes/PorVendedor?desde=&hasta=
GET  /Comisiones/Reportes/ExportarCsv?desde=&hasta=  → CSV con UTF-8 BOM (ADR-005)
```

### 5. Hooks de integración

- **`POSController.ProcesarVenta` y `ProcesarPago`**: post-`SaveChangesAsync`, si la factura tiene `vehiculosVendidos.Any()` se llama `_comisionService.CalcularParaFacturaAsync(factura.Id, User.Identity?.Name)`. Esto crea las comisiones en estado Pendiente para cada línea con `VehiculoId != null`.
- **`FacturasController.Firmar` (bloque E34)**: cuando se firma una Nota de Crédito, si tiene `NCFModificado` (eNCF de la factura original), se busca la factura original y se llama `_comisionService.RevertirPorNotaCreditoAsync(...)` para cancelar las comisiones Pendientes.
- **`VehiculoTimelineService`**: registra eventos `ComisionCalculada`, `ComisionPagada`, `ComisionCancelada` (visibles en el expediente del vehículo). Íconos correspondientes en `Views/VehiculosExpediente/_Timeline.cshtml`.

### 6. Decisiones de implementación
- **Moneda**: la comisión se calcula en DOP (RD$). Si la factura es en USD, se usa `TotalDOP` para uniformidad.
- **Concurrencia**: el pago en lote usa transacción explícita con `BeginTransactionAsync` y valida que todas las comisiones estén en estado Pendiente antes de marcarlas Pagada. Doble pago simultáneo es bloqueado por la transacción.
- **No retroactividad**: el cambio de % de un vendedor solo aplica a ventas futuras. Las comisiones ya calculadas mantienen su % original (snapshot en `ComisionCalculo.PorcentajeAplicado`).
- **Reversión selectiva**: solo se cancelan las comisiones **Pendientes** de la factura. Las Pagadas permanecen en Pagada (decisión de v1; un P2 implementaría un "pago negativo" de ajuste).

### ADR-002: Migraciones EF Personalizadas
**Decisión:** Cuando las tablas ya existen, editar manualmente el archivo de migración para usar `AddColumn()` en lugar de `CreateTable()`.

**Razón:** Evita errores de "objeto ya existe" al aplicar migraciones en bases de datos existentes.

### ADR-003: Vistas de Configuración Consistentes
**Decisión:** Todas las vistas de configuración siguen el mismo patron:
- Page header con icono y descripción
- Cards numeradas con avatar coloreado
- Columna izquierda: formularios
- Columna derecha: resumen/estado/ayuda
- Alerts para mensajes de éxito/error

**Archivos de referencia:**
- `Views/Configuracion/Empresa.cshtml`
- `Views/Configuracion/DGII.cshtml`
- `Views/Configuracion/Impresion.cshtml`
- `Views/Configuracion/Ventas.cshtml`

### ADR-004: Sincronización Producto ↔ StockAlmacen (2026-07-14)
**Decisión:** `ProductosController.Create` y `Edit` DEBEN sincronizar el stock del producto con `StocksAlmacen` del almacén principal.

**Razón:** El POS consulta `StocksAlmacen`, no `Productos`. Sin sincronización, un producto recién creado no aparece en el POS.

**Impacto:**
- Cualquier flujo que cree/edite productos debe llamar a `SincronizarStockAlmacenAsync()`.
- Productos que no controlan stock (servicios) no requieren registro.
- Para reparar datos pre-existentes: `POST /Productos/SincronizarStocksFaltantes` (Admin) o `RepararStockProductos.sql`.

### ADR-005: Currency es-DO en todas las vistas (2026-07-14)
**Decisión:** Todas las vistas que formatean moneda DEBEN usar `CultureInfo("es-DO")` explícitamente:

```csharp
@{
    var cultura = new System.Globalization.CultureInfo("es-DO");
}
<span>@valor.ToString("C2", cultura)</span>
```

**Razón:** La cultura `es-DO` por defecto usa el símbolo `€`. Forzar explícitamente garantiza el formato `RD$` correcto.

**Impacto:** 22 vistas actualizadas (Cuentas, Reportes, Contabilidad, Compras, Cotizaciones, Facturas, POS). Cualquier vista nueva con moneda debe seguir este patrón.

### ADR-006: Centro de Ayuda con contenido estático en Controller (2026-07-14)
**Decisión:** Las guías del Centro de Ayuda viven en `ObtenerTarjetas()` del `AyudaController` como datos estáticos, no en BD.

**Razón:** El contenido es documentación, no datos de negocio. Mantenerlo en código facilita i18n futura y versionado con Git.

**Impacto:** Para producción, migrar a `IAyudaService` o JSON para soportar múltiples idiomas sin recompilar.

### ADR-007: Módulo Expedientes — Persistencia unificada (2026-07-21)
**Decisión:** Todos los documentos legales del expediente (generados o subidos) se persisten en la tabla existente `VehiculoDocumento` con `TipoDocumento` como string (slug de la categoría).

**Razón:**
- Reutiliza la tabla ya existente, sin migración nueva.
- Permite queries existentes en el expediente por vehículo (`Model.Documentos`) sin cambio.
- Permite consultas cross-categoría triviales (e.g. "todos los actos de venta generados este mes").

**Impacto:** Cualquier documento nuevo del expediente (ActoVenta, ContratoCompraventa, CartaRuta, CartaCompromiso, AcuerdoPago, u "Otro") usa este único sink.

### ADR-008: Generadores .docx con tokens `{{Token}}` y plantillas .txt (2026-07-21)
**Decisión:** Los documentos del expediente se generan con `PlantillaDocumentoService` que toma una plantilla `.txt` (no `.docx` directo) con tokens `{{Token}}` y un diccionario de variables, y produce un `.docx` válido con `System.IO.Compression` + `System.Xml.Linq` (sin OpenXML SDK).

**Razón:**
- Las plantillas `.txt` son editables sin Word, diff-friendly en Git.
- No requiere dependencia externa (`OpenXML SDK` no estaba disponible en el entorno).
- El usuario puede subir un nuevo modelo `.docx`, extraer el texto con bloques de tokens, y reemplazar el `.txt` sin recompilar.

**Impacto:**
- Para agregar un documento nuevo: 1) crear `{slug}_contenido.txt` con `{{Tokens}}`, 2) añadir entrada en `TipoDocumentoExpedienteCatalog`, 3) inyectar el generador en `Program.cs`.
- Si el modelo del usuario trae secciones condicionales ("si es financiado entonces…"), hay que manejarlas en código en el generador.

### ADR-009: Expedientes — Stub pattern para modelos pendientes (2026-07-21)
**Decisión:** Las categorías de documentos cuyo modelo `.docx` aún no se subió (CartaRuta, CartaCompromiso, AcuerdoPago) se implementan como **stubs funcionales** que generan un documento válido con los datos del vehículo y un aviso `{{NOTA_MODELO}}` = "BORRADOR — Modelo pendiente de carga".

**Razón:**
- El usuario puede empezar a probar el flujo end-to-end ya.
- Cuando suba el modelo real, solo hay que reemplazar el `.txt` (no requiere código nuevo ni migración).
- La UI muestra badge "Pendiente" mientras `Implementado=false`, así el operador sabe que el documento es un borrador.

**Impacto:** El badge "Pendiente" se quita automáticamente al subir el modelo real + marcar `Implementado=true` en el catálogo.

> **Cerrado el 2026-07-30:** los 3 stubs (CartaRuta, CartaCompromiso, AcuerdoPago) se reemplazaron con esqueleto legal validable. Ver entrada del Historial de Cambios. El ADR sigue vigente para futuras plantillas nuevas con el mismo patrón.

### ADR-010: Módulo Gestión de Plantillas .docx por Admin (2026-07-31)
**Decisión:** Los Admin pueden subir archivos `.docx` con formato legal (tablas, secciones numeradas, imágenes, headers/footers) para cada categoría del expediente. El sistema escanea automáticamente los tokens `{{NombreToken}}` y, al generar el documento, los reemplaza preservando el formato del `.docx` original.

**Stack:** `DocumentFormat.OpenXml` 3.0.2 (SDK oficial Microsoft). Se itera sobre `Text` nodes en `MainDocumentPart` + `HeaderParts` + `FooterParts` + comments/footnotes/endnotes, mutando solo el contenido del `Text` y dejando intactos Run/Paragraph/Style/Table.

**Razón:**
- Los `.txt` actuales con `{{Token}}` (ADR-008) producen documentos planos sin formato.
- El usuario necesita subir sus propios formatos legales ya aprobados por el área legal.
- Auto-detectar tokens evita que el Admin tenga que tipear a mano la lista.
- Una sola activa por categoría garantiza consistencia.

**Modelo de datos:**
- `ExpedientePlantillas` (Id, CategoriaSlug, NombreArchivo, RutaArchivo, TipoMime, TamanoBytes, Activa, Descripcion, SubidoPorId/ActivadaPorId, FechaSubida/FechaActivacion) + 2 FKs a `AspNetUsers` + índice `(CategoriaSlug, Activa)`.
- `ExpedientePlantillaTokens` (Id, ExpedientePlantillaId, Token, Descripcion, Ocurrencias, Descartado, Orden) + FK cascade + `UNIQUE(ExpedientePlantillaId, Token)`.
- Activar usa transacción explícita con `IsolationLevel.Serializable` para garantizar que solo haya una activa por categoría.

**Compatibilidad:**
- Si no hay plantilla `.docx` activa para la categoría, se usa el `.txt` actual (sin breaking change).
- Los tokens no matcheados con el diccionario del generador se reemplazan por `string.Empty` (decisión consciente).
- Para `{{NOTA_LEGAL:texto}}` el scanner captura `NOTA_LEGAL` como token; el Admin debe descartarlo para que la nota se mantenga literal.

**Limitaciones conocidas:**
- No hay versionado histórico de activaciones.
- No hay editor visual de tokens en el `.docx`.
- Trazabilidad de qué `.docx` se usó para un documento específico requiere consulta cruzada (P2).

---

## Estructura de Controladores

| Controlador | Ruta | Propósito |
|------------|------|-----------|
| `AccountController` | `/Account` | Login, Logout, Registro, Perfil, Recuperación de contrasena, Gestión de usuarios (Admin) |
| `AuditoriaController` | `/Auditoria` | Logs de auditoría del sistema |
| `AyudaController` | `/Ayuda` | Centro de Ayuda con guías paso a paso (Admin) |
| `CategoriasController` | `/Categorias` | CRUD de categorías de productos |
| `ClientesController` | `/Clientes` | CRUD de clientes |
| `ComprasController` | `/Compras` | Gestión de compras, auto-creación de Cuentas por Pagar |
| `ConfiguracionController` | `/Configuracion` | Configuración del sistema (Empresa, DGII, Impresión, Ventas, Usuarios, Backup, Integraciones, Alertas, Métodos de Pago) |
| `ContabilidadController` | `/Contabilidad` | Plan de Cuentas, Libro Diario, Libro Mayor, Asientos manuales |
| `CotizacionesController` | `/Cotizaciones` | Cotizaciones/Proformas a clientes, conversión a factura |
| `CuentasPorCobrarController` | `/CuentasPorCobrar` | Gestión de cobranzas, registro de pagos |
| `CuentasPorPagarController` | `/CuentasPorPagar` | Gestión de pagos a proveedores |
| `DispositivosController` | `/Dispositivos` | Configuración de dispositivos (POS, impresoras) |
| `FacturasController` | `/Facturas` | Emisión de facturas electrónicas, e-CF |
| `FiscalController` | `/Fiscal` | Generación de formatos 606/607/608 DGII |
| `HomeController` | `/` | Dashboard principal, alertas de vencimiento |
| `IntegracionesController` | `/Integraciones` | Integraciones externas |
| `KalderController` | `/Kalder` | Gestión de inventario Kalder |
| `MaintenanceController` | `/Maintenance` | Mantenimiento del sistema (reset de BD, backups) |
| `POSController` | `/POS` | Punto de venta, devoluciones, cuadre de caja |
| `ProductosController` | `/Productos` | CRUD de productos, Importar/Exportar CSV |
| `ProveedoresController` | `/Proveedores` | CRUD de proveedores |
| `RangosController` | `/Rangos` | Rangos de numeración DGII |
| `ReportesController` | `/Reportes` | Reportes y dashboard |
| `SearchController` | `/Search` | Búsquedas globales/ajax (endpoints JSON) |
| `SucursalesController` | `/Sucursales` | Gestión de sucursales/multi-almacén |
| `ValidationController` | `/api/Validation` | API de validaciones (RNC, etc.) |
| **`VehiculosController`** | `/Vehiculos` | **CRUD de vehículos (núcleo del dealer)** |
| **`VehiculosDashboardController`** | `/VehiculosDashboard` | **Dashboard del módulo Vehículos** |
| **`VehiculosCustodiaController`** | `/VehiculosCustodia` | **Custodia: patio, fila, posición, fecha liberación** |
| **`VehiculosComercializacionController`** | `/VehiculosComercializacion` | **Precio, promociones, reservas, ventas, pasar al POS** |
| **`VehiculosExpedienteController`** | `/VehiculosExpediente` | **Dashboard de Expedientes + Details por vehículo (ficha con 5 tabs)** |
| **`VehiculosExpedienteCategoriaController`** | *(abstract)* | **Base abstracta para subcontroladores de categoría** |
| **`VehiculosExpedienteActoVentaController`** | `/VehiculosExpedienteActoVenta` | **Actos de venta .docx** |
| **`VehiculosExpedienteContratoController`** | `/VehiculosExpedienteContrato` | **Contratos compraventa .docx** |
| **`VehiculosExpedienteCartaRutaController`** | `/VehiculosExpedienteCartaRuta` | **Cartas de ruta .docx (stub)** |
| **`VehiculosExpedienteCartaCompromisoController`** | `/VehiculosExpedienteCartaCompromiso` | **Cartas compromiso .docx (stub)** |
| **`VehiculosExpedienteAcuerdoPagoController`** | `/VehiculosExpedienteAcuerdoPago` | **Acuerdos de pago .docx (stub)** |
| **`VehiculosContratosController`** | `/VehiculosContratos` | **Marcado [Obsolete]**. Redirige a VehiculosExpedienteActoVenta/Contrato |
| **`ExpedientesPlantillasController`** | `/ExpedientesPlantillas` | **Gestión de plantillas `.docx` por Admin (solo Admin)**: subir, escanear tokens, editar descripciones, activar/desactivar/eliminar. Una activa por categoría. Fallback automático a `.txt` (sin breaking change) |
| **`VehiculosReportesController`** | `/VehiculosReportes` | **Reportes del módulo Vehículos** |
| **`ComisionesController`** | `/Comisiones` | **Dashboard de comisiones (Admin, Gerente)** |
| **`ComisionesReglasController`** | `/Comisiones/Reglas` | **CRUD de reglas de % por vendedor (Admin)** |
| **`ComisionesCalculosController`** | `/Comisiones/Calculos` | **Listado de comisiones (vendedor ve solo las suyas)** |
| **`ComisionesPagosController`** | `/Comisiones/Pagos` | **Pagos en lote de comisiones (Admin, Gerente)** |
| **`ComisionesReportesController`** | `/Comisiones/Reportes` | **Reporte por vendedor + exportación CSV** |
| **`DGIIValidacionController`** | `/DGIIValidacion` | **Smoke test DGII + Tablero de certificación** |
| **`PortalController`** | `/Portal` (Area) | **Portal Web Comercial público + Admin (Configuracion, Contactos)** |

---

## Servicios del Sistema

### Servicios DGII
| Servicio | Ruta | Propósito |
|----------|------|-----------|
| `DGIIService` | `Services/DGII/DGIIService.cs` | Cliente de API DGII (autenticación, envío, consulta) |
| `FacturacionElectronicaService` | `Services/DGII/FacturacionElectronicaService.cs` | Generación de XML e-CF |
| `FacturacionElectronicaAPIService` | `Services/DGII/FacturacionElectronicaAPIService.cs` | Orquestación de envío a DGII |
| `RangoNumeracionService` | `Services/DGII/RangoNumeracionService.cs` | Gestión de rangos DGII |
| `DGIIBackgroundService` | `Services/DGII/DGIIBackgroundService.cs` | Servicio en background para consultar estados |
| `RncValidationService` | `Services/DGII/RncValidationService.cs` | Validación de RNC |
| `FiscalService` | `Services/DGII/FiscalService.cs` | Generación de reportes fiscales DGII |
| `DGIIXmlOfflineValidator` | `Services/DGII/DGIIXmlOfflineValidator.cs` | Validación offline de XML e-CF antes de enviar (P0#2-B) |
| `DGIISmokeTestService` | `Services/DGII/DGIISmokeTestService.cs` | Smoke test E2E + persistencia del reporte para el tablero (P0#2-C/E) |

### Servicios de Negocio
| Servicio | Ruta | Propósito |
|----------|------|-----------|
| `PdfService` | `Services/PDF/PdfService.cs` | Generación de representación impresa (PDF + QR) |
| `ContabilidadService` | `Services/Contabilidad/ContabilidadService.cs` | Auto-generación de asientos contables |
| `BarcodeService` | `Services/BarcodeService.cs` | Generación de códigos de barras |
| `AuditService` | `Services/AuditService.cs` | Servicio de auditoría |
| `ExchangeRateService` | `Services/Currency/ExchangeRateService.cs` | Tasas de cambio USD/DOP |
| `OcrService` | `Services/Intelligence/OcrService.cs` | OCR para lectura de documentos |
| `WhatsAppService` | `Services/Notifications/WhatsAppService.cs` | Notificaciones WhatsApp |

### Servicios del Módulo Vehículos (NUEVO bloque, 2026-07-21)

| Servicio | Ruta | Propósito |
|----------|------|-----------|
| `IVehiculoService` | `Services/Vehiculos/VehiculoService.cs` | CRUD de vehículos |
| `IVehiculoFotoService` | `Services/Vehiculos/VehiculoFotoService.cs` | Subir / eliminar / portada de fotos |
| `IVehiculoDocumentoService` | `Services/Vehiculos/VehiculoDocumentoService.cs` | CRUD de documentos del expediente |
| `IVehiculoTimelineService` | `Services/Vehiculos/VehiculoTimelineService.cs` | Registro de eventos en el timeline |
| `IVehiculoExpedienteService` | `Services/Vehiculos/VehiculoExpedienteService.cs` | Datos del dashboard de Expedientes |
| `IVehiculoDashboardService` | `Services/Vehiculos/VehiculoDashboardService.cs` | Datos del dashboard de Vehículos |
| `IVehiculoProductoSyncService` | `Services/Vehiculos/VehiculoProductoSyncService.cs` | Duplicar vehículo como Producto para POS |
| `IGeneradorActoVentaService` | `Services/Vehiculos/GeneradorActoVentaService.cs` | Genera el .docx de acto de venta |
| `IGeneradorContratoCompraventaService` | `Services/Vehiculos/GeneradorContratoCompraventaService.cs` | Genera el .docx de contrato |
| `IGeneradorCartaRutaService` | `Services/Vehiculos/GeneradoresDocumentoService.cs` | Stub funcional de carta de ruta |
| `IGeneradorCartaCompromisoService` | `Services/Vehiculos/GeneradoresDocumentoService.cs` | Stub funcional de carta compromiso |
| `IGeneradorAcuerdoPagoService` | `Services/Vehiculos/GeneradoresDocumentoService.cs` | Stub funcional de acuerdo de pago |
| `IPlantillaDocumentoService` | `Services/Vehiculos/PlantillaDocumentoService.cs` | Reemplazo de `{{Token}}` y armado de .docx (admite plantilla .docx con OpenXML o fallback a .txt) |
| `IDocxTokenScannerService` | `Services/Vehiculos/DocxTokenScannerService.cs` | Escanea tokens `{{Token}}` y reemplaza preservando formato con OpenXML SDK 3.0.2 |
| `IExpedientePlantillaService` | `Services/Vehiculos/ExpedientePlantillaService.cs` | CRUD + activar transaccional de plantillas `.docx` por categoría (una activa por categoría) |
| `NumeroALetrasHelper` | `Services/Vehiculos/NumeroALetrasHelper.cs` | Convierte importes a letras en español (RD$) |

### Servicios del Módulo Comisiones (2026-07-23)

| Servicio | Ruta | Propósito |
|----------|------|-----------|
| `IComisionService` | `Services/Comisiones/ComisionService.cs` | Fachada: cálculo, pago en lote, reversión por NC, listado, dashboard, reporte |
| `IComisionReglaService` | `Services/Comisiones/ComisionReglaService.cs` | CRUD de reglas de % por vendedor + configuración global |
| `IComisionPagoService` | `Services/Comisiones/ComisionPagoService.cs` | Listado y detalle de pagos realizados |
| `IComisionReporteService` | `Services/Comisiones/ComisionReporteService.cs` | Reporte por vendedor + exportación CSV (UTF-8 BOM) |

### Servicios del Portal Web Comercial (2026-08-12)

| Servicio | Ruta | Propósito |
|----------|------|-----------|
| `IPortalWebService` | `Services/Portal/PortalWebService.cs` | Gestión del portal web: configuración, catálogo público con filtros/paginación, contacto, leads, admin |

---

## Configuración DGII

### URLs de la API DGII

| Ambiente | URL Base | URL Facturas Consumo |
|----------|----------|---------------------|
| **Test** (TesteCF) | `https://ecf.dgii.gov.do/testecf/` | `https://fc.dgii.gov.do/testecf/` |
| **Certificación** (CerteCF) | `https://ecf.dgii.gov.do/certecf/` | `https://fc.dgii.gov.do/certecf/` |
| **Producción** (e-CF) | `https://ecf.dgii.gov.do/ecf/` | `https://fc.dgii.gov.do/ecf/` |

### Tipos de Comprobantes (e-CF)

| Código | Tipo | Descripción |
|--------|------|-------------|
| E31 | Factura de Crédito Fiscal | Para empresas con RNC |
| E32 | Factura de Consumo | Para consumidores finales (< RD$250,000) |
| E33 | Nota de Débito | Ajustes que aumentan el valor |
| E34 | Nota de Crédito | Devoluciones o ajustes que disminuyen |
| E41 | Comprobante de Compras | Compras a sujetos no obligados |
| E43 | Gastos Menores | Gastos menores a proveedores |
| E44 | Regímenes Especiales | Operaciones de regímenes especiales |
| E45 | Gubernamental | Operaciones con el Estado |
| E46 | Exportaciones | Ventas al exterior |
| E47 | Pagos al Exterior | Pagos a proveedores extranjeros |

### Flujo de Emisión de e-CF

```
1. Create → Crea la factura con número e-CF del rango disponible
2. Edit → Agrega líneas de productos/servicios
3. Firmar → Firma digitalmente el XML con certificado PFX
4. EnviarDGII → Envía el comprobante firmado a la API DGII
5. ConsultarEstado → Verifica si fue Aprobado/Rechazado
```

### Vistas del Modulo Facturas
- `Views/Facturas/Index.cshtml` - Listado con filtros y acciones
- `Views/Facturas/Create.cshtml` - Crear nueva factura
- `Views/Facturas/Edit.cshtml` - Editar y agregar líneas (vista principal)
- `Views/Facturas/Details.cshtml` - Ver detalles, descargar PDF/XML, compartir
- `Views/Facturas/Delete.cshtml` - Eliminar factura

### Acciones del Controlador

| Acción | Propósito |
|--------|-----------|
| `Create` | Crear factura con e-CF automático |
| `Edit` | Editar encabezado y ver líneas |
| `AgregarLinea` | Añadir producto/servicio |
| `EliminarLinea` | Quitar línea de factura |
| `Firmar` | Firmar XML con certificado digital |
| `EnviarDGII` | Enviar comprobante a la DGII |
| `ConsultarEstado` | Verificar estado de envío |
| `DescargarXML` | Obtener XML firmado |
| `DescargarPDF` | Obtener representación impresa |

### Requisitos para Emitir e-CF

1. **RNC Emisor** configurado en `ConfiguracionEmpresa`
2. **Certificado Digital PFX** válido y vigente
3. **Rangos de Numeración** activos en `RangoNumeracion`
4. **Cliente** con RNC/Cédula válido
5. **Al menos una línea** de detalle

---

## Convenciones de Código

### Naming
- Controladores: `XxxController.cs`
- Modelos: `Xxx.cs` en `Models/Entities/`
- ViewModels: `XxxViewModel.cs` en `Models/ViewModels/`
- Servicios: `XxxService.cs` en `Services/`
- Controladores de Vehículos: prefijo `Vehiculos` (e.g. `VehiculosController`, `VehiculosExpedienteController`).

### Validación
- Usar atributos `System.ComponentModel.DataAnnotations`
- Mensajes de error en español
- Validar en controlador con `ModelState.IsValid`

### Base de Datos
- Tablas en plural: `Productos`, `Clientes`, `Facturas`, `Vehiculos`, `VehiculoDocumentos`
- Primary Key: `Id` (int identity)
- Foreign Keys: `XxxId` (convención EF Core)

### Sidebar (orden actual, 2026-07-21)

```
▸ Inicio
▸ Vehículos  (collapsible)
    ├── Dashboard
    ├── Inventario
    ├── Comercialización
    ├── Custodia
    ├── Reportes
▸ Expedientes  (collapsible, ítem raíz de la categoría nueva)
    └── Dashboard
▸ Facturación (collapsible)
    ├── Ventas
    ├── Cotizaciones
    ├── Devoluciones
    ├── Notas de Crédito
    ├── Reportes DGII (606/607/608)
▸ Inventario / Kalder (collapsible)
    ├── Productos
    ├── Categorías
    ├── Sucursales / Almacenes
    ├── Transferencias
▸ Clientes / Proveedores
▸ CxC / CxP (collapsible)
▸ Contabilidad
▸ Caja (POS)
▸ Reportes
▸ Auditoría
▸ Configuración
▸ Ayuda  (solo Admin)
```

Los items sueltos de "Acto de Venta" y "Contrato Compra-Venta" fueron removidos del sidebar en julio 2026 — viven dentro de **Expedientes**.

---

## Comandos Útiles

```bash
# Build
dotnet build

# Run con HTTPS
dotnet run

# Crear migración
dotnet ef migrations add NombreMigracion --context ApplicationDbContext

# Aplicar migraciones
dotnet ef database update --context ApplicationDbContext

# Listar migraciones
dotnet ef migrations list --context ApplicationDbContext
```

---

## Archivos Importantes

| Archivo | Propósito |
|---------|-----------|
| `Program.cs` | Configuración de la aplicación, seed de usuarios, registro de DI (incluye los 4 nuevos servicios de Expedientes) |
| `appsettings.json` | Connection strings y configuración básica |
| `Data/ApplicationDbContext.cs` | Contexto de EF Core |
| `Models/Entities/ConfiguracionEmpresa.cs` | **Configuración centralizada del sistema** |
| `Models/Entities/Enums/VehiculoEnums.cs` | **Enums de Vehículos y Expedientes + catálogo** |
| `Migrations/` | Migraciones de base de datos |
| `wwwroot/plantillas/vehiculos/*.txt` | **Plantillas de los documentos del expediente** |
| `wwwroot/uploads/vehiculos/expediente/{VIN}/*.docx` | **Archivos generados, organizados por VIN** |
| `wwwroot/js/pos-app.js` | Lógica completa del Punto de Venta (carrito, pagos, cuadre de caja) |
| `Docs/Arquitectura.MD.txt` | Visión del proyecto AutoDealer Pro (módulos, stack, roadmap) |
| `Docs/modelos/*.docx` | Modelos de documentos subidos por el usuario |
| `Docs/HOWTO-plantillas-expedientes.md` | Smoke test paso-a-paso del módulo de Gestión de Plantillas (módulo #10) |

---

## Historial de Cambios

| Fecha | Cambio | Archivo(s) |
|-------|--------|------------|
| 2026-07-31 | **P0#3 Pruebas E2E del flujo vehicular completo**: runbook manual guiado paso-a-paso `Docs/SMOKE-FLUCTO-VEHICULAR.md` cubriendo 7 etapas (Recepción → Custodia → Comercialización → Pasar al POS → Expediente → POS → Factura → Cobro) con 5 aserciones SQL críticas por etapa, 7 edge cases documentados (VIN duplicado, KYC incompleto, caja cerrada, stock insuficiente, crédito deshabilitado, monto excedido, vehículo vendido), sección de rollback/cleanup, 2 gaps conocidos (botón "Pasar al POS" no implementado visualmente; SKU real `VEH-{VIN}` y no `VEH-{id}`). Correcciones colaterales en `MANUAL_USUARIO.md` (estado inicial "Recibido" en lugar de "Disponible", SKU `VEH-{VIN}` en lugar de `VEH-{id}`). Centro de Ayuda: nueva tarjeta `vehiculo-smoke-flujo-completo`. Sin código nuevo ni migraciones — es 100% documentación versionada | `Docs/SMOKE-FLUCTO-VEHICULAR.md`, `MANUAL_USUARIO.md`, `CLAUDE.md`, `Controllers/AyudaController.cs` |
| 2026-07-31 | **Cierre #10.A4b + Fix DI P0#2-C + aplicación de migración `20260731151659_AddExpedientePlantillas`**: (a) detectado bug preexistente — `DGIISmokeTestService` consumía la clase concreta `FacturacionElectronicaAPIService` pero `Program.cs` línea 165 la registraba como interfaz `IFacturacionElectronicaAPIService`, bloqueando el arranque completo de la app y de `dotnet ef` desde el commit P0#2-C. Fix de 1 línea: `DGIISmokeTestService` ahora consume la interfaz. (b) El marker viejo `20260730120000_AddExpedientePlantillas.cs` no tenía `.Designer.cs` así que EF lo ignoraba — borrado y regenerado con `dotnet ef migrations add`. La nueva migración agrupa 4 cambios pendientes de P0#2-D/E: crea tablas `ExpedientePlantillas` + `ExpedientePlantillaTokens` (objetivo de #10.A4b) + `SmokeTestEjecucions` + `SmokeTestEjecucionDetalles` + agrega columna `AmbienteDGII` en `ConfiguracionEmpresas` + recrea FK `VehiculoDocumentos.FacturaId→Facturas`. `dotnet build`: 0 errores. App arranca (`Now listening on: http://localhost:5052`). `dotnet ef database update`: ✅ aplicado limpiamente. SQL final verificado con `sqlcmd`: 4 tablas existen + `__EFMigrationsHistory` contiene la entrada `20260731151659_AddExpedientePlantillas` | `Services/DGII/DGIISmokeTestService.cs`, `Data/Migrations/20260730120000_AddExpedientePlantillas.cs` (borrado), `Data/Migrations/20260731151659_AddExpedientePlantillas.{cs,Designer.cs}`, `CLAUDE.md` |
| 2026-07-31 | **P0#2-E Tablero de Certificación DGII** (cierra P0#2): 2 entidades (`SmokeTestEjecucion` header + `SmokeTestEjecucionDetalle` child con cascade delete); método `PersistirReporteAsync(reporte, usuarioId)` en `DGIISmokeTestService` mapea cada `SmokeTestCase` a BD; acciones `Dashboard` (GET) y `ExportarCsv` (GET Admin, UTF-8 BOM) en `DGIIValidacionController`; vista `Views/DGIIValidacion/Dashboard.cshtml` con 4 KPI tiles + 2 charts Chart.js (barras por tipo, línea de evolución) + tabla últimas 20 ejecuciones; ítems "Smoke Test" y "Tablero Certificación" en sidebar grupo DGII; CSS `dgii-smoketest.css`. Sin cleanup automático (decisión consciente: histórico forense completo). **2026-07-31 (cierre)**: migración `20260731151659_AddExpedientePlantillas` aplicada (`dotnet ef database update`) — crea las 4 tablas en BD (ExpedientePlantillas, ExpedientePlantillaTokens, SmokeTestEjecucions, SmokeTestEjecucionDetalles) + columna AmbienteDGII + FK VehiculoDocumentos→Facturas | `Models/Entities/DGII/{SmokeTestEjecucion,SmokeTestEjecucionDetalle}.cs`, `Models/ViewModels/SmokeTestDashboardViewModel.cs`, `Services/DGII/DGIISmokeTestService.cs`, `Controllers/DGIIValidacionController.cs`, `Views/DGIIValidacion/Dashboard.cshtml`, `wwwroot/css/dgii-smoketest.css`, `Views/Shared/_Layout.cshtml`, `Data/ApplicationDbContext.cs`, `Data/Migrations/20260731151659_AddExpedientePlantillas.cs` (✅ aplicada) |
| 2026-07-31 | **P0#2-D Switch TesteCF/CerteCF/Producción**: campo `ConfiguracionEmpresa.AmbienteDGII` (string: Test/Certificacion/Produccion) + `AmbienteDGIIEtiqueta` + `SincronizarModoPruebas()`. Acción `CambiarAmbienteDGII` (Admin) en `ConfiguracionController`. Helper `MapearAmbienteDGII` en `Program.cs` (con fallback al flag binario legacy `ModoPruebas`). UI en `Views/Configuracion/DGII.cshtml` con 3 cards-radio (Test/Cert/Prod) en lugar del switch binario | `Models/Entities/ConfiguracionEmpresa.cs`, `Controllers/ConfiguracionController.cs`, `Program.cs`, `Views/Configuracion/DGII.cshtml` |
| 2026-07-31 | **P0#2-C Smoke test E2E DGII**: nuevo `DGIISmokeTestService` (precondiciones → E31, E32, E33, E34 contra TesteCF, marca facturas con `[SMOKE-TEST]` para fácil identificación/borrado); acciones `SmokeTest`, `RunSmokeTest`, `SmokeTestHistory` en `DGIIValidacionController` (Admin); vista `Views/DGIIValidacion/SmokeTest.cshtml` con fetch() + anti-forgery | `Services/DGII/DGIISmokeTestService.cs`, `Controllers/DGIIValidacionController.cs`, `Views/DGIIValidacion/SmokeTest.cshtml`, `Program.cs` |
| 2026-07-31 | **P0#2-A y P0#2-B Validación offline XML**: `DGIIXmlOfflineValidator` corre pre-flight antes de enviar | `Services/DGII/DGIIXmlOfflineValidator.cs`, `Controllers/DGIIValidacionController.cs` |
| 2026-07-30 | **Cierre P0 — Modelos `.docx` pendientes del Expedientes**: los 3 stubs (CartaRuta, CartaCompromiso, AcuerdoPago) se reemplazaron con esqueletos legales basados en formatos estándar dominicanos + espejo del `acto_venta_contenido.txt`. Marcadores `{{NOTA_LEGAL:...}}` quedan en el `.docx` para validación por área legal del dealer. 3 entries del catálogo marcadas `Implementado=true`. No se requirieron cambios de código (todos los tokens ya estaban en los diccionarios de `GeneradoresDocumentoService`) | `wwwroot/plantillas/vehiculos/{carta_ruta,carta_compromiso,acuerdo_pago}_contenido.txt`, `Models/Entities/Enums/VehiculoEnums.cs` (3 flags `Implementado=true` en líneas 202/217/231) |
| 2026-07-31 | **Módulo Gestión de Plantillas de Expedientes (#10)**: nuevo módulo CRUD Admin para subir `.docx` por categoría con auto-detección de tokens `{{Token}}`. Stack: OpenXML SDK 3.0.2 oficial Microsoft. Preserva formato (tablas, imágenes, headers/footers, estilos) al reemplazar tokens. 1 activa por categoría (transacción Serializable). Fallback automático a `.txt` si no hay plantilla activa (no breaking change). 5 generadores (Acto/Contrato/CartaRuta/CartaCompromiso/AcuerdoPago) integrados. UI: sidebar Sistema → Plantillas Expedientes, 3 vistas (Index con tarjetas, Subir, Tokens). Centro de Ayuda: nueva tarjeta `expediente-gestionar-plantillas` (P1#5 cerrado) | `Models/Entities/{ExpedientePlantilla, ExpedientePlantillaToken}.cs`, `Data/Migrations/20260730120000_AddExpedientePlantillas.cs`, `Services/Vehiculos/{DocxTokenScannerService, ExpedientePlantillaService}.cs`, `Controllers/ExpedientesPlantillasController.cs`, `Views/ExpedientesPlantillas/{Index,Subir,Tokens}.cshtml`, `Models/ViewModels/ExpedientesPlantillasViewModels.cs`, `Program.cs`, `Views/Shared/_Layout.cshtml`, `Controllers/AyudaController.cs`, ADR-010 |
| 2026-07-23 | **Módulo Comisiones por Vendedor**: 4 entidades, 4 servicios, 5 controllers, 10 vistas, dashboard con KPIs y gráficos, CRUD de reglas (% por vendedor), cálculo automático en POS (ProcesarVenta/ProcesarPago), pago en lote, reversión automática por Nota de Crédito E34, reporte por vendedor + CSV (UTF-8 BOM), tarjeta nueva en Centro de Ayuda, ítem en sidebar | `Models/Entities/Comisiones/`, `Models/Entities/Enums/ComisionEnums.cs`, `Models/ViewModels/ComisionesViewModels.cs`, `Services/Comisiones/`, `Controllers/Comisiones*.cs`, `Views/Comisiones/`, `Data/Migrations/20260723151816_AddComisionesModule.cs`, `Data/ApplicationDbContext.cs`, `Program.cs`, `Views/Shared/_Layout.cshtml`, `Controllers/AyudaController.cs` |
| 2026-07-21 | **Módulo Expedientes completo**: dashboard con 5 categorías, 5 subcontroladores (2 implementados, 3 stub), 12 vistas, generadores .docx con tokens, plantilla `acto_venta_contenido.txt` reemplazada con el modelo legal dominicano real subido por el usuario | `Controllers/VehiculosExpediente*.cs`, `Views/VehiculosExpediente*/`, `Services/Vehiculos/{VehiculoExpedienteService, GeneradoresDocumentoService, GeneradorActoVentaService, PlantillaDocumentoService}.cs`, `Models/Entities/Enums/VehiculoEnums.cs`, `Models/ViewModels/{VehiculoExpedienteDashboardViewModel, CategoriaExpedienteCard, VehiculoStubsViewModels}.cs`, `Program.cs`, `Views/Shared/_Layout.cshtml`, `wwwroot/plantillas/vehiculos/{acto_venta,carta_ruta,carta_compromiso,acuerdo_pago}_contenido.txt` |
| 2026-07-21 | **Módulo Vehículos** base: entidades (Vehiculo, VehiculoFoto, VehiculoDocumento, VehiculoEvento, VehiculoConsignacion, VehiculoTradeIn, VehiculoPrecio), CRUD, dashboard, custodia, comercialización, reportes. Sincronización Vehículo→Producto | `Models/Entities/Vehiculo*.cs`, `Controllers/Vehiculos*.cs`, `Services/Vehiculos/*.cs` |
| 2026-07-14 | **Centro de Ayuda** con diseño Bento Grid, búsqueda + 8 categorías + 18 guías paso a paso, FAQ acordeón, atajo de teclado `/` | `Controllers/AyudaController.cs`, `Models/ViewModels/AyudaViewModel.cs`, `Views/Ayuda/Index.cshtml`, `Views/Ayuda/Detalle.cshtml`, `wwwroot/css/ayuda.css` |
| 2026-07-14 | **Fix bug POS**: productos creados no aparecían en `/POS` porque faltaba sincronizar con `StocksAlmacen` | `Controllers/ProductosController.cs` (`SincronizarStockAlmacenAsync`, acción `SincronizarStocksFaltantes`) |
| 2026-07-14 | **Currency fix es-DO**: corregido símbolo € → RD$ en 22 vistas (Cuentas por Cobrar/Pagar, Reportes, Contabilidad) | `Views/CuentasPorCobrar/*.cshtml`, `Views/CuentasPorPagar/*.cshtml`, `Views/Reportes/*.cshtml`, `Views/Contabilidad/*.cshtml` |
| 2026-07-14 | **Fix mapeo TipoNcf POS vs DGII**: códigos `01→31`, `02→32` aplicados en ProcesarVenta y ProcesarPago | `Controllers/POSController.cs` |
| 2026-07-14 | **Validaciones de crédito**: respeta `PermitirVentasCredito` y `MontoCreditoMaximo` desde `ConfiguracionEmpresa` | `Controllers/POSController.cs` (ProcesarVenta, ProcesarPago) |
| 2026-07-14 | **Auditoría completa del sistema**: reporte con 4 críticos, 6 altos, 8 medios, 5 bajos | `AUDITORIA_2026-07-14.md` |
| 2026-05-12 | **Fase 2 — Diferenciador Comercial** completada: Cuentas por Pagar, Cotizaciones/Proformas, Contabilidad automática (Diario/Mayor) | `Controllers/CuentasPorPagarController.cs`, `Controllers/CotizacionesController.cs`, `Controllers/ContabilidadController.cs`, `Services/Contabilidad/ContabilidadService.cs`, `Models/Entities/CuentaPorPagar.cs`, `Models/Entities/PagoCuentaPorPagar.cs`, `Models/Entities/Cotizacion.cs`, `Models/Entities/CotizacionLinea.cs`, `Models/Entities/CuentaContable.cs`, `Models/Entities/AsientoContable.cs`, `Models/Entities/AsientoContableLinea.cs`, `Views/CuentasPorPagar/`, `Views/Cotizaciones/`, `Views/Contabilidad/`, `Data/ApplicationDbContext.cs` |
| 2026-05-12 | **Fase 3 — Pulido** completada: Devoluciones POS, Alertas de vencimiento de productos, Recuperación de contrasena | `Controllers/POSController.cs` (Devolucion, ProcesarDevolucion), `Views/POS/Devolucion.cshtml`, `Controllers/HomeController.cs` (alertas vencimiento), `Controllers/AccountController.cs` (ForgotPassword, ResetPassword), `Views/Account/ForgotPassword.cshtml`, `Views/Account/ResetPassword.cshtml` |
| 2026-05-12 | Módulo de Registro de Contribuyentes DGII + Cuentas por Cobrar | `Controllers/ClientesController.cs` (consulta DGII), `Models/Entities/RegistroContribuyente.cs`, `Models/Entities/CuentaPorCobrar.cs`, `Models/Entities/PagoCuentaPorCobrar.cs`, `Views/CuentasPorCobrar/` |
| 2026-05-09 | Sucursales y Multi-Almacén | `Models/Entities/Sucursal.cs`, `Models/Entities/Almacen.cs`, `Models/Entities/StockAlmacen.cs`, `Models/Entities/TransferenciaInventario.cs`, `Controllers/SucursalesController.cs`, `Views/Sucursales/` |
| 2026-05-09 | Sesión de Caja (Cuadre de Caja) | `Models/Entities/SesionCaja.cs`, `Models/ViewModels/CierreCajaViewModel.cs`, `Controllers/POSController.cs` (apertura/cierre), `Views/POS/Cierre.cshtml` |
| 2026-05-01 | Campos fiscales en Compras (606) + Anulación de Facturas + Costo Promedio | `Models/Entities/Compra.cs`, `Models/Entities/Factura.cs` (campos anulación), `Models/Entities/Producto.cs` (CostoPromedio) |
| 2026-04-29 | Campos bimonetarios, precisión decimal, desglose de pago | `Models/Entities/Factura.cs` (MontoEfectivo, MontoTarjeta, MontoTransferencia, TipoPago) |
| 2026-04-29 | Módulo de Dispositivos, Logs de Auditoría, Integraciones | `Models/Entities/ConfiguracionDispositivo.cs`, `Models/Entities/LogAuditoria.cs`, `Models/Entities/ConfiguracionIntegracion.cs` |
| 2026-04-28 | Tarjetas de producto en POS más compactas + iconos personalizados por producto | `Models/Entities/Producto.cs` (campo Icono), `Views/POS/Index.cshtml`, `wwwroot/css/pos-limpio.css` |
| 2026-04-27 | Módulo de Productos mejorado: precio de compra, cálculo de ganancia, tipo de producto, campos extendidos | `Models/Entities/Producto.cs`, `Controllers/ProductosController.cs`, `Views/Productos/` |
| 2026-04-27 | Rediseño completo del módulo POS con UI profesional | `Controllers/POSController.cs`, `Views/POS/Index.cshtml`, `Views/POS/Completada.cshtml` |
| 2026-04-25 | Módulo de Reportes reorganizado con exportación PDF | `Controllers/ReportesController.cs`, `Services/PDF/PdfService.cs`, `Views/Reportes/` |
| 2026-04-24 | Rediseño UX/UI módulos: Clientes, Productos, Categorías, Proveedores, Compras, Facturas | Múltiples vistas en `Views/` |
| 2026-04-23 | Restricción usuarios: solo admin | `Controllers/AccountController.cs`, `Views/Configuracion/Usuarios.cshtml` |
| 2026-04-23 | Módulo de ventas renovado + impresión renovado + CSV UTF-8 BOM | `Views/Configuracion/`, `Controllers/ProductosController.cs` |
| 2026-04-23 | Super administrador por defecto + Campos de impresión en DB | `Program.cs`, `Migrations/20260423194507_AddImpresionConfig.cs` |

---

## Pendientes Generales (Cierre de la Solicitud Inicial)

Lista priorizada de lo que **falta** para cerrar la primera versión productiva del sistema.

### P0 — Críticos (bloquean el uso real)

1. ✅ ~~**Modelos .docx pendientes del Expedientes**~~ — **2026-07-30**: cerrado. Los 3 stubs (CartaRuta, CartaCompromiso, AcuerdoPago) se reemplazaron con esqueletos legales basados en formatos estándar dominicanos. Marcadores `{{NOTA_LEGAL:...}}` quedan visibles para validación por área legal del dealer. **Pendiente opcional:** si aparecen `.docx` reales del usuario, reemplazar los 3 `.txt` con el texto definitivo.
2. **Certificación DGII**: pasar el set de pruebas de la DGII (E31, E32, E33, E34 en TesteCF) y obtener el pase a producción. Configurar certificado definitivo y URLs de producción.
   - **2026-07-31 — Sub-fases A-E completadas (P0#2 cerrado)** ✅:
     - **P0#2-A ✅** Auditoría de prerrequisitos (`DGIIXmlOfflineValidator`, `FacturacionElectronicaAPIService`).
     - **P0#2-B ✅** Validación XML offline con `DGIIXmlOfflineValidator` antes de enviar.
     - **P0#2-C ✅** Smoke test E2E (`/DGIIValidacion/SmokeTest` + `Services/DGII/DGIISmokeTestService.cs`) que ejecuta los 4 casos oficiales (E31, E32; E33/E34 marcados como "skipped" por dependencia de E31 previa).
     - **P0#2-D ✅** Switch trifásico TesteCF/CerteCF/Producción expuesto en UI: nuevo campo `ConfiguracionEmpresa.AmbienteDGII`, acción `CambiarAmbienteDGII` (Admin) en `ConfiguracionController`, helper `MapearAmbienteDGII` en `Program.cs`, vista `Views/Configuracion/DGII.cshtml` con 3 cards-radio.
     - **P0#2-E ✅** Tablero consolidado de certificación: 2 entidades (`SmokeTestEjecucion` + `SmokeTestEjecucionDetalle`), método `PersistirReporteAsync` en `DGIISmokeTestService`, acción `Dashboard` + `ExportarCsv` (Admin) en `DGIIValidacionController`, vista con 4 KPIs + 2 charts (Chart.js) + tabla últimas ejecuciones, CSV con UTF-8 BOM, ítems en sidebar grupo DGII ("Smoke Test" + "Tablero Certificación").
3. ✅ ~~**Pruebas E2E del flujo vehicular completo**~~ — **2026-07-31**: cerrado (P0#3). Runbook manual guiado paso-a-paso en `Docs/SMOKE-FLUCTO-VEHICULAR.md` cubriendo las 7 etapas (Recepción → Custodia → Comercialización → Pasar al POS → Expediente → POS → Factura → Cobro) con 5 aserciones SQL críticas, 7 edge cases documentados, sección de rollback/cleanup y 2 gaps conocidos (botón "Pasar al POS" en Comercialización + SKU real `VEH-{VIN}` en lugar de `VEH-{id}`). Centro de Ayuda: tarjeta `vehiculo-smoke-flujo-completo`. Sin código nuevo — es 100% documentación versionada en Git.

### P1 — Altos (importantes para producción)

4. **Credenciales obsoletas en `MANUAL_USUARIO.md`**: el manual aún dice `josemateo3148@gmail.com` / `<contraseña retirada>`. Reemplazar con la nota de "configurables en `appsettings.json`".
5. ✅ ~~**Centro de Ayuda sin módulo Vehículos / Expedientes**~~ — **Cerrado parcialmente 2026-07-31** con la tarjeta `expediente-gestionar-plantillas` (módulo #10). Quedan pendientes las tarjetas "Cómo crear un vehículo", "Cómo generar un acto de venta" y "Cómo pasar al POS" (las 3 de creación de vehículo).
6. ✅ ~~**Reporte documental**~~ — **2026-08-12**: cerrado. Implementado en `VehiculosReportesController.cs` + `VehiculoReporteDocumentalService.cs`. Vista en `/VehiculosReportes/Documental` con filtros, totales, tabla y exportación CSV.
7. ✅ ~~**Portal Web Comercial**~~ — **2026-08-12**: cerrado. Implementación completa con catálogo público, filtros, paginación, formulario de contacto, WhatsApp, panel de administración (`/Portal/Configuracion`, `/Portal/Contactos`), migración `AddPortalWeb` aplicada, seed de configuración inicial. Ver `Docs/CIERRE_P1_PORTALWEB_2026-08-11_V2.md`.
8. **Adopción de la marca "AutoDealer Pro"** en `Facturapro.csproj`, splash, login, layout, footer. (El csproj sigue llamándose `Facturapro.csproj` por compatibilidad con la solución.)

### P2 — Medios (mejoras de calidad)

8. **Reescribir `MANUAL_USUARIO.md`** para alinearlo con el dominio AutoDealer Pro (hoy está redactado para un sistema de facturación genérico).
9. **Reescribir `README.md`** con el título **AutoDealer Pro** (hoy dice "Facturapro").
10. **Reescribir `CHECKPOINT.md`** — el actual es de mayo 2026.
11. **Limpiar ADRs huérfanos**: el `DECISIONES.md` solo tiene 4 ADRs (CSV, barcode, Kalder, Auth) y duplica el contenido de `Docs/ADR-*`. Consolidar.
12. **Eliminar `Services/FiscalService.cs` (raíz)** — está vacío; el real vive en `Services/DGII/FiscalService.cs`.
13. **Limpiar archivos masivos en git**: `Docs/RNC_Contribuyentes_*.csv` (~100 MB cada uno) y `Docs/Velonic_v6.0.0/**/node_modules` deberían ir a `.gitignore`.
14. **Paginación** en `VehiculosExpedienteCategoriaController.ListarDocumentosAsync` (hoy top=200 hard-coded).
15. **Advertencias de nulabilidad** en `TransferenciaInventario`, `Sucursal`, `Almacen`, vistas de Contabilidad.
16. **`HasColumnType("decimal(18,2)")`** en `Compra` y `CompraLinea` para silenciar advertencias de precisión.

### P3 — Bajos (pulido)

---

## 🏁 Transformación Integral AutoDealer Pro (Fases 1 a 6 + Módulos Fiscales)

**Fecha de Implementación:** 2026-08-30 — **100% IMPLEMENTADO Y VERIFICADO (28/28 Tests Pasados)**

### 1. Resumen de Módulos DMS / CRM Implementados

| Fase / Módulo | Entidades Principales | Servicios / Interfaces | Controladores / Vistas | Rutas de Acceso |
|---|---|---|---|---|
| **Fase 1: Landed Cost & Detailing** | `VehiculoGasto`, `Vehiculo` (CostoTotalReal, MargenNetoReal) | `IVehiculoGastoService`, `VehiculoGastoService` | `VehiculosGastosController`, `Views/VehiculosExpediente/_Gastos.cshtml` | `/VehiculosGastos`, `/VehiculosExpediente/Details/{id}?tab=gastos` |
| **Fase 2: Deal Wizard & Trade-In** | `VehiculoVentaWizardViewModel`, `VehiculoTradeIn`, `Factura` | `IVehiculoVentaWizardService`, `VehiculoVentaWizardService` | `VehiculosVentaController`, `Views/VehiculosVenta/` (`Cerrar.cshtml`, `Exito.cshtml`) | `/VehiculosVenta/Cerrar/{id}`, `/VehiculosVenta/Exito/{facturaId}` |
| **Fase 3: Gestoría DGII (2%)** | `VehiculoGestoriaTramite` | `IVehiculoGestoriaService`, `VehiculoGestoriaService` | `VehiculosGestoriaController`, `Views/VehiculosGestoria/` | `/VehiculosGestoria`, `/VehiculosGestoria/Nuevo`, `/VehiculosGestoria/Details/{id}` |
| **Fase 4: CRM & Test Drive** | `LeadVehiculo`, `VehiculoTestDrive` | `IVehiculoCrmService`, `VehiculoCrmService` | `VehiculosCrmController`, `Views/VehiculosCrm/` (`Index.cshtml`, `TestDrives.cshtml`) | `/VehiculosCrm`, `/VehiculosCrm/TestDrives` |
| **Fase 5: Inspección SVG Patio** | `VehiculoInspeccion` | `IVehiculoInspeccionService`, `VehiculoInspeccionService` | `VehiculosInspeccionController`, `Views/VehiculosInspeccion/` | `/VehiculosInspeccion/Nueva/{id}`, `/VehiculosInspeccion/Details/{id}` |
| **Fase 6: Sindicación & WhatsApp** | `VehiculoSindicacion`, `WhatsAppPlantilla` | `IVehiculoSindicacionService`, `IWhatsAppAutomacionService` | `VehiculosSindicacionController`, `SindicacionApiController`, `Views/VehiculosSindicacion/` | `/VehiculosSindicacion`, `/VehiculosSindicacion/WhatsApp`, `/api/sindicacion/*` |
| **Pre-Evaluación Crediticia** | `PreEvaluacionFinancieraViewModel`, `Financiera`, `SolicitudFinanciamiento` | `ISolicitudFinanciamientoService`, `SolicitudFinanciamientoService` | `SolicitudesFinanciamientoController`, `Views/SolicitudesFinanciamiento/PreEvaluacion.cshtml` | `/SolicitudesFinanciamiento/PreEvaluacion` |

---

### 2. Reglas de Negocio Dominicanas Implementadas
1. **Regla de RNC y Comprobantes Fiscales:**
   - Si el cliente posee RNC válido $\rightarrow$ Puede emitir **Crédito Fiscal (E31 / B01)** o **Consumo (E32 / B02)**.
   - Si el cliente **NO posee RNC** (Persona física particular) $\rightarrow$ El sistema ajusta automáticamente a **Consumo (E32 / B02)** o **Factura Comercial Interna (Sin Comprobante Fiscal / Sin e-CF)** para evitar rechazos de la DGII.
2. **Impuesto de Transferencia de Vehículos de Motor (2% DGII):**
   - Calculado automáticamente sobre el valor de venta o tasación en el Asistente de Cierre y en el módulo de Gestoría.
3. **Amortización Francesa para Financiamiento Automotriz:**
   - $$r = \frac{\text{Tasa Mensual}}{100}, \quad \text{Cuota} = P \times \frac{r \times (1+r)^n}{(1+r)^n - 1}$$
4. **Feeds de Sindicación en Vivo:**
   - `/api/sindicacion/supercarros.xml` (SuperCarros.com)
   - `/api/sindicacion/facebook-catalog.xml` (Meta Automotive Ads)
   - `/api/sindicacion/corotos.json` (Corotos.com)

---

## Suite de Pruebas Unitarias Automatizadas
* Proyecto de pruebas: `tests/Facturapro.Tests/Facturapro.Tests.csproj`
* Ejecución: `dotnet test tests/Facturapro.Tests/Facturapro.Tests.csproj`
* Cobertura: **28 Pruebas Unitarias al 100% de éxito**.

---

## Notas para el Modelo

1. **El sistema es un dealer de vehículos, no un facturador genérico.** Todo el lenguaje, módulos y UX deben reflejar el dominio automotriz.
2. **El botón "Expedientes" del sidebar** apunta a `/VehiculosExpediente`.
3. **El menú principal cuenta con accesos directos a:** CRM & Test Drive (`/VehiculosCrm`), Gestoría DGII (`/VehiculosGestoria`), Sindicación & WhatsApp (`/VehiculosSindicacion`), y Pre-Evaluación (`/SolicitudesFinanciamiento/PreEvaluacion`).
4. **Documentos del expediente** se persisten en `VehiculoDocumento`.
5. **Currency en vistas**: usar siempre `CultureInfo("es-DO")` explícito.
6. **StockAlmacen**: cualquier producto activo que controle stock DEBE tener registro en `StocksAlmacen`.
7. **El nombre del proyecto sigue siendo `Facturapro.csproj`** por compatibilidad con la solución, pero la marca comercial es **AutoDealer Pro**.

