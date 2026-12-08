using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Comisiones
{
    // ========================================================================
    // REGLAS
    // ========================================================================

    /// <summary>
    /// CRUD de reglas de porcentaje de comisión por vendedor.
    /// </summary>
    public interface IComisionReglaService
    {
        Task<List<ComisionRegla>> ListarReglasAsync(bool soloVigentes = true);
        Task<List<ComisionRegla>> ListarReglasPorVendedorAsync(string usuarioId);
        Task<ComisionRegla?> ObtenerReglaVigenteAsync(string usuarioId, DateTime fecha);
        Task<ComisionRegla> CrearAsync(ComisionRegla regla, string? creadoPorId);
        Task<ComisionRegla> ActualizarAsync(ComisionRegla regla, string? modificadoPorId);
        Task CerrarReglaAsync(int id, DateTime vigenteHasta, string? modificadoPorId);
        Task<List<VendedorSelectItem>> ListarVendedoresAsync();

        // Configuración singleton
        Task<ComisionConfiguracion> ObtenerConfiguracionAsync();
        Task<ComisionConfiguracion> GuardarConfiguracionAsync(ComisionConfiguracion config, string? modificadoPorId);
    }

    public class ComisionReglaService : IComisionReglaService
    {
        private readonly ApplicationDbContext _context;

        public ComisionReglaService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ComisionRegla>> ListarReglasAsync(bool soloVigentes = true)
        {
            var q = _context.ComisionReglas
                .Include(r => r.Usuario)
                .AsQueryable();
            if (soloVigentes)
                q = q.Where(r => r.Activo && r.VigenteHasta == null || r.VigenteHasta >= DateTime.Today);
            return await q.OrderBy(r => r.Usuario!.NombreCompleto).ThenByDescending(r => r.VigenteDesde).ToListAsync();
        }

        public async Task<List<ComisionRegla>> ListarReglasPorVendedorAsync(string usuarioId)
        {
            return await _context.ComisionReglas
                .Where(r => r.UsuarioId == usuarioId)
                .OrderByDescending(r => r.VigenteDesde)
                .ToListAsync();
        }

        public async Task<ComisionRegla?> ObtenerReglaVigenteAsync(string usuarioId, DateTime fecha)
        {
            return await _context.ComisionReglas
                .Where(r => r.UsuarioId == usuarioId
                    && r.Activo
                    && r.VigenteDesde <= fecha
                    && (r.VigenteHasta == null || r.VigenteHasta >= fecha))
                .OrderByDescending(r => r.VigenteDesde)
                .FirstOrDefaultAsync();
        }

        public async Task<ComisionRegla> CrearAsync(ComisionRegla regla, string? creadoPorId)
        {
            // Si tiene VigenteDesde hoy o anterior, cerrar la regla vigente anterior del mismo vendedor
            if (regla.VigenteDesde <= DateTime.Today)
            {
                var reglaAnterior = await ObtenerReglaVigenteAsync(regla.UsuarioId, DateTime.Today);
                if (reglaAnterior != null && reglaAnterior.Id != regla.Id)
                {
                    reglaAnterior.VigenteHasta = regla.VigenteDesde.AddDays(-1);
                    _context.ComisionReglas.Update(reglaAnterior);
                }
            }

            regla.FechaCreacion = DateTime.Now;
            regla.CreadoPorId = creadoPorId;
            _context.ComisionReglas.Add(regla);
            await _context.SaveChangesAsync();
            return regla;
        }

        public async Task<ComisionRegla> ActualizarAsync(ComisionRegla regla, string? modificadoPorId)
        {
            var actual = await _context.ComisionReglas.FindAsync(regla.Id);
            if (actual == null) throw new InvalidOperationException($"Regla {regla.Id} no existe");

            actual.Porcentaje = regla.Porcentaje;
            actual.VigenteDesde = regla.VigenteDesde;
            actual.VigenteHasta = regla.VigenteHasta;
            actual.Activo = regla.Activo;
            actual.Notas = regla.Notas;
            // No se modifica CreadoPorId ni FechaCreacion
            await _context.SaveChangesAsync();
            return actual;
        }

        public async Task CerrarReglaAsync(int id, DateTime vigenteHasta, string? modificadoPorId)
        {
            var regla = await _context.ComisionReglas.FindAsync(id);
            if (regla == null) return;
            regla.VigenteHasta = vigenteHasta;
            regla.Activo = false;
            await _context.SaveChangesAsync();
        }

        public async Task<List<VendedorSelectItem>> ListarVendedoresAsync()
        {
            // Traer todos los usuarios con Rol "Vendedor" o "Gerente" (pueden vender también)
            var users = await _context.Users
                .Where(u => u.Activo && (u.Rol == "Vendedor" || u.Rol == "Gerente" || u.Rol == "Admin"))
                .OrderBy(u => u.NombreCompleto)
                .ToListAsync();

            var result = new List<VendedorSelectItem>();
            foreach (var u in users)
            {
                var reglaVigente = await ObtenerReglaVigenteAsync(u.Id, DateTime.Today);
                result.Add(new VendedorSelectItem
                {
                    Id = u.Id,
                    NombreCompleto = u.NombreCompleto,
                    Email = u.Email ?? "",
                    PorcentajeVigente = reglaVigente?.Porcentaje
                });
            }
            return result;
        }

        public async Task<ComisionConfiguracion> ObtenerConfiguracionAsync()
        {
            var config = await _context.ComisionConfiguraciones.FirstOrDefaultAsync();
            if (config == null)
            {
                config = new ComisionConfiguracion { Id = 1 };
                _context.ComisionConfiguraciones.Add(config);
                await _context.SaveChangesAsync();
            }
            return config;
        }

        public async Task<ComisionConfiguracion> GuardarConfiguracionAsync(ComisionConfiguracion config, string? modificadoPorId)
        {
            var actual = await ObtenerConfiguracionAsync();
            actual.PorcentajeDefault = config.PorcentajeDefault;
            actual.AplicarPorcentajeVehiculo = config.AplicarPorcentajeVehiculo;
            actual.MonedaBase = string.IsNullOrEmpty(config.MonedaBase) ? "DOP" : config.MonedaBase;
            actual.FechaModificacion = DateTime.Now;
            actual.ModificadoPorId = modificadoPorId;
            await _context.SaveChangesAsync();
            return actual;
        }
    }
}
