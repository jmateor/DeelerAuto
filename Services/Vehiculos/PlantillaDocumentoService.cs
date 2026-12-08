using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio para generar documentos Word (.docx) a partir de plantillas con tokens {{Token}}.
    /// Implementación mínima propia (no usa DocumentFormat.OpenXml) para no requerir dependencias
    /// adicionales. Produce .docx válidos que abren en Microsoft Word, LibreOffice y Google Docs.
    ///
    /// Estructura del .docx:
    /// - Es un ZIP con archivos XML (OpenXML / ECMA-376).
    /// - El texto está en word/document.xml dentro de elementos &lt;w:t&gt;...&lt;/w:t&gt;.
    /// - Cada línea se envuelve en &lt;w:p&gt;...&lt;/w:p&gt;.
    /// </summary>
    public interface IPlantillaDocumentoService
    {
        /// <summary>
        /// Genera un documento .docx a partir de una plantilla (ruta) y un diccionario de tokens.
        /// </summary>
        /// <param name="rutaPlantilla">Ruta absoluta al archivo .docx plantilla.</param>
        /// <param name="variables">Diccionario Token → Valor. Los tokens en el doc se ven como {{Token}}.</param>
        /// <returns>Bytes del .docx generado.</returns>
        byte[] GenerarDocx(string rutaPlantilla, Dictionary<string, string?> variables);

        /// <summary>
        /// Si <paramref name="rutaPlantillaDocx"/> existe en disco y es un .docx válido,
        /// se usa esa plantilla con OpenXML preservando formato (tablas, imágenes, estilos).
        /// Si no existe o falla la carga, se cae al fallback de texto plano
        /// (<paramref name="contenidoTextoFallback"/>) con <see cref="GenerarDocxDesdeTexto"/>.
        /// </summary>
        /// <param name="titulo">Título del documento (usado como filename de Word).</param>
        /// <param name="contenidoTextoFallback">Texto plano a usar si no hay plantilla .docx.</param>
        /// <param name="rutaPlantillaDocx">Ruta absoluta al .docx subido por el Admin, o null.</param>
        /// <param name="variables">Diccionario Token → Valor.</param>
        byte[] GenerarDocxConPlantillaOtexto(
            string titulo,
            string contenidoTextoFallback,
            string? rutaPlantillaDocx,
            Dictionary<string, string?> variables);

        /// <summary>
        /// Genera un .docx a partir de un texto plano (no desde plantilla) con tokens.
        /// Útil para Acto de Venta que se construye directamente.
        /// </summary>
        byte[] GenerarDocxDesdeTexto(string titulo, string contenido, Dictionary<string, string?> variables);
    }

    public class PlantillaDocumentoService : IPlantillaDocumentoService
    {
        private readonly IWebHostEnvironment _env;
        private readonly IDocxTokenScannerService? _scanner;
        private readonly ILogger<PlantillaDocumentoService>? _logger;

        public PlantillaDocumentoService(
            IWebHostEnvironment env,
            IDocxTokenScannerService? scanner = null,
            ILogger<PlantillaDocumentoService>? logger = null)
        {
            _env = env;
            _scanner = scanner;
            _logger = logger;
        }

        public byte[] GenerarDocx(string rutaPlantilla, Dictionary<string, string?> variables)
        {
            // Variante histórica: plantilla .docx en disco + diccionario de variables.
            // Si el archivo no existe o el scanner no está disponible, devuelve un .docx
            // minimal con un mensaje de error para no romper la generación.
            if (string.IsNullOrEmpty(rutaPlantilla) || !File.Exists(rutaPlantilla))
            {
                _logger?.LogWarning(
                    "Plantilla .docx no encontrada en {Ruta}. Se devuelve documento de fallback.",
                    rutaPlantilla);
                return GenerarDocxDesdeTexto(
                    "Documento",
                    "No se encontró la plantilla de documento configurada.",
                    variables);
            }

            if (_scanner == null)
            {
                _logger?.LogWarning(
                    "IDocxTokenScannerService no inyectado; no se puede procesar {Ruta}. Fallback a texto.",
                    rutaPlantilla);
                return GenerarDocxDesdeTexto(
                    "Documento",
                    "El servicio de plantillas no está disponible. Contacte al administrador.",
                    variables);
            }

            try
            {
                return _scanner.GenerarConFormato(rutaPlantilla, variables);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex,
                    "Error al procesar la plantilla {Ruta}. Se devuelve documento de fallback.",
                    rutaPlantilla);
                return GenerarDocxDesdeTexto(
                    "Documento",
                    "No se pudo procesar la plantilla. Verifique que el archivo .docx sea válido.",
                    variables);
            }
        }

        public byte[] GenerarDocxConPlantillaOtexto(
            string titulo,
            string contenidoTextoFallback,
            string? rutaPlantillaDocx,
            Dictionary<string, string?> variables)
        {
            // Si hay plantilla .docx activa y existe en disco, usarla con OpenXML.
            if (!string.IsNullOrEmpty(rutaPlantillaDocx) && File.Exists(rutaPlantillaDocx))
            {
                if (_scanner == null)
                {
                    _logger?.LogWarning(
                        "Plantilla .docx solicitada en {Ruta} pero IDocxTokenScannerService no está inyectado. Cae a fallback.",
                        rutaPlantillaDocx);
                }
                else
                {
                    try
                    {
                        return _scanner.GenerarConFormato(rutaPlantillaDocx, variables);
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogWarning(ex,
                            "No se pudo generar .docx con la plantilla {Ruta}. Se usa fallback de texto plano.",
                            rutaPlantillaDocx);
                        // Caer al fallback
                    }
                }
            }

            // Fallback: texto plano (preserva el comportamiento histórico sin .docx activo)
            return GenerarDocxDesdeTexto(titulo, contenidoTextoFallback ?? string.Empty, variables);
        }

        public byte[] GenerarDocxDesdeTexto(string titulo, string contenido, Dictionary<string, string?> variables)
        {
            var varDict = new Dictionary<string, string?>(variables, StringComparer.OrdinalIgnoreCase);

            // Reemplazar tokens {{Token}} de forma case-insensitive y robusta
            contenido = System.Text.RegularExpressions.Regex.Replace(
                contenido,
                @"\{\{([A-Za-z0-9_]+)\}\}",
                match =>
                {
                    var key = match.Groups[1].Value;
                    if (varDict.TryGetValue(key, out var replacement))
                        return replacement ?? string.Empty;
                    return match.Value;
                });

            // Construir el XML
            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            var doc = new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(w + "document",
                    new XAttribute(XNamespace.Xmlns + "w", w.NamespaceName),
                    new XElement(w + "body",
                        CrearParrafo(w, titulo, bold: true, fontSize: 32),
                        CrearParrafo(w, ""),
                        LineasAParrafos(w, contenido)
                    )
                )
            );

            var output = new MemoryStream();
            using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true))
            {
                // [Content_Types].xml
                AgregarEntrada(zip, "[Content_Types].xml", GetContentTypes());
                // _rels/.rels
                AgregarEntrada(zip, "_rels/.rels", GetRootRels());
                // word/document.xml
                AgregarEntrada(zip, "word/document.xml", doc.ToString());
                // word/_rels/document.xml.rels
                AgregarEntrada(zip, "word/_rels/document.xml.rels", GetDocumentRels());
                // word/styles.xml
                AgregarEntrada(zip, "word/styles.xml", GetStyles());
                // docProps/core.xml
                AgregarEntrada(zip, "docProps/core.xml", GetCoreProps(titulo));
                // docProps/app.xml
                AgregarEntrada(zip, "docProps/app.xml", GetAppProps());
            }
            return output.ToArray();
        }

        private static IEnumerable<XElement> LineasAParrafos(XNamespace w, string contenido)
        {
            var lineas = contenido.Split('\n');
            foreach (var linea in lineas)
            {
                yield return CrearParrafo(w, linea.TrimEnd('\r'));
            }
        }

        private static XElement CrearParrafo(XNamespace w, string texto, bool bold = false, int fontSize = 22)
        {
            var run = new XElement(w + "r",
                new XElement(w + "rPr",
                    bold ? new XElement(w + "b") : null,
                    new XElement(w + "sz", new XAttribute(w + "val", fontSize))
                ),
                new XElement(w + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), texto)
            );
            return new XElement(w + "p", run);
        }

        private static string ReemplazarTokensEnXml(string xml, Dictionary<string, string?> variables)
        {
            // Tokenización simple: reemplaza {{Token}} por valor escapado en los textos
            // Estrategia: recorremos todos los <w:t> y aplicamos el reemplazo.
            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            try
            {
                var doc = XDocument.Parse(xml);
                var texts = doc.Descendants(w + "t").ToList();
                foreach (var t in texts)
                {
                    if (string.IsNullOrEmpty(t.Value)) continue;
                    var val = t.Value;
                    foreach (var kv in variables)
                    {
                        var token = "{{" + kv.Key + "}}";
                        if (val.Contains(token))
                            val = val.Replace(token, kv.Value ?? string.Empty);
                    }
                    t.Value = val;
                }
                return doc.ToString();
            }
            catch
            {
                // Si falla el parseo, hacer replace simple
                foreach (var kv in variables)
                {
                    var token = "{{" + kv.Key + "}}";
                    xml = xml.Replace(token, System.Security.SecurityElement.Escape(kv.Value ?? string.Empty));
                }
                return xml;
            }
        }

        private static void AgregarEntrada(ZipArchive zip, string nombre, string contenido)
        {
            var entry = zip.CreateEntry(nombre, CompressionLevel.Optimal);
            using var stream = entry.Open();
            var bytes = Encoding.UTF8.GetBytes(contenido);
            stream.Write(bytes, 0, bytes.Length);
        }

        private static string GetContentTypes() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">
  <Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>
  <Default Extension=""xml"" ContentType=""application/xml""/>
  <Override PartName=""/word/document.xml"" ContentType=""application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml""/>
  <Override PartName=""/word/styles.xml"" ContentType=""application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml""/>
  <Override PartName=""/docProps/core.xml"" ContentType=""application/vnd.openxmlformats-package.core-properties+xml""/>
  <Override PartName=""/docProps/app.xml"" ContentType=""application/vnd.openxmlformats-officedocument.extended-properties+xml""/>
