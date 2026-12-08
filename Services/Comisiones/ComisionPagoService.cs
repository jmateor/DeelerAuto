using Facturapro.Data;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Comisiones
{
    /// <summary>
    /// Listado de pagos de comisiones.
    /// </summary>
    public interface IComisionPagoService
    {
        Task<List<ComisionPago>> ListarPagosAsync(DateTime? desde, DateTime? hasta, string? vendedorUsuarioId);
        Task<ComisionPago?> ObtenerPagoAsync(int id);
        Task<List<ComisionCalculo>> ObtenerComisionesDelPagoAsync(int pagoId);
    }

    public class ComisionPagoService : IComisionPagoService
    {
        private readonly ApplicationDbContext _context;

        public ComisionPagoService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ComisionPago>> ListarPagosAsync(DateTime? desde, DateTime? hasta, string? vendedorUsuarioId)
        {
            var q = _context.ComisionPagos
                .Include(p => p.Vendedor)
                .Include(p => p.PagadoPor)
                .Include(p => p.Comisiones)
                .AsQueryable();

            if (desde.HasValue) q = q.Where(p => p.FechaPago >= desde.Value);
            if (hasta.HasValue) q = q.Where(p => p.FechaPago < hasta.Value.Date.AddDays(1));
            if (!string.IsNullOrEmpty(vendedorUsuarioId)) q = q.Where(p => p.VendedorUsuarioId == vendedorUsuarioId);

            return await q.OrderByDescending(p => p.FechaPago).ToListAsync();
        }

        public async Task<ComisionPago?> ObtenerPagoAsync(int id)
        {
            return await _context.ComisionPagos
                .Include(p => p.Vendedor)
                .Include(p => p.PagadoPor)
                .Include(p => p.Comisiones).ThenInclude(c => c.Vehiculo!).ThenInclude(v => v!.Marca)
                .Include(p => p.Comisiones).ThenInclude(c => c.Vehiculo!).ThenInclude(v => v!.Modelo)
                .Include(p => p.Comisiones).ThenInclude(c => c.Factura)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<List<ComisionCalculo>> ObtenerComisionesDelPagoAsync(int pagoId)
        {
            return await _context.ComisionCalculos
                .Include(c => c.Vehiculo!).ThenInclude(v => v!.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v!.Modelo)
                .Include(c => c.Factura)
                .Where(c => c.ComisionPagoId == pagoId)
                .OrderBy(c => c.FechaCalculo)
                .ToListAsync();
        }
    }
}
