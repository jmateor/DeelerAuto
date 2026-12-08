# HOWTO — Smoke Test E2E del Flujo Vehicular Completo

> **Tarea:** #43 — `[P0#3]` Pruebas E2E del flujo vehicular
> **Fecha:** 2026-07-31
> **Stack:** ASP.NET Core 8 + EF Core 8 + SQL Server LocalDB + Velonic v6

Esta guía valida el flujo completo de un vehículo en AutoDealer Pro, de Recepción hasta Cobro. Está pensada para que cualquier operador o desarrollador pueda ejecutarla en su ambiente local antes de un release, después de un cambio grande, o cuando se sospecha de un side-effect roto.

**Tiempo estimado:** ≤ 30 minutos para flujo completo.
**Tipo:** Manual (no automatizado). El proyecto no tiene proyecto de tests xUnit/Moq/InMemory para el flujo vehicular.

---

## 0. Pre-requisitos

| Requisito | Cómo verificarlo |
|-----------|------------------|
| **.NET 8 SDK** instalado | `dotnet --version` debe devolver `8.x.x` |
| **SQL Server LocalDB** (o la instancia que uses) | El proyecto usa `Server=(localdb)\MSSQLLocalDB;Database=FacturaproDBdealer` por defecto (ver `appsettings.json → ConnectionStrings:DefaultConnection`) |
| **Migraciones aplicadas** | `dotnet ef database update --context ApplicationDbContext` debe estar al día |
| **Catálogos seed cargados** | `F:\proyecto\ModificadoFacturaPro\AutoDealer Pro\seed_vehiculos_inicial.sql` ejecutado al menos una vez |
| **Ambiente DGII en Test** | `ConfiguracionEmpresa.AmbienteDGII = "Test"` (visible en `/Configuracion/DGII`) |
| **Sucursal y Almacén principal** | Auto-creados al primer arranque si no existen. Verificar en `/Sucursales` |
| **Usuario Admin o Gerente** | Login con permisos de vehículos. El seed crea `admin@facturapro.com` / `Admin123!` por defecto |
| **Sesión de caja abierta** | `POST /POS/AbrirCaja` con `montoInicial` antes de empezar |
| **Cliente de prueba con KYC completo** | Cédula anverso+reverso + Licencia anverso+reverso (o RNC empresa). Ver `IClienteKycValidator` en `Services/Vehiculos/` |
| **Word / LibreOffice / Google Docs** | Para abrir y verificar los `.docx` generados en la Etapa E |

---

## 1. Precondiciones del setup

Antes de empezar el flujo, validá que el ambiente está listo. Cada item tiene un query SQL o URL que lo verifica.

### 1.1. Ambiente DGII en Test

```sql
SELECT TOP 1 AmbienteDGII, ModoPruebas FROM ConfiguracionEmpresas;
```
**Esperado:** `AmbienteDGII = 'Test'` y `ModoPruebas = 1`.

Si está en Producción, ir a `/Configuracion/DGII` → seleccionar la tarjeta-radio "Pruebas (TesteCF)" → guardar.

### 1.2. Catálogos seed cargados

```sql
SELECT COUNT(*) AS Marcas FROM Marcas;
SELECT COUNT(*) AS Modelos FROM Modelos;
SELECT COUNT(*) AS Colores FROM Colores;
```
**Esperado:** `Marcas >= 15`, `Modelos >= 30`, `Colores >= 10`.

Si están vacíos, ejecutar `seed_vehiculos_inicial.sql` desde SSMS contra la BD.

### 1.3. Sucursal y Almacén principal

```sql
SELECT s.Id, s.Nombre, s.Activa FROM Sucursales s WHERE s.Activa = 1;
SELECT a.Id, a.Nombre, a.EsPrincipalAlmacen, a.Activo
FROM Almacenes a WHERE a.EsPrincipalAlmacen = 1 AND a.Activo = 1;
```
**Esperado:** 1+ Sucursal activa y 1 Almacén principal activo.

Si no existen, crearlos en `/Sucursales/Create` (marcar `EsPrincipalAlmacen = true`).

### 1.4. Sesión de caja abierta

