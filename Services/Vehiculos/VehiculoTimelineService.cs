using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Constantes estáticas para los tipos de eventos del timeline de un vehículo.
    /// Se almacenan en VehiculoEvento.TipoEvento como string.
    /// </summary>
    public static class TipoEventoVehiculo
    {
        public const string Recepcion = "Recepcion";
        public const string CambioEstado = "CambioEstado";
        public const string IngresoPatio = "IngresoPatio";
        public const string CambioPatio = "CambioPatio";
        public const string IngresoTaller = "IngresoTaller";
        public const string SalidaTaller = "SalidaTaller";
        public const string FotoSubida = "FotoSubida";
        public const string FotoEliminada = "FotoEliminada";
        public const string DocumentoSubido = "DocumentoSubido";
        public const string DocumentoEliminado = "DocumentoEliminado";
        public const string Reserva = "Reserva";
        public const string LiberacionReserva = "LiberacionReserva";
        public const string PromocionAplicada = "PromocionAplicada";
        public const string PromocionRemovida = "PromocionRemovida";
        public const string PrecioModificado = "PrecioModificado";
        public const string CotizacionGenerada = "CotizacionGenerada";
        public const string Venta = "Venta";
        public const string Entrega = "Entrega";
        public const string Nota = "Nota";
        public const string ConsignacionAsignada = "ConsignacionAsignada";
        public const string TradeInAsignado = "TradeInAsignado";
        public const string ComisionCalculada = "ComisionCalculada";
        public const string ComisionPagada = "ComisionPagada";
        public const string ComisionCancelada = "ComisionCancelada";
        public const string SolicitudFinanciamientoCreada = "SolicitudFinanciamientoCreada";
        public const string SolicitudFinanciamientoEnviada = "SolicitudFinanciamientoEnviada";
        public const string SolicitudFinanciamientoAprobada = "SolicitudFinanciamientoAprobada";
        public const string SolicitudFinanciamientoRechazada = "SolicitudFinanciamientoRechazada";
        public const string SolicitudFinanciamientoDesistida = "SolicitudFinanciamientoDesistida";
        public const string GastoRegistrado = "GastoRegistrado";
        public const string GastoModificado = "GastoModificado";
        public const string GastoEliminado = "GastoEliminado";
    }

    public interface IVehiculoTimelineService
    {
        Task<VehiculoEvento> RegistrarAsync(
            int vehiculoId,
            string tipoEvento,
            string usuarioId,
            string? descripcion = null,
            string? estadoAnterior = null,
            string? estadoNuevo = null,
            int? patioAnteriorId = null,
            int? patioNuevoId = null,
            string? metadataJson = null,
            bool visibleEnExpediente = true);

        Task<List<VehiculoEvento>> ObtenerTimelineAsync(int vehiculoId, bool soloVisibles = true);

        Task<byte[]> ExportarPdfAsync(int vehiculoId);
    }

    public class VehiculoTimelineService : IVehiculoTimelineService
    {
        private readonly ApplicationDbContext _context;

        public VehiculoTimelineService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<VehiculoEvento> RegistrarAsync(
            int vehiculoId,
            string tipoEvento,
            string usuarioId,
            string? descripcion = null,
            string? estadoAnterior = null,
            string? estadoNuevo = null,
            int? patioAnteriorId = null,
            int? patioNuevoId = null,
            string? metadataJson = null,
            bool visibleEnExpediente = true)
        {
            var evento = new VehiculoEvento
            {
                VehiculoId = vehiculoId,
                TipoEvento = tipoEvento,
                UsuarioId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId,
                Descripcion = descripcion,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estadoNuevo,
                PatioAnteriorId = patioAnteriorId,
                PatioNuevoId = patioNuevoId,
                MetadataJson = metadataJson,
                VisibleEnExpediente = visibleEnExpediente,
                Fecha = DateTime.Now
            };

            _context.VehiculoEventos.Add(evento);
            await _context.SaveChangesAsync();
            return evento;
        }

        public async Task<List<VehiculoEvento>> ObtenerTimelineAsync(int vehiculoId, bool soloVisibles = true)
        {
            var query = _context.VehiculoEventos
                .Include(e => e.Usuario)
                .Include(e => e.PatioAnterior)
                .Include(e => e.PatioNuevo)
                .Where(e => e.VehiculoId == vehiculoId);

            if (soloVisibles)
                query = query.Where(e => e.VisibleEnExpediente);

            return await query
                .OrderByDescending(e => e.Fecha)
                .ToListAsync();
        }

        public Task<byte[]> ExportarPdfAsync(int vehiculoId)
        {
            // Implementación de PDF se delega al servicio PdfService en otra fase.
            return Task.FromResult(Array.Empty<byte>());
        }
    }
}
