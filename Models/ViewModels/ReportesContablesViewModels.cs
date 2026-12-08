using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    public class BalanzaComprobacionViewModel
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string Periodo { get; set; } = "";
        public List<BalanzaCuentaViewModel> Cuentas { get; set; } = new();
        public decimal TotalDebito { get; set; }
        public decimal TotalCredito { get; set; }
        public bool Cuadra => Math.Abs(TotalDebito - TotalCredito) < 0.01m;
    }

    public class BalanzaCuentaViewModel
    {
        public int CuentaContableId { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Tipo { get; set; } = "";
        public decimal Debito { get; set; }
        public decimal Credito { get; set; }
        public decimal Saldo { get; set; }
    }

    public class BalanceGeneralViewModel
    {
        public DateTime FechaCorte { get; set; }
        public List<BalanceCuentaViewModel> Activos { get; set; } = new();
        public List<BalanceCuentaViewModel> Pasivos { get; set; } = new();
        public List<BalanceCuentaViewModel> Patrimonio { get; set; } = new();
        public decimal TotalActivos => Activos.Sum(a => Math.Abs(a.Saldo));
        public decimal TotalPasivos => Pasivos.Sum(p => Math.Abs(p.Saldo));
        public decimal TotalPatrimonio => Patrimonio.Sum(p => Math.Abs(p.Saldo));
        public bool Cuadra => Math.Abs(TotalActivos - (TotalPasivos + TotalPatrimonio)) < 0.01m;
    }

    public class BalanceCuentaViewModel
    {
        public int CuentaContableId { get; set; }
        public string Codigo { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Tipo { get; set; } = "";
        public decimal Saldo { get; set; }
    }

    public class FlujoEfectivoViewModel
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string Periodo { get; set; } = "";
        public decimal UtilidadNeta { get; set; }
        public decimal FlujoOperativo { get; set; }
        public decimal FlujoInversion { get; set; }
        public decimal FlujoFinanciamiento { get; set; }
        public decimal VariacionCaja { get; set; }
    }
}