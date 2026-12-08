using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Auditoría automática del cliente: alta, modificación, documentos subidos/eliminados,
    /// venta, escalamiento de riesgo, etc. Append-only (no se actualiza ni elimina).
    /// </summary>
    public class ClienteEvento
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Tipo de Evento")]
        public string TipoEvento { get; set; } = string.Empty;   // Alta, Modificacion, DocumentoSubido, DocumentoEliminado, DocumentoValidado, DocumentoRechazado, Venta, Escalamiento, etc.

        [Required]
        [StringLength(2000)]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        [StringLength(450)]
        [Display(Name = "Usuario")]
        public string? UsuarioId { get; set; }
        public ApplicationUser? Usuario { get; set; }

        [Display(Name = "Fecha")]
        public DateTime Fecha { get; set; } = DateTime.Now;

        /// <summary>Tipos de evento del cliente (constantes, similar a TipoEventoVehiculo).</summary>
        public static class Tipos
        {
            public const string Alta              = "Alta";
            public const string Modificacion      = "Modificacion";
            public const string DocumentoSubido   = "DocumentoSubido";
            public const string DocumentoEliminado = "DocumentoEliminado";
            public const string DocumentoValidado = "DocumentoValidado";
            public const string DocumentoRechazado = "DocumentoRechazado";
            public const string DocumentoVentaGenerado = "DocumentoVentaGenerado";
            public const string Venta             = "Venta";
            public const string Escalamiento      = "Escalamiento";
            public const string RiesgoModificado  = "RiesgoModificado";
        }
    }
}
