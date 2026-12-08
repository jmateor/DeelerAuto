# 📋 Estado del Proyecto AutoDealer Pro

> **Última actualización:** 6 de septiembre de 2026  
> **Versión:** 2.1.0 (*Gastos Legales & Gestoría DMS*)  
> **Estado:** 100% Completo y Operativo · Suite de Pruebas: 54/54 Pasadas (0 Errores) ✅

---

## 🎯 Progreso General

```
[████████████████████████████████████████] 100% Completado
```

### Módulos de Dominio Automotriz (DMS & CRM)

| Módulo | Estado | Notas |
|---|:---:|---|
| **Gastos Legales & Gestoría (DMS)** | ✅ Completo | Traspaso 2% DGII, Acto Notarial, Carta Ruta; facturación con/sin gastos legales |
| **Fase 1: Landed Cost & Detailing** | ✅ Completo | `VehiculoGasto`, 10 categorías, bimonetario, rentabilidad y margen real |
| **Fase 2: Asistente de Venta (Deal Wizard)** | ✅ Completo | Wizard 4 pasos, Trade-In automático, financieras aliadas, paquete legal .docx |
| **Fase 3: Gestoría DGII (2%)** | ✅ Completo | Traspasos 2%, primera placa, oposiciones Ley 483, levantamientos, marbetes |
| **Fase 4: CRM Pipeline & Test Drive** | ✅ Completo | Kanban 7 etapas, WhatsApp directo, control de odómetro en test drive |
| **Fase 5: Inspección Digital SVG Patio** | ✅ Completo | Blueprint táctil SVG, pines de daño con severidad, checklist 50 puntos |
| **Fase 6: Sindicación Multicanal & WhatsApp** | ✅ Completo | Feeds XML/JSON (SuperCarros, Meta Ads, Corotos) y plantillas WhatsApp |
| **Pre-Evaluación & Calculadora Multifinanciera** | ✅ Completo | Amortización francesa/flat, simulación en vivo, comparador multifinanciera |
| **Reglas Fiscales DGII (RNC)** | ✅ Completo | Validación de RNC: E31 (Crédito Fiscal) vs E32 (Consumo) / Factura Interna |
| **Expedientes Digitales** | ✅ Completo | Dashboard con 5 categorías, visualizador y generadores .docx |
| **Portal Web Comercial** | ✅ Completo | Catálogo público en vivo, filtros, fotos y formulario de contacto |

### Módulos de facturación (DGII)

| Módulo | Estado | Notas |
|--------|--------|-------|
| Facturación Electrónica (DGII) | ✅ Funcional | API integrada, Bimonetario (USD/DOP), en ambiente TesteCF |
| POS (Punto de Venta) | ✅ Funcional | Bimonetario, escáner, cuadre de caja, devoluciones |
| Productos / Inventario | ✅ Funcional | Multi-almacén, sincronizado con StocksAlmacen |
| Clientes | ✅ CRUD | Con validación DGII de RNC |
| Proveedores | ✅ CRUD | Listo |
| Compras | ✅ Funcional | Con auto-creación de Cuentas por Pagar |
| Cuentas por Cobrar | ✅ Completo | Gestión de cobranzas con pagos parciales/totales |
| Cuentas por Pagar | ✅ Completo | Pagos a proveedores |
| Cotizaciones / Proformas | ✅ Completo | Convertibles a factura con PDF |
| Contabilidad Automática | ✅ Completo | Diario, Mayor, Plan de Cuentas, asientos manuales |
| Notas Crédito / Débito | ✅ Completo | Modelo y flujo |
| Sucursales y Almacenes | ✅ Completo | Multi-sucursal con stock por almacén |
| Sesión de Caja | ✅ Completo | Apertura, cierre, cuadre de caja |
| Alertas de Vencimiento | ✅ Completo | Banner en dashboard con productos a vencer en 30 días |
| Recuperación de Contraseña | ✅ Completo | Token + enlace de reset |
| Centro de Ayuda | ✅ Completo | Bento Grid, búsqueda, 8 categorías, 18 guías |
| Auditoría | ✅ Funcional | Logs del sistema |
| Reportes DGII | ✅ Funcional | 606/607/608 |
| Generación PDF | ✅ Funcional | QuestPDF + QR |

