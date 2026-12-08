using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Meta mensual de ventas y comisiones fijada para un asesor comercial.
    /// Alimenta el Leaderboard, medidores de progreso y bonos por cumplimiento.
    /// </summary>
    public class VendedorMeta
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        [Display(Name = "Asesor Comercial / Vendedor")]
        public string UsuarioId { get; set; } = string.Empty;
        public ApplicationUser? Usuario { get; set; }

        [Required]
        [Range(1, 12)]
        [Display(Name = "Mes")]
        public int Mes { get; set; } = DateTime.Now.Month;

        [Required]
        [Range(2020, 2040)]
        [Display(Name = "Año")]
        public int Anio { get; set; } = DateTime.Now.Year;

        [Required]
        [Display(Name = "Meta de Unidades a Vender")]
        public int MetaUnidades { get; set; } = 5;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Meta de Monto Facturado (DOP)")]
        public decimal MetaMontoFacturado { get; set; } = 5000000m;

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Bono por Cumplimiento de Meta (DOP)")]
        public decimal BonoCumplimiento { get; set; } = 25000m;

        [Display(Name = "Fecha de Asignación")]
        public DateTime FechaAsignacion { get; set; } = DateTime.Now;

        [StringLength(500)]
        [Display(Name = "Comentarios o Notas")]
        public string? Notas { get; set; }
    }
}
