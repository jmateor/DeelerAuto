using Facturapro.Models.Entities.Enums;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// Resumen plano de un <c>VehiculoDocumento</c> para mostrar en
    /// la tabla de "Documentos recientes" del dashboard de expedientes.
    /// </summary>
    public class VehiculoDocumentoResumen
    {
        public int Id { get; set; }
        public int VehiculoId { get; set; }
        public string VehiculoDescripcion { get; set; } = string.Empty;
        public string TipoDocumento { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public DateTime FechaSubida { get; set; }

        public string CategoriaNombre =>
            VehiculoEnumsHelper.NombreCategoriaPorSlug(TipoDocumento);
    }

    internal static class VehiculoEnumsHelper
    {
        public static string NombreCategoriaPorSlug(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return "Documento";
            var meta = TipoDocumentoExpedienteCatalog.GetBySlug(slug);
            return meta?.Nombre ?? slug;
        }
    }
}
