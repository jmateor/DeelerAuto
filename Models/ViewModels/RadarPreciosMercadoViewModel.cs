using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    public class RadarPreciosMercadoViewModel
    {
        public List<VehiculoPrecioBenchmarkItem> Vehiculos { get; set; } = new();

        // KPIs Globales de Competitividad
        public int TotalVehiculos { get; set; }
        public int MuyCompetitivosCount { get; set; }
        public int EnRangoCount { get; set; }
        public int SobreprecioCount { get; set; }
        public int MargenRiesgoCount { get; set; }
        public decimal MargenPromedioPorcentaje { get; set; }
        public decimal ValorTotalInventario { get; set; }
        public decimal CostoTotalInventario { get; set; }
        public decimal GananciaProyectadaTotal { get; set; }

        // Filtros Activos
        public string? Buscar { get; set; }
        public int? MarcaId { get; set; }
        public int? Anio { get; set; }
        public string? Competitividad { get; set; }

        // Listas para desplegables de filtro
        public List<Marca> MarcasDisponibles { get; set; } = new();
        public List<int> AniosDisponibles { get; set; } = new();
    }

    public class VehiculoPrecioBenchmarkItem
    {
        public int VehiculoId { get; set; }
        public string VIN { get; set; } = string.Empty;
        public string Placa { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public int Anio { get; set; }
        public string? Color { get; set; }
        public int Kilometraje { get; set; }
        public string? Combustible { get; set; }
        public string? Transmision { get; set; }
        public string? FotoPortada { get; set; }
        public int DiasEnPatio { get; set; }
        public string Estado { get; set; } = "Disponible";

        // Estructura Financiera del Dealer
        public decimal PrecioCompra { get; set; }
        public decimal TotalGastos { get; set; }
        public decimal CostoTotal { get; set; }
        public decimal? PrecioLista { get; set; }
        public decimal PrecioVentaPublico { get; set; }
        public DateTime? PromocionVigenteHasta { get; set; }

        // Rentabilidad Dealer
        public decimal MargenMonto { get; set; }
        public decimal MargenPorcentaje { get; set; }

        // Benchmark de Mercado Dominicano
        public decimal PrecioMercadoMinimo { get; set; }
        public decimal PrecioMercadoPromedio { get; set; }
        public decimal PrecioMercadoMaximo { get; set; }

        // Comparativa vs Mercado
        public decimal DiferenciaMercadoMonto { get; set; }
        public decimal DiferenciaMercadoPorcentaje { get; set; }

        // Clasificación: "MuyCompetitivo", "EnRango", "Sobreprecio", "MargenRiesgo"
        public string ClasificacionCompetitividad { get; set; } = "EnRango";
        public string BadgeClass { get; set; } = "bg-warning";
        public string BadgeTexto { get; set; } = "En Rango";
        public string Explicacion { get; set; } = string.Empty;

        // Enlaces de búsqueda en vivo en portales dominicanos
        public string UrlSuperCarros { get; set; } = string.Empty;
        public string UrlCorotos { get; set; } = string.Empty;
        public string UrlFacebookMarketplace { get; set; } = string.Empty;
        public string UrlMercadoLibre { get; set; } = string.Empty;
    }

    public class AjustarPrecioMercadoRequest
    {
        public int VehiculoId { get; set; }
        public decimal NuevoPrecioVenta { get; set; }
        public decimal? PrecioLista { get; set; }
        public DateTime? PromocionHasta { get; set; }
        public string? Motivo { get; set; }
    }

    public class TasadorMercadoSimuladorRequest
    {
        public string? Marca { get; set; }
        public string? Modelo { get; set; }
        public int Anio { get; set; }
        public int Kilometraje { get; set; }
        public string Condicion { get; set; } = "Excelente"; // Excelente, Buena, Regular
        public decimal? CostoEstimadoReparaciones { get; set; }
    }

    public class TasadorMercadoSimuladorResult
    {
        public string VehiculoResumen { get; set; } = string.Empty;
        public decimal PrecioMercadoPromedio { get; set; }
        public decimal PrecioMercadoMinimo { get; set; }
        public decimal PrecioMercadoMaximo { get; set; }
        public decimal PrecioCompraSugerido { get; set; }
        public decimal PrecioVentaRecomendado { get; set; }
        public decimal MargenEstimadoMonto { get; set; }
        public decimal MargenEstimadoPorcentaje { get; set; }
        public string RecomendacionEstrategica { get; set; } = string.Empty;
        public string UrlSuperCarros { get; set; } = string.Empty;
        public string UrlCorotos { get; set; } = string.Empty;
        public string UrlFacebookMarketplace { get; set; } = string.Empty;
    }
}
