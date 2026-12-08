using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio para escanear tokens <c>{{Token}}</c> dentro de un .docx y para reemplazar tokens
    /// preservando el formato del documento (tablas, imágenes, headers, footers, estilos).
    /// Implementación basada en <c>DocumentFormat.OpenXml</c> oficial de Microsoft.
    ///
    /// El .docx es un ZIP con archivos XML. El texto está en <c>word/document.xml</c>,
    /// <c>word/header*.xml</c>, <c>word/footer*.xml</c>, etc., dentro de elementos
    /// <c>&lt;w:t&gt;...&lt;/w:t&gt;</c>. Para preservar el formato SOLO se muta el contenido
    /// del nodo <c>Text</c>; cualquier otro elemento (Run, Paragraph, estilo, tabla, imagen)
    /// se deja intacto.
    /// </summary>
    public interface IDocxTokenScannerService
    {
        /// <summary>
        /// Escanea todos los <c>{{Token}}</c> en el .docx indicado por ruta y devuelve
        /// la lista única de tokens con la cantidad de ocurrencias.
        /// </summary>
        Task<List<TokenDetectado>> EscanearAsync(string rutaDocx, CancellationToken ct = default);

        /// <summary>
        /// Variante para cuando el archivo ya está en memoria (ej. validación antes de persistir).
        /// </summary>
        Task<List<TokenDetectado>> EscanearAsync(byte[] bytes, CancellationToken ct = default);

        /// <summary>
        /// Carga el .docx de plantilla, reemplaza los tokens presentes en <paramref name="variables"/>
        /// por su valor (string.Empty si es null o no está en el diccionario) y devuelve los bytes
        /// del nuevo documento. Preserva tablas, imágenes, estilos, headers/footers.
        /// </summary>
        byte[] GenerarConFormato(string rutaPlantilla, Dictionary<string, string?> variables);
    }

    /// <summary>Token detectado en un .docx con la cantidad de veces que aparece.</summary>
    /// <param name="Token">Nombre del token sin las llaves. Para <c>{{NOTA_LEGAL:texto}}</c> el token
    /// se captura como <c>NOTA_LEGAL</c>.</param>
    /// <param name="Ocurrencias">Cantidad de veces que aparece en el documento.</param>
    public record TokenDetectado(string Token, int Ocurrencias);

    public class DocxTokenScannerService : IDocxTokenScannerService
    {
        // Regex: \{\{([A-Za-z0-9_]+)\}\}. Captura el nombre del token dentro de {{ }}.
        // El sub-string post-':' (caso NOTA_LEGAL:texto) se ignora aquí — lo extrae la UI.
        private static readonly Regex TokenRegex = new(
            @"\{\{([A-Za-z0-9_]+)\}\}",
            RegexOptions.Compiled,
            TimeSpan.FromSeconds(5));

        public Task<List<TokenDetectado>> EscanearAsync(string rutaDocx, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(rutaDocx))
                throw new ArgumentException("La ruta del .docx no puede estar vacía.", nameof(rutaDocx));
            if (!File.Exists(rutaDocx))
                throw new FileNotFoundException($"Plantilla no encontrada: {rutaDocx}");

            var bytes = File.ReadAllBytes(rutaDocx);
            return EscanearAsync(bytes, ct);
        }

        public Task<List<TokenDetectado>> EscanearAsync(byte[] bytes, CancellationToken ct = default)
        {
            if (bytes == null || bytes.Length == 0)
                throw new ArgumentException("El archivo .docx está vacío.", nameof(bytes));

            using var ms = new MemoryStream(bytes, writable: false);
            using var doc = WordprocessingDocument.Open(ms, isEditable: false);

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var part in EnumerateTextParts(doc))
            {
                ct.ThrowIfCancellationRequested();

                // 1. Escaneo por párrafos (detecta tokens partidos entre runs de Word)
                foreach (var p in part.RootElement!.Descendants<Paragraph>())
                {
                    var fullPText = string.Concat(p.Descendants<Text>().Select(t => t.Text));
                    if (string.IsNullOrEmpty(fullPText) || !fullPText.Contains("{{")) continue;

                    foreach (Match m in TokenRegex.Matches(fullPText))
                    {
                        var token = m.Groups[1].Value;
                        counts[token] = counts.TryGetValue(token, out var c) ? c + 1 : 1;
                    }
                }

                // 2. Escaneo adicional por Text nodes aislados (headers, celdas)
                foreach (var text in part.RootElement.Descendants<Text>())
                {
                    if (text.Parent is Paragraph) continue; // ya procesado en párrafos
                    var val = text.Text;
                    if (string.IsNullOrEmpty(val) || !val.Contains("{{")) continue;
                    foreach (Match m in TokenRegex.Matches(val))
                    {
                        var token = m.Groups[1].Value;
                        counts[token] = counts.TryGetValue(token, out var c) ? c + 1 : 1;
                    }
                }
            }

            var result = counts
                .Select(kv => new TokenDetectado(kv.Key, kv.Value))
                .OrderBy(t => t.Token, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }

        public byte[] GenerarConFormato(string rutaPlantilla, Dictionary<string, string?> variables)
        {
            if (string.IsNullOrEmpty(rutaPlantilla))
                throw new ArgumentException("La ruta de la plantilla no puede estar vacía.", nameof(rutaPlantilla));
            if (!File.Exists(rutaPlantilla))
                throw new FileNotFoundException($"Plantilla no encontrada: {rutaPlantilla}");

            var bytes = File.ReadAllBytes(rutaPlantilla);
            using var ms = new MemoryStream();
            ms.Write(bytes, 0, bytes.Length);

            var varDict = new Dictionary<string, string?>(variables, StringComparer.OrdinalIgnoreCase);

            using (var doc = WordprocessingDocument.Open(ms, isEditable: true))
            {
                foreach (var part in EnumerateTextParts(doc))
                {
                    // 1. Reemplazo en párrafos (maneja tokens normales y tokens partidos entre múltiples <w:r><w:t>)
                    foreach (var p in part.RootElement!.Descendants<Paragraph>())
                    {
                        var textNodes = p.Descendants<Text>().ToList();
                        if (!textNodes.Any()) continue;

                        // Reemplazo directo en cada nodo Text
                        foreach (var text in textNodes)
                        {
                            if (string.IsNullOrEmpty(text.Text) || !text.Text.Contains("{{")) continue;

                            text.Text = TokenRegex.Replace(text.Text, match =>
                            {
                                var key = match.Groups[1].Value;
                                if (varDict.TryGetValue(key, out var replacement))
                                    return replacement ?? string.Empty;
                                return match.Value;
                            });
                        }

                        // Si tras el reemplazo directo aún quedan tokens partidos entre runs adyacentes de Word:
                        var pText = string.Concat(textNodes.Select(t => t.Text));
                        if (pText.Contains("{{") && TokenRegex.IsMatch(pText))
                        {
                            var replacedText = TokenRegex.Replace(pText, match =>
                            {
                                var key = match.Groups[1].Value;
                                if (varDict.TryGetValue(key, out var replacement))
                                    return replacement ?? string.Empty;
                                return match.Value;
                            });

                            if (replacedText != pText)
                            {
                                textNodes[0].Text = replacedText;
                                for (int i = 1; i < textNodes.Count; i++)
                                {
                                    textNodes[i].Text = string.Empty;
                                }
                            }
                        }
                    }

                    // 2. Reemplazo en Text nodes no contenidos directamente en Paragraphs
                    foreach (var text in part.RootElement.Descendants<Text>())
                    {
                        if (text.Parent is Paragraph) continue;
                        if (string.IsNullOrEmpty(text.Text) || !text.Text.Contains("{{")) continue;

                        text.Text = TokenRegex.Replace(text.Text, match =>
                        {
                            var key = match.Groups[1].Value;
                            if (varDict.TryGetValue(key, out var replacement))
                                return replacement ?? string.Empty;
                            return match.Value;
                        });
                    }
                }
                doc.MainDocumentPart!.Document.Save();
            }

            return ms.ToArray();
        }

        /// <summary>
        /// Devuelve las partes del .docx que contienen texto susceptible de tener tokens:
        /// documento principal, headers, footers, comments, footnotes, endnotes.
        /// Usa <see cref="OpenXmlPartContainer.GetPartsOfType{T}"/> para compatibilidad
        /// entre versiones del SDK (2.x expone <c>CommentsPart</c>, 3.x usa nombres distintos).
        /// </summary>
        private static IEnumerable<OpenXmlPart> EnumerateTextParts(WordprocessingDocument doc)
        {
            var main = doc.MainDocumentPart;
            if (main?.RootElement != null) yield return main;

            if (main != null)
            {
                foreach (var h in main.HeaderParts)
                    if (h?.RootElement != null) yield return h;
                foreach (var f in main.FooterParts)
                    if (f?.RootElement != null) yield return f;

                // Comments, footnotes y endnotes: enumerar por tipo (estable entre versiones).
                foreach (var part in main.GetPartsOfType<OpenXmlPart>())
                {
                    // Filtrar por nombre de clase como string estable
                    var typeName = part.GetType().Name;
                    if (typeName.Contains("Comment", StringComparison.Ordinal) ||
                        typeName.Contains("Footnote", StringComparison.Ordinal) ||
                        typeName.Contains("Endnote", StringComparison.Ordinal))
                    {
                        if (part.RootElement != null) yield return part;
                    }
                }
            }
        }
    }
}