`GET /POS` → si redirige a `/POS/Cierre` con mensaje "Debe abrir caja primero", entonces **abrir caja primero**:
1. Click en "Abrir Caja".
2. Ingresar `MontoInicial` (cualquier valor positivo, p.ej. `RD$ 5,000`).
3. Confirmar.

### 1.5. Cliente de prueba con KYC

Crear cliente nuevo en `/Clientes/Create` con datos válidos:
- **Persona física** (para venta E32 - Consumo): RNC/Cédula de 11 dígitos, Cédula anverso+reverso cargada, Licencia anverso+reverso cargada.
- **Empresa** (para venta E31 - Crédito Fiscal): RNC de 9 u 11 dígitos, RNC empresa cargado.

```sql
SELECT c.Id, c.Nombre, c.RNC, c.Activo,
       (SELECT COUNT(*) FROM ClienteDocumentos cd WHERE cd.ClienteId = c.Id) AS DocsCargados
FROM Clientes c WHERE c.Activo = 1 ORDER BY c.Id DESC;
```
**Esperado:** Al menos 1 cliente activo con `DocsCargados >= 2` (Cédula anverso+reverso como mínimo).

---

## 2. Flujo principal — 7 etapas (A-G)

Las etapas siguen el orden natural del dealer: Recepción → Custodia → Comercialización → Pasar al POS → Expediente → Venta → Cobro.

Para cada etapa: **(URL)** → **(acción esperada)** → **(verificación)** → **(asserción crítica)**.

---

### Etapa A — Recepción del Vehículo

**URL:** `GET /Vehiculos/Recibir` → completar formulario → `POST /Vehiculos/Recibir`

**Acción esperada:**
1. Form con campos: VIN (17 chars), Marca, Modelo, Año (1900-2100), Color, Sucursal, Almacén, Condición (default "Usado"), Origen (default "Consignación"), Placa (opcional).
2. Completar con VIN único (sugerido: usar timestamp + random, ej. `SMOKE2026ABC12345`).

**Verificación visual:** Redirige a `/Vehiculos/Details/{id}` mostrando datos del vehículo recién creado. Estado inicial: **"Recibido"**.

**Asserción crítica (BD):**

```sql
SELECT v.Id, v.VIN, v.Estado, v.MarcaId, v.ModeloId, v.SucursalId, v.AlmacenId,
       v.Condicion, v.Origen, v.FechaIngreso
FROM Vehiculos v WHERE v.VIN = '<VIN_DE_PRUEBA>';
```
**Esperado:** 1 fila, `Estado='Recibido'`, `FechaIngreso IS NOT NULL`.

**Asserción crítica (producto espejo creado automáticamente):**

```sql
SELECT p.Id, p.Codigo, p.Nombre, p.Activo, p.TipoProducto, p.ControlaStock,
       sa.Cantidad AS Stock
FROM Productos p
LEFT JOIN StocksAlmacen sa ON sa.ProductoId = p.Id
WHERE p.Codigo = 'VEH-<VIN_DE_PRUEBA>';
```
**Esperado:** 1 fila, `Codigo = 'VEH-{VIN}'`, `Activo=1` (porque el estado `Recibido` deja el producto activo según `VehiculoProductoSyncService`), `Stock=1`, `TipoProducto=4` (Artículo único).

> **Nota:** `VehiculoController.Recibir` invoca `_syncService.SincronizarProductoEspejoAsync(id)` en el mismo POST, así que el producto espejo aparece antes de retornar al cliente.

---

### Etapa B — Custodia (Cambio de estado)

**URL:** `GET /VehiculosCustodia/CambiarEstado/{id}` → seleccionar `nuevoEstado="EnCustodia"` → `POST /VehiculosCustodia/CambiarEstado/{id}`

**Acción esperada:**
1. Desde el menú lateral **Vehículos → Custodia**, filtrar por VIN o buscar el vehículo recién creado.
2. Click en "Cambiar Estado", seleccionar `EnCustodia`, opcionalmente notas.
3. Confirmar.

**Verificación visual:** Vehículo cambia de "Recibido" a "EnCustodia" en la lista de Custodia. Aparece evento en el timeline del expediente.

**Asserción crítica (BD):**

