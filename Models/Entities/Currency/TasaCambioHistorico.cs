using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities.Currency
{
    /// <summary>
    /// Tasa de cambio USD/DOP histórica, obtenida de la API oficial del Banco Central.
    /// Se persiste una fila por (fecha, fuente) para auditoría y fallback.
    /// </summary>
    [Table("TasaCambioHistorico")]
    public class TasaCambioHistorico
    {
        [Key]
        public int Id { get; set; }

        /// <summary>Fecha de la tasa (sin hora, una fila por día).</summary>
        [Required]
        [Column(TypeName = "date")]
        public DateTime Fecha { get; set; }

        /// <summary>Moneda base (siempre "USD" por ahora).</summary>
        [Required]
        [StringLength(3)]
        public string MonedaBase { get; set; } = "USD";

        /// <summary>Moneda destino (siempre "DOP").</summary>
        [Required]
        [StringLength(3)]
        public string MonedaDestino { get; set; } = "DOP";

        /// <summary>Tasa de venta del dólar en pesos dominicanos (referencia BCRD).</summary>
        [Required]
        [Column(TypeName = "decimal(18,4)")]
        public decimal TasaVenta { get; set; }

        /// <summary>Tasa de compra del dólar en pesos dominicanos (referencia BCRD). 0 si la API no la provee.</summary>
        [Column(TypeName = "decimal(18,4)")]
        public decimal TasaCompra { get; set; }

        /// <summary>Fuente de los datos: "BCRD-API" o "BCRD-Scraping" para fallback histórico.</summary>
        [Required]
        [StringLength(20)]
        public string Fuente { get; set; } = "BCRD-API";

        /// <summary>Fecha/hora de la última sincronización desde la API.</summary>
        public DateTime FechaSincronizacion { get; set; } = DateTime.Now;

        /// <summary>Indica si esta fila es la tasa "vigente" para cálculos del sistema.</summary>
        public bool EsVigente { get; set; } = false;
    }
}
