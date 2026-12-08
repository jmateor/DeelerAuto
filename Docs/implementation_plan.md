# 🅿️ Plan de Implementación: Módulo de Custodia & Vehículos Reposeídos por Financieras

---

## 🎯 Objetivo del Módulo

Implementar una solución especializada para la **Guarda, Custodia y Control de Plazos de Vehículos Reposeídos / Incautados por Financieras**, permitiendo la recepción móvil con fotografías detalladas (*Exterior 4 vistas, Interior, Motor y Acta*), diagnóstico mecánico (*¿Prende el motor?*), control de fecha de gracia/vencimiento con semáforo, pase automático a inventario de venta en caso de impago y reportes ejecutivos para las entidades financieras aliadas.

---

## 🏗️ Arquitectura y Componentes Propuestos

```mermaid
graph TD
    A[Recepción en Patio: Vehiculo / Financiera / Deudor] --> B[Evaluación Mecánica: ¿Prende el motor? + Checklist]
    B --> C[Fotografías Guiadas: Exterior, Interior, Motor, Acta]
    C --> D[Ubicación Física: Patio, Fila, Posición]
    D --> E[Monitoreo en Tablero de Custodia con Semáforo de Vencimiento]
    E --> F{Resolución del Caso}
    F -- Pagó a la Financiera --> G[Devolución a Propietario con Acta de Salida]
    F -- Venció Plazo sin Pago --> H[Pase a Venta en Dealer con 1 Clic]
    H --> I[Comercialización, POS y Sindicación]
    E --> J[Reporte Especializado de Custodia para Financieras]
```

---

## 📁 Cambios Propuestos

### 1. Entidades y Modelo de Datos (BD)
* **`Models/Entities/VehiculoCustodiaRegistro.cs` [NEW]:**
  * `VehiculoId`, `FinancieraId`, `NumeroCasoExpediente`, `ClienteDeudorNombre`, `ClienteDeudorRncCedula`, `ClienteDeudorTelefono`.
  * `FechaIngreso`, `FechaVencimientoGracia` (fecha límite para que el cliente pague a la financiera), `FechaLiberacionReal`.
  * `EstadoCustodia` (`Vigente`, `PorVencer`, `VencidoListoParaVenta`, `DevueltoACliente`, `PasadoAVenta`).
  * `MotorEnciende` (bool), `CondicionMecanica` (string), `NivelCombustible` (string), `KilometrajeEntrada` (int).
  * `TieneLlaveOriginal`, `TieneCopiaLlave`, `TieneMatriculaOriginal`, `TieneMarbeteAlDia`.
  * `TarifaDiariaParqueo`, `DiasEnCustodia`, `MontoTotalCustodia`.
  * Rutas de fotos: `FotoExteriorFrente`, `FotoExteriorTrasera`, `FotoExteriorLateralIzq`, `FotoExteriorLateralDer`, `FotoInteriorTablero`, `FotoInteriorAsientos`, `FotoMotor`, `FotoActaIncautacion`.
  * `ObservacionesRecepcion`, `UsuarioRecibioId`, `UsuarioLiberoId`.
* **`Models/Entities/Vehiculo.cs` [MODIFY]:**
  * Agregar relación `public VehiculoCustodiaRegistro? CustodiaRegistro { get; set; }`.
* **`Data/ApplicationDbContext.cs` [MODIFY]:**
  * Agregar `public DbSet<VehiculoCustodiaRegistro> VehiculoCustodiaRegistros { get; set; }`.
* **Script SQL de migración [NEW]:**
  * `Data/Migrations/manual_Create_VehiculoCustodiaRegistros.sql` para crear la tabla en SQL Server LocalDB de forma no destructiva.

---

### 2. Servicios de Negocio
* **`Services/Vehiculos/IVehiculoCustodiaService.cs` & `VehiculoCustodiaService.cs` [NEW]:**
  * `RegistrarIngresoCustodiaAsync(...)`: Recepción con subida de fotos, cálculo de fechas y ubicación.
  * `ObtenerDashboardCustodiaAsync(...)`: Métricas de vehículos en custodia (Vigentes, Por vencer ≤5 días, Vencidos listos para venta, Devueltos).
  * `PasarAVentaAsync(int custodiaId, decimal precioVenta, string userId)`: Pasa el vehículo de custodia a inventario disponible, crea producto espejo para POS y timeline.
  * `RegistrarDevolucionAsync(int custodiaId, string notas, string userId)`: Registra la entrega al deudor que pagó a la financiera.
  * `ObtenerReporteCustodiaAsync(...)`: Listado para exportación / reportes.

---

### 3. Controladores y Vistas
* **`Controllers/VehiculosCustodiaController.cs` [MODIFY]:**
  * `Index`: Tablero bento con semáforo de estados (*Vigente*, *Por Vencer*, *Vencido Listo para Venta*), filtro por Financiera y Patio.
  * `Recepcion` (GET/POST): Formulario móvil/desktop para registrar vehículo incautado con fotos guiadas y evaluación de motor.
  * `Details`: Ficha pericial de custodia con galería de fotos (Exterior/Interior/Motor), checklist mecánico y botón de acción directa (*Pasar a Venta* o *Devolver*).
  * `PasarAVenta` (POST): Acción en 1 clic para habilitar el vehículo en venta.
  * `Devolver` (POST): Acción para registrar devolución con carta de saldo.
  * `ActaRecepcionPdf` / `Imprimir`: Hoja formal de custodia con logos, datos de la financiera y fotos.
* **`Controllers/VehiculosReportesController.cs` [MODIFY]:**
  * `Custodia`: Acción y vista de reporte de vehículos en custodia con liquidación de días y estados.
* **Vistas [NEW / MODIFY]:**
  * `Views/VehiculosCustodia/Index.cshtml` (Tablero Kanban / Bento con semáforo y filtros).
  * `Views/VehiculosCustodia/Recepcion.cshtml` (Formulario con captura de fotos y diagnóstico de motor).
  * `Views/VehiculosCustodia/Details.cshtml` (Ficha de custodia con galería de fotos e historial).
  * `Views/VehiculosReportes/Custodia.cshtml` (Reporte de flota en custodia con exportación).

---

### 4. Menú de Navegación y Centro de Ayuda
* En [`_Layout.cshtml`](file:///f:/proyecto/ModificadoFacturaPro/AutoDealer%20Pro/Views/Shared/_Layout.cshtml): Acceso directo a **Custodia & Reposeídos Financieras**.
* En [`AyudaController.cs`](file:///f:/proyecto/ModificadoFacturaPro/AutoDealer%20Pro/Controllers/AyudaController.cs): Guía dedicada para recepción fotográfica y pase a venta.

---

## 🧪 Plan de Verificación

1. **Base de Datos:** Ejecutar el script SQL para crear `VehiculoCustodiaRegistros` y verificar creación.
2. **Build C#:** Ejecutar `dotnet build` para asegurar 0 errores de compilación.
3. **Pruebas Unitarias:** Ejecutar `dotnet test` y agregar pruebas unitarias para `VehiculoCustodiaService`.
4. **Prueba Funcional:**
   - Registrar un vehículo reposeído de "Banco Popular" con motor que prende, 4 fotos y fecha de vencimiento a 15 días.
   - Verificar cálculo de días y semáforo verde "Vigente".
   - Simular vehículo vencido y ejecutar acción "Pasar a la Venta" para confirmar que pasa a `Disponible` y se activa en el POS.
   - Verificar reporte en `/VehiculosReportes/Custodia`.
