using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Financieras
{
    public interface IFinancieraService
    {
        Task<(List<Financiera> Items, int Total)> ListarAsync(
            string? busqueda = null, bool? soloActivas = true,
            int pagina = 1, int tamanoPagina = 20);

        Task<Financiera?> ObtenerPorIdAsync(int id);
        Task<List<Financiera>> ListarActivasAsync();
        Task<Financiera> CrearAsync(Financiera financiera, string? usuarioId);
        Task<Financiera> ActualizarAsync(Financiera financiera, string? usuarioId);
        Task<bool> DesactivarAsync(int id, string? usuarioId);
        Task<int> ContarSolicitudesAsync(int financieraId);
    }

    public class FinancieraService : IFinancieraService
    {
        private readonly ApplicationDbContext _context;

        public FinancieraService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(List<Financiera> Items, int Total)> ListarAsync(
            string? busqueda = null, bool? soloActivas = true,
            int pagina = 1, int tamanoPagina = 20)
        {
            var q = _context.Financieras.AsQueryable();

            if (soloActivas == true)
                q = q.Where(f => f.Activo);
            else if (soloActivas == false)
                q = q.Where(f => !f.Activo);

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var b = busqueda.Trim().ToLower();
                q = q.Where(f =>
                    f.Nombre.ToLower().Contains(b) ||
                    (f.RNC != null && f.RNC.Contains(b)) ||
                    (f.Contacto != null && f.Contacto.ToLower().Contains(b)));
            }

            var total = await q.CountAsync();

            var items = await q
                .OrderBy(f => f.Nombre)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync();

            // Enriquecer con conteo de solicitudes
            var ids = items.Select(f => f.Id).ToList();
            if (ids.Any())
            {
                var counts = await _context.SolicitudesFinanciamiento
                    .Where(s => ids.Contains(s.FinancieraId))
                    .GroupBy(s => s.FinancieraId)
                    .Select(g => new { Id = g.Key, Count = g.Count() })
                    .ToListAsync();
                foreach (var item in items)
                    item.TotalSolicitudes = counts.FirstOrDefault(c => c.Id == item.Id)?.Count ?? 0;
            }

            return (items, total);
        }

        public async Task<Financiera?> ObtenerPorIdAsync(int id)
        {
            return await _context.Financieras
                .FirstOrDefaultAsync(f => f.Id == id);
        }

        public async Task<List<Financiera>> ListarActivasAsync()
        {
            return await _context.Financieras
                .Where(f => f.Activo)
                .OrderBy(f => f.Nombre)
                .ToListAsync();
        }

        public async Task<Financiera> CrearAsync(Financiera financiera, string? usuarioId)
        {
            financiera.FechaAlta = DateTime.Now;
            financiera.Activo = true;
            _context.Financieras.Add(financiera);
            await _context.SaveChangesAsync();
            return financiera;
        }

        public async Task<Financiera> ActualizarAsync(Financiera financiera, string? usuarioId)
        {
            var existing = await _context.Financieras.FindAsync(financiera.Id);
            if (existing == null) throw new InvalidOperationException($"Financiera {financiera.Id} no encontrada.");

            existing.Nombre = financiera.Nombre;
            existing.RNC = financiera.RNC;
            existing.Telefono = financiera.Telefono;
            existing.Email = financiera.Email;
            existing.Direccion = financiera.Direccion;
            existing.Contacto = financiera.Contacto;
            existing.TelefonoContacto = financiera.TelefonoContacto;
            existing.EmailContacto = financiera.EmailContacto;
            existing.Requisitos = financiera.Requisitos;
            existing.Activo = financiera.Activo;

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DesactivarAsync(int id, string? usuarioId)
        {
            var f = await _context.Financieras.FindAsync(id);
            if (f == null) return false;
            f.Activo = false;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> ContarSolicitudesAsync(int financieraId)
        {
            return await _context.SolicitudesFinanciamiento
                .CountAsync(s => s.FinancieraId == financieraId);
        }
    }
}