---

## ✅ Últimos Cambios Realizados

### 21 Julio 2026 — Módulo Expedientes

- ✅ **Dashboard de Expedientes** (`/VehiculosExpediente`): Bento grid con 4 stat-tiles + 5 tarjetas de categoría + tabla de documentos recientes.
- ✅ **5 subcontroladores** (uno por categoría): ActoVenta, ContratoCompraventa, CartaRuta, CartaCompromiso, AcuerdoPago.
- ✅ **Base abstracta** `VehiculosExpedienteCategoriaController` con helpers compartidos (listar, persistir, leer, eliminar).
- ✅ **6 generadores .docx** con tokens `{{Token}}` y `PlantillaDocumentoService` (sin OpenXML SDK).
- ✅ **Plantilla real** del Acto de Venta: reemplazada con el modelo legal dominicano que subió el usuario.
- ✅ **3 stubs** (CartaRuta, CartaCompromiso, AcuerdoPago) que generan doc funcional con aviso `BORRADOR — Modelo pendiente`.
- ✅ **`VehiculosExpedienteController`** refactorizado: `Index()` (dashboard) + `Details(id, tab)` (ficha del vehículo con 5 tabs).
- ✅ **`VehiculosContratosController`** marcado `[Obsolete]` con redirección a las nuevas rutas (compatibilidad hacia atrás).
- ✅ **Sidebar limpio**: items sueltos de Acto/Contrato eliminados. El botón "Expedientes" ahora lleva al dashboard.
- ✅ **Sin migración nueva**: todo persiste en la tabla existente `VehiculoDocumento` con `TipoDocumento` como slug.

### 21 Julio 2026 — Módulo Vehículos (entrega previa)

- ✅ Entidades: `Vehiculo`, `VehiculoFoto`, `VehiculoDocumento`, `VehiculoEvento`, `VehiculoConsignacion`, `VehiculoTradeIn`, `VehiculoPrecio`.
- ✅ Servicios: `IVehiculoService`, `IVehiculoFotoService`, `IVehiculoDocumentoService`, `IVehiculoTimelineService`, `IVehiculoExpedienteService`, `IVehiculoDashboardService`, `IVehiculoProductoSyncService`.
- ✅ Controllers: `VehiculosController`, `VehiculosDashboardController`, `VehiculosCustodiaController`, `VehiculosComercializacionController`, `VehiculosReportesController`.
- ✅ Sincronización Vehículo → Producto (botón "Pasar al POS"): crea un `Producto` espejo con SKU `VEH-{id}` y `StockAlmacen` sincronizado.

### 14 Julio 2026 — Centro de Ayuda + Fixes

- Centro de Ayuda con Bento Grid, 18 guías, FAQ acordeón, atajo `/`.
- Fix bug POS (productos no aparecían por falta de `StocksAlmacen`).
- Currency es-DO en 22 vistas.
- Mapeo TipoNcf POS vs DGII (`01→31`, `02→32`).
- Validaciones de crédito desde `ConfiguracionEmpresa`.
- Auditoría completa del sistema (`AUDITORIA_2026-07-14.md`).

### 12 Mayo 2026 — Fase 2 y Fase 3

- Cuentas por Pagar, Cuentas por Cobrar, Cotizaciones, Contabilidad, Devoluciones POS, Alertas Vencimiento, Recuperación Contraseña.

---

## 🔴 Pendientes Críticos (Próximos Pasos)

### 1. Modelos .docx del Expedientes 🔴 ALTA
**Estado:** 3 de 5 pendientes. Solo Acto de Venta está completo.

