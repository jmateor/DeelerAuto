using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Documento adjunto al expediente digital del vehículo
    /// (matrícula, título, seguro, contrato, etc.).
    /// </summary>
    public class VehiculoDocumento
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        /// <summary>
        /// Cliente (comprador) asociado al documento. Se llena cuando el documento de venta
        /// se genera para un cliente específico. Permite la navegación Cliente → Documentos
        /// y la trazabilidad del expediente.
        /// </summary>
        [Display(Name = "Cliente (comprador)")]
        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Tipo de Documento")]
        public string TipoDocumento { get; set; } = "Otro"; // TituloPropiedad, Placa, Seguro, Verificacion, Matricula, CedulaAnterior, ContratoFirmado, ActoVenta, ContratoCompraventa, Otro

        [Required]
        [StringLength(200)]
        [Display(Name = "Nombre del Archivo")]
        public string NombreArchivo { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        [Display(Name = "Ruta del Archivo")]
        public string RutaArchivo { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Tipo MIME")]
        public string? TipoMime { get; set; }

        [Display(Name = "Tamaño (bytes)")]
        public long TamanoBytes { get; set; }

        [Display(Name = "Fecha de Emisión")]
        public DateTime? FechaEmision { get; set; }

        [Display(Name = "Fecha de Vencimiento")]
        public DateTime? FechaVencimiento { get; set; }

        [StringLength(500)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        [StringLength(450)]
        [Display(Name = "Subido por")]
        public string? SubidoPorId { get; set; }
        public ApplicationUser? SubidoPor { get; set; }

        [Display(Name = "Fecha de Subida")]
        public DateTime FechaSubida { get; set; } = DateTime.Now;

        /// <summary>
        /// FK opcional a la Factura que disparó la generación del documento.
        /// Permite trazabilidad: "qué factura generó este acto de venta / contrato".
        /// Si el documento fue subido manualmente (no auto-generado), queda en null.
        /// </summary>
        [Display(Name = "Factura de origen")]
        public int? FacturaId { get; set; }
        public Factura? Factura { get; set; }

        /// <summary>
        /// Origen del documento:
        /// - "Subido" (default): el operador subió el archivo manualmente
        /// - "AutoGenerado": se generó automáticamente tras una venta POS
        /// - "Generado": se generó manualmente desde el expediente
        /// </summary>
        [StringLength(20)]
        [Display(Name = "Origen")]
        public string Origen { get; set; } = "Subido";
    }
}
