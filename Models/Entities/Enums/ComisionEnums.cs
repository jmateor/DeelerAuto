using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities.Enums
{
    /// <summary>
    /// Estado de una comisión calculada para un vendedor.
    /// Transiciones:
    ///   Pendiente → Pagada    (vía pago en lote)
    ///   Pendiente → Cancelada (vía Nota de Crédito E34 sobre la factura original)
    /// </summary>
    public enum EstadoComision
    {
        [Display(Name = "Pendiente")]  Pendiente  = 1,
        [Display(Name = "Pagada")]     Pagada     = 2,
        [Display(Name = "Cancelada")]  Cancelada  = 3
    }
}