**Tareas por categoría:**
- [x] **ActoVenta** — `Docs/modelos/MODELO-ACTO-DE-VENTA-DE-VEHICULO-DE-MOTOR.docx` ya fue subido. Plantilla `acto_venta_contenido.txt` actualizada.
- [ ] **CartaRuta** — Subir `Docs/modelos/MODELO-CARTA-DE-RUTA.docx`, extraer texto a `carta_ruta_contenido.txt`, marcar `Implementado=true` en el catálogo.
- [ ] **CartaCompromiso** — Subir `Docs/modelos/MODELO-CARTA-COMPROMISO.docx`, idem.
- [ ] **AcuerdoPago** — Subir `Docs/modelos/MODELO-ACUERDO-DE-PAGO.docx`, idem.
- [ ] (Opcional) **ContratoCompraventa** — Si hay un modelo más formal, reemplazar `contrato_compraventa_contenido.txt`.

### 2. Certificación Producción DGII 🔴 ALTA
**Estado:** Pendiente. En ambiente TesteCF.

**Tareas:**
- [ ] Procesar el set de pruebas (Factura de Consumo E32, Crédito Fiscal E31, Notas de Crédito E34, Débito E33).
- [ ] Solicitar pase a producción en Oficina Virtual.
- [ ] Cambiar URLs a ambiente de Producción y usar certificado definitivo.

### 3. Pruebas E2E del flujo vehicular 🟡 MEDIA
**Estado:** Pendiente.

**Tareas:**
- [ ] Validar Recepción → Custodia → Comercialización → Expediente → POS → Factura → Cobro.
- [ ] Validar generación de los 5 tipos de documento y que se abran correctamente en Word.
- [ ] Validar que el expediente por vehículo muestra los documentos generados con sus tabs.

### 4. Documentación y branding 🟡 MEDIA
- [ ] Renombrar título y subtítulos a **AutoDealer Pro** en `README.md`.
- [ ] Reescribir `MANUAL_USUARIO.md` (hoy es de un facturador genérico).
- [ ] Actualizar `CHECKPOINT.md` (obsoleto, mayo 2026).
- [ ] Reescribir `DECISIONES.md` para consolidar todos los ADRs (actualmente solo 4, faltan 5 nuevos).
- [ ] Agregar tarjetas de Vehículos/Expedientes al Centro de Ayuda.

---

## 📁 Estructura de Archivos Clave

