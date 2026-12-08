using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public class CuentaContable
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        public TipoCuentaContable Tipo { get; set; }

        public int Nivel { get; set; } = 1;

        public int? CuentaPadreId { get; set; }
        public CuentaContable? CuentaPadre { get; set; }
        public ICollection<CuentaContable>? Subcuentas { get; set; }

        [Column(TypeName = "decimal(19,4)")]
        public decimal Saldo { get; set; }

        public bool Activo { get; set; } = true;
    }
}
