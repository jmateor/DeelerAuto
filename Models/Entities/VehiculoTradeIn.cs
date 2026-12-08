using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Datos del trade-in (entrega de vehículo usado como parte de pago).
    /// Relación 1:1 opcional con Vehiculo.
    /// </summary>
    public class VehiculoTradeIn
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo (Trade-In)")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [Display(Name = "Cliente que Entregó")]
        public int ClienteOrigenId { get; set; }
        public Cliente? ClienteOrigen { get; set; }

        [StringLength(17)]
        [Display(Name = "VIN del Vehículo Entregado")]
        public string? VehiculoEntregadoVIN { get; set; }

        [StringLength(500)]
        [Display(Name = "Descripción del Vehículo Entregado")]
        public string? VehiculoEntregadoDescripcion { get; set; }

        [Required]
        [Display(Name = "Valoración Trade-In")]
        [DataType(DataType.Currency)]
        public decimal ValoracionTradeIn { get; set; }

        /// <summary>
        /// Si el trade-in se aplicó a otro vehículo del inventario, FK a ese Vehiculo.
        /// </summary>
        [Display(Name = "Aplicado a Vehículo Nuevo")]
        public int? AplicadoAVehiculoNuevoId { get; set; }
        public Vehiculo? AplicadoAVehiculoNuevo { get; set; }

        [Required]
        [Display(Name = "Fecha del Trade-In")]
        public DateTime FechaTradeIn { get; set; } = DateTime.Now;

        [StringLength(1000)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }
    }
}
