using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Facturapro.Services.Vehiculos
{
    public class ResumenGestoriaDto
    {
        public int TotalTramites { get; set; }
        public int PendientesDocumentos { get; set; }
        public int DepositadosDGII { get; set; }
        public int EnRevision { get; set; }
        public int Completados { get; set; }
        public int Rechazados { get; set; }
        public decimal TotalImpuestosDGII { get; set; }
        public decimal TotalHonorariosGestoria { get; set; }
        public decimal TotalRecaudado => TotalImpuestosDGII + TotalHonorariosGestoria;
    }

    public interface IVehiculoGestoriaService
    {
        Task<List<VehiculoGestoriaTramite>> ListarTramitesAsync(string? estado = null, string? tipo = null, string? buscar = null);
        Task<List<VehiculoGestoriaTramite>> ListarPorVehiculoAsync(int vehiculoId);
        Task<VehiculoGestoriaTramite?> ObtenerPorIdAsync(int id);
        Task<VehiculoGestoriaTramite> IniciarTramiteAsync(VehiculoGestoriaTramite tramite, IFormFile? comprobante, string usuarioId);
        Task<VehiculoGestoriaTramite> ActualizarEstadoAsync(int id, string nuevoEstado, string? numeroRecibo, string? notas, IFormFile? matriculaNueva, string usuarioId);
        Task EliminarTramiteAsync(int id, string usuarioId);
        Task<ResumenGestoriaDto> ObtenerResumenGestoriaAsync();
    }

    public class VehiculoGestoriaService : IVehiculoGestoriaService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<VehiculoGestoriaService> _logger;

        public VehiculoGestoriaService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            IWebHostEnvironment env,
            ILogger<VehiculoGestoriaService> logger)
        {
            _context = context;
            _timeline = timeline;
            _env = env;
            _logger = logger;
        }

        public async Task<List<VehiculoGestoriaTramite>> ListarTramitesAsync(string? estado = null, string? tipo = null, string? buscar = null)
        {
            var query = _context.VehiculoGestoriaTramites
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(t => t.Cliente)
                .Include(t => t.UsuarioRegistro)
                .AsQueryable();

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(t => t.EstadoTramite == estado);

            if (!string.IsNullOrEmpty(tipo))
                query = query.Where(t => t.TipoTramite == tipo);

            if (!string.IsNullOrEmpty(buscar))
            {
                buscar = buscar.ToLower().Trim();
                query = query.Where(t =>
                    t.Vehiculo!.VIN.ToLower().Contains(buscar) ||
                    (t.Vehiculo.Placa != null && t.Vehiculo.Placa.ToLower().Contains(buscar)) ||
                    (t.Cliente != null && t.Cliente.Nombre.ToLower().Contains(buscar)) ||
                    (t.NumeroReciboDGII != null && t.NumeroReciboDGII.ToLower().Contains(buscar)) ||
                    (t.GestorResponsable != null && t.GestorResponsable.ToLower().Contains(buscar)));
            }

            return await query.OrderByDescending(t => t.FechaInicio).ToListAsync();
        }

        public async Task<List<VehiculoGestoriaTramite>> ListarPorVehiculoAsync(int vehiculoId)
        {
            return await _context.VehiculoGestoriaTramites
                .Where(t => t.VehiculoId == vehiculoId)
                .Include(t => t.Cliente)
                .Include(t => t.UsuarioRegistro)
                .OrderByDescending(t => t.FechaInicio)
                .ToListAsync();
        }

        public async Task<VehiculoGestoriaTramite?> ObtenerPorIdAsync(int id)
        {
            return await _context.VehiculoGestoriaTramites
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(t => t.Cliente)
                .Include(t => t.UsuarioRegistro)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<VehiculoGestoriaTramite> IniciarTramiteAsync(VehiculoGestoriaTramite tramite, IFormFile? comprobante, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.Id == tramite.VehiculoId)
                ?? throw new InvalidOperationException($"Vehículo con ID {tramite.VehiculoId} no encontrado.");

            tramite.FechaRegistro = DateTime.Now;
            tramite.UsuarioRegistroId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId;

            if (comprobante != null && comprobante.Length > 0)
            {
                tramite.MatriculaNuevaUrl = await GuardarDocumentoGestoriaAsync(vehiculo.VIN, comprobante);
            }

            _context.VehiculoGestoriaTramites.Add(tramite);
            await _context.SaveChangesAsync();

            var tipoNombre = TiposTramiteGestoria.Catalogo.TryGetValue(tramite.TipoTramite, out var info) ? info.Nombre : tramite.TipoTramite;

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculo.Id,
                tipoEvento: TipoEventoVehiculo.DocumentoSubido,
                usuarioId: usuarioId,
                descripcion: $"Trámite DGII iniciado: {tipoNombre}. Estado: {tramite.EstadoTramite}. Impuesto: RD$ {tramite.MontoImpuestoDGII:N2}",
                metadataJson: JsonSerializer.Serialize(new
                {
                    TramiteId = tramite.Id,
                    tramite.TipoTramite,
                    tramite.EstadoTramite,
                    tramite.NumeroReciboDGII,
                    tramite.MontoImpuestoDGII,
                    tramite.HonorariosGestoria,
                    tramite.GestorResponsable,
                    tramite.AgenciaDGII
                }));

            return tramite;
        }

        public async Task<VehiculoGestoriaTramite> ActualizarEstadoAsync(int id, string nuevoEstado, string? numeroRecibo, string? notas, IFormFile? matriculaNueva, string usuarioId)
        {
            var tramite = await _context.VehiculoGestoriaTramites
                .Include(t => t.Vehiculo)
                .FirstOrDefaultAsync(t => t.Id == id)
                ?? throw new InvalidOperationException($"Trámite con ID {id} no encontrado.");

            var estadoAnterior = tramite.EstadoTramite;
            tramite.EstadoTramite = nuevoEstado;

            if (!string.IsNullOrWhiteSpace(numeroRecibo))
                tramite.NumeroReciboDGII = numeroRecibo.Trim();

            if (!string.IsNullOrWhiteSpace(notas))
                tramite.Notas = notas.Trim();

            if (nuevoEstado == EstadosTramiteGestoria.Completado)
                tramite.FechaFinalizacion = DateTime.Today;

            if (matriculaNueva != null && matriculaNueva.Length > 0)
            {
                var vin = tramite.Vehiculo?.VIN ?? "GENERAL";
                tramite.MatriculaNuevaUrl = await GuardarDocumentoGestoriaAsync(vin, matriculaNueva);

                // Registrar también como documento oficial del expediente si está completado
                if (tramite.VehiculoId > 0)
                {
                    var doc = new VehiculoDocumento
                    {
                        VehiculoId = tramite.VehiculoId,
                        ClienteId = tramite.ClienteId,
                        TipoDocumento = "Matricula",
                        NombreArchivo = $"Matricula_Nueva_{tramite.Vehiculo?.VIN ?? "DOC"}.pdf",
                        RutaArchivo = tramite.MatriculaNuevaUrl,
                        TipoMime = matriculaNueva.ContentType,
                        TamanoBytes = matriculaNueva.Length,
                        FechaEmision = DateTime.Today,
                        Notas = $"Matrícula actualizada mediante trámite DGII: {tramite.TipoTramite}",
                        SubidoPorId = usuarioId
                    };
                    _context.VehiculoDocumentos.Add(doc);
                }
            }

            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: tramite.VehiculoId,
                tipoEvento: TipoEventoVehiculo.CambioEstado,
                usuarioId: usuarioId,
                descripcion: $"Estado de trámite DGII ({tramite.TipoTramite}) actualizado de '{estadoAnterior}' a '{nuevoEstado}'. Recibo DGII: {tramite.NumeroReciboDGII ?? "Pendiente"}");

            return tramite;
        }

        public async Task EliminarTramiteAsync(int id, string usuarioId)
        {
            var tramite = await _context.VehiculoGestoriaTramites.FirstOrDefaultAsync(t => t.Id == id);
            if (tramite == null) return;

            var vehiculoId = tramite.VehiculoId;
            var tipo = tramite.TipoTramite;

            _context.VehiculoGestoriaTramites.Remove(tramite);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculoId,
                tipoEvento: TipoEventoVehiculo.DocumentoEliminado,
                usuarioId: usuarioId,
                descripcion: $"Trámite de gestoría DGII ({tipo}) cancelado/eliminado.");
        }

        public async Task<ResumenGestoriaDto> ObtenerResumenGestoriaAsync()
        {
            var tramites = await _context.VehiculoGestoriaTramites.ToListAsync();

            return new ResumenGestoriaDto
            {
                TotalTramites = tramites.Count,
                PendientesDocumentos = tramites.Count(t => t.EstadoTramite == EstadosTramiteGestoria.PendienteDocumentos),
                DepositadosDGII = tramites.Count(t => t.EstadoTramite == EstadosTramiteGestoria.DepositadoDGII),
                EnRevision = tramites.Count(t => t.EstadoTramite == EstadosTramiteGestoria.EnRevision),
                Completados = tramites.Count(t => t.EstadoTramite == EstadosTramiteGestoria.Completado),
                Rechazados = tramites.Count(t => t.EstadoTramite == EstadosTramiteGestoria.Rechazado),
                TotalImpuestosDGII = tramites.Sum(t => t.MontoImpuestoDGII),
                TotalHonorariosGestoria = tramites.Sum(t => t.HonorariosGestoria)
            };
        }

        private async Task<string> GuardarDocumentoGestoriaAsync(string vin, IFormFile archivo)
        {
            var carpeta = Path.Combine(_env.WebRootPath, "uploads", "vehiculos", "gestoria", vin);
            if (!Directory.Exists(carpeta))
                Directory.CreateDirectory(carpeta);

            var extension = Path.GetExtension(archivo.FileName);
            var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }

            return $"/uploads/vehiculos/gestoria/{vin}/{nombreArchivo}";
        }
    }
}
