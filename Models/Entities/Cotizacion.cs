using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class Cotizacion
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string NumeroCotizacion { get; set; } = string.Empty;

        [Required]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        public DateTime FechaEmision { get; set; } = DateTime.Now;
        public DateTime FechaVencimiento { get; set; } = DateTime.Now.AddDays(15);

        [Column(TypeName = "decimal(19,4)")]
        public decimal Subtotal { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal MontoITBIS { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal Total { get; set; }

        [StringLength(10)]
        public string Moneda { get; set; } = "DOP";

        [Column(TypeName = "decimal(18,6)")]
        public decimal TasaCambio { get; set; } = 1.0m;

        /// <summary>
        /// Fecha y hora en que se capturó la TasaCambio vigente del sistema.
        /// Nullable: cotizaciones antiguas (pre-feature) tendrán null.
        /// Permite auditar "qué tasa estaba vigente cuando se cotizó".
        /// </summary>
        public DateTime? TasaCambioFecha { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal TotalDOP { get; set; }

        [StringLength(50)]
        public string Estado { get; set; } = "Borrador";

        public int? FacturaId { get; set; }
        public Factura? Factura { get; set; }

        [StringLength(500)]
        public string? Notas { get; set; }

        [StringLength(450)]
        public string? UsuarioId { get; set; }

        public ICollection<CotizacionLinea>? Lineas { get; set; }
    }
}
