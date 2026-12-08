using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class CotizacionLinea
    {
        public int Id { get; set; }

        [Required]
        public int CotizacionId { get; set; }
        public Cotizacion? Cotizacion { get; set; }

        public int NumeroLinea { get; set; }

        [Required]
        [StringLength(500)]
        public string Descripcion { get; set; } = string.Empty;

        [Column(TypeName = "decimal(19,4)")]
        public decimal Cantidad { get; set; } = 1;

        [Column(TypeName = "decimal(19,4)")]
        public decimal PrecioUnitario { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal Descuento { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal Subtotal { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal MontoITBIS { get; set; }

        public int IndicadorITBIS { get; set; } = 1;

        /// <summary>
        /// Vínculo opcional con el Producto del catálogo.
        /// Nullable para preservar cotizaciones históricas con descripciones libres.
        /// </summary>
        public int? ProductoId { get; set; }
        public Producto? Producto { get; set; }

        /// <summary>
        /// Indicador de facturación para la DGII (1=ITBIS 18%, 2=ITBIS 16%, 3=ITBIS 0%, 4=Exento).
        /// Se preserva al convertir la cotización a factura.
        /// </summary>
        public int IndicadorFacturacion { get; set; } = 1;

        public int Orden { get; set; }

        /// <summary>
        /// Vínculo opcional con un Vehículo (cuando la cotización es una proforma de venta de vehículo).
        /// </summary>
        public int? VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [NotMapped]
        public decimal TotalLinea => Subtotal + MontoITBIS - Descuento;
    }
}