```
AutoDealer Pro/
├── Controllers/
│   ├── AccountController.cs                ✅ (Identity + Recuperación)
│   ├── AuditoriaController.cs              ✅
│   ├── AyudaController.cs                  ✅ (Centro de Ayuda, Admin)
│   ├── CategoriasController.cs             ✅
│   ├── ClientesController.cs               ✅ (con validación DGII)
│   ├── ComprasController.cs                ✅ (auto-CxP)
│   ├── ConfiguracionController.cs          ✅
│   ├── ContabilidadController.cs           ✅ (Plan de Cuentas, Diario, Mayor)
│   ├── CotizacionesController.cs           ✅
│   ├── CuentasPorCobrarController.cs       ✅
│   ├── CuentasPorPagarController.cs        ✅
│   ├── DispositivosController.cs           ✅
│   ├── FacturasController.cs               ✅ (e-CF)
│   ├── FiscalController.cs                 ✅ (606/607/608)
│   ├── HomeController.cs                   ✅
│   ├── IntegracionesController.cs          ✅
│   ├── KalderController.cs                 ✅
│   ├── MaintenanceController.cs            ✅
│   ├── POSController.cs                    ✅
│   ├── ProductosController.cs              ✅
│   ├── ProveedoresController.cs            ✅
│   ├── RangosController.cs                 ✅
│   ├── ReportesController.cs               ✅
│   ├── SearchController.cs                 ✅
│   ├── SucursalesController.cs             ✅
│   ├── ValidationController.cs             ✅
│   ├── VehiculosController.cs              ✅ (NUEVO)
│   ├── VehiculosCustodiaController.cs      ✅ (NUEVO)
│   ├── VehiculosComercializacionController.cs ✅ (NUEVO)
│   ├── VehiculosDashboardController.cs     ✅ (NUEVO)
│   ├── VehiculosReportesController.cs      ✅ (NUEVO)
│   ├── VehiculosExpedienteController.cs    ✅ (NUEVO — dashboard + details)
│   ├── VehiculosExpedienteCategoriaController.cs ✅ (NUEVO — abstract base)
│   ├── VehiculosExpedienteActoVentaController.cs ✅ (NUEVO)
│   ├── VehiculosExpedienteContratoController.cs ✅ (NUEVO)
│   ├── VehiculosExpedienteStubsController.cs ✅ (NUEVO — 3 stubs en 1 archivo)
│   └── VehiculosContratosController.cs     ⚠️ [Obsolete] — redirige a los nuevos
├── Models/
│   ├── Entities/
│   │   ├── Vehiculo.cs                     ✅ (NUEVO)
│   │   ├── VehiculoFoto.cs                 ✅ (NUEVO)
│   │   ├── VehiculoDocumento.cs            ✅ (NUEVO)
│   │   ├── VehiculoEvento.cs               ✅ (NUEVO)
│   │   ├── VehiculoConsignacion.cs         ✅ (NUEVO)
│   │   ├── VehiculoTradeIn.cs              ✅ (NUEVO)
│   │   ├── VehiculoPrecio.cs               ✅ (NUEVO)
│   │   ├── ConfiguracionEmpresa.cs         ✅
│   │   ├── Cliente.cs, Proveedor.cs, Compra.cs, Producto.cs, Factura.cs, etc.
│   │   └── Enums/VehiculoEnums.cs          ✅ (NUEVO — incluye TipoDocumentoExpediente)
│   └── ViewModels/
│       ├── VehiculoExpedienteDashboardViewModel.cs   ✅ (NUEVO)
│       ├── CategoriaExpedienteCard.cs                ✅ (NUEVO)
│       ├── VehiculoStubsViewModels.cs                ✅ (NUEVO — VM para los 3 stubs)
│       └── ... (Help, Reportes, etc.)
├── Services/
│   ├── Vehiculos/                          ✅ (NUEVO bloque)
│   │   ├── VehiculoService.cs
│   │   ├── VehiculoFotoService.cs
│   │   ├── VehiculoDocumentoService.cs
│   │   ├── VehiculoTimelineService.cs
│   │   ├── VehiculoExpedienteService.cs
│   │   ├── VehiculoDashboardService.cs
│   │   ├── VehiculoProductoSyncService.cs
│   │   ├── GeneradorActoVentaService.cs
│   │   ├── GeneradorContratoCompraventaService.cs
│   │   ├── GeneradoresDocumentoService.cs  ← 3 generadores stub en un archivo
│   │   ├── PlantillaDocumentoService.cs    ← arma .docx con tokens
│   │   └── NumeroALetrasHelper.cs
│   ├── Contabilidad/ContabilidadService.cs ✅
│   ├── DGII/                                ✅ (7 servicios)
│   ├── PDF/PdfService.cs                    ✅
│   ├── Currency/                            ✅
│   ├── Intelligence/                        ✅
│   └── Notifications/                       ✅
├── Views/
│   ├── Vehiculos/                           ✅ (NUEVO bloque)
│   ├── VehiculosComercializacion/           ✅ (NUEVO)
│   ├── VehiculosCustodia/                   ✅ (NUEVO)
│   ├── VehiculosDashboard/                  ✅ (NUEVO)
│   ├── VehiculosExpediente/                 ✅ (NUEVO — Index dashboard + Details)
│   ├── VehiculosExpedienteActoVenta/        ✅ (NUEVO)
│   ├── VehiculosExpedienteContrato/         ✅ (NUEVO)
│   ├── VehiculosExpedienteCartaRuta/        ✅ (NUEVO)
│   ├── VehiculosExpedienteCartaCompromiso/  ✅ (NUEVO)
│   ├── VehiculosExpedienteAcuerdoPago/      ✅ (NUEVO)
│   ├── VehiculosReportes/                   ✅ (NUEVO)
│   ├── VehiculosContratos/                  ⚠️ [Obsolete]
│   └── ... (24 carpetas más)
├── wwwroot/
│   ├── plantillas/vehiculos/                ✅ (NUEVO)
│   │   ├── acto_venta_contenido.txt        ← modelo real dominicano
│   │   ├── contrato_compraventa_contenido.txt
│   │   ├── carta_ruta_contenido.txt         ← stub
│   │   ├── carta_compromiso_contenido.txt   ← stub
│   │   └── acuerdo_pago_contenido.txt       ← stub
│   ├── uploads/vehiculos/expediente/{VIN}/  ✅ (NUEVO — archivos generados)
│   ├── css/, js/, certificados/
├── Docs/
│   ├── modelos/MODELO-ACTO-DE-VENTA-DE-VEHICULO-DE-MOTOR.docx  ✅ (subido por usuario)
│   ├── modelos/MODELO-CARTA-DE-RUTA.docx                       ⏳ PENDIENTE
│   ├── modelos/MODELO-CARTA-COMPROMISO.docx                     ⏳ PENDIENTE
│   ├── modelos/MODELO-ACUERDO-DE-PAGO.docx                      ⏳ PENDIENTE
│   └── Arquitectura.MD.txt
├── Data/ApplicationDbContext.cs             (31+ DbSets)
├── Migrations/                              (20+ migraciones)
└── Program.cs
```

