namespace Facturapro.Models.ViewModels.Reportes
{
    /// <summary>
    /// Filtro unificado para el reporte combinado
    /// </summary>
    public class FiltroReporteViewModel
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public string? UsuarioId { get; set; }
        public int? ClienteId { get; set; }
        public int? ProductoId { get; set; }
        public int? ProveedorId { get; set; }
        public string? MetodoPago { get; set; } // "Efectivo", "Tarjeta", "Transferencia", "Cheque", "Credito"
        public string? TipoECF { get; set; }
        public string? EstadoDGII { get; set; }
    }

    /// <summary>
    /// Reporte de ventas agrupado por usuario/vendedor
    /// </summary>
    public class ReportePorUsuarioViewModel
    {
        public string UsuarioId { get; set; } = string.Empty;
        public string NombreUsuario { get; set; } = string.Empty;
        public int CantidadFacturas { get; set; }
        public decimal TotalVentas { get; set; }
        public decimal TotalEfectivo { get; set; }
        public decimal TotalTarjeta { get; set; }
        public decimal TotalTransferencia { get; set; }
        public decimal TotalCheque { get; set; }
        public decimal TotalCredito { get; set; }
        public decimal PromedioFactura => CantidadFacturas > 0 ? TotalVentas / CantidadFacturas : 0;
    }

    /// <summary>
    /// Reporte de ventas agrupado por producto
    /// </summary>
    public class ReportePorProductoViewModel
    {
        public int ProductoId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Codigo { get; set; }
        public decimal CantidadVendida { get; set; }
        public decimal TotalVentas { get; set; }
        public decimal TotalITBIS { get; set; }
        public int CantidadFacturas { get; set; }
        public decimal StockActual { get; set; }
    }

    /// <summary>
    /// Reporte de ventas por método de pago
    /// </summary>
    public class ReportePorMetodoPagoViewModel
    {
        public string MetodoPago { get; set; } = string.Empty;
        public string MetodoPagoTexto { get; set; } = string.Empty;
        public int CantidadTransacciones { get; set; }
        public decimal MontoTotal { get; set; }
        public decimal Porcentaje { get; set; }
    }

    /// <summary>
    /// Reporte de balance mensual (ventas vs compras)
    /// </summary>
    public class ReporteBalanceViewModel
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string MesNombre { get; set; } = string.Empty;
        public decimal TotalVentas { get; set; }
        public decimal TotalCompras { get; set; }
        public decimal TotalGastos { get; set; }
        public decimal Balance => TotalVentas - TotalCompras - TotalGastos;
        public decimal UtilidadBruta => TotalVentas - TotalCompras;
    }

    /// <summary>
    /// Historial de cierres de caja
    /// </summary>
    public class CierreCajaHistorialViewModel
    {
        public int SesionId { get; set; }
        public string UsuarioNombre { get; set; } = string.Empty;
        public DateTime FechaApertura { get; set; }
        public DateTime? FechaCierre { get; set; }
        public decimal MontoInicial { get; set; }
        public decimal MontoFinalCalculado { get; set; }
        public decimal? MontoFinalDeclarado { get; set; }
        public decimal? Diferencia { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int CantidadFacturas { get; set; }
        public decimal TotalVentas { get; set; }
        public string? Notas { get; set; }
    }

    /// <summary>
    /// Detalle de un cierre específico con facturas
    /// </summary>
    public class DetalleCierreViewModel : CierreCajaViewModel
    {
        public List<VentaDetalleViewModel> FacturasSesion { get; set; } = new();
    }

    /// <summary>
    /// Resultado del reporte combinado
    /// </summary>
    public class ReporteCombinadoViewModel
    {
        public FiltroReporteViewModel Filtros { get; set; } = new();
        public List<VentaDetalleViewModel> Facturas { get; set; } = new();
        public decimal TotalVentas { get; set; }
        public decimal TotalITBIS { get; set; }
        public int TotalFacturas { get; set; }

        // Listas para selects de filtros
        public List<ClienteFilterViewModel> Clientes { get; set; } = new();
        public List<UsuarioFilterViewModel> Usuarios { get; set; } = new();
        public List<ProductoFilterViewModel> Productos { get; set; } = new();
    }

    public class UsuarioFilterViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
    }

    public class ProductoFilterViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }
}
