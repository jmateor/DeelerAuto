namespace Facturapro.Models.ViewModels
{
    public class CierreCajaViewModel
    {
        public int SesionId { get; set; }
        public string UsuarioNombre { get; set; } = string.Empty;
        public DateTime FechaApertura { get; set; }
        public decimal MontoInicial { get; set; }

        public decimal VentasEfectivo { get; set; }
        public decimal VentasTarjeta { get; set; }
        public decimal VentasTransferencia { get; set; }
        public decimal TotalVentas { get; set; }
        public int CantidadTransacciones { get; set; }

        public decimal MontoFinalCalculado { get; set; }
        public decimal? MontoFinalDeclarado { get; set; }
        public decimal? Diferencia { get; set; }
        public DateTime? FechaCierre { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? Notas { get; set; }
    }
}