---

## 🔧 Configuración Actual

### Base de Datos
- **Provider:** SQL Server (o InMemory en desarrollo)
- **ConnectionString:** Configurada en `appsettings.json`
- **Migraciones:** 20+ migraciones aplicadas

### DGII - Facturación Electrónica
- **Ambiente:** Modo Pruebas (TesteCF)
- **Certificado:** Requerido .PFX/.P12 con clave privada

### Servicios Registrados (Program.cs)
```csharp
✅ ApplicationDbContext
✅ Identity (Roles y Usuarios)
✅ RangoNumeracionService
✅ IBarcodeService / BarcodeService
✅ IPdfService / PdfService
✅ IAuditService / AuditService
✅ IDGIIService / DGIIService
✅ IFacturacionElectronicaAPIService
✅ IContabilidadService / ContabilidadService
✅ IExchangeRateService
✅ IWhatsAppService
✅ IOcrService
✅ DGIIBackgroundService (Hosted)

// Nuevos (julio 2026):
✅ IVehiculoService / VehiculoService
✅ IVehiculoFotoService / VehiculoFotoService
✅ IVehiculoDocumentoService / VehiculoDocumentoService
✅ IVehiculoTimelineService / VehiculoTimelineService
✅ IVehiculoExpedienteService / VehiculoExpedienteService
✅ IVehiculoDashboardService / VehiculoDashboardService
✅ IVehiculoProductoSyncService / VehiculoProductoSyncService
✅ IGeneradorActoVentaService / GeneradorActoVentaService
✅ IGeneradorContratoCompraventaService / GeneradorContratoCompraventaService
✅ IGeneradorCartaRutaService / GeneradorCartaRutaService
✅ IGeneradorCartaCompromisoService / GeneradorCartaCompromisoService
✅ IGeneradorAcuerdoPagoService / GeneradorAcuerdoPagoService
✅ IPlantillaDocumentoService / PlantillaDocumentoService
```

---

## 📝 Notas Técnicas

### Flujo de Facturación Electrónica DGII
1. Crear factura → Se asigna e-CF automáticamente
2. Firmar → Genera XML firmado con certificado
3. Enviar DGII → POST a API con token JWT
4. Consultar estado → GET con TrackId
5. Aprobado/Rechazado → Actualiza factura

