using System.Text;
using Facturapro.Data;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Comisiones
{
    /// <summary>
    /// Generación de reportes y exportación CSV de Comisiones.
    /// </summary>
    public interface IComisionReporteService
    {
        Task<byte[]> ExportarCsvAsync(DateTime desde, DateTime hasta, string? vendedorUsuarioId = null);
    }

    public class ComisionReporteService : IComisionReporteService
    {
        private readonly ApplicationDbContext _context;

        public ComisionReporteService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<byte[]> ExportarCsvAsync(DateTime desde, DateTime hasta, string? vendedorUsuarioId = null)
        {
            var hastaExcl = hasta.Date.AddDays(1);
            var q = _context.ComisionCalculos
                .Include(c => c.Factura)
                .Include(c => c.Vehiculo!).ThenInclude(v => v!.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v!.Modelo)
                .Include(c => c.Vendedor)
                .Where(c => c.FechaCalculo >= desde && c.FechaCalculo < hastaExcl);

            if (!string.IsNullOrEmpty(vendedorUsuarioId))
                q = q.Where(c => c.VendedorUsuarioId == vendedorUsuarioId);

            var calculos = await q.OrderByDescending(c => c.FechaCalculo).ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("FechaCálculo,NúmeroFactura,eNCF,VIN,Marca,Modelo,Año,Vendedor,Email,PrecioBase,Porcentaje,MontoComisión,Estado,MotivoCancelación");

            foreach (var c in calculos)
            {
                var vehiculo = c.Vehiculo;
                var factura = c.Factura;
                var vendedor = c.Vendedor;
                sb.Append(EscapeCsv(c.FechaCalculo.ToString("yyyy-MM-dd HH:mm:ss"))).Append(',');
                sb.Append(EscapeCsv(factura?.NumeroFactura ?? "")).Append(',');
                sb.Append(EscapeCsv(factura?.eNCF ?? "")).Append(',');
                sb.Append(EscapeCsv(vehiculo?.VIN ?? "")).Append(',');
                sb.Append(EscapeCsv(vehiculo?.Marca?.Nombre ?? "")).Append(',');
                sb.Append(EscapeCsv(vehiculo?.Modelo?.Nombre ?? "")).Append(',');
                sb.Append(vehiculo?.Anio.ToString() ?? "").Append(',');
                sb.Append(EscapeCsv(vendedor?.NombreCompleto ?? "")).Append(',');
                sb.Append(EscapeCsv(vendedor?.Email ?? "")).Append(',');
                sb.Append(c.PrecioBase.ToString("F2")).Append(',');
                sb.Append(c.PorcentajeAplicado.ToString("F2")).Append(',');
                sb.Append(c.MontoComision.ToString("F2")).Append(',');
                sb.Append(c.Estado.ToString()).Append(',');
                sb.Append(EscapeCsv(c.MotivoCancelacion ?? ""));
                sb.AppendLine();
            }

            // UTF-8 con BOM (ADR-005)
            var utf8WithBom = new UTF8Encoding(true);
            return utf8WithBom.GetBytes(sb.ToString());
        }

        private static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }
    }
}
