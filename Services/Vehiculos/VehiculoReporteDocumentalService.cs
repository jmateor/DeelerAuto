using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio para reportes documentales del módulo Expedientes
    /// </summary>
    public interface IVehiculoReporteDocumentalService
    {
        Task<ReporteDocumentalViewModel> ObtenerReporteAsync(DateTime? desde, DateTime? hasta, string? tipoDocumento, int? vehiculoId, int? sucursalId);
        Task<byte[]> ExportarCsvAsync(DateTime? desde, DateTime? hasta, string? tipoDocumento, int? vehiculoId, int? sucursalId);
    }

    public class ReporteDocumentalViewModel
    {
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public string? TipoDocumento { get; set; }
        public int? VehiculoId { get; set; }
        public int? SucursalId { get; set; }

        public List<VehiculoDocumento> Documentos { get; set; } = new();
        public List<SelectListItem> TiposDocumento { get; set; } = new();
        public List<SelectListItem> Vehiculos { get; set; } = new();
        public List<SelectListItem> Sucursales { get; set; } = new();

        // Totales
        public int TotalDocumentos => Documentos.Count;
        public int TotalActosVenta => Documentos.Count(d => d.TipoDocumento == "ActoVenta");
        public int TotalContratos => Documentos.Count(d => d.TipoDocumento == "ContratoCompraventa");
        public int TotalCartasRuta => Documentos.Count(d => d.TipoDocumento == "CartaRuta");
        public int TotalCartasCompromiso => Documentos.Count(d => d.TipoDocumento == "CartaCompromiso");
        public int TotalAcuerdosPago => Documentos.Count(d => d.TipoDocumento == "AcuerdoPago");
        public int TotalOtros => Documentos.Count(d => !new[] { "ActoVenta", "ContratoCompraventa", "CartaRuta", "CartaCompromiso", "AcuerdoPago" }.Contains(d.TipoDocumento));

        // Agrupaciones
        public IEnumerable<GrupoDocumento> PorTipo => Documentos.GroupBy(d => d.TipoDocumento)
            .Select(g => new GrupoDocumento { Tipo = g.Key, Cantidad = g.Count() });

        public IEnumerable<GrupoDocumento> PorMes => Documentos.GroupBy(d => d.FechaSubida.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new GrupoDocumento { Tipo = g.Key, Cantidad = g.Count() });

        public IEnumerable<GrupoDocumento> PorVehiculo => Documentos.GroupBy(d => d.VehiculoId)
            .Select(g => new GrupoDocumento
            {
                Tipo = g.Key.ToString(),
                Cantidad = g.Count(),
                VehiculoVIN = g.First().Vehiculo?.VIN,
                VehiculoDescripcion = $"{g.First().Vehiculo?.Marca?.Nombre} {g.First().Vehiculo?.Modelo?.Nombre} {g.First().Vehiculo?.Anio}"
            });
    }

    public class GrupoDocumento
    {
        public string Tipo { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string? VehiculoVIN { get; set; }
        public string? VehiculoDescripcion { get; set; }
    }

    public class VehiculoReporteDocumentalService : IVehiculoReporteDocumentalService
    {
        private readonly ApplicationDbContext _context;

        public VehiculoReporteDocumentalService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ReporteDocumentalViewModel> ObtenerReporteAsync(
            DateTime? desde, DateTime? hasta, string? tipoDocumento, int? vehiculoId, int? sucursalId)
        {
            var query = _context.VehiculoDocumentos
                .Include(d => d.Vehiculo)
                    .ThenInclude(v => v!.Marca)
                .Include(d => d.Vehiculo)
                    .ThenInclude(v => v!.Modelo)
                .Include(d => d.SubidoPor)
                .AsQueryable();

            // Filtros
            if (desde.HasValue)
                query = query.Where(d => d.FechaSubida >= desde.Value);

            if (hasta.HasValue)
                query = query.Where(d => d.FechaSubida <= hasta.Value);

            if (!string.IsNullOrWhiteSpace(tipoDocumento))
                query = query.Where(d => d.TipoDocumento == tipoDocumento);

            if (vehiculoId.HasValue)
                query = query.Where(d => d.VehiculoId == vehiculoId.Value);

            if (sucursalId.HasValue)
                query = query.Where(d => d.Vehiculo!.SucursalId == sucursalId.Value);

            var documentos = await query.OrderByDescending(d => d.FechaSubida).ToListAsync();

            var vm = new ReporteDocumentalViewModel
            {
                Desde = desde,
                Hasta = hasta,
                TipoDocumento = tipoDocumento,
                VehiculoId = vehiculoId,
                SucursalId = sucursalId,
                Documentos = documentos,
                TiposDocumento = await ObtenerTiposDocumentoAsync(),
                Vehiculos = await ObtenerVehiculosActivosAsync(),
                Sucursales = await ObtenerSucursalesAsync()
            };

            return vm;
        }

        public async Task<byte[]> ExportarCsvAsync(
            DateTime? desde, DateTime? hasta, string? tipoDocumento, int? vehiculoId, int? sucursalId)
        {
            var reporte = await ObtenerReporteAsync(desde, hasta, tipoDocumento, vehiculoId, sucursalId);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Fecha,Vehiculo VIN,Vehiculo,Tipo Documento,Nombre Archivo,Origen,Subido Por,Notas");

            foreach (var doc in reporte.Documentos)
            {
                var vehiculoDesc = doc.Vehiculo != null
                    ? $"{doc.Vehiculo.Marca?.Nombre} {doc.Vehiculo.Modelo?.Nombre} {doc.Vehiculo.Anio}"
                    : "N/A";

                sb.AppendLine($"{doc.FechaSubida:yyyy-MM-dd HH:mm:ss}," +
                    $"\"{doc.Vehiculo?.VIN ?? "N/A"}\"," +
                    $"\"{vehiculoDesc}\"," +
                    $"{doc.TipoDocumento}," +
                    $"\"{doc.NombreArchivo}\"," +
                    $"{doc.Origen}," +
                    $"\"{doc.SubidoPor?.Email ?? "N/A"}\"," +
                    $"\"{(doc.Notas ?? "").Replace("\"", "\"\"")}\"");
            }

            var utf8WithBom = new System.Text.UTF8Encoding(true);
            return utf8WithBom.GetBytes(sb.ToString());
        }

        private async Task<List<SelectListItem>> ObtenerTiposDocumentoAsync()
        {
            return new List<SelectListItem>
            {
                new() { Value = "ActoVenta", Text = "Acto de Venta" },
                new() { Value = "ContratoCompraventa", Text = "Contrato Compraventa" },
                new() { Value = "CartaRuta", Text = "Carta de Ruta" },
                new() { Value = "CartaCompromiso", Text = "Carta Compromiso" },
                new() { Value = "AcuerdoPago", Text = "Acuerdo de Pago" },
                new() { Value = "Otro", Text = "Otro" }
            };
        }

        private async Task<List<SelectListItem>> ObtenerVehiculosActivosAsync()
        {
            return await _context.Vehiculos
                .Where(v => v.Estado != "Vendido")
                .OrderBy(v => v.Marca!.Nombre)
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = $"{v.Marca!.Nombre} {v.Modelo!.Nombre} {v.Anio} ({v.VIN})"
                })
                .ToListAsync();
        }

        private async Task<List<SelectListItem>> ObtenerSucursalesAsync()
        {
            return await _context.Sucursales
                .Where(s => s.Activo)
                .OrderBy(s => s.Nombre)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Nombre
                })
                .ToListAsync();
        }
    }
}
