using Facturapro.Models.Entities.Enums;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// Tarjeta visual de una categoría de documento para el dashboard
    /// de <see cref="VehiculoExpedienteDashboardViewModel"/>.
    /// Construida en <c>VehiculoExpedienteService</c> a partir del catálogo
    /// estático <see cref="TipoDocumentoExpedienteCatalog"/>.
    /// </summary>
    public class CategoriaExpedienteCard
    {
        public TipoDocumentoExpediente Tipo { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Icono { get; set; } = "ri-file-line";
        public string Color { get; set; } = "secondary";
        public string ColorBadge { get; set; } = "bg-secondary";

        /// <summary>Cantidad total de documentos generados/subidos con este TipoDocumento.</summary>
        public int CantidadDocumentos { get; set; }

        /// <summary>Fecha del documento más reciente de la categoría (o null si no hay).</summary>
        public DateTime? UltimoDocumento { get; set; }

        /// <summary>True si la categoría tiene generador funcional; false = stub pendiente de modelo.</summary>
        public bool Implementado { get; set; }

        /// <summary>URL canónica del submódulo (controlador de la categoría).</summary>
        public string AccionUrl { get; set; } = "#";
    }
}
