# Decisiones Arquitectónicas (ADR)

Este documento registra las decisiones arquitectónicas importantes tomadas en el proyecto **AutoDealer Pro**.

> Para una descripción más detallada, ver `CLAUDE.md` (sección "Decisiones Arquitectónicas"). Este archivo es un resumen consolidado.

## Índice

1. [ADR-001: Formato CSV para Importación/Exportación](#adr-001-formato-csv-para-importaciónexportación)
2. [ADR-002: Generación de Códigos de Barra](#adr-002-generación-de-códigos-de-barra)
3. [ADR-003: Soporte de Lectora de Código de Barra en POS](#adr-003-soporte-de-lectora-de-código-de-barra-en-pos)
4. [ADR-004: Módulo Kalder para Gestión de Almacén](#adr-004-módulo-kalder-para-gestión-de-almacén)
5. [ADR-005: Currency es-DO en todas las vistas](#adr-005-currency-es-do-en-todas-las-vistas)
6. [ADR-006: Centro de Ayuda con contenido estático en Controller](#adr-006-centro-de-ayuda-con-contenido-estático-en-controller)
7. [ADR-007: Módulo Expedientes — Persistencia unificada en VehiculoDocumento](#adr-007-módulo-expedientes--persistencia-unificada-en-vehiculodocumento)
8. [ADR-008: Generadores .docx con tokens `{{Token}}` y plantillas .txt](#adr-008-generadores-docx-con-tokens-token-y-plantillas-txt)
9. [ADR-009: Expedientes — Stub pattern para modelos pendientes](#adr-009-expedientes--stub-pattern-para-modelos-pendientes)

---

## ADR-001: Formato CSV para Importación/Exportación

**Estado:** Aceptado  
**Fecha:** 2026-04-20  
**Contexto:** El sistema necesitaba soporte para importar y exportar productos desde/hacia archivos externos. Inicialmente se consideró Excel (.xlsx).

**Decisión:** Usar formato CSV nativo en lugar de bibliotecas externas como EPPlus o ClosedXML.

**Motivación:**
- NuGet PackageSourceMapping impedía la instalación de paquetes externos (EPPlus y ClosedXML fallaron)
- CSV no requiere dependencias externas - se maneja con clases nativas de .NET (`StreamReader`, `StreamWriter`)
- Formato universalmente compatible y legible
- Menor complejidad y tamaño del proyecto
- Fácil de generar y parsear sin librerías de terceros

**Consecuencias:**
- ✅ Proyecto se mantiene sin dependencias pesadas de Excel
- ✅ Funcionalidad completamente operativa
- ✅ Reducción de tamaño de binarios
- ⚠️ Los usuarios deben usar formato CSV en lugar de Excel
- ⚠️ CSV se exporta con UTF-8 BOM para que Excel reconozca acentos y ñ (ver CLAUDE.md, sección "Exportación CSV con UTF-8 BOM")

**Implementación:**
- `ProductosController.Importar()` - Parseo CSV con `ParseCsvLine()` personalizado
- `ProductosController.Exportar()` - Generación CSV con `EscapeCsvField()` y BOM
- `ProductosController.DescargarPlantilla()` - Plantilla CSV de ejemplo

---

## ADR-002: Generación de Códigos de Barra

**Estado:** Aceptado  
**Fecha:** 2026-04-20  
**Contexto:** El usuario solicitó que cada producto tuviera un código de barra generado automáticamente.

**Decisión:** Implementar generación de códigos de barra Code 128 como SVG inline, sin dependencias de librerías de gráficos.

**Motivación:**
- Code 128 es un estándar universal de códigos de barra
- Generación SVG pura (sin imágenes raster) para escalabilidad e impresión
- No requiere librerías externas de generación de imágenes
- Fácil de imprimir desde el navegador
- Integración directa con el sistema existente

**Consecuencias:**
- ✅ Cada producto tiene código de barras único generado automáticamente
- ✅ Visualización e impresión desde la vista de detalles del producto
- ✅ Compatible con lectores de código de barra estándar
- ⚠️ Códigos generados son Code 128 (no EAN-13 que requiere registro GS1)

**Implementación:**
- Nuevo campo `Producto.CodigoBarras` en entidad
- `IBarcodeService` / `BarcodeService` - Servicio de generación
- Patrones Code 128 codificados en el servicio
- Generación automática al crear/importar productos

---

## ADR-003: Soporte de Lectora de Código de Barra en POS

**Estado:** Aceptado  
**Fecha:** 2026-04-20  
**Contexto:** Se requería permitir el uso de lectoras de código de barra en el Punto de Venta (POS).

**Decisión:** Implementar campo de entrada dedicado para códigos de barra con manejo de eventos JavaScript optimizado para escáneres USB.

**Motivación:**
- Las lectoras de código de barra USB actúan como teclado, enviando caracteres rápidamente
- Se requiere detectar la entrada completa del código sin interferir con la navegación normal
- Los escáneres suelen enviar caracteres seguidos de Enter/Return
- Enfoque "scan-and-go": escanear y agregar al carrito automáticamente

**Consecuencias:**
- ✅ Compatible con cualquier lectora de código de barra USB (HID Keyboard)
- ✅ Agregado automático al carrito al escanear
- ✅ Foco automático en el campo de escaneo para flujo continuo
- ✅ Fallback para entrada manual del código

**Implementación:**
- Campo dedicado `#scanBarcode` en la vista POS
- Event listeners: `input` con debounce y `keypress` para Enter
- Endpoint `POS/AgregarPorCodigoBarras` para búsqueda por código
- Detección global de teclado para autofoco en campo de escaneo

---

## ADR-004: Módulo Kalder para Gestión de Almacén

**Estado:** Aceptado  
**Fecha:** 2026-04-20  
**Contexto:** El usuario solicitó un módulo "Kalder" para gestión del almacén/warehouse.

**Decisión:** Crear un controlador y vistas independientes (`KalderController`) especializado en operaciones de inventario: entradas, salidas, ajustes, historial y reportes.

**Motivación:**
- Separación de responsabilidades: Kalder se enfoca en operaciones de almacén
- El controlador existente `MovimientosInventario` era más de consulta
- Necesidad de flujos de trabajo específicos: entrada de mercancía, salidas manuales, ajustes de inventario
- Dashboard específico para almacén con alertas de stock
- Reutilización del sistema de `MovimientoInventario` existente

**Consecuencias:**
- ✅ Módulo completo de gestión de almacén
- ✅ Dashboard con estadísticas y alertas en tiempo real
- ✅ Control de entradas con registro de proveedor y factura
- ✅ Control de salidas con validación de stock
- ✅ Ajustes de inventario con auditoría obligatoria
- ✅ Historial completo de movimientos
- ✅ Reportes por estado (bajo, agotado, sobre-stock)

**Implementación:**
- `KalderController` - Controlador principal del módulo
- Vistas: Index, Inventario, Entrada, Salida, Ajuste, Historial, ReporteStock
- Integración con entidad `MovimientoInventario` existente
- Agregado al menú lateral con estilo destacado

---

## ADR-005: Currency es-DO en todas las vistas

**Estado:** Aceptado  
**Fecha:** 2026-07-14  
**Contexto:** El formateo de moneda en las vistas estaba usando la cultura por defecto del sistema, lo que producía el símbolo `€` en lugar de `RD$`.

**Decisión:** Todas las vistas que formatean moneda DEBEN usar `CultureInfo("es-DO")` explícitamente:

```csharp
@{
    var cultura = new System.Globalization.CultureInfo("es-DO");
}
<span>@valor.ToString("C2", cultura)</span>
```

**Motivación:**
- La cultura `es-DO` por defecto usa el símbolo `€`. Forzar explícitamente garantiza el formato `RD$` correcto.

**Consecuencias:**
- ✅ Currency consistente en todo el sistema (RD$).
- ✅ 22 vistas actualizadas (Cuentas, Reportes, Contabilidad, Compras, Cotizaciones, Facturas, POS).
- ⚠️ Cualquier vista nueva con moneda debe seguir este patrón, sino vuelve a aparecer `€`.

**Implementación:**
- Aplicado en todas las vistas del sistema que formatean moneda.
- Documentado en `CLAUDE.md` para que futuros desarrollos lo respeten.

---

## ADR-006: Centro de Ayuda con contenido estático en Controller

**Estado:** Aceptado  
**Fecha:** 2026-07-14  
**Contexto:** El Centro de Ayuda necesitaba alimentar 18 guías paso a paso para 8 categorías de funcionalidad.

**Decisión:** Las guías viven en `ObtenerTarjetas()` del `AyudaController` como datos estáticos en código, no en BD.

**Motivación:**
- El contenido es documentación, no datos de negocio.
- Mantenerlo en código facilita i18n futura y versionado con Git.
- Permite editar la ayuda junto al código que documenta.

**Consecuencias:**
- ✅ 18 guías paso a paso disponibles de inmediato.
- ✅ Versionado con Git: cada cambio en una guía queda en el diff.
- ✅ Sin esquema de BD adicional.
- ⚠️ Para producción, migrar a `IAyudaService` o JSON para soportar múltiples idiomas sin recompilar.
- ⚠️ Falta agregar tarjetas para Vehículos y Expedientes (no existen todavía).

**Implementación:**
- `Controllers/AyudaController.cs` con `ObtenerTarjetas()`.
- `Models/ViewModels/AyudaViewModel.cs` (tipados, sin ViewBag).
- `Views/Ayuda/Index.cshtml` + `Detalle.cshtml`.
- `wwwroot/css/ayuda.css` con Bento Grid y microinteracciones.

---

## ADR-007: Módulo Expedientes — Persistencia unificada en VehiculoDocumento

**Estado:** Aceptado  
**Fecha:** 2026-07-21  
**Contexto:** El módulo Expedientes genera 5 tipos de documentos legales por vehículo (ActoVenta, ContratoCompraventa, CartaRuta, CartaCompromiso, AcuerdoPago). La pregunta era si crear una tabla por categoría o reutilizar una tabla única.

**Decisión:** Todos los documentos del expediente (generados por el sistema o subidos manualmente) se persisten en la tabla existente `VehiculoDocumento` con `TipoDocumento` como string (slug de la categoría).

**Motivación:**
- Reutiliza la tabla ya existente, sin migración nueva.
- Permite queries existentes en el expediente por vehículo (`Model.Documentos`) sin cambio.
- Permite consultas cross-categoría triviales (e.g. "todos los actos de venta generados este mes").
- Mantiene el timeline unificado (`VehiculoEvento` con tipo `DocumentoGenerado` / `DocumentoEliminado`).

**Consecuencias:**
- ✅ Sin migración de BD.
- ✅ Queries pre-existentes en el expediente siguen funcionando.
- ✅ Listado de "Documentos recientes" en el dashboard con una sola query.
- ⚠️ `TipoDocumento` no está restringido por enum a nivel de BD (es `nvarchar`). La validación se hace en el catálogo `TipoDocumentoExpedienteCatalog`.

**Implementación:**
- Tabla `VehiculoDocumento` (existente) con `TipoDocumento` como string.
- Catálogo estático en `Models/Entities/Enums/VehiculoEnums.cs` → `TipoDocumentoExpedienteCatalog.GetAll()`.
- Enum `TipoDocumentoExpediente` con 5 valores: ActoVenta, ContratoCompraventa, CartaRuta, CartaCompromiso, AcuerdoPago.
- Subida manual desde `VehiculosExpediente/Details/{id}?tab=documentos` con `<select>` que incluye los 5 slugs.

---

## ADR-008: Generadores .docx con tokens `{{Token}}` y plantillas .txt

**Estado:** Aceptado  
**Fecha:** 2026-07-21  
**Contexto:** El módulo Expedientes necesita generar documentos `.docx` (Word) con datos del vehículo, cliente, precio, fecha, etc. Inicialmente se consideró usar `OpenXML SDK`.

**Decisión:** Los documentos se generan con `PlantillaDocumentoService` que toma una plantilla `.txt` con tokens `{{Token}}` y un diccionario de variables, y produce un `.docx` válido usando `System.IO.Compression` + `System.Xml.Linq` (sin OpenXML SDK).

**Motivación:**
- Las plantillas `.txt` son editables sin Word, diff-friendly en Git.
- No requiere dependencia externa (OpenXML SDK no estaba disponible en el entorno NuGet).
- El usuario puede subir un nuevo modelo `.docx`, extraer el texto con bloques de tokens, y reemplazar el `.txt` sin recompilar.
- El armado del binario .docx se hace con clases nativas de .NET (un ZIP con `word/document.xml`).

**Consecuencias:**
- ✅ Sin dependencia de OpenXML SDK.
- ✅ Plantillas editables y versionables en Git.
- ✅ Para agregar un documento nuevo: 1) crear `{slug}_contenido.txt` con `{{Tokens}}`, 2) añadir entrada en `TipoDocumentoExpedienteCatalog`, 3) inyectar el generador en `Program.cs`.
- ⚠️ Si el modelo del usuario trae secciones condicionales ("si es financiado entonces…"), hay que manejarlas en código en el generador (no en la plantilla).
- ⚠️ El `.docx` producido es estilísticamente simple (un párrafo por línea del `.txt`). Para estilos avanzados, se puede enriquecer `PlantillaDocumentoService` con un esquema de markup.

**Implementación:**
- `Services/Vehiculos/PlantillaDocumentoService.cs` con `GenerarDocxDesdeTexto(string titulo, string contenido, Dictionary<string,string?> variables)`.
- Plantillas en `wwwroot/plantillas/vehiculos/{slug}_contenido.txt`.
- Tokens del Acto de Venta: `{{Vehiculo_Marca}}`, `{{Vehiculo_Modelo}}`, `{{Vehiculo_Anio}}`, `{{Vehiculo_VIN}}`, `{{Vehiculo_Placa}}`, `{{Vehiculo_Color}}`, `{{Vehiculo_Motor}}`, `{{Vehiculo_Chasis}}`, `{{Cliente_Nombre}}`, `{{Cliente_RNC}}`, `{{Cliente_Direccion}}`, `{{Cliente_Telefono}}`, `{{Precio_EnLetras}}`, `{{Precio_Numero}}`, `{{Metodo_Pago}}`, `{{Fecha}}`, `{{Empresa_Nombre}}`, `{{Empresa_RNC}}`, `{{Empresa_Direccion}}`, `{{Vendedor_Nombre}}`, `{{Sucursal_Ciudad}}`, `{{Estado_Civil}}`, `{{Cliente_Oficio}}`, `{{Vehiculo_Cilindrada}}`, `{{Vehiculo_Transmision}}`, `{{Vehiculo_Combustible}}`, `{{Vehiculo_Puertas}}`, `{{Vehiculo_Pasajeros}}`.
- `NumeroALetrasHelper.ConvertirParaContrato(decimal)` para convertir el precio a letras en español.

---

## ADR-009: Expedientes — Stub pattern para modelos pendientes

**Estado:** Aceptado  
**Fecha:** 2026-07-21  
**Contexto:** El usuario tenía 1 modelo `.docx` (Acto de Venta) y dijo que subiría los demás después. La pregunta era si bloquear las 4 categorías pendientes hasta tener todos los modelos, o si entregar stubs funcionales que el operador puede usar mientras tanto.

**Decisión:** Las categorías cuyo modelo `.docx` aún no se subió (CartaRuta, CartaCompromiso, AcuerdoPago) se implementan como **stubs funcionales** que generan un documento válido con los datos del vehículo y un aviso `{{NOTA_MODELO}}` = "BORRADOR — Modelo pendiente de carga".

**Motivación:**
- El usuario puede empezar a probar el flujo end-to-end ya.
- Cuando suba el modelo real, solo hay que reemplazar el `.txt` (no requiere código nuevo ni migración).
- La UI muestra badge "Pendiente" mientras `Implementado=false`, así el operador sabe que el documento es un borrador.

**Consecuencias:**
- ✅ El operador puede generar documentos inmediatamente con datos correctos.
- ✅ El badge "Pendiente" desaparece automáticamente al subir el modelo real + marcar `Implementado=true`.
- ✅ Cero cambio de código al activar una categoría: solo subir el `.txt` y poner `true` en el catálogo.
- ⚠️ Los documentos generados como stub NO son legalmente válidos (marcados como BORRADOR). El operador debe editarlos en Word antes de imprimir.

**Implementación:**
- `GetContenidoPorDefecto()` en cada generador stub (`GeneradoresDocumentoService.cs`).
- Variable `{{NOTA_MODELO}}` siempre presente y resaltada en el documento.
- Campo `Implementado` en `TipoDocumentoExpedienteCatalog.Metadata`.
- UI: badge "Activo" verde si `Implementado=true`, "Pendiente" gris si `false`. Botón "Abrir" si activo, "Próximamente" (disabled con tooltip) si pendiente.

---

## Convenciones seguidas en el proyecto

- **Inyección de dependencias** para servicios (`IXxxService` → `XxxService`).
- **Patrón MVC** consistente.
- **TempData** para mensajes de éxito/error entre acciones.
- **Nomenclatura** estándar: `XxxController.cs`, `XxxService.cs`, `IXxxService`, `Xxx.cs`, `XxxViewModel.cs`.
- **Tablas en plural**, `Id` como PK, `XxxId` como FK.
- **Mensajes en español**, validaciones con `DataAnnotations`.
- **ViewModels tipados**, sin abusar de `ViewBag`/`ViewData`.
- **Sidebar limpio**: items sueltos de sub-categorías evitados; las sub-categorías viven dentro del dashboard de su módulo.

## Consideraciones futuras

- Evaluar migración a EAN-13 si se requiere cumplimiento GS1 (ADR-002).
- Migrar Centro de Ayuda a `IAyudaService` o JSON para i18n (ADR-006).
- Considerar paginación en reportes grandes de Kalder.
- Considerar enriquecimiento de `PlantillaDocumentoService` con markup para estilos en `.docx` (ADR-008).
- Evaluar OpenXML SDK cuando esté disponible en el entorno NuGet (ADR-008).