```sql
SELECT v.Estado FROM Vehiculos v WHERE v.Id = <vehiculoId>;
SELECT TOP 1 ve.TipoEvento, ve.EstadoAnterior, ve.EstadoNuevo, ve.Fecha
FROM VehiculoEventos ve WHERE ve.VehiculoId = <vehiculoId>
ORDER BY ve.Fecha DESC;
```
**Esperado:** `Estado='EnCustodia'` y evento `CambiarEstado` con `EstadoAnterior='Recibido'`, `EstadoNuevo='EnCustodia'`.

**Asserción crítica (producto espejo desactivado):**

```sql
SELECT p.Activo, sa.Cantidad FROM Productos p
LEFT JOIN StocksAlmacen sa ON sa.ProductoId = p.Id
WHERE p.Codigo = 'VEH-<VIN_DE_PRUEBA>';
```
**Esperado:** `Activo=0`, `Cantidad=0` (el estado `EnCustodia` desactiva el producto según la lista de `VehiculoProductoSyncService` líneas 41-49).

> **Consecuencia:** El vehículo **desaparece del POS** al estar en `EnCustodia`. Esto es intencional: el POS solo vende vehículos en estado vendible.

---

### Etapa C — Comercialización (Asignar precio)

**URL:** `GET /VehiculosComercializacion/Precios/{id}` → `POST /VehiculosComercializacion/Precios/{id}` con `tipoPrecio="VentaPublico"` y un monto (ej. `RD$ 1,500,000`)

**Acción esperada:**
1. Vehículos → Comercialización → buscar el vehículo.
2. Click en "Precios".
3. Tipo de precio = `VentaPublico`, monto = (a definir).
4. Confirmar.

**Verificación visual:** El precio aparece en `Vehiculo.PrecioVentaPublico`. Aparece entrada en "Historial de Precios".

**Asserción crítica (BD):**

```sql
SELECT v.PrecioVentaPublico FROM Vehiculos v WHERE v.Id = <vehiculoId>;
SELECT TOP 1 vp.TipoPrecio, vp.Monto, vp.Fecha
FROM VehiculoPrecios vp WHERE vp.VehiculoId = <vehiculoId>
ORDER BY vp.Fecha DESC;
```
**Esperado:** `PrecioVentaPublico > 0` y entrada en `VehiculoPrecios` con `TipoPrecio='VentaPublico'` y monto coincidente.

---

### Etapa D — Pasar al POS

**Objetivo:** Activar el producto espejo y dejarlo visible en POS.

**URL 1:** `POST /Vehiculos/SincronizarProductoEspejo/{id}` (Admin, Gerente, Vendedor)

**URL 2:** `POST /VehiculosCustodia/CambiarEstado/{id}` con `nuevoEstado="ListoParaVenta"` (o `"Disponible"`)

**Acción esperada:**
1. Vehículos → Inventario → buscar el vehículo → click en "Pasar al POS" (si el botón existe; ver nota abajo).
2. **Si el botón no existe** (gap conocido, ver sección 6), ejecutar `POST /Vehiculos/SincronizarProductoEspejo/{id}` directamente desde la barra de URL del navegador (con DevTools o el atajo de "Send POST request" del DevTools).
3. Cambiar estado a `ListoParaVenta` o `Disponible` desde Custodia.

> **Gap conocido:** El botón "Pasar al POS" no está implementado visualmente en `Views/VehiculosComercializacion/Index.cshtml`. El botón está documentado en `MANUAL_USUARIO.md` como intención pero el código actual no lo renderiza. Se ejecuta el endpoint manualmente.

**Verificación visual:** Producto espejo reaparece en el POS con `Activo=true`, `Stock=1`, precio = `PrecioVentaPublico`.

**Asserción crítica (BD):**

```sql
SELECT p.Activo, sa.Cantidad, p.PrecioVenta1 AS Precio
FROM Productos p
LEFT JOIN StocksAlmacen sa ON sa.ProductoId = p.Id
WHERE p.Codigo = 'VEH-<VIN_DE_PRUEBA>';
SELECT v.Estado FROM Vehiculos v WHERE v.Id = <vehiculoId>;
```
**Esperado:** `Activo=1`, `Cantidad=1`, `Precio > 0` y `Vehiculo.Estado IN ('ListoParaVenta', 'Disponible')`.

