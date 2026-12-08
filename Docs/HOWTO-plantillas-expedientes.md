# HOWTO — Smoke Test del Módulo de Plantillas de Expedientes

> **Tarea:** #10 — Módulo Gestión de Plantillas por Admin (CRUD `.docx` con tokens)
> **Fecha:** 2026-07-31
> **Stack:** ASP.NET Core 8 + OpenXML SDK 3.0.2 + EF Core 8 + SQL Server LocalDB

Esta guía te lleva de cero a un documento Word generado con tu propia plantilla `.docx` con formato legal preservado.

---

## 0. Pre-requisitos

| Requisito | Cómo verificarlo |
|-----------|------------------|
| **.NET 8 SDK** instalado | `dotnet --version` debe devolver `8.x.x` |
| **SQL Server LocalDB** (o la instancia que uses) | El proyecto usa `Server=(localdb)\MSSQLLocalDB;Database=FacturaproDBdealer` por defecto (ver `appsettings.json → ConnectionStrings:DefaultConnection`) |
| **dotnet-ef CLI** instalado globalmente | `dotnet ef --version` debe devolver `8.x.x`. Si no: `dotnet tool install --global dotnet-ef --version 8.*` |
| **Word / LibreOffice / Google Docs** para abrir el `.docx` resultante y verificar formato |
| **Modelo .docx disponible** | `F:\proyecto\ModificadoFacturaPro\AutoDealer Pro\Docs\modelos\MODELO-ACTO-DE-VENTA-DE-VEHICULO-DE-MOTOR.docx` |

---

## 1. Generar la migración EF (en tu terminal)

El proyecto incluye un **migration marker** (`20260730120000_AddExpedientePlantillas.cs`) que no tiene SQL porque las tablas las crearemos a mano. Necesitás reemplazarlo con la migración real:

```bash
cd "F:\proyecto\ModificadoFacturaPro\AutoDealer Pro"

# 1. Borrar el marker
del Data\Migrations\20260730120000_AddExpedientePlantillas.cs

# 2. Generar la migración real
dotnet ef migrations add AddExpedientePlantillas -o Data\Migrations --context ApplicationDbContext
```

Verificá que se generó `Data\Migrations\20260730120000_AddExpedientePlantillas.cs` (o con timestamp nuevo) con `CreateTable(...)` para `ExpedientePlantillas` y `ExpedientePlantillaTokens`.

---

## 2. Aplicar SQL manual en BD

**Importante:** No corras `dotnet ef database update` todavía. La migración real puede fallar por:
- Tablas pre-existentes en la BD (poco probable, es un módulo nuevo).
- Orden de ejecución con migraciones anteriores.

Si `dotnet ef database update` aplica la migración limpiamente, listo. Si falla, aplicá el SQL manualmente:

```sql
-- Conectate a (localdb)\MSSQLLocalDB\FacturaproDBdealer y ejecutá:

CREATE TABLE [dbo].[ExpedientePlantillas](
  [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
  [CategoriaSlug] NVARCHAR(30) NOT NULL,
  [NombreArchivo] NVARCHAR(200) NOT NULL,
  [RutaArchivo] NVARCHAR(500) NOT NULL,
  [TipoMime] NVARCHAR(50) NULL,
  [TamanoBytes] BIGINT NOT NULL,
  [Activa] BIT NOT NULL CONSTRAINT [DF_ExpedientePlantillas_Activa] DEFAULT 0,
  [Descripcion] NVARCHAR(1000) NULL,
  [SubidoPorId] NVARCHAR(450) NULL,
  [ActivadaPorId] NVARCHAR(450) NULL,
  [FechaSubida] DATETIME2 NOT NULL,
  [FechaActivacion] DATETIME2 NULL,
  CONSTRAINT [FK_ExpedientePlantillas_AspNetUsers_SubidoPorId]
    FOREIGN KEY ([SubidoPorId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE SET NULL,
  CONSTRAINT [FK_ExpedientePlantillas_AspNetUsers_ActivadaPorId]
    FOREIGN KEY ([ActivadaPorId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE SET NULL
);
CREATE INDEX [IX_ExpedientePlantillas_CategoriaSlug_Activa]
  ON [dbo].[ExpedientePlantillas]([CategoriaSlug], [Activa]);

CREATE TABLE [dbo].[ExpedientePlantillaTokens](
  [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
  [ExpedientePlantillaId] INT NOT NULL,
  [Token] NVARCHAR(100) NOT NULL,
  [Descripcion] NVARCHAR(300) NULL,
  [Ocurrencias] INT NOT NULL CONSTRAINT [DF_ExpedientePlantillaTokens_Ocurrencias] DEFAULT 0,
  [Descartado] BIT NOT NULL CONSTRAINT [DF_ExpedientePlantillaTokens_Descartado] DEFAULT 0,
  [Orden] INT NOT NULL CONSTRAINT [DF_ExpedientePlantillaTokens_Orden] DEFAULT 0,
  CONSTRAINT [FK_ExpedientePlantillaTokens_ExpedientePlantillas_PlantillaId]
    FOREIGN KEY ([ExpedientePlantillaId]) REFERENCES [dbo].[ExpedientePlantillas]([Id]) ON DELETE CASCADE
);
CREATE UNIQUE INDEX [UX_ExpedientePlantillaTokens_PlantillaId_Token]
  ON [dbo].[ExpedientePlantillaTokens]([ExpedientePlantillaId], [Token]);
```

