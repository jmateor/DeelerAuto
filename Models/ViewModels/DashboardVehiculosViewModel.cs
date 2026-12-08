namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para el dashboard ejecutivo de vehículos (KPIs, distribuciones, alertas, flujo comercial).
    /// </summary>
    public class DashboardVehiculosViewModel
    {
        // Inventario y Estados
        public int TotalInventario { get; set; }
        public int Disponibles { get; set; }
        public int Reservados { get; set; }
        public int EnNegociacion { get; set; }
        public int EnCustodia { get; set; }
        public int ListosParaVenta { get; set; }
        public int Recibidos { get; set; }
        public int VendidosDelMes { get; set; }
        public int VendidosTotal { get; set; }

        // Métricas Financieras
        public decimal ValorInventario { get; set; }
        public decimal CostoTotalInventario { get; set; }
        public decimal MargenProyectado => Math.Max(0, ValorInventario - CostoTotalInventario);
        public decimal IngresosDelMes { get; set; }
        public decimal GananciaBrutaDelMes { get; set; }

        // Indicadores de Patio
        public int TiempoPromedioEnPatioDias { get; set; }
        public int AntiguedadPromedioDias { get; set; }

        // Semáforo de Rotación (Aging)
        public int StockFrescoCount { get; set; }      // < 30 días
        public decimal StockFrescoValor { get; set; }
        public int StockAtencionCount { get; set; }    // 30 - 60 días
        public decimal StockAtencionValor { get; set; }
        public int StockEstancadoCount { get; set; }   // > 60 días
        public decimal StockEstancadoValor { get; set; }

        // Módulos Especializados
        public int SeparacionesActivasCount { get; set; }
        public decimal SeparacionesMontoAbonadoTotal { get; set; }
        public int GarantiasVigentesCount { get; set; }
        public int ReclamosGarantiaAbiertosCount { get; set; }
        public int TestDrivesDelMesCount { get; set; }

        // Gráficos y Listas
        public Dictionary<string, int> DistribucionPorEstado { get; set; } = new();
        public Dictionary<string, int> DistribucionEstados => DistribucionPorEstado;
        public List<TopModeloItem> TopModelos { get; set; } = new();
        public List<VehiculoAlertaItem> AlertasAntiguedad { get; set; } = new();
        public List<DashboardVentaRecienteItem> UltimasVentas { get; set; } = new();
        public List<DashboardVehiculoDestacadoItem> VehiculosDestacados { get; set; } = new();
        public List<DashboardTendenciaMensualItem> TendenciaVentasMeses { get; set; } = new();
    }

    public class TopModeloItem
    {
        public string Nombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal Valor { get; set; }
    }

    public class VehiculoAlertaItem
    {
        public int Id { get; set; }
        public int VehiculoId { get; set; }
        public string VIN { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public int Anio { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int DiasEnInventario { get; set; }
        public decimal? CostoReal { get; set; }
        public decimal? PrecioVentaPublico { get; set; }
        public string? FotoPortada { get; set; }
    }

    public class DashboardVentaRecienteItem
    {
        public int FacturaId { get; set; }
        public string NumeroFactura { get; set; } = string.Empty;
        public string? eNCF { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string VehiculoDescripcion { get; set; } = string.Empty;
        public string VendedorNombre { get; set; } = string.Empty;
        public decimal TotalVenta { get; set; }
        public DateTime FechaVenta { get; set; }
    }

    public class DashboardVehiculoDestacadoItem
    {
        public int Id { get; set; }
        public string VIN { get; set; } = string.Empty;
        public string Resumen { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public int Anio { get; set; }
        public string Color { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public int Kilometraje { get; set; }
        public decimal Precio { get; set; }
        public decimal? PrecioLista { get; set; }
        public int DiasEnPatio { get; set; }
        public string? FotoPortada { get; set; }
    }

    public class DashboardTendenciaMensualItem
    {
        public string MesNombre { get; set; } = string.Empty;
        public int UnidadesVendidas { get; set; }
        public decimal MontoFacturado { get; set; }
    }
}
