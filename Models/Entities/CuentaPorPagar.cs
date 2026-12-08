using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class CuentaPorPagar
    {
        public int Id { get; set; }

        [Required]
        public int CompraId { get; set; }
        public Compra? Compra { get; set; }

        [Required]
        public int ProveedorId { get; set; }
        public Proveedor? Proveedor { get; set; }

        [StringLength(50)]
        public string NumeroFactura { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MontoOriginal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal MontoPagado { get; set; }

        [NotMapped]
        public decimal SaldoPendiente => MontoOriginal - MontoPagado;

        public DateTime FechaEmision { get; set; }
        public DateTime FechaVencimiento { get; set; }

        [StringLength(20)]
        public string Estado { get; set; } = "Pendiente";

        [StringLength(500)]
        public string? Notas { get; set; }

        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        public ICollection<PagoCuentaPorPagar>? Pagos { get; set; }

        [NotMapped]
        public bool EstaVencida => Estado != "Pagado" && DateTime.Now.Date > FechaVencimiento.Date;
    }
}