Después de aplicar el SQL manualmente, marcalá la migración como ejecutada:

```bash
dotnet ef migrations list --context ApplicationDbContext
# Identificá el nombre exacto de la migración generada en el paso 1
# y marcala como aplicada (ajustá Id según tu caso):
dotnet ef database update 0 --context ApplicationDbContext
dotnet ef database update AddExpedientePlantillas --context ApplicationDbContext
```

Verificá que ambas tablas existen:

```sql
SELECT name FROM sys.tables WHERE name IN ('ExpedientePlantillas', 'ExpedientePlantillaTokens');
-- Debe devolver 2 filas
```

---

## 3. Compilar y arrancar la app

```bash
cd "F:\proyecto\ModificadoFacturaPro\AutoDealer Pro"
dotnet build
# Build succeeded. 0 Errores.  ← esperado

dotnet run
# Ahora escuchando en: http://localhost:5000 o https://localhost:5001
```

---

## 4. Smoke test end-to-end

### 4.1 Login como Admin
1. Abrí `https://localhost:5001` (o el puerto que diga consola).
2. Login con `admin@facturapro.com` / `Admin123!` (configurables en `appsettings.json → InitialSetup`).

### 4.2 Ir a Sistema → Plantillas Expedientes
1. En el sidebar izquierdo, expandí **Sistema** (ícono escudo).
2. Clic en **Plantillas Expedientes** (ícono Word azul).

Deberías ver:
- 4 stat tiles arriba: Plantillas subidas, Activas, Tokens detectados, Categorías disponibles (todo en 0).
- 5 tarjetas (Acto de Venta, Contrato Compra-Venta, Carta de Ruta, Carta Compromiso, Acuerdo de Pago), cada una con badge amarillo **"Fallback .txt"** y botón **"Subir"**.
- Sección "¿Cómo funciona?" con instrucciones.

### 4.3 Subir el modelo de Acto de Venta
1. Clic en **Subir** sobre la tarjeta "Acto de Venta".
2. En el form:
   - **Archivo**: arrastrá o seleccioná `Docs\modelos\MODELO-ACTO-DE-VENTA-DE-VEHICULO-DE-MOTOR.docx`
   - **Descripción** (opcional): escribí `Modelo legal dominicano - Smoke test`
3. Clic **Subir plantilla**.

**Resultado esperado:**
- Alert verde: *"Plantilla subida correctamente. MODELO-ACTO-DE-VENTA-DE-VEHICULO-DE-MOTOR.docx — NNN KB. Revise los tokens detectados antes de activarla."*
- Redirige a la pantalla **Tokens** (gestión de tokens).

### 4.4 Revisar tokens detectados
En la pantalla Tokens deberías ver:
- Encabezado con icono verde + "Revisar tokens — Acto de Venta" + badge "Inactiva".
- Columna izquierda: textarea "Descripción" + tabla con los tokens detectados.

**Tabla de tokens esperados** (los nombres exactos dependen del contenido del `.docx`):
- `{{Cliente_Nombre}}`, `{{Cliente_RNC}}`
- `{{Vehiculo_Marca}}`, `{{Vehiculo_Modelo}}`, `{{Vehiculo_VIN}}`
- `{{Precio_Numero}}`, `{{Precio_EnLetras}}`
- `{{Fecha}}`, `{{Empresa_Nombre}}`, `{{Vendedor_Nombre}}`
- Otros según el contenido real.

