using System.Text;

namespace Facturapro.Services.Common
{
    /// <summary>
    /// Helper para generar archivos CSV con UTF-8 BOM (compatible con Excel).
    /// Patrón replicado de ComisionReporteService; extraído para evitar duplicación
    /// entre el reporte de Comisiones y el Reporte Documental de Expedientes.
    /// </summary>
    public static class CsvExporter
    {
        /// <summary>
        /// Genera bytes CSV con BOM. Las celdas que contengan coma, comillas o saltos
        /// de línea se envuelven en comillas y duplican las comillas internas.
        /// </summary>
        public static byte[] ToBytes(IEnumerable<string> headers, IEnumerable<IEnumerable<string?>> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", headers.Select(Escape)));
            foreach (var row in rows)
                sb.AppendLine(string.Join(",", row.Select(Escape)));
            return new UTF8Encoding(true).GetBytes(sb.ToString());
        }

        private static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }
    }
}
