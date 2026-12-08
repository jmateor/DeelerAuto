using Facturapro.Data;
using Facturapro.Models.ViewModels.DGII;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Xml.Linq;
using System.Xml.Schema;

namespace Facturapro.Services.DGII
{
    /// <summary>
    /// Validador offline de comprobantes electrónicos (e-CF) DGII v1.0.
    /// Genera el XML sin firmar de una Factura y ejecuta validaciones
    /// estructurales para detectar campos faltantes / malformados ANTES
    /// de consumir un rango y enviar a TesteCF.
    ///
    /// Si el operador tiene los XSD oficiales DGII en wwwroot/xsd/, también
    /// ejecuta validación XSD formal. Si no, cae a validación estructural
    /// propia + marca como Warning.
    ///
    /// Uso:
    ///   var validator = new DGIIXmlOfflineValidator(context, facturacion);
    ///   var items = await validator.ValidarAsync(facturaId);
    /// </summary>
    public class DGIIXmlOfflineValidator
    {
        private readonly ApplicationDbContext _context;
        private readonly FacturacionElectronicaService _facturacionService;

        // Códigos DGII canónicos para campos requeridos según spec v1.0
        private static readonly HashSet<string> _tiposValidos = new() { "31", "32", "33", "34", "41", "43", "44", "45", "46", "47" };
        private static readonly HashSet<string> _codigosModValidos = new() { "1", "2", "3", "4", "5" };

        public DGIIXmlOfflineValidator(ApplicationDbContext context, FacturacionElectronicaService facturacionService)
        {
            _context = context;
            _facturacionService = facturacionService;
        }

        public async Task<DiffXmlViewModel> ValidarAsync(int facturaId)
        {
            var items = new List<ValidacionXmlItem>();

            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == facturaId);

            if (factura == null)
                throw new InvalidOperationException($"Factura {facturaId} no encontrada.");

            if (factura.Cliente == null)
                throw new InvalidOperationException($"La factura {facturaId} no tiene un cliente asociado.");

            // 1. Generar el XML sin firmar
            var xmlSinFirmar = _facturacionService.GenerarXMLECF(factura, factura.Cliente);

            // 2. Validación estructural (campos requeridos DGII)
            ValidarCamposRequeridosDGII(factura, items);

            // 3. Validación XSD si está disponible en disco
            var xsdPath = Path.Combine("wwwroot", "xsd", $"ecf_{factura.TipoECF}_v1.0.xsd");
            if (File.Exists(xsdPath))
            {
                ValidarContraXsd(xmlSinFirmar.ToString(), xsdPath, items);
            }
            else
            {
                items.Add(new ValidacionXmlItem
                {
                    Codigo = "W001",
                    Mensaje = $"XSD DGII no encontrado en {xsdPath}. Coloque el XSD oficial de e-CF v1.0 allí para validación formal. Se ejecutó solo validación estructural.",
                    Tipo = "Warning"
                });
            }

            return new DiffXmlViewModel
            {
                FacturaId = factura.Id,
                TipoECF = factura.TipoECF ?? "",
                TipoECFTexto = factura.TipoECFTexto,
                eNCF = factura.eNCF ?? "(sin asignar)",
                Total = factura.Total,
                ClienteRNC = factura.Cliente?.RNC ?? "(sin RNC)",
                ClienteNombre = factura.Cliente?.Nombre ?? "",
                XmlGenerado = FormatearXml(xmlSinFirmar),
                Validaciones = items
            };
        }