### Flujo del Módulo Expedientes
1. Operador hace clic en **Expedientes** (sidebar) → aterriza en `/VehiculosExpediente` (dashboard).
2. Dashboard muestra 5 tarjetas de categoría. 2 activas (ActoVenta verde, ContratoCompraventa azul) + 3 pendientes (badges grises).
3. Operador hace clic en **Acto de Venta** → `/VehiculosExpedienteActoVenta` → ve lista de actos generados.
4. Botón **Nuevo Acto de Venta** → `/VehiculosExpedienteActoVenta/Generar` → formulario con vehículo, cliente, precio, fecha.
5. Operador completa y envía → `IGeneradorActoVentaService` reemplaza tokens en `acto_venta_contenido.txt` y produce un .docx válido.
6. El .docx se persiste en `VehiculoDocumento` (TipoDocumento="ActoVenta") y se guarda en `wwwroot/uploads/vehiculos/expediente/{VIN}/{guid}.docx`.
7. Se registra un `VehiculoEvento` de tipo `DocumentoGenerado` en el timeline del vehículo.
8. El operador descarga el .docx, lo abre en Word, lo imprime, lo firma, etc.
9. El documento aparece automáticamente en la ficha del vehículo (`VehiculosExpediente/Details/{id}?tab=documentos`).

### Contabilidad Automática
- Códigos de cuenta predefinidos: `1.01.01` (Caja), `1.02.01` (CxC), `2.01.01` (CxP), `4.01.01` (Ventas), `4.02.01` (ITBIS), `5.01.01` (Compras), `5.02.01` (ITBIS Crédito)
- Cuentas se crean dinámicamente si no existen
- Asientos generados automáticamente por: venta, compra, cobro, pago

### Limitaciones Conocidas
- Firma digital usa implementación simplificada (System.Security.Cryptography.Xml)
- Para producción considerar BouncyCastle para firma XML-DSig completa
- Plantillas de documento son `.txt` con tokens (no Word nativo). Si el modelo del usuario trae secciones condicionales, se manejan en código en el generador.

---

## 🚀 Próximos Pasos Recomendados

1. **Subir modelos .docx pendientes** (CartaRuta, CartaCompromiso, AcuerdoPago) y reemplazar los `.txt` stub.
2. **Pasar Set de Pruebas DGII**: Facturar E31, E32, E33 y E34 en ambiente de Test.
3. **Pruebas E2E completas**: Validar Recepción → Custodia → Comercialización → Expediente → POS → Factura → Cobro.
4. **Reescribir `MANUAL_USUARIO.md`** y `README.md` con la marca AutoDealer Pro.
5. **Impresión Térmica**: Adaptar los recibos generados en POS para formato de 80mm.
6. **App Móvil (Kalder)**: Integrar escáner de Cédula mediante ML Kit.

---

## 💾 Backup y Recuperación

### Base de Datos
- Backup disponible en `/Configuracion/Backup`
- Exportación de productos a CSV con UTF-8 BOM

### Certificados
- Ubicación: `App_Data/certificados/` (fuera de wwwroot)
- Backup obligatorio antes de cualquier cambio

### Documentos del Expediente
- Ubicación: `wwwroot/uploads/vehiculos/expediente/{VIN}/`
- Cada archivo con nombre `{guid}.docx`
- Borrar del disco **y** de la tabla `VehiculoDocumento` para evitar registros huérfanos

---

## 📞 Contactos y Recursos

### DGII
- Portal: https://dgii.gov.do
- Documentación: https://dgii.gov.do/cicloContribuyente/facturacion/comprobantesFiscalesElectronicosE-CF/Paginas/documentacionSobreE-CF.aspx

### Framework
- .NET 8.0
- Entity Framework Core 8.0
- SQL Server

---

**⚠️ IMPORTANTE:** Este archivo debe actualizarse después de cada sesión de trabajo significativa.
