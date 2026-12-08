using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Registro de pago de separación / anticipo para apartar un vehículo.
    /// Bloquea el vehículo en estado Reservado y se aplica como deducción al inicial en el cierre de venta.
    /// </summary>
    public class VehiculoSeparacion
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "No. de Recibo")]
        public string NumeroRecibo { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [StringLength(450)]
        [Display(Name = "Vendedor / Asesor")]
        public string UsuarioId { get; set; } = string.Empty;
        public ApplicationUser? Usuario { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monto del Abono / Separación")]
        public decimal MontoAbono { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Precio Total Pactado")]
        public decimal PrecioTotalPactado { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Balance Pendiente")]
        public decimal BalancePendiente => Math.Max(0, PrecioTotalPactado - MontoAbono);

        [NotMapped]
        public decimal MontoPendiente => BalancePendiente;

        [NotMapped]
        public bool EstaVencida => Estado == "Activa" && FechaLimite < DateTime.Now;

        [Required]
        [StringLength(50)]
        [Display(Name = "Método de Pago")]
        public string MetodoPago { get; set; } = "Efectivo"; // Efectivo, Transferencia, Tarjeta, Cheque, Mixto

        [StringLength(100)]
        [Display(Name = "Referencia / No. Transferencia")]
        public string? ReferenciaPago { get; set; }

        [Required]
        [Display(Name = "Fecha de Separación")]
        public DateTime FechaSeparacion { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Fecha Límite para Completar")]
        public DateTime FechaLimite { get; set; } = DateTime.Now.AddDays(7);

        [Required]
        [StringLength(30)]
        [Display(Name = "Estado de la Separación")]
        public string Estado { get; set; } = "Activa"; // Activa, AplicadaAVenta, Vencida, Reembolsada, Cancelada

        [Display(Name = "Factura de Venta Final (FK)")]
        public int? FacturaVentaId { get; set; }
        public Factura? FacturaVenta { get; set; }

        [StringLength(1000)]
        [Display(Name = "Condiciones / Términos de la Reserva")]
        public string? Notas { get; set; }

        [Display(Name = "Fecha de Aplicación a Venta o Cierre")]
        public DateTime? FechaResolucion { get; set; }
    }
}
