using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Facturapro.Services.Vehiculos
{
    public class ResumenCosteoVehiculoDto
    {
        public int VehiculoId { get; set; }
        public string VIN { get; set; } = string.Empty;
        public decimal PrecioCompra { get; set; }
        public decimal TotalGastosCapitalizables { get; set; }
        public decimal TotalGastosNoCapitalizables { get; set; }
        public decimal TotalGastos { get; set; }
        public decimal CostoTotalReal { get; set; }
        public decimal? PrecioLista { get; set; }
        public decimal? PrecioVentaPublico { get; set; }
        public decimal? MargenBruto => (PrecioVentaPublico.HasValue && PrecioCompra > 0)
            ? PrecioVentaPublico.Value - PrecioCompra : (decimal?)null;
        public decimal? MargenNetoReal => (PrecioVentaPublico.HasValue && CostoTotalReal > 0)
            ? PrecioVentaPublico.Value - CostoTotalReal : (decimal?)null;
        public decimal? MargenNetoPorcentaje => (PrecioVentaPublico > 0 && CostoTotalReal > 0)
            ? Math.Round((PrecioVentaPublico.Value - CostoTotalReal) / PrecioVentaPublico.Value * 100, 2) : (decimal?)null;

        public Dictionary<string, decimal> GastosPorTipo { get; set; } = new();
        public int CantidadGastos { get; set; }
    }

    public interface IVehiculoGastoService
    {
        Task<List<VehiculoGasto>> ListarPorVehiculoAsync(int vehiculoId);
        Task<VehiculoGasto?> ObtenerPorIdAsync(int id);
        Task<VehiculoGasto> RegistrarGastoAsync(VehiculoGasto gasto, IFormFile? comprobante, string usuarioId);
        Task<VehiculoGasto> ActualizarGastoAsync(VehiculoGasto gasto, IFormFile? comprobante, string usuarioId);
        Task EliminarGastoAsync(int id, string usuarioId);
        Task<ResumenCosteoVehiculoDto> ObtenerResumenCosteoAsync(int vehiculoId);
    }

    public class VehiculoGastoService : IVehiculoGastoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly IWebHostEnvironment _env;

        public VehiculoGastoService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            IWebHostEnvironment env)
        {
            _context = context;
            _timeline = timeline;
            _env = env;
        }

        public async Task<List<VehiculoGasto>> ListarPorVehiculoAsync(int vehiculoId)
        {
            return await _context.VehiculoGastos
                .Where(g => g.VehiculoId == vehiculoId)
                .Include(g => g.Proveedor)
                .Include(g => g.UsuarioRegistro)
                .OrderByDescending(g => g.FechaGasto)
                .ToListAsync();
        }

        public async Task<VehiculoGasto?> ObtenerPorIdAsync(int id)
        {
            return await _context.VehiculoGastos
                .Include(g => g.Vehiculo)
                .Include(g => g.Proveedor)
                .Include(g => g.UsuarioRegistro)
                .FirstOrDefaultAsync(g => g.Id == id);
        }

        public async Task<VehiculoGasto> RegistrarGastoAsync(VehiculoGasto gasto, IFormFile? comprobante, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.Id == gasto.VehiculoId);
            if (vehiculo == null)
                throw new InvalidOperationException($"Vehículo con ID {gasto.VehiculoId} no encontrado.");

            // Calcular monto en DOP si es USD
            if (gasto.Moneda.Equals("USD", StringComparison.OrdinalIgnoreCase))
            {
                if (gasto.TasaCambio <= 0) gasto.TasaCambio = 1.0m;
                gasto.MontoDOP = Math.Round(gasto.Monto * gasto.TasaCambio, 2);
            }
            else
            {
                gasto.Moneda = "DOP";
                gasto.TasaCambio = 1.0m;
                gasto.MontoDOP = gasto.Monto;
            }

            gasto.FechaRegistro = DateTime.Now;
            gasto.UsuarioRegistroId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId;

            // Procesar comprobante adjunto si existe
            if (comprobante != null && comprobante.Length > 0)
            {
                gasto.ComprobanteUrl = await GuardarComprobanteAsync(vehiculo.VIN, comprobante);
            }

            _context.VehiculoGastos.Add(gasto);
            await _context.SaveChangesAsync();

            // Registrar evento en el timeline del vehículo
            var tipoNombre = TiposGastoVehiculo.Catalogo.TryGetValue(gasto.TipoGasto, out var info) ? info.Nombre : gasto.TipoGasto;
            await _timeline.RegistrarAsync(
                vehiculoId: gasto.VehiculoId,
                tipoEvento: TipoEventoVehiculo.GastoRegistrado,
                usuarioId: usuarioId,
                descripcion: $"Gasto registrado: {tipoNombre} - {gasto.Concepto} ({gasto.Moneda} {gasto.Monto:N2})",
                metadataJson: JsonSerializer.Serialize(new
                {
                    GastoId = gasto.Id,
                    gasto.TipoGasto,
                    gasto.Concepto,
                    gasto.Monto,
                    gasto.Moneda,
                    gasto.MontoDOP,
                    gasto.EsCapitalizableAlCosto,
                    gasto.NumeroFacturaNCF,
                    gasto.TallerOTercero
                }));

            return gasto;
        }

        public async Task<VehiculoGasto> ActualizarGastoAsync(VehiculoGasto gasto, IFormFile? comprobante, string usuarioId)
        {
            var existente = await _context.VehiculoGastos
                .Include(g => g.Vehiculo)
                .FirstOrDefaultAsync(g => g.Id == gasto.Id);

            if (existente == null)
                throw new InvalidOperationException($"Gasto con ID {gasto.Id} no encontrado.");

            existente.TipoGasto = gasto.TipoGasto;
            existente.Concepto = gasto.Concepto;
            existente.Monto = gasto.Monto;
            existente.Moneda = gasto.Moneda;
            existente.TasaCambio = gasto.TasaCambio;
            existente.EsCapitalizableAlCosto = gasto.EsCapitalizableAlCosto;
            existente.ProveedorId = gasto.ProveedorId;
            existente.TallerOTercero = gasto.TallerOTercero;
            existente.NumeroFacturaNCF = gasto.NumeroFacturaNCF;
            existente.FechaGasto = gasto.FechaGasto;
            existente.Notas = gasto.Notas;

            if (existente.Moneda.Equals("USD", StringComparison.OrdinalIgnoreCase))
            {
                if (existente.TasaCambio <= 0) existente.TasaCambio = 1.0m;
                existente.MontoDOP = Math.Round(existente.Monto * existente.TasaCambio, 2);
            }
            else
            {
                existente.Moneda = "DOP";
                existente.TasaCambio = 1.0m;
                existente.MontoDOP = existente.Monto;
            }

            if (comprobante != null && comprobante.Length > 0)
            {
                var vin = existente.Vehiculo?.VIN ?? "GENERAL";
                existente.ComprobanteUrl = await GuardarComprobanteAsync(vin, comprobante);
            }

            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: existente.VehiculoId,
                tipoEvento: TipoEventoVehiculo.GastoModificado,
                usuarioId: usuarioId,
                descripcion: $"Gasto modificado: {existente.Concepto} ({existente.Moneda} {existente.Monto:N2})");

            return existente;
        }

        public async Task EliminarGastoAsync(int id, string usuarioId)
        {
            var gasto = await _context.VehiculoGastos.FirstOrDefaultAsync(g => g.Id == id);
            if (gasto == null) return;

            var vehiculoId = gasto.VehiculoId;
            var concepto = gasto.Concepto;
            var monto = gasto.MontoDOP;

            _context.VehiculoGastos.Remove(gasto);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculoId,
                tipoEvento: TipoEventoVehiculo.GastoEliminado,
                usuarioId: usuarioId,
                descripcion: $"Gasto eliminado: {concepto} (RD$ {monto:N2})");
        }

        public async Task<ResumenCosteoVehiculoDto> ObtenerResumenCosteoAsync(int vehiculoId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Gastos)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);

            if (vehiculo == null)
                throw new InvalidOperationException($"Vehículo con ID {vehiculoId} no encontrado.");

            var gastos = vehiculo.Gastos.ToList();
            var capitalizables = gastos.Where(g => g.EsCapitalizableAlCosto).Sum(g => g.MontoDOP);
            var noCapitalizables = gastos.Where(g => !g.EsCapitalizableAlCosto).Sum(g => g.MontoDOP);
            var precioCompra = vehiculo.PrecioCompra ?? 0m;

            var porTipo = gastos
                .GroupBy(g => g.TipoGasto)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.MontoDOP));

            return new ResumenCosteoVehiculoDto
            {
                VehiculoId = vehiculo.Id,
                VIN = vehiculo.VIN,
                PrecioCompra = precioCompra,
                TotalGastosCapitalizables = capitalizables,
                TotalGastosNoCapitalizables = noCapitalizables,
                TotalGastos = capitalizables + noCapitalizables,
                CostoTotalReal = precioCompra + capitalizables,
                PrecioLista = vehiculo.PrecioLista,
                PrecioVentaPublico = vehiculo.PrecioVentaPublico,
                GastosPorTipo = porTipo,
                CantidadGastos = gastos.Count
            };
        }

        private async Task<string> GuardarComprobanteAsync(string vin, IFormFile archivo)
        {
            var carpeta = Path.Combine(_env.WebRootPath, "uploads", "vehiculos", "gastos", vin);
            if (!Directory.Exists(carpeta))
                Directory.CreateDirectory(carpeta);

            var extension = Path.GetExtension(archivo.FileName);
            var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }

            return $"/uploads/vehiculos/gastos/{vin}/{nombreArchivo}";
        }
    }
}
