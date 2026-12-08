using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Facturapro.Services
{
    public interface IAuditService
    {
        Task LogAsync(string usuario, string modulo, string accion, string descripcion, string? entidadId = null, string nivel = "Info", string? ipAddress = null);

        // Métodos de conveniencia
        Task LogCreateAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null);
        Task LogEditAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null);
        Task LogDeleteAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null);
        Task LogViewAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null);
        Task LogLoginAsync(string usuario, bool exitoso, string? ipAddress = null);
        Task LogLogoutAsync(string usuario, string? ipAddress = null);
        Task LogErrorAsync(string usuario, string modulo, string descripcion, string? ipAddress = null);
        Task LogConfigChangeAsync(string usuario, string modulo, string descripcion, string? ipAddress = null, string? entidadId = null);
    }

    public class AuditService : IAuditService
    {
        private readonly ApplicationDbContext _context;

        public AuditService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task LogAsync(string usuario, string modulo, string accion, string descripcion, string? entidadId = null, string nivel = "Info", string? ipAddress = null)
        {
            try
            {
                var log = new LogAuditoria
                {
                    Usuario = usuario ?? "Sistema",
                    Modulo = modulo ?? "Desconocido",
                    Accion = accion ?? "Acción",
                    Descripcion = descripcion ?? string.Empty,
                    EntidadId = entidadId,
                    Nivel = nivel,
                    IpAddress = ipAddress,
                    Fecha = DateTime.Now
                };

                _context.LogsAuditoria.Add(log);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // No fallar la operación principal por un error de auditoría
                Console.WriteLine($"ERROR en auditoría: {ex.Message}");
            }
        }

        public async Task LogCreateAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null)
        {
            await LogAsync(usuario, modulo, "Crear", descripcion, entidadId, "Info", ipAddress);
        }

        public async Task LogEditAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null)
        {
            await LogAsync(usuario, modulo, "Editar", descripcion, entidadId, "Info", ipAddress);
        }

        public async Task LogDeleteAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null)
        {
            await LogAsync(usuario, modulo, "Eliminar", descripcion, entidadId, "Warning", ipAddress);
        }

        public async Task LogViewAsync(string usuario, string modulo, string descripcion, string? entidadId = null, string? ipAddress = null)
        {
            await LogAsync(usuario, modulo, "Consultar", descripcion, entidadId, "Info", ipAddress);
        }

        public async Task LogLoginAsync(string usuario, bool exitoso, string? ipAddress = null)
        {
            var nivel = exitoso ? "Info" : "Warning";
            var descripcion = exitoso
                ? $"Inicio de sesión exitoso"
                : $"Intento de inicio de sesión fallido";
            await LogAsync(usuario, "Autenticación", "Login", descripcion, null, nivel, ipAddress);
        }

        public async Task LogLogoutAsync(string usuario, string? ipAddress = null)
        {
            await LogAsync(usuario, "Autenticación", "Logout", "Cierre de sesión", null, "Info", ipAddress);
        }

        public async Task LogErrorAsync(string usuario, string modulo, string descripcion, string? ipAddress = null)
        {
            await LogAsync(usuario, modulo, "Error", descripcion, null, "Error", ipAddress);
        }

        public async Task LogConfigChangeAsync(string usuario, string modulo, string descripcion, string? ipAddress = null, string? entidadId = null)
        {
            await LogAsync(usuario, modulo, "Configuración", descripcion, entidadId, "Warning", ipAddress);
        }
    }
}
