using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para filtros y listado del inventario de vehículos.
    /// </summary>
    public class VehiculoListViewModel
    {
        [Display(Name = "Buscar")]
        public string? Buscar { get; set; }

        [Display(Name = "Marca")]
        public int? MarcaId { get; set; }

        [Display(Name = "Modelo")]
        public int? ModeloId { get; set; }

        [Display(Name = "Estado")]
        public string? Estado { get; set; }

        [Display(Name = "Sucursal")]
        public int? SucursalId { get; set; }

        [Display(Name = "Patio")]
        public int? AlmacenId { get; set; }

        [Display(Name = "Año")]
        public int? Anio { get; set; }

        [Display(Name = "Desde")]
        public DateTime? FechaDesde { get; set; }

        [Display(Name = "Hasta")]
        public DateTime? FechaHasta { get; set; }

        public List<Vehiculo> Vehiculos { get; set; } = new();

        // Selects
        public List<Marca> Marcas { get; set; } = new();
        public List<Modelo> Modelos { get; set; } = new();
        public List<Sucursal> Sucursales { get; set; } = new();
        public List<Almacen> Almacenes { get; set; } = new();
        public List<string> EstadosDisponibles { get; set; } = new()
        {
            "Recibido", "EnCustodia", "EnReparacion", "ListoParaVenta", "Disponible",
            "Reservado", "EnNegociacion", "Vendido", "Entregado", "Retenido"
        };
    }
}
