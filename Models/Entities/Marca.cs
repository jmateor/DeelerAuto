using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Marca de vehículos (Toyota, Honda, Nissan, etc.).
    /// </summary>
    public class Marca
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre de la marca es obligatorio")]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(80)]
        [Display(Name = "País de Origen")]
        public string? PaisOrigen { get; set; }

        [StringLength(500)]
        [Display(Name = "Logo (URL)")]
        public string? LogoUrl { get; set; }

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        [Display(Name = "Fecha de creación")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        // Propiedades de navegación
        public ICollection<Modelo> Modelos { get; set; } = new List<Modelo>();
        public ICollection<Vehiculo> Vehiculos { get; set; } = new List<Vehiculo>();
    }
}
