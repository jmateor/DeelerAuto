using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities.Comisiones
{
    /// <summary>
    /// Configuración singleton (Id=1) del módulo de Comisiones.
    /// Almacena el % por defecto que se usa cuando un vendedor no tiene regla vigente.
    /// </summary>
    public class ComisionConfiguracion
    {
        public int Id { get; set; } = 1;

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100)]
        [Display(Name = "% por Defecto")]
        [DisplayFormat(DataFormatString = "{0:F2}", ApplyFormatInEditMode = false)]
        public decimal PorcentajeDefault { get; set; } = 3.00m;

        [Display(Name = "Aplicar % del Vehículo (override)")]
        public bool AplicarPorcentajeVehiculo { get; set; } = true;

        [Required]
        [StringLength(10)]
        [Display(Name = "Moneda Base")]
        public string MonedaBase { get; set; } = "DOP";

        [Display(Name = "Última Modificación")]
        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        [StringLength(450)]
        [Display(Name = "Modificado Por")]
        public string? ModificadoPorId { get; set; }
    }
}
