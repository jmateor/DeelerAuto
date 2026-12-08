using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    public class MayorResumenItemViewModel
    {
        public CuentaContable? Cuenta { get; set; }
        public decimal TotalDebito { get; set; }
        public decimal TotalCredito { get; set; }
        public decimal Movimiento { get; set; }
    }
}