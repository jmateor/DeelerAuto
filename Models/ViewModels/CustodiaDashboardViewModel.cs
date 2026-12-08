using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    public class CustodiaDashboardViewModel
    {
        public List<VehiculoCustodiaRegistro> Registros { get; set; } = new();

        // Resumen y Métricas
        public int TotalEnCustodia { get; set; }
        public int TotalVigentes { get; set; }
        public int TotalPorVencer { get; set; }
        public int TotalVencidos { get; set; }
        public int TotalDevueltos { get; set; }
        public int TotalPasadosAVenta { get; set; }

        // Filtros
        public int? FinancieraIdFiltro { get; set; }
        public int? AlmacenIdFiltro { get; set; }
        public string? EstadoFiltro { get; set; }
        public string? Busqueda { get; set; }

        public List<Financiera> Financieras { get; set; } = new();
        public List<Almacen> Almacenes { get; set; } = new();
    }
}
