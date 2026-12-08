using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio que agrega datos para el dashboard del módulo Expedientes
    /// (<c>/VehiculosExpediente</c>). Combina el catálogo estático de
    /// <see cref="TipoDocumentoExpedienteCatalog"/> con conteos reales
    /// de la tabla <c>VehiculoDocumentos</c>.
    /// </summary>
    public interface IVehiculoExpedienteService
    {
        Task<VehiculoExpedienteDashboardViewModel> ObtenerDashboardAsync();
        Task<List<VehiculoDocumento>> ObtenerRecientesAsync(int top = 10);
        Task<Dictionary<string, int>> ContarPorCategoriaAsync();
    }

    public class VehiculoExpedienteService : IVehiculoExpedienteService
    {
        private readonly ApplicationDbContext _context;

        public VehiculoExpedienteService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<VehiculoExpedienteDashboardViewModel> ObtenerDashboardAsync()
        {
            // Carga única de los documentos del módulo (5 categorías canónicas)
            var slugs = TipoDocumentoExpedienteCatalog.GetAll().Select(m => m.Slug).ToList();

            // Documentos por categoría
            var docsPorCategoria = await _context.VehiculoDocumentos
                .Where(d => slugs.Contains(d.TipoDocumento))
                .GroupBy(d => d.TipoDocumento)
                .Select(g => new { Tipo = g.Key, Count = g.Count(), Ultimo = g.Max(x => x.FechaSubida) })
                .ToListAsync();

            // Estadísticas globales
            var totalDocumentos = docsPorCategoria.Sum(x => x.Count);
            var inicioMes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var documentosEsteMes = await _context.VehiculoDocumentos
                .Where(d => slugs.Contains(d.TipoDocumento) && d.FechaSubida >= inicioMes)
                .CountAsync();

            var vehiculosConExpediente = await _context.VehiculoDocumentos
                .Where(d => slugs.Contains(d.TipoDocumento))
                .Select(d => d.VehiculoId)
                .Distinct()
                .CountAsync();

            // Construir tarjetas de categorías
            var categorias = TipoDocumentoExpedienteCatalog.GetAll().Select(meta =>
            {
                var stat = docsPorCategoria.FirstOrDefault(x =>
                    string.Equals(x.Tipo, meta.Slug, StringComparison.OrdinalIgnoreCase));
                return new CategoriaExpedienteCard
                {
                    Tipo = meta.Tipo,
                    Slug = meta.Slug,
                    Nombre = meta.Nombre,
                    Descripcion = meta.Descripcion,
                    Icono = meta.Icono,
                    Color = meta.Color,
                    ColorBadge = meta.ColorBadge,
                    Implementado = meta.Implementado,
                    AccionUrl = meta.AccionUrl,
                    CantidadDocumentos = stat?.Count ?? 0,
                    UltimoDocumento = stat?.Ultimo
                };
            }).ToList();

            // Documentos recientes (top 10)
            var recientes = await ObtenerRecientesAsync(10);

            return new VehiculoExpedienteDashboardViewModel
            {
                TotalDocumentos = totalDocumentos,
                DocumentosEsteMes = documentosEsteMes,
                VehiculosConExpediente = vehiculosConExpediente,
                CategoriasActivas = categorias.Count(c => c.Implementado),
                Categorias = categorias,
                DocumentosRecientes = recientes
            };
        }

        public async Task<List<VehiculoDocumento>> ObtenerRecientesAsync(int top = 10)
        {
            var slugs = TipoDocumentoExpedienteCatalog.GetAll().Select(m => m.Slug).ToList();

            return await _context.VehiculoDocumentos
                .Where(d => slugs.Contains(d.TipoDocumento))
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Modelo)
                .OrderByDescending(d => d.FechaSubida)
                .Take(top)
                .ToListAsync();
        }

        public async Task<Dictionary<string, int>> ContarPorCategoriaAsync()
        {
            var slugs = TipoDocumentoExpedienteCatalog.GetAll().Select(m => m.Slug).ToList();

            var counts = await _context.VehiculoDocumentos
                .Where(d => slugs.Contains(d.TipoDocumento))
                .GroupBy(d => d.TipoDocumento)
                .Select(g => new { Tipo = g.Key, Count = g.Count() })
                .ToListAsync();

            return counts.ToDictionary(c => c.Tipo, c => c.Count);
        }
    }
}