**Acciones:**
1. Completá una descripción útil en al menos 3 tokens (ej: `Cliente_Nombre` → "Nombre completo del comprador").
2. Si hay tokens como `{{NOTA_LEGAL:...}}`, marcalos como **descartados** (checkbox).
3. Dejá todos los demás "no descartados".
4. Clic **Guardar y activar** (botón verde a la derecha).

**Resultado esperado:**
- Alert verde: *"Plantilla guardada y activada. Los nuevos documentos usarán esta plantilla."*
- Badge cambia de "Inactiva" a **"Activa"** en el encabezado.
- Botón "Guardar y activar" desaparece, aparece alerta verde "Esta plantilla está activa".

### 4.5 Verificar en el listado
Volvé a **Sistema → Plantillas Expedientes**.

**Esperado:**
- Stat tile "Plantillas subidas" = 1, "Activas" = 1, "Tokens detectados" = N.
- Tarjeta "Acto de Venta" muestra badge **"Usando plantilla .docx"** (verde).
- En la tarjeta: nombre del archivo, tamaño en KB, fecha de subida, contador de tokens, descripción.

### 4.6 Generar un documento del expediente
1. En el sidebar, **Vehículos → Inventario** (o el flujo equivalente).
2. Abrí cualquier vehículo que tenga cliente asignado (o creá uno con un cliente).
3. En la ficha del vehículo, clic en la pestaña **Expediente** o andá directo a **Expedientes → Acto de Venta**.
4. Clic en **Generar nuevo documento**.
5. Llená el form (vehículo + cliente + precio).
6. Clic **Generar**.

**Resultado esperado:**
- Se descarga un `.docx` con nombre `Acto de Venta de Vehículo.docx` o similar.

### 4.7 Verificar el documento
Abrí el `.docx` descargado con Word / LibreOffice.

**Verificaciones críticas:**
- ✅ **Formato preservado**: tablas del modelo, secciones numeradas, headers/footers, imágenes, estilos de fuente.
- ✅ **Tokens reemplazados**: NO debe haber `{{Token}}` literal visible en ninguna parte del documento.
- ✅ **Datos correctos**: el nombre del cliente, RNC, VIN, precio, fecha actual, etc. coinciden con los del vehículo/cliente seleccionado.
- ✅ **Notas legales intactas**: si el modelo tenía `{{NOTA_LEGAL:...}}` marcado como descartado, el texto literal debe aparecer (no el `{{}}`).

Si todo se ve bien: **¡smoke test exitoso!** 🎉

---

## 5. Rollback (volver al fallback .txt)

Si querés volver al comportamiento anterior (documento plano desde `.txt`):

1. Sistema → Plantillas Expedientes.
2. En la tarjeta "Acto de Venta" con badge verde, clic en **Desactivar**.
3. Confirmá.

**Esperado:**
- Badge vuelve a amarillo "Fallback .txt".
- Los próximos documentos generados vuelven al formato plano del `.txt`.

Para volver a activarla después, simplemente reactivá (botón "Guardar y activar" en Tokens).

---

## 6. Edge cases que el sistema maneja

| Caso | Comportamiento esperado |
|------|------------------------|
| Subir archivo no-`.docx` (ej. `.pdf`) | Error: "Solo se aceptan archivos .docx. Recibido: .pdf" |
| Subir archivo > 10 MB | Error: "El archivo excede el máximo permitido de 10 MB." |
| Subir `.docx` corrupto | Error: "El archivo .docx está corrupto o no se puede leer" + rollback (archivo borrado del disco, sin entrada huérfana en BD) |
| Activar plantilla con todos los tokens descartados | Error: "No se puede activar la plantilla porque todos los tokens están descartados" |
| Activar 2da plantilla misma categoría | La 1ra pasa a `Activa=false` automáticamente (transaccional) |
| Eliminar plantilla activa | Error: "No se puede eliminar una plantilla activa. Desactívela primero." |
| Token `{{Foo}}` no está en el diccionario del generador | Se reemplaza por texto vacío (decisión consciente, no error) |
| `{{NOTA_LEGAL:texto sugerido}}` | Se captura `NOTA_LEGAL` como token, descripción = "texto sugerido". Marcar como descartado para que la nota se preserve literal |
| Subir 2 `.docx` para misma categoría sin activar ninguno | Ambas quedan `Activa=false`. Se puede revisar tokens de cualquiera y luego activar la preferida |
| Concurrencia: 2 admins activan al mismo tiempo | Garantizado por transacción `IsolationLevel.Serializable` que solo deja 1 activa |