> **Estados que dejan el producto `Activo=true`** (referencia `VehiculoProductoSyncService`):
> `Disponible`, `ListoParaVenta`, `Listo Para Venta`, `En Exhibición`, `En Exhibicion`, `EnPatio`, `Recibido`.

---

### Etapa E — Expediente (Generar Acto de Venta)

**URL:** `GET /VehiculosExpediente` → click en el vehículo → "Documentos" → elegir "ActoVenta" → `GET /VehiculosExpedienteActoVenta/Generar?vehiculoId={id}&clienteId={id}` → `POST .../Generar` con `precio` y `metodoPago`

**Acción esperada:**
1. Sidebar → **Expedientes → Dashboard** → click en la tarjeta del vehículo.
2. Tab "Documentos" → sección "Acto de Venta" → "Nuevo".
3. Form: cliente (buscar por RNC/Cédula), precio, método de pago.
4. Click en "Generar Documento".

**Verificación visual:** Descarga un `.docx` con el acto de venta. El documento aparece en la lista de "Documentos" del expediente con fecha, tipo y enlace de descarga.

**Asserción crítica (BD):**

```sql
SELECT TOP 1 vd.Id, vd.TipoDocumento, vd.NombreArchivo, vd.FechaSubida
FROM VehiculoDocumentos vd WHERE vd.VehiculoId = <vehiculoId>
  AND vd.TipoDocumento = 'ActoVenta'
ORDER BY vd.FechaSubida DESC;

SELECT TOP 1 ve.TipoEvento, ve.Descripcion, ve.Fecha
FROM VehiculoEventos ve WHERE ve.VehiculoId = <vehiculoId>
  AND ve.TipoEvento = 'DocumentoGenerado'
ORDER BY ve.Fecha DESC;
```
**Esperado:** 1 fila en `VehiculoDocumentos` con `TipoDocumento='ActoVenta'` + 1 evento `DocumentoGenerado` reciente.

**Asserción crítica (archivo en disco):**

Verificar que existe el archivo en:
```
wwwroot/uploads/vehiculos/expediente/<VIN>/<guid>.docx
```
Si no aparece, revisar permisos de escritura de `wwwroot/uploads/`.

> **KYC:** Si el cliente no tiene los documentos requeridos para el tipo de documento (Cédula+Licencia para ActoVenta), el formulario bloquea con un mensaje de "Documentos faltantes". Hay un checkbox `forzarKyc` que permite saltarse la validación para Admin (no recomendado en producción).

---

### Etapa F — Venta en POS

**URL:** `GET /POS` → buscar `VEH-<VIN>` → `POST /POS/AgregarAlCarrito` → `POST /POS/ProcesarPago`

**Acción esperada:**
1. Ir a `/POS`.
2. En el buscador de productos, escribir `VEH-` (o el VIN completo) → debe aparecer el vehículo como producto.
3. Click en el producto → se agrega al carrito.
4. Seleccionar cliente (si no está pre-seleccionado).
5. Seleccionar `Tipo de Comprobante`:
   - **`E32` (Consumo)** si el RNC del cliente es Cédula (11 dígitos, persona física).
   - **`E31` (Crédito Fiscal)** si el RNC del cliente es RNC de empresa (9 u 11 dígitos).
6. Seleccionar `Condición de Pago`:
   - **Contado** → no genera CxC.
   - **Crédito** → genera CxC automáticamente. Requiere `ConfiguracionEmpresa.PermitirVentasCredito = true`.
7. Si Crédito: ingresar el monto de inicial o cubrir el total con desglose Efectivo/Tarjeta/Transferencia.
8. Confirmar → redirige a `/POS/Completada/{facturaId}` con la factura recién creada.

**Verificación visual:** Página de factura completada con número e-CF, total, datos del cliente. Botones: "Imprimir", "Ver PDF", "Enviar por email".

**Asserción crítica (BD):**

