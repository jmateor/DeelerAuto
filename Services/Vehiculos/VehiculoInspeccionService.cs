using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Facturapro.Services.Vehiculos
{
    public interface IVehiculoInspeccionService
    {
        Task<List<VehiculoInspeccion>> ListarPorVehiculoAsync(int vehiculoId);
        Task<VehiculoInspeccion?> ObtenerPorIdAsync(int id);
        Task<VehiculoInspeccion> RegistrarInspeccionAsync(VehiculoInspeccion inspeccion, string usuarioId);
        Task EliminarInspeccionAsync(int id, string usuarioId);
    }

    public class VehiculoInspeccionService : IVehiculoInspeccionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly ILogger<VehiculoInspeccionService> _logger;

        public VehiculoInspeccionService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            ILogger<VehiculoInspeccionService> logger)
        {
            _context = context;
            _timeline = timeline;
            _logger = logger;
        }

        public async Task<List<VehiculoInspeccion>> ListarPorVehiculoAsync(int vehiculoId)
        {
            return await _context.VehiculoInspecciones
                .Where(i => i.VehiculoId == vehiculoId)
                .Include(i => i.InspectorUsuario)
                .OrderByDescending(i => i.FechaInspeccion)
                .ToListAsync();
        }

        public async Task<VehiculoInspeccion?> ObtenerPorIdAsync(int id)
        {
            return await _context.VehiculoInspecciones
                .Include(i => i.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(i => i.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(i => i.InspectorUsuario)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<VehiculoInspeccion> RegistrarInspeccionAsync(VehiculoInspeccion inspeccion, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.Id == inspeccion.VehiculoId)
                ?? throw new InvalidOperationException($"Vehículo con ID {inspeccion.VehiculoId} no encontrado.");

            inspeccion.FechaRegistro = DateTime.Now;
            inspeccion.FechaInspeccion = DateTime.Now;
            inspeccion.InspectorUsuarioId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId;

            // Actualizar odómetro del vehículo si el kilometraje de la inspección es mayor
            if (inspeccion.Kilometraje > vehiculo.Kilometraje)
            {
                vehiculo.Kilometraje = inspeccion.Kilometraje;
            }

            _context.VehiculoInspecciones.Add(inspeccion);
            await _context.SaveChangesAsync();

            var tipoNombre = TiposInspeccionVehiculo.Catalogo.TryGetValue(inspeccion.TipoInspeccion, out var info)
                ? info.Nombre : inspeccion.TipoInspeccion;

            var resultadoNombre = ResultadosInspeccionVehiculo.Catalogo.TryGetValue(inspeccion.ResultadoAprobacion, out var resInfo)
                ? resInfo.Nombre : inspeccion.ResultadoAprobacion;

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculo.Id,
                tipoEvento: TipoEventoVehiculo.Nota,
                usuarioId: usuarioId,
                descripcion: $"Inspección digital realizada: {tipoNombre}. Calificación: {inspeccion.PuntuacionGeneral}/100 pts ({resultadoNombre}). Km: {inspeccion.Kilometraje:N0} km.",
                metadataJson: JsonSerializer.Serialize(new
                {
                    InspeccionId = inspeccion.Id,
                    inspeccion.TipoInspeccion,
                    inspeccion.PuntuacionGeneral,
                    inspeccion.ResultadoAprobacion,
                    inspeccion.Kilometraje,
                    inspeccion.NivelCombustible,
                    inspeccion.BateriaEstado,
                    inspeccion.NeumaticosEstado
                }));

            return inspeccion;
        }

        public async Task EliminarInspeccionAsync(int id, string usuarioId)
        {
            var inspeccion = await _context.VehiculoInspecciones.FirstOrDefaultAsync(i => i.Id == id);
            if (inspeccion == null) return;

            var vehiculoId = inspeccion.VehiculoId;
            var tipo = inspeccion.TipoInspeccion;

            _context.VehiculoInspecciones.Remove(inspeccion);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculoId,
                tipoEvento: TipoEventoVehiculo.DocumentoEliminado,
                usuarioId: usuarioId,
                descripcion: $"Registro de inspección digital ({tipo}) eliminado.");
        }
    }
}