        private void ValidarCamposRequeridosDGII(Models.Entities.Factura f, List<ValidacionXmlItem> items)
        {
            if (string.IsNullOrEmpty(f.TipoECF) || !_tiposValidos.Contains(f.TipoECF))
                items.Add(new ValidacionXmlItem
                {
                    Codigo = "E001", Campo = "TipoECF", Tipo = "Error",
                    Mensaje = $"TipoECF '{f.TipoECF}' no es un código válido DGII. Permitidos: {string.Join(", ", _tiposValidos)}"
                });

            if (string.IsNullOrEmpty(f.eNCF))
                items.Add(new ValidacionXmlItem
                {
                    Codigo = "E002", Campo = "eNCF", Tipo = "Error",
                    Mensaje = "Factura sin número e-CF asignado. Configure un rango DGII antes de firmar."
                });

            if (string.IsNullOrEmpty(f.RNCEmisor))
                items.Add(new ValidacionXmlItem
                {
                    Codigo = "E003", Campo = "RNCEmisor", Tipo = "Error",
                    Mensaje = "RNC del emisor no configurado. Vaya a Configuración > Empresa y complete el RNC."
                });

            if (f.Total <= 0)
                items.Add(new ValidacionXmlItem
                {
                    Codigo = "E004", Campo = "Total", Tipo = "Error",
                    Mensaje = "El total de la factura es 0 o negativo. Agregue líneas con subtotal."
                });

            // Cliente
            if (f.Cliente == null)
                items.Add(new ValidacionXmlItem
                {
                    Codigo = "E005", Campo = "Cliente", Tipo = "Error",
                    Mensaje = "Factura sin cliente asignado."
                });

            // NC/ND requiere referencia + CodigoModificacion + FechaModificacion (B3)
            if ((f.TipoECF == "33" || f.TipoECF == "34"))
            {
                if (string.IsNullOrEmpty(f.NCFModificado))
                    items.Add(new ValidacionXmlItem
                    {
                        Codigo = "E010", Campo = "NCFModificado", Tipo = "Error",
                        Mensaje = $"NC/ND requiere NCFModificado (e-CF de la factura original)."
                    });

                if (!string.IsNullOrEmpty(f.CodigoModificacion) && !_codigosModValidos.Contains(f.CodigoModificacion))
                    items.Add(new ValidacionXmlItem
                    {
                        Codigo = "E011", Campo = "CodigoModificacion", Tipo = "Error",
                        Mensaje = $"CodigoModificacion '{f.CodigoModificacion}' no válido. Spec DGII: 1=Anulación, 2=Corrección info, 3=Corrección monto, 4=Devolución, 5=Otros."
                    });

                if (!f.FechaModificacion.HasValue)
                    items.Add(new ValidacionXmlItem
                    {
                        Codigo = "W010", Campo = "FechaModificacion", Tipo = "Warning",
                        Mensaje = "NC/ND sin FechaModificacion poblada. El XML no incluirá <FechaNCFModificado> (la DGII podría rechazar)."
                    });
            }

            // Validar UnidadMedida de líneas (B4)
            if (f.Lineas != null)
            {
                foreach (var linea in f.Lineas)
                {
                    if (string.IsNullOrEmpty(linea.UnidadMedida))
                    {
                        items.Add(new ValidacionXmlItem
                        {
                            Codigo = "W020", Campo = $"Linea[{linea.NumeroLinea}].UnidadMedida", Tipo = "Warning",
                            Mensaje = $"Línea #{linea.NumeroLinea} sin UnidadMedida. Se usará '14' (genérico) en el XML."
                        });
                    }
                }

                if (f.Lineas.Count == 0)
                    items.Add(new ValidacionXmlItem
                    {
                        Codigo = "E020", Campo = "Lineas", Tipo = "Error",
                        Mensaje = "La factura no tiene líneas de detalle."
                    });
            }
        }

        private void ValidarContraXsd(string xml, string xsdPath, List<ValidacionXmlItem> items)
        {
            try
            {
                var schemas = new System.Xml.Schema.XmlSchemaSet();
                schemas.Add(null, xsdPath);

                var doc = XDocument.Parse(xml);
                doc.Validate(schemas, (sender, e) =>
                {
                    items.Add(new ValidacionXmlItem
                    {
                        Codigo = $"X{e.Severity.ToString().Substring(0, 1)}",
                        Tipo = e.Severity == System.Xml.Schema.XmlSeverityType.Error ? "Error" : "Warning",
                        Mensaje = $"[{e.Exception.SourceUri}] Línea {e.Exception.LineNumber}: {e.Exception.Message}"
                    });
                });
            }
            catch (Exception ex)
            {
                items.Add(new ValidacionXmlItem
                {
                    Codigo = "X000", Tipo = "Error",
                    Mensaje = $"Error al ejecutar validación XSD: {ex.Message}"
                });
            }
        }

        private string FormatearXml(XDocument doc)
        {
            var sb = new StringBuilder();
            var settings = new System.Xml.XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                OmitXmlDeclaration = false,
                Encoding = new UTF8Encoding(false)
            };
            using var writer = System.Xml.XmlWriter.Create(sb, settings);
            doc.Save(writer);
            return sb.ToString();
        }
    }
}