```sql
SELECT f.Id, f.eNCF, f.TipoECF, f.TipoPago, f.Total, f.Estado, f.EstadoDGII,
       f.NumeroFactura, f.FechaEmision
FROM Facturas f WHERE f.Id = <facturaId>;

SELECT fl.ProductoId, fl.VehiculoId, fl.UnidadMedida, fl.Cantidad, fl.Subtotal
FROM FacturaLineas fl WHERE fl.FacturaId = <facturaId>;
```
**Esperado:** `eNCF NOT NULL` (formato `3100000NNNN` o `3200000NNNN`), `TipoECF='31'|'32'` según elección, `TipoPago=1|2` según Contado/Crédito. Línea con `VehiculoId = <vehiculoId>` y `UnidadMedida='43'` (DGII: Vehículo).

**Asserción crítica (side-effects post-venta):**

```sql
SELECT v.Estado, v.FacturaVentaId, v.FechaVenta FROM Vehiculos v WHERE v.Id = <vehiculoId>;

SELECT p.Activo, sa.Cantidad FROM Productos p
LEFT JOIN StocksAlmacen sa ON sa.ProductoId = p.Id
WHERE p.Codigo = 'VEH-<VIN_DE_PRUEBA>';
```
**Esperado:** Vehículo en `Estado='Vendido'`, `FacturaVentaId NOT NULL`, `FechaVenta IS NOT NULL`. Producto espejo con `Activo=0`, `Cantidad=0` (o NULL si se eliminó el registro de stock).

**Asserción crítica (asiento contable generado):**

```sql
SELECT TOP 1 a.Id, a.Fecha, a.Descripcion, a.OrigenDocumento, a.OrigenDocumentoId
FROM AsientosContables a WHERE a.OrigenDocumento = 'Factura' AND a.OrigenDocumentoId = <facturaId>;
```
**Esperado:** 1 fila con asiento contable generado automáticamente.

---

### Etapa G — Cobro / Cuentas por Cobrar

**Aplica solo si la venta fue a crédito (`TipoPago=2`).**

**URL:** `GET /CuentasPorCobrar` (filtrar por `estado=Pendiente` o por cliente) → `GET /CuentasPorCobrar/Details/{cxcId}`

**Acción esperada:**
1. Sidebar → **CxC → Cuentas por Cobrar**.
2. Filtrar por estado `Pendiente`.
3. Verificar que aparece la CxC recién creada con:
   - `NumeroFactura` de la Etapa F.
   - `MontoOriginal = factura.Total`.
   - `MontoPagado = factura.MontoEfectivo + factura.MontoTarjeta + factura.MontoTransferencia`.
   - `SaldoPendiente = MontoOriginal - MontoPagado`.
   - `FechaVencimiento = FechaEmision + ConfiguracionEmpresa.DiasPlazoCredito` (default 30 días).

**Asserción crítica (BD):**

```sql
SELECT cxc.Id, cxc.FacturaId, cxc.NumeroFactura, cxc.ClienteId,
       cxc.MontoOriginal, cxc.MontoPagado, cxc.SaldoPendiente,
       cxc.Estado, cxc.FechaEmision, cxc.FechaVencimiento
FROM CuentasPorCobrar cxc WHERE cxc.FacturaId = <facturaId>;
```
**Esperado:** 1 fila, `Estado='Pendiente'`, `SaldoPendiente > 0` (a menos que el cliente haya pagado el total en la venta), `FechaVencimiento = FechaEmision + 30 días` (o el valor de `DiasPlazoCredito` configurado).

---

## 3. Variantes del flujo

### 3.1. Contado vs Crédito

- **Contado** (`CondicionPago="Contado"`): completa el flujo A→F, pero **NO** crea CxC en la Etapa G. La factura queda con `TipoPago=1`.
- **Crédito** (`CondicionPago="Crédito"`): completa el flujo A→G completo. La factura queda con `TipoPago=2` y se crea una CxC automática.

### 3.2. E31 (Crédito Fiscal) vs E32 (Consumo)

- **E31**: para clientes con RNC de empresa (RNC de 9 u 11 dígitos que NO sea Cédula). Permite al comprador deducir ITBIS como crédito fiscal.
- **E32**: para consumidores finales o personas físicas con Cédula.

**El monto NO determina E31 vs E32** — lo determina el `TipoNcf` enviado en la UI del POS. El mapeo es:
- `TipoNcf="01"` → `Factura.TipoECF="31"` (Crédito Fiscal).
- `TipoNcf="02"` → `Factura.TipoECF="32"` (Consumo).

