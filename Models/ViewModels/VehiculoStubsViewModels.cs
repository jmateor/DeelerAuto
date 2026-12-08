using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para generar una Carta de Ruta.
    /// </summary>
    public class VehiculoCartaRutaViewModel
    {
        [Required, Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }

        [Display(Name = "Conductor / Responsable")]
        public int? ClienteId { get; set; }

        [Required, StringLength(2000), Display(Name = "Descripción de la Ruta")]
        public string RutaDescripcion { get; set; } = string.Empty;

        [StringLength(2000), Display(Name = "Paradas Autorizadas")]
        public string? Paradas { get; set; }

        [Display(Name = "Km Salida")]
        public int? KmSalida { get; set; }

        [Display(Name = "Km Llegada estimada")]
        public int? KmLlegada { get; set; }

        [Required, Display(Name = "Fecha")]
        public DateTime Fecha { get; set; } = DateTime.Today;

        [StringLength(1000), Display(Name = "Nota adicional")]
        public string? Nota { get; set; }

        public List<Vehiculo> Vehiculos { get; set; } = new();
        public List<Cliente> Clientes { get; set; } = new();
    }

    /// <summary>
    /// ViewModel para generar una Carta Compromiso.
    /// </summary>
    public class VehiculoCartaCompromisoViewModel
    {
        [Required, Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }

        [Required, Display(Name = "Cliente")]
        public int ClienteId { get; set; }

        [Required, StringLength(2000), Display(Name = "Descripción del Compromiso")]
        public string CompromisoDescripcion { get; set; } = string.Empty;

        [Required, Display(Name = "Fecha de Cumplimiento")]
        public DateTime FechaCumplimiento { get; set; } = DateTime.Today.AddDays(15);

        [StringLength(2000), Display(Name = "Condiciones")]
        public string? Condiciones { get; set; }

        [Required, Display(Name = "Fecha de Emisión")]
        public DateTime Fecha { get; set; } = DateTime.Today;

        [StringLength(1000), Display(Name = "Nota adicional")]
        public string? Nota { get; set; }

        public List<Vehiculo> Vehiculos { get; set; } = new();
        public List<Cliente> Clientes { get; set; } = new();
    }

    /// <summary>
    /// ViewModel para generar un Acuerdo de Pago.
    /// </summary>
    public class VehiculoAcuerdoPagoViewModel
    {
        [Required, Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }

        [Required, Display(Name = "Cliente / Deudor")]
        public int ClienteId { get; set; }

        [Required, DataType(DataType.Currency), Display(Name = "Monto Total")]
        public decimal MontoTotal { get; set; }

        [Required, Range(1, 360), Display(Name = "Número de Cuotas")]
        public int NumeroCuotas { get; set; } = 12;

        [Required, DataType(DataType.Currency), Display(Name = "Monto por Cuota")]
        public decimal MontoCuota { get; set; }

        [Required, Display(Name = "Frecuencia")]
        public string Frecuencia { get; set; } = "Mensual";

        [Required, Display(Name = "Fecha Primera Cuota")]
        public DateTime FechaPrimeraCuota { get; set; } = DateTime.Today.AddMonths(1);

        [StringLength(2000), Display(Name = "Garantía")]
        public string? Garantia { get; set; }

        [Range(0, 60), Display(Name = "Días de Gracia")]
        public int DiasGracia { get; set; } = 10;

        [Range(0, 100), Display(Name = "% Mora mensual")]
        public decimal PorcentajeMora { get; set; } = 5m;

        [StringLength(1000), Display(Name = "Nota adicional")]
        public string? Nota { get; set; }

        public List<Vehiculo> Vehiculos { get; set; } = new();
        public List<Cliente> Clientes { get; set; } = new();
    }
}
