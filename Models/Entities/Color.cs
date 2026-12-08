using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Color de vehículos. Usado en la entidad Vehiculo.ColorId.
    /// </summary>
    public class Color
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del color es obligatorio")]
        [StringLength(50)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(7)]
        [Display(Name = "Código Hex")]
        [RegularExpression(@"^#?[0-9A-Fa-f]{6}$", ErrorMessage = "Formato hex inválido (ej: #C8102E)")]
        public string? CodigoHex { get; set; }

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        // Propiedades de navegación
        public ICollection<Vehiculo> Vehiculos { get; set; } = new List<Vehiculo>();
    }
}
