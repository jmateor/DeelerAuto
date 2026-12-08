using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Entidad principal del módulo de vehículos de AutoDealer Pro.
    /// Cada vehículo es una unidad única identificada por VIN.
    /// No se mezcla con Producto (que sigue siendo para repuestos/servicios del taller).
    /// </summary>
    public class Vehiculo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El VIN es obligatorio")]
        [StringLength(17, MinimumLength = 17, ErrorMessage = "El VIN debe tener exactamente 17 caracteres")]
        [Display(Name = "VIN")]
        public string VIN { get; set; } = string.Empty;

        [StringLength(15)]
        [Display(Name = "Placa")]
        public string? Placa { get; set; }

        // === Identidad vehicular ===

        [Required]
        [Display(Name = "Marca")]
        public int MarcaId { get; set; }
        public Marca? Marca { get; set; }

        [Required]
        [Display(Name = "Modelo")]
        public int ModeloId { get; set; }
        public Modelo? Modelo { get; set; }

        [Required(ErrorMessage = "El año es obligatorio")]
        [Range(1900, 2100, ErrorMessage = "Año fuera de rango")]
        [Display(Name = "Año")]
        public int Anio { get; set; }

        [Display(Name = "Color")]
        public int? ColorId { get; set; }
        public Color? Color { get; set; }

        /// <summary>
        /// Tipo de vehículo: Sedán, SUV, Pickup, Moto, etc. Reutiliza la tabla Categorias.
        /// </summary>
        [Display(Name = "Tipo de Vehículo")]
        public int? CategoriaVehiculoId { get; set; }
        public Categoria? CategoriaVehiculo { get; set; }

        // === Datos mecánicos ===

        [StringLength(50)]
        [Display(Name = "Número de Motor")]
        public string? NumeroMotor { get; set; }

        [StringLength(50)]
        [Display(Name = "Número de Chasis")]
        public string? NumeroChasis { get; set; }

        [StringLength(20)]
        [Display(Name = "Cilindrada")]
        public string? Cilindrada { get; set; }

        [StringLength(30)]
        [Display(Name = "Transmisión")]
        public string? Transmision { get; set; }

        [StringLength(30)]
        [Display(Name = "Combustible")]
        public string? Combustible { get; set; }

        [StringLength(20)]
        [Display(Name = "Tracción")]
        public string? Traccion { get; set; }

        [Display(Name = "Kilometraje")]
        public int Kilometraje { get; set; } = 0;

        [Display(Name = "Nº Puertas")]
        public int? NumeroPuertas { get; set; }

        [Display(Name = "Nº Pasajeros")]
        public int? NumeroPasajeros { get; set; }

        // === Estado comercial ===

        [StringLength(20)]
        [Display(Name = "Condición")]
        public string Condicion { get; set; } = "Usado"; // Nuevo, Usado, Certificado

        [StringLength(20)]
        [Display(Name = "Origen")]
        public string Origen { get; set; } = "Consignacion"; // Consignacion, CompraDirecta, TradeIn, Recuperado, Financiamiento

        [Display(Name = "Proveedor/Consignatario")]
        public int? ProveedorId { get; set; }
        public Proveedor? Proveedor { get; set; }

        [Display(Name = "Cliente Propietario Anterior")]
        public int? ClientePropietarioId { get; set; }
        public Cliente? ClientePropietario { get; set; }

        // === Ubicación física ===

        [Required]
        [Display(Name = "Sucursal")]
        public int SucursalId { get; set; }
        public Sucursal? Sucursal { get; set; }

        [Required]
        [Display(Name = "Patio (Almacén)")]
        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        [StringLength(10)]
        [Display(Name = "Fila")]
        public string? Fila { get; set; }

        [StringLength(10)]
        [Display(Name = "Posición")]
        public string? Posicion { get; set; }

        [Display(Name = "Fecha de Ingreso")]
        public DateTime FechaIngreso { get; set; } = DateTime.Now;

        [Display(Name = "Fecha de Salida")]
        public DateTime? FechaSalida { get; set; }

        [Display(Name = "Fecha Liberación Estimada")]
        public DateTime? FechaLiberacionEstimada { get; set; }

        [StringLength(20)]
        [Display(Name = "Estado")]
        public string Estado { get; set; } = "Recibido"; // Recibido, EnCustodia, EnReparacion, ListoParaVenta, Disponible, Reservado, EnNegociacion, Vendido, Entregado, Retenido

        // === Precios y comisiones ===

        [Display(Name = "Precio Compra")]
        [DataType(DataType.Currency)]
        public decimal? PrecioCompra { get; set; }

        [Display(Name = "Precio Lista")]
        [DataType(DataType.Currency)]
        public decimal? PrecioLista { get; set; }

        [Display(Name = "Precio Venta Público")]
        [DataType(DataType.Currency)]
        public decimal? PrecioVentaPublico { get; set; }

        [Display(Name = "Precio Promoción")]
        [DataType(DataType.Currency)]
        public decimal? PrecioPromocion { get; set; }

        [Display(Name = "Promoción Vigente Hasta")]
        public DateTime? PromocionVigenteHasta { get; set; }

        [Display(Name = "% Comisión Vendedor")]
        public decimal? PorcentajeComisionVendedor { get; set; }

        // === Metadata ===

        [StringLength(2000)]
        [Display(Name = "Notas Generales")]
        public string? NotasGenerales { get; set; }

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        [Display(Name = "Fecha de Creación")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [StringLength(450)]
        [Display(Name = "Usuario que Recibió")]
        public string? UsuarioRecibioId { get; set; }
        public ApplicationUser? UsuarioRecibio { get; set; }

        // === Vínculos con venta y reserva ===

        [Display(Name = "Factura de Venta")]
        public int? FacturaVentaId { get; set; }
        public Factura? FacturaVenta { get; set; }

        [Display(Name = "Cotización de Reserva")]
        public int? CotizacionReservaId { get; set; }
        public Cotizacion? CotizacionReserva { get; set; }

        [Display(Name = "Fecha de Venta")]
        public DateTime? FechaVenta { get; set; }

        [Display(Name = "Fecha de Entrega")]
        public DateTime? FechaEntrega { get; set; }

        // === Propiedades calculadas de solo lectura ===

        [Display(Name = "Días en Inventario")]
        public int DiasEnInventario => (int)(DateTime.Now - FechaIngreso).TotalDays;

        [Display(Name = "Margen Bruto")]
        [DataType(DataType.Currency)]
        public decimal? MargenBruto => (PrecioVentaPublico.HasValue && PrecioCompra.HasValue)
            ? PrecioVentaPublico.Value - PrecioCompra.Value : (decimal?)null;

        [Display(Name = "Margen %")]
        public decimal? MargenPorcentaje => (PrecioVentaPublico > 0 && PrecioCompra.HasValue)
            ? Math.Round((PrecioVentaPublico.Value - PrecioCompra.Value) / PrecioVentaPublico.Value * 100, 2) : (decimal?)null;

        [Display(Name = "Total Gastos Capitalizables")]
        [DataType(DataType.Currency)]
        public decimal TotalGastosCapitalizables => Gastos?.Where(g => g.EsCapitalizableAlCosto).Sum(g => g.MontoDOP) ?? 0m;

        [Display(Name = "Total Gastos No Capitalizables")]
        [DataType(DataType.Currency)]
        public decimal TotalGastosNoCapitalizables => Gastos?.Where(g => !g.EsCapitalizableAlCosto).Sum(g => g.MontoDOP) ?? 0m;

        [Display(Name = "Total Inversión en Reacondicionamiento")]
        [DataType(DataType.Currency)]
        public decimal TotalGastos => Gastos?.Sum(g => g.MontoDOP) ?? 0m;

        [Display(Name = "Costo Total Real (Landed Cost)")]
        [DataType(DataType.Currency)]
        public decimal CostoTotalReal => (PrecioCompra ?? 0m) + TotalGastosCapitalizables;

        [Display(Name = "Margen Neto Real")]
        [DataType(DataType.Currency)]
        public decimal? MargenNetoReal => (PrecioVentaPublico.HasValue && CostoTotalReal > 0)
            ? PrecioVentaPublico.Value - CostoTotalReal : (decimal?)null;

        [Display(Name = "Margen Neto %")]
        public decimal? MargenNetoPorcentaje => (PrecioVentaPublico > 0 && CostoTotalReal > 0)
            ? Math.Round((PrecioVentaPublico.Value - CostoTotalReal) / PrecioVentaPublico.Value * 100, 2) : (decimal?)null;

        // === Propiedades de navegación ===

        public ICollection<VehiculoFoto> Fotos { get; set; } = new List<VehiculoFoto>();
        public ICollection<VehiculoDocumento> Documentos { get; set; } = new List<VehiculoDocumento>();
        public ICollection<VehiculoEvento> Eventos { get; set; } = new List<VehiculoEvento>();
        public ICollection<VehiculoGasto> Gastos { get; set; } = new List<VehiculoGasto>();
        public ICollection<VehiculoGestoriaTramite> TramitesGestoria { get; set; } = new List<VehiculoGestoriaTramite>();
        public ICollection<VehiculoTestDrive> TestDrives { get; set; } = new List<VehiculoTestDrive>();
        public ICollection<LeadVehiculo> LeadsAsociados { get; set; } = new List<LeadVehiculo>();
        public ICollection<VehiculoInspeccion> Inspecciones { get; set; } = new List<VehiculoInspeccion>();
        public ICollection<VehiculoSindicacion> Sindicaciones { get; set; } = new List<VehiculoSindicacion>();
        public ICollection<VehiculoCustodiaRegistro> RegistrosCustodia { get; set; } = new List<VehiculoCustodiaRegistro>();
        public ICollection<VehiculoSeparacion> Separaciones { get; set; } = new List<VehiculoSeparacion>();
        public ICollection<VehiculoGarantia> Garantias { get; set; } = new List<VehiculoGarantia>();
        public VehiculoConsignacion? Consignacion { get; set; }
        public VehiculoTradeIn? TradeIn { get; set; }
        public ICollection<VehiculoPrecio> HistorialPrecios { get; set; } = new List<VehiculoPrecio>();
    }
}