Ver `POSController.ProcesarPago` líneas 833-838.

### 3.3. Expediente — ActoVenta vs ContratoCompraventa

Por defecto el runbook cubre **ActoVenta**. Para probar **ContratoCompraventa**, reemplazar la Etapa E por:
- `GET /VehiculosExpedienteContrato/Generar?vehiculoId={id}&clienteId={id}` → `POST .../Generar`.

Mismas aserciones, pero `TipoDocumento='ContratoCompraventa'`.

Los stubs **CartaRuta / CartaCompromiso / AcuerdoPago** tienen su propio flujo con KYC distinto. Cada uno se prueba por separado con el mismo patrón.

---

## 4. Edge cases / Casos de error documentados

Estos casos verifican que el sistema **falla correctamente** cuando se violan invariantes.

| # | Caso | Disparador | Resultado esperado |
|---|------|-----------|-------------------|
| 1 | **VIN duplicado** | `POST /Vehiculos/Recibir` con VIN que ya existe en BD | Validation error 400 con mensaje "VIN ya registrado". No crea vehículo ni producto espejo. |
| 2 | **KYC incompleto** | Generar ActoVenta (Etapa E) sin cargar Cédula del cliente | Bloquea con mensaje "Documentos faltantes: Cédula anverso, Cédula reverso". Si `forzarKyc=true` (Admin), permite continuar. |
| 3 | **Caja cerrada** | `POST /POS/ProcesarPago` sin SesionCaja abierta | Redirect a `/POS/Cierre` con mensaje "Debe abrir caja primero". No crea factura. |
| 4 | **Stock insuficiente** | Vehículo en estado `Vendido` → intentar vender de nuevo en POS | Carrito rechaza con mensaje "Stock insuficiente". Producto espejo debe estar `Activo=0`. |
| 5 | **Crédito deshabilitado** | `ConfiguracionEmpresa.PermitirVentasCredito=false` + intentar venta a crédito | Bloquea en POS con mensaje "Las ventas a crédito están deshabilitadas en la configuración actual". |
| 6 | **Monto crédito excedido** | `totalCarrito > ConfiguracionEmpresa.MontoCreditoMaximo` (si está configurado) | Bloquea en POS con mensaje "El monto excede el máximo de crédito permitido (RD$ X)". |
| 7 | **Vehículo en estado `Vendido`** | Intentar editar precio desde Comercialización | UI lo permite (Admin/Gerente), pero el producto espejo está desactivado y no aparece en POS. |

Para cada caso:
1. Reproducir el disparador.
2. Verificar el mensaje de error esperado.
3. Verificar que **no** se persistió nada en BD (consultar tablas relevantes).

---

## 5. Verificación SQL completa (al final del flujo)

Esta query consolida las 5 aserciones críticas de las etapas A-G en una sola corrida. Reemplazar `<VIN_DE_PRUEBA>` y `<facturaId>` con valores reales.

```sql
-- 1. Vehículo vendido y vinculado a factura (Etapa F)
SELECT v.Id, v.VIN, v.Estado, v.FacturaVentaId, v.FechaVenta
FROM Vehiculos v WHERE v.VIN = '<VIN_DE_PRUEBA>';
-- Esperado: Estado='Vendido', FacturaVentaId NOT NULL, FechaVenta IS NOT NULL

-- 2. Producto espejo desactivado y sin stock (Etapa F, post-venta)
SELECT p.Codigo, p.Activo, sa.Cantidad
FROM Productos p
LEFT JOIN StocksAlmacen sa ON sa.ProductoId = p.Id
WHERE p.Codigo = 'VEH-<VIN_DE_PRUEBA>';
-- Esperado: Activo=0, Cantidad=0 (o NULL)

-- 3. Factura con eNCF y línea de vehículo (Etapa F)
SELECT f.Id, f.eNCF, f.TipoECF, f.TipoPago, f.Total, f.Estado
FROM Facturas f WHERE f.Id = <facturaId>;
-- Esperado: eNCF NOT NULL, TipoECF='31'|'32', TipoPago=1|2 según variante

SELECT fl.ProductoId, fl.VehiculoId, fl.UnidadMedida, fl.Cantidad
FROM FacturaLineas fl WHERE fl.FacturaId = <facturaId>;
-- Esperado: VehiculoId NOT NULL, UnidadMedida='43' (DGII: Vehículo)

-- 4. CxC si fue venta a crédito (Etapa G, solo si Crédito)
SELECT cxc.Id, cxc.FacturaId, cxc.MontoOriginal, cxc.MontoPagado,
       (cxc.MontoOriginal - cxc.MontoPagado) AS SaldoPendiente, cxc.Estado
FROM CuentasPorCobrar cxc WHERE cxc.FacturaId = <facturaId>;
-- Esperado: SaldoPendiente = Total factura (si no pagó inicial), Estado='Pendiente'

-- 5. Eventos del timeline del vehículo (Etapas B, D, E, F)
SELECT ve.TipoEvento, ve.EstadoAnterior, ve.EstadoNuevo, ve.Fecha
FROM VehiculoEventos ve WHERE ve.VehiculoId = <vehiculoId>
ORDER BY ve.Fecha;
-- Esperado (mínimo): CambiarEstado (Etapas B/D), DocumentoGenerado (Etapa E), Venta (Etapa F)
```

