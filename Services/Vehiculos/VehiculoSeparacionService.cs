using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    public interface IVehiculoSeparacionService
    {
        Task<List<VehiculoSeparacion>> ListarAsync(int? vehiculoId = null, int? clienteId = null, string? estado = null);
        Task<VehiculoSeparacion?> ObtenerPorIdAsync(int id);
        Task<VehiculoSeparacion?> ObtenerSeparacionActivaPorVehiculoAsync(int vehiculoId);
        Task<VehiculoSeparacion> RegistrarSeparacionAsync(VehiculoSeparacionCrearViewModel model, string usuarioId);
        Task<bool> CancelarSeparacionAsync(int id, string motivo, string usuarioId);
        Task<bool> AplicarSeparacionAVentaAsync(int separacionId, int facturaId, string usuarioId);
    }

    public class VehiculoSeparacionService : IVehiculoSeparacionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly ILogger<VehiculoSeparacionService> _logger;

        public VehiculoSeparacionService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            ILogger<VehiculoSeparacionService> logger)
        {
            _context = context;
            _timeline = timeline;
            _logger = logger;
        }

        public async Task<List<VehiculoSeparacion>> ListarAsync(int? vehiculoId = null, int? clienteId = null, string? estado = null)
        {
            var query = _context.VehiculoSeparaciones
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(s => s.Cliente)
                .Include(s => s.Usuario)
                .AsQueryable();

            if (vehiculoId.HasValue)
                query = query.Where(s => s.VehiculoId == vehiculoId.Value);

            if (clienteId.HasValue)
                query = query.Where(s => s.ClienteId == clienteId.Value);

            if (!string.IsNullOrWhiteSpace(estado))
                query = query.Where(s => s.Estado == estado);

            return await query.OrderByDescending(s => s.FechaSeparacion).ToListAsync();
        }

        public async Task<VehiculoSeparacion?> ObtenerPorIdAsync(int id)
        {
            return await _context.VehiculoSeparaciones
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Color)
                .Include(s => s.Cliente)
                .Include(s => s.Usuario)
                .Include(s => s.FacturaVenta)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<VehiculoSeparacion?> ObtenerSeparacionActivaPorVehiculoAsync(int vehiculoId)
        {
            return await _context.VehiculoSeparaciones
                .Include(s => s.Cliente)
                .Include(s => s.Usuario)
                .Where(s => s.VehiculoId == vehiculoId && s.Estado == "Activa")
                .OrderByDescending(s => s.FechaSeparacion)
                .FirstOrDefaultAsync();
        }

        public async Task<VehiculoSeparacion> RegistrarSeparacionAsync(VehiculoSeparacionCrearViewModel model, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos.FindAsync(model.VehiculoId);
            if (vehiculo == null)
                throw new InvalidOperationException("Vehículo no encontrado.");

            string resolvedUserId = usuarioId;
            if (string.IsNullOrWhiteSpace(resolvedUserId))
            {
                var primerUser = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
                resolvedUserId = primerUser ?? string.Empty;
            }

            // Generar número de recibo secuencial único
            var countHoy = await _context.VehiculoSeparaciones.CountAsync(s => s.FechaSeparacion.Date == DateTime.Today) + 1;
            var numeroRecibo = $"REC-{DateTime.Today:yyyyMMdd}-{countHoy:D3}";

            var separacion = new VehiculoSeparacion
            {
                NumeroRecibo = numeroRecibo,
                VehiculoId = model.VehiculoId,
                ClienteId = model.ClienteId,
                UsuarioId = resolvedUserId,
                MontoAbono = model.MontoAbono,
                PrecioTotalPactado = model.PrecioTotalPactado,
                MetodoPago = model.MetodoPago,
                ReferenciaPago = model.ReferenciaPago,
                FechaSeparacion = DateTime.Now,
                FechaLimite = model.FechaLimite,
                Estado = "Activa",
                Notas = model.Notas
            };

            // Bloquear vehículo como Reservado
            vehiculo.Estado = "Reservado";

            _context.VehiculoSeparaciones.Add(separacion);
            await _context.SaveChangesAsync();

            // Registrar en el timeline de auditoría del vehículo
            await _timeline.RegistrarAsync(
                vehiculoId: vehiculo.Id,
                tipoEvento: "VehiculoReservado",
                usuarioId: resolvedUserId,
                descripcion: $"Abono de RD$ {model.MontoAbono:N2} recibido vía {model.MetodoPago}. Balance restante: RD$ {separacion.MontoPendiente:N2}. Vence: {model.FechaLimite:dd/MM/yyyy}.",
                estadoAnterior: "Disponible",
                estadoNuevo: "Reservado");

            _logger.LogInformation("Separación {NumeroRecibo} creada para vehículo {VehiculoId} por {UsuarioId}", numeroRecibo, model.VehiculoId, resolvedUserId);

            return separacion;
        }

        public async Task<bool> CancelarSeparacionAsync(int id, string motivo, string usuarioId)
        {
            var separacion = await _context.VehiculoSeparaciones.Include(s => s.Vehiculo).FirstOrDefaultAsync(s => s.Id == id);
            if (separacion == null || separacion.Estado != "Activa") return false;

            separacion.Estado = "Cancelada";
            separacion.FechaResolucion = DateTime.Now;
            separacion.Notas = $"{separacion.Notas} [CANCELADA: {motivo} por {usuarioId}]";

            // Liberar vehículo a Disponible
            if (separacion.Vehiculo != null && separacion.Vehiculo.Estado == "Reservado")
            {
                separacion.Vehiculo.Estado = "Disponible";
            }

            await _context.SaveChangesAsync();

            if (separacion.VehiculoId > 0)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: separacion.VehiculoId,
                    tipoEvento: "EstadoCambiado",
                    usuarioId: usuarioId,
                    descripcion: $"La separación {separacion.NumeroRecibo} fue cancelada. Motivo: {motivo}.",
                    estadoAnterior: "Reservado",
                    estadoNuevo: "Disponible");
            }

            return true;
        }

        public async Task<bool> AplicarSeparacionAVentaAsync(int separacionId, int facturaId, string usuarioId)
        {
            var separacion = await _context.VehiculoSeparaciones.FindAsync(separacionId);
            if (separacion == null || separacion.Estado != "Activa") return false;

            separacion.Estado = "AplicadaAVenta";
            separacion.FacturaVentaId = facturaId;
            separacion.FechaResolucion = DateTime.Now;

            await _context.SaveChangesAsync();
            return true;
        }
    }
}
