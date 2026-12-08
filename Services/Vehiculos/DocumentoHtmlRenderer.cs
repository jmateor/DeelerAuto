using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Utilidad para renderizar el contenido de documentos Word (.docx) o texto en HTML limpio y seguro
    /// listo para visualización e impresión web en el módulo de expedientes.
    /// </summary>
    public static class DocumentoHtmlRenderer
    {
        public static string ConvertDocxToHtml(byte[] docxBytes)
        {
            if (docxBytes == null || docxBytes.Length == 0)
                return "<p class=\"text-muted fst-italic\">Documento vacío sin contenido.</p>";

            try
            {
                using var ms = new MemoryStream(docxBytes);
                using var doc = WordprocessingDocument.Open(ms, isEditable: false);
                var body = doc.MainDocumentPart?.Document?.Body;
                if (body == null)
                    return "<p class=\"text-muted fst-italic\">El documento no contiene cuerpo de texto.</p>";

                var sb = new StringBuilder();
                foreach (var element in body.Elements())
                {
                    if (element is Paragraph p)
                    {
                        var jc = p.ParagraphProperties?.Justification?.Val?.Value;
                        string alignStyle = "";
                        if (jc == JustificationValues.Center) alignStyle = "text-center";
                        else if (jc == JustificationValues.Right) alignStyle = "text-end";
                        else if (jc == JustificationValues.Both) alignStyle = "text-justify";

                        var html = RenderParagraph(p);
                        if (string.IsNullOrWhiteSpace(html))
                        {
                            sb.AppendLine("<div class=\"doc-spacer my-2\"></div>");
                        }
                        else
                        {
                            // Detectar si parece un encabezado/título principal
                            if (html.StartsWith("<strong>") && html.EndsWith("</strong>") && html.Length < 140 && (html.ToUpper().Contains("ACTO") || html.ToUpper().Contains("CONTRATO") || html.ToUpper().Contains("CARTA") || html.ToUpper().Contains("ACUERDO")))
                            {
                                sb.AppendLine($"<h4 class=\"doc-title text-center text-primary fw-bold my-3 pb-2 border-bottom\">{html}</h4>");
                            }
                            else
                            {
                                sb.AppendLine($"<p class=\"doc-paragraph mb-2 {alignStyle}\">{html}</p>");
                            }
                        }
                    }
                    else if (element is Table table)
                    {
                        sb.AppendLine(RenderTable(table));
                    }
                }

                return sb.ToString();
            }
            catch
            {
                // Fallback de texto plano si no es un docx válido o falla la descompresión
                return ConvertTextToHtml(Encoding.UTF8.GetString(docxBytes));
            }
        }

        public static string ConvertTextToHtml(string plainText)
        {
            if (string.IsNullOrWhiteSpace(plainText))
                return "<p class=\"text-muted fst-italic\">Sin contenido.</p>";

            var sb = new StringBuilder();
            var lines = plainText.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed))
                {
                    sb.AppendLine("<div class=\"doc-spacer my-2\"></div>");
                    continue;
                }

                var encoded = System.Net.WebUtility.HtmlEncode(trimmed);

                // Si parece título
                if (encoded.ToUpper() == encoded && encoded.Length < 80 && (encoded.Contains("ACTO") || encoded.Contains("CONTRATO") || encoded.Contains("CARTA") || encoded.Contains("ACUERDO")))
                {
                    sb.AppendLine($"<h4 class=\"doc-title text-center text-primary fw-bold my-3 pb-2 border-bottom\">{encoded}</h4>");
                    continue;
                }

                // Detectar pares clave: valor
                if (encoded.Contains(":") && !encoded.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    var colonIdx = encoded.IndexOf(':');
                    var key = encoded.Substring(0, colonIdx);
                    var val = encoded.Substring(colonIdx + 1);
                    sb.AppendLine($"<p class=\"doc-paragraph mb-1\"><strong>{key}:</strong>{val}</p>");
                }
                else
                {
                    sb.AppendLine($"<p class=\"doc-paragraph mb-2\">{encoded}</p>");
                }
            }

            return sb.ToString();
        }

        private static string RenderParagraph(Paragraph p)
        {
            var sb = new StringBuilder();
            foreach (var run in p.Elements<Run>())
            {
                var rPr = run.RunProperties;
                bool isBold = rPr?.Bold != null && (rPr.Bold.Val == null || rPr.Bold.Val.Value);
                bool isItalic = rPr?.Italic != null && (rPr.Italic.Val == null || rPr.Italic.Val.Value);
                bool isUnderline = rPr?.Underline != null;

                var runText = new StringBuilder();
                foreach (var child in run.Elements())
                {
                    if (child is Text t)
                    {
                        runText.Append(System.Net.WebUtility.HtmlEncode(t.Text));
                    }
                    else if (child is Break)
                    {
                        runText.Append("<br/>");
                    }
                    else if (child is TabChar)
                    {
                        runText.Append("&nbsp;&nbsp;&nbsp;&nbsp;");
                    }
                }

                var text = runText.ToString();
                if (string.IsNullOrEmpty(text)) continue;

                if (isBold) text = $"<strong>{text}</strong>";
                if (isItalic) text = $"<em>{text}</em>";
                if (isUnderline) text = $"<u>{text}</u>";

                sb.Append(text);
            }
            return sb.ToString();
        }

        private static string RenderTable(Table table)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<div class=\"table-responsive my-3\"><table class=\"table table-bordered table-sm doc-table align-middle\"><tbody>");
            foreach (var row in table.Elements<TableRow>())
            {
                sb.AppendLine("<tr>");
                foreach (var cell in row.Elements<TableCell>())
                {
                    sb.Append("<td>");
                    foreach (var p in cell.Elements<Paragraph>())
                    {
                        var pText = RenderParagraph(p);
                        if (!string.IsNullOrWhiteSpace(pText))
                            sb.Append($"<p class=\"mb-1\">{pText}</p>");
                    }
                    sb.AppendLine("</td>");
                }
                sb.AppendLine("</tr>");
            }
            sb.AppendLine("</tbody></table></div>");
            return sb.ToString();
        }
    }
}
