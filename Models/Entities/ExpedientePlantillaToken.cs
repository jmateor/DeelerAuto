using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Token <c>{{Token}}</c> detectado al subir una plantilla .docx de <see cref="ExpedientePlantilla"/>.
    /// El Admin puede editar la <see cref="Descripcion"/> y marcar <see cref="Descartado"/>
    /// desde la UI de tokens. Los tokens no matcheados con el diccionario del generador
    /// se reemplazan por string vacío al generar el documento.
    /// </summary>
    public class ExpedientePlantillaToken
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Plantilla")]
        public int ExpedientePlantillaId { get; set; }
        public ExpedientePlantilla? ExpedientePlantilla { get; set; }

        /// <summary>
        /// Nombre del token sin las llaves. Ej: "Cliente_Nombre", "Vehiculo_VIN".
        /// Si el .docx contenía <c>{{NOTA_LEGAL:texto}}</c>, se captura <c>NOTA_LEGAL</c> como token
        /// y la subcadena post-<c>:</c> se popula como <see cref="Descripcion"/>.
        /// </summary>
        [Required]
        [StringLength(100)]
        [Display(Name = "Token")]
        public string Token { get; set; } = string.Empty;

        [StringLength(300)]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        /// <summary>
        /// Cantidad de veces que el token aparece en el .docx. Útil para saber si el
        /// Admin debe revisar o si se trata de un duplicado accidental.
        /// </summary>
        [Display(Name = "Ocurrencias")]
        public int Ocurrencias { get; set; }

        /// <summary>
        /// Si el Admin descarta el token, se ignora al listar/validar pero NO se borra de BD
        /// (queda como histórico). Para los tokens con <c>{{NOTA_LEGAL:...}}</c>, descartar
        /// es la forma de preservar la nota literal en el documento generado.
        /// </summary>
        [Display(Name = "Descartado")]
        public bool Descartado { get; set; }

        [Display(Name = "Orden")]
        public int Orden { get; set; }
    }
}