using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para la generación de contratos (Acto de Venta, Contrato Compra-Venta).
    /// </summary>
    public class VehiculoContratoViewModel
    {
        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }

        [Required]
        [Display(Name = "Precio de Venta")]
        [DataType(DataType.Currency)]
        public decimal PrecioVenta { get; set; }

        [Display(Name = "Reserva / Inicial")]
        [DataType(DataType.Currency)]
        public decimal ReservaMonto { get; set; }

        [Required]
        [Display(Name = "Método de Pago")]
        public string MetodoPago { get; set; } = "Contado";

        [Required]
        [Display(Name = "Fecha de Entrega")]
        public DateTime FechaEntrega { get; set; } = DateTime.Now.AddDays(7);

        [StringLength(2000)]
        [Display(Name = "Observaciones")]
        public string? Observaciones { get; set; }

        // Selects
        public List<Vehiculo> Vehiculos { get; set; } = new();
        public List<Cliente> Clientes { get; set; } = new();

        public Vehiculo? VehiculoSeleccionado { get; set; }
        public Cliente? ClienteSeleccionado { get; set; }

        // Proyecciones planas (para fácil acceso desde las vistas)
        public string VehiculoResumen => VehiculoSeleccionado != null
            ? $"{VehiculoSeleccionado.Marca?.Nombre} {VehiculoSeleccionado.Modelo?.Nombre} {VehiculoSeleccionado.Anio}"
            : string.Empty;
        public string VIN => VehiculoSeleccionado?.VIN ?? string.Empty;
        public string Placa => VehiculoSeleccionado?.Placa ?? string.Empty;
        public int Anio => VehiculoSeleccionado?.Anio ?? 0;
        public string Color => VehiculoSeleccionado?.Color?.Nombre ?? string.Empty;

        public string ClienteNombre => ClienteSeleccionado?.Nombre ?? string.Empty;
        public string ClienteRncCedula => ClienteSeleccionado?.RNC ?? string.Empty;
        public string ClienteDireccion => ClienteSeleccionado?.Direccion ?? string.Empty;
        public string ClienteTelefono => ClienteSeleccionado?.Telefono ?? string.Empty;
    }
}
