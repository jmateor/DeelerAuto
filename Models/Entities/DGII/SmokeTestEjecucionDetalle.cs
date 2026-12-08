using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities.DGII
{
    /// <summary>
    /// Un caso individual dentro de una <see cref="SmokeTestEjecucion"/>.
    /// Cada fila = 1 caso del set oficial: E31, E32, E33, E34 o
    /// "00" para la validación de precondiciones.
    ///
    /// Persistir en tabla separada (no JSON en el header) permite:
    /// - GROUP BY TipoECF para el chart de barras del tablero.
    /// - Cascada automática si se borra la corrida (P3).
    /// </summary>
    public class SmokeTestEjecucionDetalle
    {
        public int Id { get; set; }

        [Required]
        public int SmokeTestEjecucionId { get; set; }

        [ForeignKey(nameof(SmokeTestEjecucionId))]
        public SmokeTestEjecucion Ejecucion { get; set; } = null!;

        /// <summary>
        /// Código del tipo: "31", "32", "33", "34", o "00" para precondiciones.
        /// String (no enum) para evitar rigidez ante nuevos tipos.
        /// </summary>
        [Required]
        [StringLength(10)]
        public string TipoECF { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Descripcion { get; set; }

        [Required]
        public bool Exitoso { get; set; }

        [StringLength(100)]
        public string? TrackId { get; set; }

        [StringLength(20)]
        public string? ENCF { get; set; }

        [StringLength(1000)]
        public string? Error { get; set; }

        /// <summary>
        /// Duración del caso en ticks (TimeSpan.Ticks).
        /// </summary>
        [Required]
        public long DuracionTicks { get; set; }

        [NotMapped]
        public TimeSpan Duracion => TimeSpan.FromTicks(DuracionTicks);

        [NotMapped]
        public string TipoECFTexto => TipoECF == "00" ? "Precondiciones" : $"E{TipoECF}";
    }
}