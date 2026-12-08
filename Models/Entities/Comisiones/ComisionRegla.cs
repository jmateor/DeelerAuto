using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities.Comisiones
{
    /// <summary>
    /// Regla de porcentaje de comisión por vendedor (con vigencia temporal).
    /// Cada vendedor puede tener múltiples reglas a lo largo del tiempo; la vigente
    /// en una fecha se usa para calcular la comisión de una venta.
    /// Si el vendedor no tiene regla vigente, se usa ComisionConfiguracion.PorcentajeDefault.
    /// </summary>
    public class ComisionRegla
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        [Display(Name = "Vendedor")]
        public string UsuarioId { get; set; } = string.Empty;
        public ApplicationUser? Usuario { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100)]
        [Display(Name = "Porcentaje")]
        [DisplayFormat(DataFormatString = "{0:F2}", ApplyFormatInEditMode = false)]
        public decimal Porcentaje { get; set; } = 3.00m;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Vigente Desde")]
        public DateTime VigenteDesde { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Vigente Hasta")]
        public DateTime? VigenteHasta { get; set; }

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        [StringLength(500)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        [Display(Name = "Fecha de Creación")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [StringLength(450)]
        [Display(Name = "Creado Por")]
        public string? CreadoPorId { get; set; }
        public ApplicationUser? CreadoPor { get; set; }

        // Propiedades calculadas (no persistidas)
        [Display(Name = "Vigente")]
        public bool EstaVigente => Activo
            && VigenteDesde.Date <= DateTime.Today
            && (VigenteHasta == null || VigenteHasta.Value.Date >= DateTime.Today);
    }
}
