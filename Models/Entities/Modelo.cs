using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Modelo de vehículo (Corolla, Civic, Sentra, etc.). Pertenece a una Marca.
    /// </summary>
    public class Modelo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del modelo es obligatorio")]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Marca")]
        public int MarcaId { get; set; }

        [Display(Name = "Marca")]
        public Marca? Marca { get; set; }

        [Display(Name = "Año Inicio")]
        [Range(1900, 2100)]
        public int? AnioInicio { get; set; }

        [Display(Name = "Año Fin")]
        [Range(1900, 2100)]
        public int? AnioFin { get; set; }

        /// <summary>
        /// FK opcional a Categoria para clasificar el modelo por tipo de vehículo
        /// (Sedán, SUV, Pickup, Moto, etc.). Reutiliza la tabla Categorias existente.
        /// </summary>
        [Display(Name = "Tipo de Vehículo")]
        public int? CategoriaVehiculoId { get; set; }

        [Display(Name = "Tipo de Vehículo")]
        public Categoria? CategoriaVehiculo { get; set; }

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        [Display(Name = "Fecha de creación")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        // Propiedades de navegación
        public ICollection<Vehiculo> Vehiculos { get; set; } = new List<Vehiculo>();
    }
}