**Si las 5 queries devuelven los resultados esperados → P0#3 cerrado.**

---

## 6. Rollback / Cleanup

Después de validar el flujo, limpiar los datos de prueba para no contaminar el ambiente.

### 6.1. Devolver stock sin NC (rollback rápido)

`POST /POS/ProcesarDevolucion?tipoDevolucionFiscal=stock` (Admin) → seleccionar la factura de prueba → confirmar.

Esto reactiva el producto espejo y pone el stock en 1, pero **no** revierte el estado del Vehículo (queda `Vendido`).

### 6.2. Reversión con NC E34 (rollback contable)

1. Generar Nota de Crédito desde la factura: `/Facturas/Create?tipo=E34&facturaOrigenId={facturaId}`.
2. Firmar la NC (acción `Firmar`).
3. Esto cancela automáticamente las comisiones pendientes del vendedor (módulo Comisiones, ver ADR-002 del módulo).

### 6.3. Borrar datos de prueba (rollback total)

```sql
-- Borrar CxC
DELETE FROM CuentasPorCobrar WHERE FacturaId = <facturaId>;

-- Borrar factura de prueba (solo si EstadoDGII='Pendiente' o nunca enviada)
DELETE FROM Facturas WHERE Id = <facturaId>;
-- Cascada limpia: FacturaLineas, AsientosContables (OrigenDocumento='Factura')

-- Borrar producto espejo
DELETE FROM Productos WHERE Codigo = 'VEH-<VIN_DE_PRUEBA>';
-- Cascada limpia: StocksAlmacen

-- Borrar vehículo (último, por las FKs)
DELETE FROM Vehiculos WHERE VIN = '<VIN_DE_PRUEBA>';
-- Cascada limpia: VehiculoFotos, VehiculoDocumentos, VehiculoEventos, VehiculoPrecios

-- Borrar cliente de prueba (opcional)
DELETE FROM Clientes WHERE Id = <clienteId>;
-- Cascada limpia: ClienteDocumentos
```

> **Importante:** El orden importa. Borrar el vehículo primero **antes** que el producto espejo causará errores de FK en `FacturaLineas.VehiculoId` que ya no existe. Lo mismo con la factura antes que la CxC.

---

## 7. Limitaciones conocidas

