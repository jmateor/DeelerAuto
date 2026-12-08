using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Clientes
{
    /// <summary>
    /// Timeline append-only del cliente (análogo a <c>IVehiculoTimelineService</c>).
    /// Registra alta, modificación, documentos subidos/eliminados, venta, etc.
    /// </summary>
    public interface IClienteTimelineService
    {
        Task RegistrarAsync(int clienteId, string tipoEvento, string? usuarioId, string descripcion);
    }

    public class ClienteTimelineService : IClienteTimelineService
    {
        private readonly ApplicationDbContext _context;

        public ClienteTimelineService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task RegistrarAsync(int clienteId, string tipoEvento, string? usuarioId, string descripcion)
        {
            var ev = new ClienteEvento
            {
                ClienteId = clienteId,
                TipoEvento = tipoEvento,
                Descripcion = descripcion,
                UsuarioId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId,
                Fecha = DateTime.Now
            };
            _context.ClienteEventos.Add(ev);
            await _context.SaveChangesAsync();
        }
    }
}