</Types>";

        private static string GetRootRels() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""word/document.xml""/>
  <Relationship Id=""rId2"" Type=""http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties"" Target=""docProps/core.xml""/>
  <Relationship Id=""rId3"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties"" Target=""docProps/app.xml""/>
</Relationships>";

        private static string GetDocumentRels() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
  <Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"" Target=""styles.xml""/>
</Relationships>";

        private static string GetStyles() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<w:styles xmlns:w=""http://schemas.openxmlformats.org/wordprocessingml/2006/main"">
  <w:style w:type=""paragraph"" w:default=""1"" w:styleId=""Normal"">
    <w:name w:val=""Normal""/>
    <w:sz w:val=""22""/>
  </w:style>
</w:styles>";

        private static string GetCoreProps(string titulo) => $@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<cp:coreProperties xmlns:cp=""http://schemas.openxmlformats.org/package/2006/metadata/core-properties"" xmlns:dc=""http://purl.org/dc/elements/1.1/"" xmlns:dcterms=""http://purl.org/dc/terms/"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">
  <dc:title>{System.Security.SecurityElement.Escape(titulo)}</dc:title>
  <dc:creator>AutoDealer Pro</dc:creator>
  <cp:lastModifiedBy>AutoDealer Pro</cp:lastModifiedBy>
  <dcterms:created xsi:type=""dcterms:W3CDTF"">{DateTime.Now:yyyy-MM-ddTHH:mm:ssZ}</dcterms:created>
</cp:coreProperties>";

        private static string GetAppProps() => @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Properties xmlns=""http://schemas.openxmlformats.org/officeDocument/2006/extended-properties"">
  <Application>AutoDealer Pro</Application>
  <Company>AutoDealer Pro</Company>
</Properties>";
    }
}
