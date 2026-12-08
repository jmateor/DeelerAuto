using Facturapro.Models.Entities.Enums;
using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Documento del expediente documental del cliente (KYC).
    /// Cédula anverso/reverso, licencia, RNC empresa, acta de asamblea, poderes, etc.
    /// Persiste archivos en wwwroot/uploads/clientes/{clienteId}/{guid}{ext}.
    /// </summary>
    public class ClienteDocumento
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [Display(Name = "Tipo de Documento")]
        public TipoDocumentoCliente TipoDocumento { get; set; }

        [Required]
        [StringLength(255)]
        [Display(Name = "Nombre del Archivo")]
        public string NombreArchivo { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        [Display(Name = "Ruta del Archivo")]
        public string RutaArchivo { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Tipo MIME")]
        public string? TipoMime { get; set; }

        [Display(Name = "Tamaño (bytes)")]
        public long TamanoBytes { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Emisión")]
        public DateTime? FechaEmision { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Vencimiento")]
        public DateTime? FechaVencimiento { get; set; }

        [Display(Name = "Estado")]
        public EstadoDocumentoCliente Estado { get; set; } = EstadoDocumentoCliente.Pendiente;

        [StringLength(500)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        [StringLength(450)]
        [Display(Name = "Subido por")]
        public string? SubidoPorId { get; set; }
        public ApplicationUser? SubidoPor { get; set; }

        [Display(Name = "Fecha de Subida")]
        public DateTime FechaSubida { get; set; } = DateTime.Now;

        // Propiedades calculadas
        public bool EstaVencido => FechaVencimiento.HasValue && FechaVencimiento.Value < DateTime.Today;
        public int? DiasParaVencimiento => FechaVencimiento.HasValue
            ? (int)(FechaVencimiento.Value - DateTime.Today).TotalDays
            : (int?)null;
    }
}