---

## 7. Verificación opcional: estructura en BD

```sql
-- Ver todas las plantillas (activas e inactivas)
SELECT Id, CategoriaSlug, NombreArchivo, Activa, FechaSubida, FechaActivacion
FROM dbo.ExpedientePlantillas
ORDER BY FechaSubida DESC;

-- Ver tokens de una plantilla específica
SELECT Token, Descripcion, Ocurrencias, Descartado, Orden
FROM dbo.ExpedientePlantillaTokens
WHERE ExpedientePlantillaId = 1  -- ajustá el ID
ORDER BY Orden, Token;

-- Confirmar garantía de "1 activa por categoría"
SELECT CategoriaSlug, COUNT(*) AS PlantillasActivas
FROM dbo.ExpedientePlantillas
WHERE Activa = 1
GROUP BY CategoriaSlug;
-- Esperado: cada fila con COUNT = 1
```

---

## 8. Troubleshooting

### La migración EF genera un archivo vacío
Probablemente `dotnet ef` no detectó las entidades nuevas. Verificá que `Data/ApplicationDbContext.cs` tenga:
```csharp
public DbSet<ExpedientePlantilla> ExpedientePlantillas { get; set; }
public DbSet<ExpedientePlantillaToken> ExpedientePlantillaTokens { get; set; }
```
Si falta, agregalas y reintentá.

### El build falla con `ExpedientePlantilla.Tokens` no existe
La nav collection `Tokens` no está en la entidad. Verificá que `Models/Entities/ExpedientePlantilla.cs` tenga:
```csharp
public List<ExpedientePlantillaToken> Tokens { get; set; } = new();
```

### El scanner no detecta tokens
El scanner usa regex `\{\{([A-Za-z0-9_]+)\}\}`. Si tus tokens tienen caracteres especiales (guiones, puntos), el scanner no los va a detectar. Renombrá los tokens a `{{NombreToken_Sin_Guion}}`.

### El documento generado sale con `{{Token}}` literal
Causas posibles:
1. La plantilla no está activa (verificá el badge).
2. La plantilla activa está en otra categoría (verificá CategoriaSlug en BD).
3. El token tiene caracteres no soportados por el regex (ver punto anterior).
4. El archivo `.docx` fue reemplazado en disco pero la BD apunta a otra ruta (revisá `RutaArchivo` en BD).

### La categoría "X" no aparece en Plantillas Expedientes
El módulo itera `TipoDocumentoExpedienteCatalog.GetAll()`. Si agregaste una categoría nueva al enum pero no la agregaste al catálogo, no va a aparecer. Editá `Models/Entities/Enums/VehiculoEnums.cs → TipoDocumentoExpedienteCatalog`.

---

## 9. Próximos pasos

Una vez completado el smoke test, podés:

1. **Subir los modelos reales** de ContratoCompraventa, CartaRuta, CartaCompromiso y AcuerdoPago cuando los tengas (mismo flujo que ActoVenta).
2. **Marcar `Implementado=true`** en el catálogo si querés que aparezca como activo en el dashboard de Expedientes (ya está así desde el 2026-07-30).
3. **Cerrar P1#5 restantes**: agregar al Centro de Ayuda las tarjetas "Cómo crear un vehículo", "Cómo generar un acto de venta", "Cómo pasar al POS".
4. **Empezar P0#3**: pruebas E2E completas del flujo vehicular (Recepción → Custodia → Comercialización → Expediente → POS → Factura).

---

## 10. Referencias

- **Plan del módulo:** `C:\Users\josem\.claude\plans\typed-bouncing-thimble.md`
- **ADR-010** (decisión arquitectónica): `CLAUDE.md → ADR-010`
- **Historial 2026-07-31**: `CLAUDE.md → Historial de Cambios`
- **Servicios nuevos**:
  - `Services/Vehiculos/DocxTokenScannerService.cs`
  - `Services/Vehiculos/ExpedientePlantillaService.cs`
- **Controller nuevo**: `Controllers/ExpedientesPlantillasController.cs`
- **Vistas**: `Views/ExpedientesPlantillas/{Index,Subir,Tokens}.cshtml`
