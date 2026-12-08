using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Foto del vehículo en su expediente digital.
    /// </summary>
    public class VehiculoFoto
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Ruta del Archivo")]
        public string RutaArchivo { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Nombre Original")]
        public string? NombreOriginal { get; set; }

        [StringLength(50)]
        [Display(Name = "Tipo MIME")]
        public string? TipoMime { get; set; }

        [Display(Name = "Tamaño (bytes)")]
        public long TamanoBytes { get; set; }

        [Display(Name = "Es Portada")]
        public bool EsPortada { get; set; } = false;

        [Display(Name = "Orden")]
        public int Orden { get; set; } = 0;

        [StringLength(200)]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        [StringLength(450)]
        [Display(Name = "Subido por")]
        public string? SubidoPorId { get; set; }
        public ApplicationUser? SubidoPor { get; set; }

        [Display(Name = "Fecha de Subida")]
        public DateTime FechaSubida { get; set; } = DateTime.Now;
    }
}
