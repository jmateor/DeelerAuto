using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class AsientoContableLinea
    {
        public int Id { get; set; }

        [Required]
        public int AsientoContableId { get; set; }
        public AsientoContable? AsientoContable { get; set; }

        [Required]
        public int CuentaContableId { get; set; }
        public CuentaContable? CuentaContable { get; set; }

        [StringLength(500)]
        public string? Descripcion { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal Debito { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal Credito { get; set; }
    }
}
