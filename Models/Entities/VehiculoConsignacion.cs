using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Datos de la consignación de un vehículo. Relación 1:1 opcional con Vehiculo.
    /// </summary>
    public class VehiculoConsignacion
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [Display(Name = "Consignatario (Proveedor)")]
        public int ProveedorConsignatarioId { get; set; }
        public Proveedor? ProveedorConsignatario { get; set; }

        [Required]
        [Display(Name = "Fecha de Inicio")]
        public DateTime FechaInicioConsignacion { get; set; } = DateTime.Now;

        [Display(Name = "Fecha de Fin")]
        public DateTime? FechaFinConsignacion { get; set; }

        [Required]
        [Display(Name = "% Comisión Consignatario")]
        public decimal ComisionConsignatarioPorcentaje { get; set; }

        [Required]
        [Display(Name = "Precio Mínimo de Venta")]
        [DataType(DataType.Currency)]
        public decimal PrecioMinimoVenta { get; set; }

        [StringLength(20)]
        [Display(Name = "Estado de Consignación")]
        public string EstadoConsignacion { get; set; } = "Activa"; // Activa, Finalizada, Cancelada

        [StringLength(500)]
        [Display(Name = "Ruta del Contrato")]
        public string? ContratoPath { get; set; }

        [StringLength(2000)]
        [Display(Name = "Notas del Acuerdo")]
        public string? NotasAcuerdo { get; set; }
    }
}
