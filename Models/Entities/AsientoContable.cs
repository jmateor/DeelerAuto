using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class AsientoContable
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string NumeroAsiento { get; set; } = string.Empty;

        public DateTime Fecha { get; set; } = DateTime.Now;

        [Required]
        [StringLength(500)]
        public string Concepto { get; set; } = string.Empty;

        public TipoAsientoContable Tipo { get; set; } = TipoAsientoContable.Manual;

        public int? DocumentoId { get; set; }

        [StringLength(50)]
        public string? TipoDocumento { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal TotalDebito { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal TotalCredito { get; set; }

        [StringLength(450)]
        public string? UsuarioId { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        public ICollection<AsientoContableLinea> Lineas { get; set; } = new List<AsientoContableLinea>();
    }
}
