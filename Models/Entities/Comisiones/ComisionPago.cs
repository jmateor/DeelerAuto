using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities.Comisiones
{
    /// <summary>
    /// Pago en lote de comisiones.
    /// Cada pago agrupa N ComisionCalculo (de un mismo vendedor) y registra
    /// el monto total, método, referencia y el Admin/Gerente que pagó.
    /// </summary>
    public class ComisionPago
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Fecha de Pago")]
        public DateTime FechaPago { get; set; } = DateTime.Now;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [DataType(DataType.Currency)]
        [Display(Name = "Monto Total")]
        public decimal MontoTotal { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Método de Pago")]
        public string MetodoPago { get; set; } = "Transferencia";

        [StringLength(200)]
        [Display(Name = "Referencia")]
        public string? Referencia { get; set; }

        [StringLength(1000)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        [Required]
        [StringLength(450)]
        [Display(Name = "Pagado Por")]
        public string PagadoPorId { get; set; } = string.Empty;
        public ApplicationUser? PagadoPor { get; set; }

        // === Vendedor beneficiario del pago (todas las líneas son del mismo) ===
        [Required]
        [StringLength(450)]
        [Display(Name = "Vendedor")]
        public string VendedorUsuarioId { get; set; } = string.Empty;
        public ApplicationUser? Vendedor { get; set; }

        // === Navegación ===
        public ICollection<ComisionCalculo> Comisiones { get; set; } = new List<ComisionCalculo>();
    }
}