- **100% manual.** No hay automatización CI. Cada ejecución requiere presencia humana.
- **Sin validación contra DGII real.** El smoke test de DGII (`/DGIIValidacion/SmokeTest` de P0#2-C) cubre eso por separado. Este runbook asume que DGII está en Test y que las facturas se crean con eNCF válido del rango activo, pero **no** verifica la respuesta de la API DGII.
- **No cubre CartaRuta / CartaCompromiso / AcuerdoPago.** Solo ActoVenta (con variante a ContratoCompraventa). Los 3 stubs tienen su propio flujo con KYC distinto — cada uno se prueba por separado.
- **Botón "Pasar al POS" en Comercialización no existe.** Gap de UI conocido. Se documenta el endpoint `POST /Vehiculos/SincronizarProductoEspejo/{id}` como workaround. P1 (futuro): agregar el botón visualmente.
- **Sin screenshot automático.** Recomendado: capturar pantalla de cada paso la primera ejecución y anexarlos al runbook para iteraciones futuras. Esto ayuda a devs que no han tocado el módulo a entender qué esperar visualmente.
- **Asume ambiente DGII en Test.** En Producción los pasos E y F requieren conectividad real a DGII y el flujo se rompe si DGII está caído.
- **No cubre el flujo de devolución** (rollback 6.1 y 6.2) — solo lo documenta como cleanup.

---

## 8. Resumen de archivos referenciados

| Archivo | Propósito en el runbook |
|---------|--------------------------|
| `Controllers/VehiculosController.cs` (líneas 84-147) | Acción `Recibir` (Etapa A). |
| `Controllers/VehiculosCustodiaController.cs` (líneas 285, 267) | Acciones `MoverPatioAsync`, `CambiarEstadoAsync` (Etapa B, D). |
| `Controllers/VehiculosComercializacionController.cs` (líneas 32, `Precios`) | Filtro default + acción `Precios` (Etapa C). |
| `Services/Vehiculos/VehiculoProductoSyncService.cs` (líneas 41-49, 52, 110, 201) | Sync producto espejo con estados válidos (Etapa A, D, F). |
| `Controllers/VehiculosExpedienteActoVentaController.cs` | Acción `Generar` (Etapa E). |
| `Controllers/VehiculosExpedienteCategoriaController.cs` (base abstracto) | `PersistirDocumentoAsync`, KYC check (Etapa E). |
| `Controllers/POSController.cs` (líneas 108, 294, 408, 493, 641-751, 784, 833-838, 1187-1206) | FiltrarProductos, AgregarAlCarrito, ProcesarVenta/ProcesarPago, mapeo TipoNcf, CxC auto (Etapa F). |
| `Controllers/CuentasPorCobrarController.cs` (líneas 24) | Index, Details, RegistrarPago (Etapa G). |
| `Models/Entities/Vehiculo.cs` | Entidad principal, estados string (Etapas A-F). |
| `Models/Entities/Enums/VehiculoEnums.cs` (líneas 14-26) | `EstadoVehiculo` enum. |
| `Models/Entities/ConfiguracionEmpresa.cs` | `PermitirVentasCredito`, `MontoCreditoMaximo`, `DiasPlazoCredito`, `AmbienteDGII` (Precondiciones 1.1, Edge cases 5-6). |
| `wwwroot/uploads/vehiculos/expediente/<VIN>/<guid>.docx` | Archivo generado en Etapa E. |
| `seed_vehiculos_inicial.sql` | Seed de catálogos (Precondición 1.2). |

---

## 9. Cómo reportar un fallo

Si alguna aserción crítica falla durante el smoke test:

1. **Capturar pantalla** de la UI en el momento del fallo.
2. **Copiar el query SQL** que mostró el resultado inesperado (con el resultado real incluido).
3. **Anotar la etapa exacta** (A, B, C, D, E, F, G) y el sub-paso.
4. **Anotar el ambiente** (Test/Certificación/Producción) y la fecha/hora.
5. **Crear issue en el tracker** con la etiqueta `smoke-test` + las evidencias anteriores.

Ejemplo de reporte:
```
[smoke-test] P0#3 - Etapa F falla: Vehículo queda en "ListoParaVenta" en lugar de "Vendido"
- Ambiente: Test
- Fecha: 2026-07-31 14:23 UTC-4
- VIN: SMOKE2026ABC12345
- Query: SELECT v.Estado FROM Vehiculos v WHERE v.Id = 42;
- Resultado real: 'ListoParaVenta' (esperado 'Vendido')
- Log: [adjuntar log de la aplicación]
```

---

**Si todo OK → P0#3 cerrado.**

Próximos pasos lógicos (no parte de este runbook):
- P1#4: Corregir credenciales obsoletas en `MANUAL_USUARIO.md`.
- P1#5: Agregar tarjetas de Centro de Ayuda para "Crear vehículo", "Generar acto de venta", "Pasar al POS".
- P1#6: Reporte documental (auditoría de documentos generados por período).
- P1#7: Adopción de marca "AutoDealer Pro" en csproj/splash/login.
