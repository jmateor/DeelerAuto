using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Plantilla .docx subida por el Admin para ser usada al generar documentos del expediente
    /// (ActoVenta, ContratoCompraventa, CartaRuta, CartaCompromiso, AcuerdoPago).
    /// Solo puede haber una plantilla activa por <see cref="CategoriaSlug"/>.
    /// Las inactivas se conservan como histórico y pueden volver a activarse.
    /// </summary>
    public class ExpedientePlantilla
    {
        public int Id { get; set; }

        /// <summary>
        /// Slug de la categoría de documento. Coincide con <c>TipoDocumentoExpedienteCatalog.Slug</c>
        /// y con <c>VehiculoDocumento.TipoDocumento</c>. No se usa FK relacional porque la fuente
        /// de verdad es el enum estático.
        /// Valores posibles: "ActoVenta", "ContratoCompraventa", "CartaRuta", "CartaCompromiso", "AcuerdoPago".
        /// </summary>
        [Required]
        [StringLength(30)]
        [Display(Name = "Categoría")]
        public string CategoriaSlug { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        [Display(Name = "Nombre del archivo original")]
        public string NombreArchivo { get; set; } = string.Empty;

        /// <summary>
        /// Ruta relativa servible desde el browser. Formato: "/uploads/plantillas/expediente/{slug}/{guid}.docx".
        /// </summary>
        [Required]
        [StringLength(500)]
        [Display(Name = "Ruta del archivo")]
        public string RutaArchivo { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Tipo MIME")]
        public string? TipoMime { get; set; }

        [Display(Name = "Tamaño (bytes)")]
        public long TamanoBytes { get; set; }

        /// <summary>
        /// Solo una plantilla activa por <see cref="CategoriaSlug"/>.
        /// La transición activa/inactiva se controla en <c>ExpedientePlantillaService.ActivarAsync</c>
        /// con transacción explícita y <c>UPDLOCK/HOLDLOCK</c>.
        /// </summary>
        [Display(Name = "Activa")]
        public bool Activa { get; set; }

        [StringLength(1000)]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        [StringLength(450)]
        [Display(Name = "Subido por")]
        public string? SubidoPorId { get; set; }
        public ApplicationUser? SubidoPor { get; set; }

        [Display(Name = "Fecha de subida")]
        public DateTime FechaSubida { get; set; } = DateTime.Now;

        [StringLength(450)]
        [Display(Name = "Activada por")]
        public string? ActivadaPorId { get; set; }
        public ApplicationUser? ActivadaPor { get; set; }

        [Display(Name = "Fecha de activación")]
        public DateTime? FechaActivacion { get; set; }

        /// <summary>
        /// Tokens <c>{{Token}}</c> detectados al subir la plantilla. El Admin puede editar
        /// su <c>Descripcion</c> y <c>Descartado</c> desde la vista de tokens.
        /// </summary>
        public List<ExpedientePlantillaToken> Tokens { get; set; } = new();
    }
}