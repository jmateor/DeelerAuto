using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Clientes
{
    /// <summary>
    /// Operaciones de consulta y validación KYC agregada sobre el cliente.
    /// </summary>
    public interface IClienteService
    {
        Task<KycStatusInfo> ObtenerKycStatusAsync(int clienteId);
        Task<List<Cliente>> ListarClientesConKycAsync(string? filtro, int top = 500);
    }

    public class ClienteService : IClienteService
    {
        private readonly ApplicationDbContext _context;

        public ClienteService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<KycStatusInfo> ObtenerKycStatusAsync(int clienteId)
        {
            var cliente = await _context.Clientes
                .Include(c => c.Documentos)
                .FirstOrDefaultAsync(c => c.Id == clienteId);
            if (cliente == null) return new KycStatusInfo { Id = clienteId, Status = "Inexistente", DocumentosSubidos = 0, DocumentosRequeridos = 4 };

            return new KycStatusInfo
            {
                Id = cliente.Id,
                Nombre = cliente.NombreCompleto,
                Status = cliente.KycStatus,
                DocumentosSubidos = cliente.DocumentosObligatoriosSubidos,
                DocumentosRequeridos = 4,
                LicenciaVigente = cliente.LicenciaVigente,
                DiasParaVencimientoLicencia = cliente.DiasParaVencimientoLicencia,
                ListaRiesgo = cliente.ListaRiesgo
            };
        }

        public async Task<List<Cliente>> ListarClientesConKycAsync(string? filtro, int top = 500)
        {
            var q = _context.Clientes
                .Include(c => c.Documentos)
                .Include(c => c.Facturas)
                .AsQueryable();

            if (!string.IsNullOrEmpty(filtro))
            {
                var f = filtro.ToLower();
                q = q.Where(c => c.Nombre.ToLower().Contains(f) ||
                                 (c.RNC != null && c.RNC.Contains(f)) ||
                                 (c.Email != null && c.Email.ToLower().Contains(f)));
            }

            return await q.OrderBy(c => c.Nombre).Take(top).ToListAsync();
        }
    }

    public class KycStatusInfo
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;     // Completo, Parcial, Incompleto, En Riesgo
        public int DocumentosSubidos { get; set; }
        public int DocumentosRequeridos { get; set; }
        public bool LicenciaVigente { get; set; }
        public int? DiasParaVencimientoLicencia { get; set; }
        public bool ListaRiesgo { get; set; }
    }
}
