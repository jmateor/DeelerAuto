using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    public class VehiculoVentaWizardViewModel
    {
        // === Datos del Vehículo a Vender ===
        public int VehiculoId { get; set; }
        public string VIN { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public int Anio { get; set; }
        public string Color { get; set; } = string.Empty;
        public string Placa { get; set; } = string.Empty;
        public string EstadoActual { get; set; } = string.Empty;
        public decimal PrecioCompraBase { get; set; }
        public decimal TotalGastosReacondicionamiento { get; set; }
        public decimal CostoTotalReal { get; set; }
        public decimal? PrecioLista { get; set; }
        public decimal? PrecioSugerido { get; set; }

        // === PASO 1: Cliente & Vendedor ===
        [Display(Name = "Cliente Existente")]
        public int? ClienteId { get; set; }

        [Display(Name = "¿Crear Nuevo Cliente?")]
        public bool CrearNuevoCliente { get; set; } = false;

        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string? NuevoClienteNombre { get; set; }

        [StringLength(100)]
        [Display(Name = "Apellido")]
        public string? NuevoClienteApellido { get; set; }

        [StringLength(20)]
        [Display(Name = "Tipo de Documento")]
        public string NuevoClienteTipoDocumento { get; set; } = "Cedula"; // Cedula, RNC, Pasaporte

        [StringLength(20)]
        [Display(Name = "Cédula / RNC")]
        public string? NuevoClienteRncCedula { get; set; }

        [StringLength(50)]
        [Display(Name = "Teléfono / WhatsApp")]
        public string? NuevoClienteTelefono { get; set; }

        [EmailAddress]
        [StringLength(150)]
        [Display(Name = "Correo Electrónico")]
        public string? NuevoClienteEmail { get; set; }

        [StringLength(250)]
        [Display(Name = "Dirección")]
        public string? NuevoClienteDireccion { get; set; }

        [Required(ErrorMessage = "Debe seleccionar el vendedor responsable")]
        [Display(Name = "Asesor / Vendedor")]
        public string VendedorUsuarioId { get; set; } = string.Empty;

        // === PASO 2: Estructura Financiera del Negocio ===
        [Required(ErrorMessage = "El precio de venta acordado es obligatorio")]
        [Range(0.01, 100000000.00, ErrorMessage = "Precio inválido")]
        [Display(Name = "Precio de Venta Acordado")]
        public decimal PrecioAcordado { get; set; }

        [Display(Name = "Descuento Concedido")]
        public decimal Descuento { get; set; } = 0m;

        // --- Gastos Legales y Gestoría Automotriz (DMS) ---
        [Display(Name = "¿Venta CON Gastos Legales y Gestoría?")]
        public bool CobrarGastosLegales { get; set; } = true;

        [Display(Name = "¿Incluir y Desglosar Gastos Legales en la Factura e-CF?")]
        public bool FacturarGastosLegales { get; set; } = true;

        [Display(Name = "Traspaso de Matrícula DGII (2%)")]
        public decimal GastosTraspaso { get; set; } = 0m;

        [Display(Name = "Honorarios Notaría / Acto de Venta")]
        public decimal GastosActoVenta { get; set; } = 0m;

        [Display(Name = "Carta de Ruta Provisional")]
        public decimal GastosCartaRuta { get; set; } = 0m;

        [Display(Name = "Otros Trámites Legales / Gestoría")]
        public decimal GastosOtrosLegales { get; set; } = 0m;

        public decimal TotalGastosLegales => CobrarGastosLegales
            ? (GastosTraspaso + GastosActoVenta + GastosCartaRuta + GastosOtrosLegales)
            : 0m;

        [Display(Name = "Póliza de Seguro")]
        public decimal GastosSeguro { get; set; } = 0m;

        [Display(Name = "Accesorios / Servicios Adicionales")]
        public decimal GastosAccesorios { get; set; } = 0m;

        public List<Facturapro.Models.Entities.Modelo> ModelosTradeInDisponibles { get; set; } = new();
        public FotosRecepcionViewModel FotosTradeIn { get; set; } = new();

        // --- Trade-In (Recepción de vehículo usado) ---
        [Display(Name = "¿Aplica Trade-In (Vehículo como parte de pago)?")]
        public bool TieneTradeIn { get; set; } = false;

        [StringLength(17)]
        [Display(Name = "VIN del Trade-In")]
        public string? TradeInVIN { get; set; }

        [StringLength(100)]
        [Display(Name = "Marca")]
        public string? TradeInMarca { get; set; }

        [StringLength(100)]
        [Display(Name = "Modelo")]
        public string? TradeInModelo { get; set; }

        [Display(Name = "Año")]
        public int? TradeInAnio { get; set; }

        [StringLength(50)]
        [Display(Name = "Color")]
        public string? TradeInColor { get; set; }

        [StringLength(20)]
        [Display(Name = "Placa")]
        public string? TradeInPlaca { get; set; }

        [Display(Name = "Kilometraje")]
        public int? TradeInKilometraje { get; set; }

        [StringLength(30)]
        [Display(Name = "Condición")]
        public string? TradeInCondicion { get; set; } = "Usado";

        [Display(Name = "Valor de Tasación Acordado")]
        public decimal TradeInValorTasacion { get; set; } = 0m;

        [StringLength(500)]
        [Display(Name = "Detalles / Observaciones del Trade-In")]
        public string? TradeInNotas { get; set; }

        // --- Financiamiento Bancario ---
        [Display(Name = "¿Venta con Financiamiento Bancario?")]
        public bool TieneFinanciamiento { get; set; } = false;

        [Display(Name = "Entidad Financiera / Banco")]
        public int? FinancieraId { get; set; }

        [Display(Name = "Monto a Financiar")]
        public decimal MontoFinanciado { get; set; } = 0m;

        [Display(Name = "Plazo en Meses")]
        public int PlazoMeses { get; set; } = 48; // 12, 24, 36, 48, 60, 72

        [Display(Name = "Tasa de Interés Anual (%)")]
        public decimal TasaInteresAnual { get; set; } = 14.5m;

        [Display(Name = "Cuota Mensual Estimada")]
        public decimal CuotaMensualEstimada { get; set; } = 0m;

        // --- Abono Previo por Separación ---
        public int? SeparacionId { get; set; }
        public decimal SeparacionMontoAbonado { get; set; } = 0m;
        public string? SeparacionRecibo { get; set; }

        // --- Certificado de Garantía Notarial & Comercial ---
        [Display(Name = "¿Emitir Certificado de Garantía?")]
        public bool EmitirGarantia { get; set; } = true;

        [Display(Name = "Tipo de Cobertura")]
        public string GarantiaCobertura { get; set; } = "Motor & Transmisión";

        [Display(Name = "Meses de Garantía")]
        public int GarantiaMeses { get; set; } = 3;

        [Display(Name = "Límite de Kilometraje (km)")]
        public int GarantiaKm { get; set; } = 5000;

        // --- Pagos Directos del Cliente ---
        [Display(Name = "Efectivo en Caja")]
        public decimal MontoEfectivo { get; set; } = 0m;

        [Display(Name = "Transferencia Bancaria")]
        public decimal MontoTransferencia { get; set; } = 0m;

        [StringLength(100)]
        [Display(Name = "Referencia de Transferencia")]
        public string? ReferenciaTransferencia { get; set; }

        [Display(Name = "Tarjeta de Crédito / Débito")]
        public decimal MontoTarjeta { get; set; } = 0m;

        [StringLength(50)]
        [Display(Name = "Nº Aprobación Tarjeta")]
        public string? NumeroAprobacionTarjeta { get; set; }

        [Display(Name = "Cheque")]
        public decimal MontoCheque { get; set; } = 0m;

        [StringLength(50)]
        [Display(Name = "Nº de Cheque")]
        public string? NumeroCheque { get; set; }

        // === PASO 3: Facturación Fiscal e-CF DGII o Interna ===
        [Required]
        [Display(Name = "Modalidad de Facturación / Comprobante")]
        public string TipoECF { get; set; } = "32"; // "00" = Sin Comprobante Fiscal (Interna), "32" = Consumo (E32), "31" = Crédito Fiscal (E31)

        [Display(Name = "¿Generar Comprobante Fiscal Electrónico?")]
        public bool GenerarFacturaFiscal { get; set; } = true;

        [Display(Name = "¿El cliente tiene RNC fiscal?")]
        public bool ClienteTieneRnc { get; set; } = false;

        [Display(Name = "¿Generar Documentos Legales Automáticos (.docx)?")]
        public bool GenerarDocumentosLegales { get; set; } = true;

        [StringLength(1000)]
        [Display(Name = "Observaciones de la Venta")]
        public string? ObservacionesVenta { get; set; }

        // === Listas para Selects ===
        public List<Cliente> ClientesDisponibles { get; set; } = new();
        public List<ApplicationUser> VendedoresDisponibles { get; set; } = new();
        public List<Financiera> FinancierasDisponibles { get; set; } = new();
        public List<Marca> MarcasDisponibles { get; set; } = new();
    }

    public class ResultadoCierreVentaDto
    {
        public bool Success { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public int FacturaId { get; set; }
        public string NumeroFactura { get; set; } = string.Empty;
        public string? eNCF { get; set; }
        public int VehiculoId { get; set; }
        public string VIN { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public decimal TotalVenta { get; set; }
        public int? VehiculoTradeInId { get; set; }
        public string? TradeInVIN { get; set; }
        public int DocumentosLegalesGenerados { get; set; }
        public List<VehiculoDocumento> Documentos { get; set; } = new();
    }
}
