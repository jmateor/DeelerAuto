using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Histórico de cambios de precios de un vehículo.
    /// Cada cambio de precio registra el valor anterior, el nuevo y el motivo.
    /// </summary>
    public class VehiculoPrecio
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Tipo de Precio")]
        public string TipoPrecio { get; set; } = string.Empty; // Compra, Lista, VentaPublico, Promocion, Minimo, Comision

        [Display(Name = "Precio Anterior")]
        [DataType(DataType.Currency)]
        public decimal? PrecioAnterior { get; set; }

        [Required]
        [Display(Name = "Precio Nuevo")]
        [DataType(DataType.Currency)]
        public decimal PrecioNuevo { get; set; }

        [StringLength(500)]
        [Display(Name = "Motivo")]
        public string? Motivo { get; set; }

        [StringLength(450)]
        [Display(Name = "Usuario")]
        public string? UsuarioId { get; set; }
        public ApplicationUser? Usuario { get; set; }

        [Display(Name = "Fecha del Cambio")]
        public DateTime FechaCambio { get; set; } = DateTime.Now;

        [Display(Name = "Vigente Hasta")]
        public DateTime? VigenteHasta { get; set; }
    }
}
