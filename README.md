# 🚗 AutoDealer Pro — DMS & CRM Automotriz Integral

> **El Sistema Integral de Gestión para Dealers y Concesionarios de Vehículos más avanzado de República Dominicana**  
> **Versión:** 2.0.0 (*Grand Automotive DMS Transformation*) | **Normativa DGII / DGA:** 100% Compatible ✅ | **Pruebas:** 28/28 Pasadas ✅

![.NET 8.0](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet)
![Entity Framework](https://img.shields.io/badge/EF%20Core-8.0-512BD4?style=flat-square)
![DGII e-CF](https://img.shields.io/badge/DGII-Comprobantes%20e--CF%20(E31%2FE32)-green?style=flat-square)
![Tests](https://img.shields.io/badge/Tests-28%2F28%20Passed-success?style=flat-square)

---

## 📋 Descripción General

**AutoDealer Pro** es una plataforma tecnológica de clase empresarial diseñada exclusivamente para la administración, comercialización, peritaje, gestoría fiscal y post-venta de concesionarios y dealers de vehículos en República Dominicana.

Cubre de punta a punta todo el ciclo operativo:  
**Recepción & Peritaje SVG ➔ Costeo Real (Landed Cost) ➔ CRM & Test Drive ➔ Sindicación Multicanal ➔ Pre-Evaluación Financiera ➔ Asistente de Cierre (Deal Wizard) & Trade-In ➔ Gestoría DGII (2%) ➔ Facturación e-CF ➔ Contabilidad Autónoma**.

---

## 🌟 Módulos Principales del Sistema (DMS & CRM)

```mermaid
graph LR
    A[Patio & Inspección SVG] --> B[Landed Cost & Detailing]
    B --> C[CRM Pipeline & Test Drive]
    C --> D[Sindicación & Portales]
    D --> E[Pre-Evaluación Bancaria]
    E --> F[Deal Wizard & Trade-In]
    F --> G[Gestoría DGII 2%]
    F --> H[Facturación e-CF / Interna]
```

### 1️⃣ Costeo Real y Reacondicionamiento (*Landed Cost & Detailing*)
* **Catálogo de 10 Tipos de Gastos:** Mecánica, Pintura/Detailing, Neumáticos/Batería, Repuestos, Aduanas DGA, Flete Marítimo, Primera Placa, etc.
* **Bimonetario (DOP / USD):** Registro con tasa de cambio histórica.
* **Discriminación de Costo:** Gastos capitalizables al valor del activo vs operacionales.
* **Métricas de Rentabilidad en Tiempo Real:**
  $$\text{Costo Total Real} = \text{Precio Compra} + \text{Total Gastos Capitalizables}$$
  $$\text{Margen Neto Real (RD\$)} = \text{Precio Venta} - \text{Costo Total Real}$$

### 2️⃣ Asistente de Cierre de Venta (*Deal Wizard*) & Trade-In
* **Wizard en 4 Pasos Guiados (`/VehiculosVenta/Cerrar/{id}`):**
  * **Paso 1 (Cliente & KYC):** Selección de cliente existente con autocompletado de RNC/Cédula o alta rápida.
  * **Paso 2 (Estructura Financiera del Negocio):** Precio acordado, descuentos, gastos de traspaso DGII (2%), seguros y accesorios.
  * **Trade-In en Vivo:** Recepción de auto usado como parte de pago con auto-ingreso al inventario en procedencia `TradeIn`.
  * **Financiamiento Bancario:** Amortización francesa en tiempo real.
  * **Liquidación de Caja:** Cuadre de pagos (efectivo, transferencia, tarjeta, cheque).
  * **Paso 3 (Facturación Fiscal / Interna & Legal):** Reglas fiscales DGII automáticas y generación instantánea del paquete legal `.docx` (*Acto de Venta Notarial, Contrato Compraventa, Carta de Ruta, Acuerdo de Pago*).
  * **Paso 4 (Pantalla de Éxito):** Enlace directo al vehículo de Trade-In ingresado y descarga directa de contratos.

### 3️⃣ Gestoría de Vehículos de Motor DGII
* **Catálogo Oficial de Trámites:** Traspaso de Matrícula (2% DGII), Primera Placa, Oposiciones Prendarias (Ley 483), Levantamiento de Oposición / Carta de Saldo, Duplicados de Matrícula y Renovación de Marbetes.
* **Flujo de Vida:** `PendienteDocumentos` ➔ `DepositadoDGII` ➔ `EnRevision` ➔ `Completado` ➔ `Rechazado`.
* **Checklist Documental Notarial:** Validación de recaudos oficiales y vinculación automática de la nueva matrícula al expediente digital.

### 4️⃣ CRM Automotriz, Pipeline Kanban & Test Drive
* **Pipeline Comercial de 7 Etapas:** `NuevoLead` ➔ `Contactado` ➔ `CitaVisita` ➔ `TestDrive` ➔ `Negociacion` ➔ `Ganado` / `Perdido`.
* **Tablero Kanban Interactivo:** Arrastre de prospectos, botón de **Chat Directo de WhatsApp** y acceso rápido a Test Drive o Cierre de Venta.
* **Control de Pruebas de Manejo (Test Drive):** Verificación de licencia con fotografía, odómetro inicial/final, nivel de combustible y auto-actualización del kilometraje del vehículo.

### 5️⃣ Inspección Digital Móvil en Patio & Diagrama SVG Interactivo
* **Blueprint Vectorial de Carrocería (4 Vistas):** Frente, Posterior, Techo/Capó y Costado.
* **Marcado Táctil de Daños en Tiempo Real:** Toque directo sobre el diagrama para colocar pines de daño con severidad por color (*Amarillo = Leve, Naranja = Moderado, Rojo = Grave*) y notas periciales.
* **Checklist de 50 Puntos:** Gato hidráulico, goma de repuesto, manuales, llaves de repuesto, tuerca de seguridad, batería, etc.
* **Hoja Pericial Imprimible y Digital:** Acta pericial con los daños mapeados visualmente.

### 6️⃣ Sindicación Multicanal & Automatizaciones WhatsApp
* **Feeds Públicos XML / JSON en Vivo:**
  * `/api/sindicacion/supercarros.xml` (Feed oficial para SuperCarros.com).
  * `/api/sindicacion/facebook-catalog.xml` (Catálogo para Meta Automotive Ads en Facebook/Instagram).
  * `/api/sindicacion/corotos.json` (Feed JSON para Corotos).
* **Asistente de WhatsApp:** Plantillas dinámicas de bienvenida, confirmación de test drives, entrega de unidad y recordatorios de marbetes.

### 7️⃣ Pre-Evaluación Crediticia & Calculadora Multifinanciera
* **Calculadora Reactiva en Tiempo Real (`/SolicitudesFinanciamiento/PreEvaluacion`):** Ingreso de valor del vehículo, inicial aportado, tasa mensual de la financiera (ej: 1.30%) y plazo (ej: 48m) con cálculo instantáneo de cuota mensual por fórmula francesa o flat.
* **Tabla Comparativa de Financieras Aliadas:** Comparación simultánea de cuotas entre todos los bancos y financieras socias (Banco Popular, BHD, Scotiabank, MotorCrédito, etc.).
* **Semáforo de Capacidad de Pago (DTI):** Evaluación de relación cuota/ingreso (Verde $\le 35\%$, Amarillo $\le 45\%$, Rojo $> 45\%$).
* **Envío Inmediato por WhatsApp:** Generación del mensaje formal para el oficial de crédito de la financiera en un clic.

### 8️⃣ Facturación Fiscal Dominicana Inteligente (Reglas DGII de RNC)
* **Con RNC:** Emisión de **Factura de Crédito Fiscal Electrónica (E31 / B01)**.
* **Sin RNC (Particulares / Personas Físicas):** Emisión de **Factura de Consumo Electrónica (E32 / B02)** o **Factura Comercial Interna (Sin Comprobante Fiscal)**, evitando de forma automática rechazos por parte de la DGII.

---

## 🚀 Instalación y Ejecución

### Requisitos
* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [SQL Server](https://www.microsoft.com/sql-server) o InMemory para desarrollo.

```bash
# 1. Clonar el repositorio
git clone https://github.com/tuusuario/autodealer-pro.git
cd autodealer-pro

# 2. Restaurar paquetes
dotnet restore

# 3. Ejecutar pruebas unitarias
dotnet test tests/Facturapro.Tests/Facturapro.Tests.csproj

# 4. Iniciar la aplicación
dotnet run
```

---

## 🧪 Pruebas Automatizadas

El sistema cuenta con una suite completa de **28 pruebas unitarias** que cubren:
* Costeo real y Landed Cost (`VehiculoGastoServiceTests`).
* Liquidación de ventas y amortización bancaria (`VehiculoVentaWizardTests`).
* Reglas fiscales de RNC dominicanas (`ReglaFiscalDominicana_ValidaRNCYAsignaTipoComprobanteCorrecto`).
* Gestoría y trámites de traspaso 2% DGII (`VehiculoGestoriaServiceTests`).
* CRM, pipeline y test drive (`VehiculoCrmServiceTests`).
* Peritaje e inspección SVG (`VehiculoInspeccionServiceTests`).
* Feeds de sindicación multicanal (`VehiculoSindicacionServiceTests`).
* Pre-evaluación crediticia y comparativa multifinanciera (`PreEvaluacionFinancieraServiceTests`).
