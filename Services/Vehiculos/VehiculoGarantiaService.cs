using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    public interface IVehiculoGarantiaService
    {
        Task<List<VehiculoGarantia>> ListarAsync(int? vehiculoId = null, int? clienteId = null, string? estado = null);
        Task<VehiculoGarantia?> ObtenerPorIdAsync(int id);
        Task<VehiculoGarantia?> ObtenerPorVehiculoIdAsync(int vehiculoId);
        Task<VehiculoGarantia> EmitirGarantiaAsync(VehiculoGarantiaEmitirViewModel model, string usuarioId);
        Task<VehiculoGarantiaReclamo> RegistrarReclamoAsync(VehiculoGarantiaReclamoViewModel model, string usuarioId);
        Task<bool> ResolverReclamoAsync(int reclamoId, string solucion, decimal costoFinal, string usuarioId);
        Task<List<VehiculoGarantiaReclamo>> ListarReclamosAsync(int? garantiaId = null, string? estado = null);
    }

    public class VehiculoGarantiaService : IVehiculoGarantiaService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly ILogger<VehiculoGarantiaService> _logger;

        public VehiculoGarantiaService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            ILogger<VehiculoGarantiaService> logger)
        {
            _context = context;
            _timeline = timeline;
            _logger = logger;
        }

        public async Task<List<VehiculoGarantia>> ListarAsync(int? vehiculoId = null, int? clienteId = null, string? estado = null)
        {
            var query = _context.VehiculoGarantias
                .Include(g => g.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(g => g.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(g => g.Cliente)
                .Include(g => g.UsuarioEmisor)
                .Include(g => g.Reclamos)
                .AsQueryable();

            if (vehiculoId.HasValue)
                query = query.Where(g => g.VehiculoId == vehiculoId.Value);

            if (clienteId.HasValue)
                query = query.Where(g => g.ClienteId == clienteId.Value);

            if (!string.IsNullOrWhiteSpace(estado))
                query = query.Where(g => g.Estado == estado);

            return await query.OrderByDescending(g => g.FechaInicio).ToListAsync();
        }

        public async Task<VehiculoGarantia?> ObtenerPorIdAsync(int id)
        {
            return await _context.VehiculoGarantias
                .Include(g => g.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(g => g.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(g => g.Vehiculo).ThenInclude(v => v!.Color)
                .Include(g => g.Cliente)
                .Include(g => g.UsuarioEmisor)
                .Include(g => g.FacturaVenta)
                .Include(g => g.Reclamos).ThenInclude(r => r.UsuarioRegistro)
                .FirstOrDefaultAsync(g => g.Id == id);
        }

        public async Task<VehiculoGarantia?> ObtenerPorVehiculoIdAsync(int vehiculoId)
        {
            return await _context.VehiculoGarantias
                .Include(g => g.Cliente)
                .Include(g => g.Reclamos)
                .Where(g => g.VehiculoId == vehiculoId)
                .OrderByDescending(g => g.FechaInicio)
                .FirstOrDefaultAsync();
        }

        public async Task<VehiculoGarantia> EmitirGarantiaAsync(VehiculoGarantiaEmitirViewModel model, string usuarioId)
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

            var countTotal = await _context.VehiculoGarantias.CountAsync() + 1;
            var numeroCertificado = $"GAR-{DateTime.Today:yyyyMM}-{countTotal:D4}";

            var fechaVencimiento = model.FechaInicio.AddMonths(model.MesesGarantia);

            var garantia = new VehiculoGarantia
            {
                NumeroCertificado = numeroCertificado,
                VehiculoId = model.VehiculoId,
                ClienteId = model.ClienteId,
                FacturaVentaId = model.FacturaVentaId,
                TipoCobertura = model.TipoCobertura,
                MesesGarantia = model.MesesGarantia,
                KilometrajeLimite = model.KilometrajeLimite,
                KilometrajeInicial = model.KilometrajeInicial > 0 ? model.KilometrajeInicial : vehiculo.Kilometraje,
                FechaInicio = model.FechaInicio,
                FechaVencimiento = fechaVencimiento,
                Estado = "Vigente",
                ClausulasEspeciales = model.ClausulasEspeciales,
                UsuarioEmisorId = resolvedUserId
            };

            _context.VehiculoGarantias.Add(garantia);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculo.Id,
                tipoEvento: "GarantiaEmitida",
                usuarioId: resolvedUserId,
                descripcion: $"Certificado {garantia.NumeroCertificado} emitido por {model.MesesGarantia} meses o {model.KilometrajeLimite:N0} km para {model.TipoCobertura}. Vence: {fechaVencimiento:dd/MM/yyyy}.");

            _logger.LogInformation("Garantía {NumeroCertificado} emitida para vehículo {VehiculoId}", numeroCertificado, model.VehiculoId);

            return garantia;
        }

        public async Task<VehiculoGarantiaReclamo> RegistrarReclamoAsync(VehiculoGarantiaReclamoViewModel model, string usuarioId)
        {
            var garantia = await _context.VehiculoGarantias.Include(g => g.Vehiculo).FirstOrDefaultAsync(g => g.Id == model.VehiculoGarantiaId);
            if (garantia == null)
                throw new InvalidOperationException("Garantía no encontrada.");

            string resolvedUserId = usuarioId;
            if (string.IsNullOrWhiteSpace(resolvedUserId))
            {
                var primerUser = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
                resolvedUserId = primerUser ?? string.Empty;
            }

            var countReclamos = await _context.VehiculoGarantiaReclamos.CountAsync() + 1;
            var numeroOrden = $"ORD-GAR-{DateTime.Today:yyyyMM}-{countReclamos:D4}";

            var reclamo = new VehiculoGarantiaReclamo
            {
                VehiculoGarantiaId = model.VehiculoGarantiaId,
                NumeroOrden = numeroOrden,
                FechaReclamo = DateTime.Now,
                KilometrajeActual = model.KilometrajeActual,
                FallaReportada = model.FallaReportada,
                DiagnosticoTecnico = model.DiagnosticoTecnico,
                TallerAsignado = model.TallerAsignado,
                CostoReparacion = model.CostoReparacion,
                ImputacionGasto = model.ImputacionGasto,
                Estado = "EnDiagnostico",
                UsuarioRegistroId = resolvedUserId
            };

            garantia.Estado = "EnReclamo";

            _context.VehiculoGarantiaReclamos.Add(reclamo);
            await _context.SaveChangesAsync();

            if (garantia.VehiculoId > 0)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: garantia.VehiculoId,
                    tipoEvento: "ReclamoGarantia",
                    usuarioId: resolvedUserId,
                    descripcion: $"Orden {numeroOrden} bajo garantía {garantia.NumeroCertificado}: {model.FallaReportada}. Taller: {model.TallerAsignado ?? "Interno"}.");
            }

            return reclamo;
        }

        public async Task<bool> ResolverReclamoAsync(int reclamoId, string solucion, decimal costoFinal, string usuarioId)
        {
            var reclamo = await _context.VehiculoGarantiaReclamos
                .Include(r => r.VehiculoGarantia)
                .FirstOrDefaultAsync(r => r.Id == reclamoId);

            if (reclamo == null) return false;

            reclamo.Estado = "Resuelto";
            reclamo.SolucionAplicada = solucion;
            reclamo.CostoReparacion = costoFinal;
            reclamo.FechaResolucion = DateTime.Now;

            // Si no hay más reclamos abiertos, restablecer garantía a Vigente
            if (reclamo.VehiculoGarantia != null)
            {
                var otrosAbiertos = await _context.VehiculoGarantiaReclamos
                    .AnyAsync(r => r.VehiculoGarantiaId == reclamo.VehiculoGarantiaId && r.Id != reclamoId && r.Estado != "Resuelto" && r.Estado != "Rechazado");

                if (!otrosAbiertos)
                {
                    reclamo.VehiculoGarantia.Estado = "Vigente";
                }
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<VehiculoGarantiaReclamo>> ListarReclamosAsync(int? garantiaId = null, string? estado = null)
        {
            var query = _context.VehiculoGarantiaReclamos
                .Include(r => r.VehiculoGarantia).ThenInclude(g => g!.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(r => r.VehiculoGarantia).ThenInclude(g => g!.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(r => r.VehiculoGarantia).ThenInclude(g => g!.Cliente)
                .Include(r => r.UsuarioRegistro)
                .AsQueryable();

            if (garantiaId.HasValue)
                query = query.Where(r => r.VehiculoGarantiaId == garantiaId.Value);

            if (!string.IsNullOrWhiteSpace(estado))
                query = query.Where(r => r.Estado == estado);

            return await query.OrderByDescending(r => r.FechaReclamo).ToListAsync();
        }
    }
}
