using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.Entities.Enums;

namespace Facturapro.Models.ViewModels
{
    // ========================================================================
    // DASHBOARD
    // ========================================================================

    /// <summary>
    /// KPIs + gráficos para el dashboard principal de Comisiones.
    /// </summary>
    public class ComisionDashboardViewModel
    {
        public DateTime Desde { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime Hasta { get; set; } = DateTime.Today;

        // KPIs principales
        public decimal TotalPendiente { get; set; }
        public decimal TotalPagadoPeriodo { get; set; }
        public int CantidadCalculosPendientes { get; set; }
        public int CantidadCalculosPagadosPeriodo { get; set; }
        public int CantidadCalculosCanceladosPeriodo { get; set; }

        // Top vendedor del período
        public string? TopVendedorNombre { get; set; }
        public decimal? TopVendedorMonto { get; set; }

        // Distribución por estado (para doughnut)
        public List<ComisionEstadoKpi> DistribucionPorEstado { get; set; } = new();
        public List<ComisionVendedorKpi> TopVendedores { get; set; } = new();

        // Últimos pagos
        public List<ComisionPagoResumen> UltimosPagos { get; set; } = new();
    }

    public class ComisionEstadoKpi
    {
        public string Estado { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal Monto { get; set; }
    }

    public class ComisionVendedorKpi
    {
        public string UsuarioId { get; set; } = string.Empty;
        public string NombreVendedor { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int CantidadCalculos { get; set; }
    }

    public class ComisionPagoResumen
    {
        public int Id { get; set; }
        public DateTime FechaPago { get; set; }
        public decimal MontoTotal { get; set; }
        public string VendedorNombre { get; set; } = string.Empty;
        public string PagadoPorNombre { get; set; } = string.Empty;
        public string MetodoPago { get; set; } = string.Empty;
        public int CantidadComisiones { get; set; }
    }

    // ========================================================================
    // REGLAS
    // ========================================================================

    /// <summary>
    /// Form de creación / edición de reglas de comisión por vendedor.
    /// </summary>
    public class ComisionReglaViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El vendedor es obligatorio")]
        [Display(Name = "Vendedor")]
        public string UsuarioId { get; set; } = string.Empty;

        [Required(ErrorMessage = "El porcentaje es obligatorio")]
        [Range(0.01, 100, ErrorMessage = "El porcentaje debe estar entre 0.01% y 100%")]
        [Display(Name = "Porcentaje")]
        [DisplayFormat(DataFormatString = "{0:F2}", ApplyFormatInEditMode = true)]
        public decimal Porcentaje { get; set; } = 3.00m;

        [Required(ErrorMessage = "La fecha de inicio de vigencia es obligatoria")]
        [DataType(DataType.Date)]
        [Display(Name = "Vigente Desde")]
        public DateTime VigenteDesde { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Vigente Hasta (opcional)")]
        public DateTime? VigenteHasta { get; set; }

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        [StringLength(500)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        // Para el form
        public List<VendedorSelectItem> VendedoresDisponibles { get; set; } = new();

        // Vista
        public string? NombreVendedor { get; set; }
    }

    public class VendedorSelectItem
    {
        public string Id { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal? PorcentajeVigente { get; set; }
    }

    public class ComisionReglaListViewModel
    {
        public List<ComisionReglaViewModel> ReglasVigentes { get; set; } = new();
        public List<ComisionReglaViewModel> ReglasHistoricas { get; set; } = new();
    }

    // ========================================================================
    // CÁLCULOS (LISTADO)
    // ========================================================================

    public class ComisionCalculoViewModel
    {
        public int Id { get; set; }
        public int FacturaId { get; set; }
        public string? NumeroFactura { get; set; }
        public string? Ecnf { get; set; }
        public int? VehiculoId { get; set; }
        public string? VehiculoResumen { get; set; }   // "Toyota Corolla 2024 (VIN=...)"
        public string VendedorUsuarioId { get; set; } = string.Empty;
        public string VendedorNombre { get; set; } = string.Empty;
        public decimal PrecioBase { get; set; }
        public decimal PorcentajeAplicado { get; set; }
        public decimal MontoComision { get; set; }
        public EstadoComision Estado { get; set; }
        public string EstadoNombre => Estado switch
        {
            EstadoComision.Pendiente => "Pendiente",
            EstadoComision.Pagada => "Pagada",
            EstadoComision.Cancelada => "Cancelada",
            _ => "Desconocido"
        };
        public string EstadoBadgeClass => Estado switch
        {
            EstadoComision.Pendiente => "bg-warning",
            EstadoComision.Pagada => "bg-success",
            EstadoComision.Cancelada => "bg-secondary",
            _ => "bg-light"
        };
        public DateTime FechaCalculo { get; set; }
        public DateTime? FechaCancelacion { get; set; }
        public string? MotivoCancelacion { get; set; }
        public string? DetalleCalculo { get; set; }
    }

    public class ComisionFiltroViewModel
    {
        [Display(Name = "Vendedor")]
        public string? VendedorUsuarioId { get; set; }

        [Display(Name = "Estado")]
        public EstadoComision? Estado { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Desde")]
        public DateTime? Desde { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Hasta")]
        public DateTime? Hasta { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public int Total { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)Total / PageSize);
        public List<ComisionCalculoViewModel> Calculos { get; set; } = new();
        public List<VendedorSelectItem> Vendedores { get; set; } = new();

        public bool EsVendedor { get; set; }     // se setea en el controller
    }

    // ========================================================================
    // PAGOS
    // ========================================================================

    public class ComisionPagoViewModel
    {
        public int Id { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Pago")]
        public DateTime FechaPago { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Método de Pago")]
        public string MetodoPago { get; set; } = "Transferencia";

        [StringLength(200)]
        [Display(Name = "Referencia")]
        public string? Referencia { get; set; }

        [StringLength(1000)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        public string VendedorUsuarioId { get; set; } = string.Empty;
        public string? VendedorNombre { get; set; }
        public decimal MontoTotal { get; set; }
        public int CantidadComisiones { get; set; }

        // Para Create: IDs de comisiones seleccionadas
        public List<int> ComisionCalculoIds { get; set; } = new();
        public List<ComisionCalculoViewModel> ComisionesSeleccionadas { get; set; } = new();
    }

    public class ComisionPagoListViewModel
    {
        public List<ComisionPagoViewModel> Pagos { get; set; } = new();
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public string? VendedorUsuarioId { get; set; }
        public decimal MontoTotalPeriodo { get; set; }
    }

    // ========================================================================
    // REPORTES
    // ========================================================================

    public class ComisionReporteViewModel
    {
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public List<ComisionReportePorVendedor> PorVendedor { get; set; } = new();
        public decimal TotalGeneral { get; set; }
        public int TotalCalculos { get; set; }
    }

    public class ComisionReportePorVendedor
    {
        public string VendedorUsuarioId { get; set; } = string.Empty;
        public string VendedorNombre { get; set; } = string.Empty;
        public int CantidadCalculos { get; set; }
        public decimal TotalPendiente { get; set; }
        public decimal TotalPagado { get; set; }
        public decimal TotalCancelado { get; set; }
        public decimal TotalGeneral { get; set; }
        public decimal PorcentajePromedio { get; set; }
    }
}
