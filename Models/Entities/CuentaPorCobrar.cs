using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class CuentaPorCobrar
    {
        public int Id { get; set; }

        [Required]
        public int FacturaId { get; set; }
        public Factura? Factura { get; set; }

        [Required]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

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
        public string Estado { get; set; } = "Pendiente"; // Pendiente, Parcial, Pagado, Vencido

        [StringLength(500)]
        public string? Notas { get; set; }

        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        public ICollection<PagoCuentaPorCobrar>? Pagos { get; set; }

        [NotMapped]
        public bool EstaVencida => Estado != "Pagado" && DateTime.Now.Date > FechaVencimiento.Date;
    }
}
