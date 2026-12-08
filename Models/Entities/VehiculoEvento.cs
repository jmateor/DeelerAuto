using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Evento del timeline del vehículo. Append-only: no se borra ni se edita.
    /// Cualquier acción sobre el vehículo debe registrar un evento aquí.
    /// </summary>
    public class VehiculoEvento
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [StringLength(40)]
        [Display(Name = "Tipo de Evento")]
        public string TipoEvento { get; set; } = string.Empty;
        // Ver static class TipoEventoVehiculo para valores permitidos.

        [StringLength(20)]
        [Display(Name = "Estado Anterior")]
        public string? EstadoAnterior { get; set; }

        [StringLength(20)]
        [Display(Name = "Estado Nuevo")]
        public string? EstadoNuevo { get; set; }

        [Display(Name = "Patio Anterior")]
        public int? PatioAnteriorId { get; set; }
        public Almacen? PatioAnterior { get; set; }

        [Display(Name = "Patio Nuevo")]
        public int? PatioNuevoId { get; set; }
        public Almacen? PatioNuevo { get; set; }

        [StringLength(2000)]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        [Display(Name = "Metadata (JSON)")]
        public string? MetadataJson { get; set; }

        [StringLength(450)]
        [Display(Name = "Usuario")]
        public string? UsuarioId { get; set; }
        public ApplicationUser? Usuario { get; set; }

        [Display(Name = "Fecha")]
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Display(Name = "Visible en Expediente")]
        public bool VisibleEnExpediente { get; set; } = true;
    }
}
