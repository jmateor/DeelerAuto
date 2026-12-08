using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    public class VehiculoCustodiaViewModel
    {
        public int? VehiculoId { get; set; }
        public string? VehiculoActual { get; set; }

        public List<Entities.Vehiculo>? Vehiculos { get; set; }
        public List<Entities.Almacen>? Almacenes { get; set; }

        [Display(Name = "Estado nuevo")]
        public string? EstadoNuevo { get; set; }

        [Display(Name = "Fila")]
        public string? Fila { get; set; }

        [Display(Name = "Posición")]
        public string? Posicion { get; set; }

        [Display(Name = "Patio")]
        public int? AlmacenId { get; set; }

        public string? Notas { get; set; }
    }
}
