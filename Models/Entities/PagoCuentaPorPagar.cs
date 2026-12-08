using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class PagoCuentaPorPagar
    {
        public int Id { get; set; }

        [Required]
        public int CuentaPorPagarId { get; set; }
        public CuentaPorPagar? CuentaPorPagar { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Monto { get; set; }

        [StringLength(20)]
        public string MetodoPago { get; set; } = "Efectivo";

        [StringLength(50)]
        public string? NumeroReferencia { get; set; }

        [StringLength(500)]
        public string? Notas { get; set; }

        public DateTime FechaPago { get; set; } = DateTime.Now;

        [StringLength(450)]
        public string UsuarioId { get; set; } = string.Empty;
    }
}
