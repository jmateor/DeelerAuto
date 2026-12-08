using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    public class FacturaLinea
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Factura")]
        public int FacturaId { get; set; }
        public Factura? Factura { get; set; }

        [Display(Name = "Número de Línea")]
        public int NumeroLinea { get; set; }

        [StringLength(500)]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        [StringLength(80)]
        [Display(Name = "Nombre del Ítem")]
        public string? NombreItem { get; set; }

        /// <summary>
        /// FK opcional al Producto vendido (FIX B5).
        /// Permite que la Nota de Crédito revierta el stock del producto
        /// correcto sin depender del match frágil por NombreItem/Descripcion.
        /// Se popula automáticamente en POSController.ProcesarVenta/ProcesarPago.
        /// </summary>
        [Display(Name = "Producto")]
        public int? ProductoId { get; set; }

        /// <summary>
        /// Código/SKU del producto (FIX B5, fallback secundario).
        /// Permite match por código cuando la FK no existe (legacy lines).
        /// </summary>
        [StringLength(50)]
        [Display(Name = "Código del Ítem")]
        public string? CodigoItem { get; set; }

        [Display(Name = "Indicador Facturación")]
        public int IndicadorFacturacion { get; set; } = 1; // 1=ITBIS 18%, 2=ITBIS 16%, 3=ITBIS 0%, 4=Exento

        [Display(Name = "Tipo Ítem")]
        public int IndicadorBienoServicio { get; set; } = 1; // 1=Bien, 2=Servicio

        [Display(Name = "Cantidad")]
        public decimal Cantidad { get; set; } = 1;

        [Display(Name = "Unidad de Medida")]
        [StringLength(20)]
        /// <summary>
        /// Código DGII de unidad de medida (catálogo controlado, NO strings libres).
        /// Valores frecuentes usados en AutoDealer Pro:
        ///   43 = Vehículo (cuando la línea referencia a un Vehiculo)
        ///   14 = Unidad genérica (productos sin distinción)
        ///   99 = Servicio (mano de obra, asesoría, etc.)
        ///   21 = Litros (combustibles)
        ///   55 = Juego (kits, sets)
        /// Cualquier código del catálogo DGII es válido; mantener [StringLength(20)]
        /// para tolerar entradas de usuarios que aún no estén estandarizadas.
        /// </summary>
        public string? UnidadMedida { get; set; }

        [Display(Name = "Precio unitario")]
        [DataType(DataType.Currency)]
        public decimal PrecioUnitario { get; set; }

        [Display(Name = "Descuento (%)")]
        [Range(0, 100)]
        public decimal Descuento { get; set; } = 0;

        [Display(Name = "Monto Descuento")]
        [DataType(DataType.Currency)]
        public decimal MontoDescuento { get; set; }

        [Display(Name = "ITBIS")]
        [DataType(DataType.Currency)]
        public decimal MontoITBIS { get; set; }

        [Display(Name = "Subtotal")]
        [DataType(DataType.Currency)]
        public decimal Subtotal { get; set; }

        [Display(Name = "Orden")]
        public int Orden { get; set; }

        /// <summary>
        /// Vínculo opcional con un Vehículo (cuando la factura es la venta de un vehículo).
        /// Nullable para preservar líneas de productos genéricos.
        /// </summary>
        [Display(Name = "Vehículo")]
        public int? VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        // Propiedad de solo lectura para monto total de línea
        [Display(Name = "Monto Total Línea")]
        public decimal MontoItem => Subtotal + MontoITBIS - MontoDescuento;
    }
}
