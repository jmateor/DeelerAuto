using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para la pantalla de visualización e impresión de documentos generados
    /// del módulo de Expedientes (Acto de Venta, Contrato Compra-Venta, Carta de Ruta, Carta Compromiso, Acuerdo de Pago).
    /// </summary>
    public class DocumentoExpedientePrintViewModel
    {
        public VehiculoDocumento Documento { get; set; } = null!;
        public Vehiculo? Vehiculo { get; set; }
        public Cliente? Cliente { get; set; }
        public ConfiguracionEmpresa? Empresa { get; set; }

        public string TituloDocumento { get; set; } = "Documento";
        public string SlugCategoria { get; set; } = string.Empty;
        public string ColorCategoria { get; set; } = "primary";
        public string IconoCategoria { get; set; } = "ri-file-text-line";

        public string HtmlContenido { get; set; } = string.Empty;
        public bool AutoPrint { get; set; }
        public string? UrlVolver { get; set; }
    }
}
