namespace Facturapro.Models.ViewModels.DGII
{
    /// <summary>
    /// Resultado de la validación XML offline de una Factura DGII.
    /// Se usa en /DGIIValidacion/Validar?facturaId=X para mostrar
    /// al operador el XML generado y los issues detectados antes
    /// de enviar a TesteCF / Producción.
    /// </summary>
    public class ValidacionXmlItem
    {
        public string Codigo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public string Tipo { get; set; } = "Error"; // Error | Warning | Info
        public string? Campo { get; set; }
    }

    public class DiffXmlViewModel
    {
        public int FacturaId { get; set; }
        public string TipoECF { get; set; } = string.Empty;
        public string TipoECFTexto { get; set; } = string.Empty;
        public string eNCF { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public string ClienteRNC { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;

        /// <summary>XML generado (sin firmar) según spec DGII v1.0</summary>
        public string XmlGenerado { get; set; } = string.Empty;

        /// <summary>Lista de errores/warnings detectados</summary>
        public List<ValidacionXmlItem> Validaciones { get; set; } = new();

        public bool TieneErrores => Validaciones.Any(v => v.Tipo == "Error");
        public int CantidadErrores => Validaciones.Count(v => v.Tipo == "Error");
        public int CantidadWarnings => Validaciones.Count(v => v.Tipo == "Warning");
    }
}
