using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Facturapro.Models.Entities.Enums;

namespace Facturapro.Models.Entities.Comisiones
{
    /// <summary>
    /// Cálculo de comisión generado al vender un vehículo desde el POS.
    /// Se crea una fila por cada línea de factura que tenga VehiculoId != null.
    /// Transiciones:
    ///   Pendiente → Pagada    (vía pago en lote, registra ComisionPagoId)
    ///   Pendiente → Cancelada (vía Nota de Crédito E34 sobre la factura original)
    /// </summary>
    public class ComisionCalculo
    {
        public int Id { get; set; }

        // === Vínculo a la venta ===
        [Required]
        [Display(Name = "Factura")]
        public int FacturaId { get; set; }
        public Factura? Factura { get; set; }

        [Display(Name = "Vehículo")]
        public int? VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Display(Name = "Línea de Factura")]
        public int? FacturaLineaId { get; set; }

        // === Vendedor ===
        [Required]
        [StringLength(450)]
        [Display(Name = "Vendedor")]
        public string VendedorUsuarioId { get; set; } = string.Empty;
        public ApplicationUser? Vendedor { get; set; }

        // === Snapshot al momento del cálculo ===
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [DataType(DataType.Currency)]
        [Display(Name = "Precio Base")]
        public decimal PrecioBase { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        [Display(Name = "% Aplicado")]
        [DisplayFormat(DataFormatString = "{0:F2}", ApplyFormatInEditMode = false)]
        public decimal PorcentajeAplicado { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [DataType(DataType.Currency)]
        [Display(Name = "Monto Comisión")]
        public decimal MontoComision { get; set; }

        [StringLength(200)]
        [Display(Name = "Detalle del Cálculo")]
        public string? DetalleCalculo { get; set; }

        // === Estado y transiciones ===
        [Required]
        [Display(Name = "Estado")]
        public EstadoComision Estado { get; set; } = EstadoComision.Pendiente;

        [Display(Name = "Pago")]
        public int? ComisionPagoId { get; set; }
        public ComisionPago? ComisionPago { get; set; }

        [StringLength(500)]
        [Display(Name = "Motivo Cancelación")]
        public string? MotivoCancelacion { get; set; }

        [Display(Name = "Fecha Cancelación")]
        public DateTime? FechaCancelacion { get; set; }

        // === Auditoría ===
        [Display(Name = "Fecha de Cálculo")]
        public DateTime FechaCalculo { get; set; } = DateTime.Now;

        [StringLength(450)]
        [Display(Name = "Calculado Por")]
        public string? CalculadoPorId { get; set; }
    }
}
