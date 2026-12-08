using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Facturapro.Services.Vehiculos
{
    public interface IWhatsAppAutomacionService
    {
        Task<List<WhatsAppPlantilla>> ListarPlantillasAsync(string? categoria = null);
        Task<WhatsAppPlantilla?> ObtenerPlantillaPorCodigoAsync(string codigo);
        Task<WhatsAppPlantilla> GuardarPlantillaAsync(WhatsAppPlantilla plantilla);
        Task<string> RenderizarMensajeAsync(string codigoPlantilla, Dictionary<string, string> variables);
        string GenerarEnlaceWhatsApp(string telefono, string mensaje);
    }

    public class WhatsAppAutomacionService : IWhatsAppAutomacionService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<WhatsAppAutomacionService> _logger;

        public WhatsAppAutomacionService(
            ApplicationDbContext context,
            ILogger<WhatsAppAutomacionService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<WhatsAppPlantilla>> ListarPlantillasAsync(string? categoria = null)
        {
            var query = _context.WhatsAppPlantillas.Where(p => p.Activo).AsQueryable();

            if (!string.IsNullOrEmpty(categoria))
                query = query.Where(p => p.Categoria == categoria);

            return await query.OrderBy(p => p.Nombre).ToListAsync();
        }

        public async Task<WhatsAppPlantilla?> ObtenerPlantillaPorCodigoAsync(string codigo)
        {
            return await _context.WhatsAppPlantillas
                .FirstOrDefaultAsync(p => p.Codigo == codigo && p.Activo);
        }

        public async Task<WhatsAppPlantilla> GuardarPlantillaAsync(WhatsAppPlantilla plantilla)
        {
            if (plantilla.Id == 0)
            {
                _context.WhatsAppPlantillas.Add(plantilla);
            }
            else
            {
                var existente = await _context.WhatsAppPlantillas.FirstOrDefaultAsync(p => p.Id == plantilla.Id)
                    ?? throw new InvalidOperationException($"Plantilla {plantilla.Id} no encontrada.");

                existente.Nombre = plantilla.Nombre;
                existente.Categoria = plantilla.Categoria;
                existente.ContenidoMensaje = plantilla.ContenidoMensaje;
                existente.VariablesDisponibles = plantilla.VariablesDisponibles;
                existente.Activo = plantilla.Activo;
            }

            await _context.SaveChangesAsync();
            return plantilla;
        }

        public async Task<string> RenderizarMensajeAsync(string codigoPlantilla, Dictionary<string, string> variables)
        {
            var plantilla = await ObtenerPlantillaPorCodigoAsync(codigoPlantilla);
            var mensaje = plantilla?.ContenidoMensaje ?? string.Empty;

            if (string.IsNullOrEmpty(mensaje)) return string.Empty;

            foreach (var kvp in variables)
            {
                mensaje = mensaje.Replace(kvp.Key, kvp.Value);
            }

            return mensaje;
        }

        public string GenerarEnlaceWhatsApp(string telefono, string mensaje)
        {
            if (string.IsNullOrWhiteSpace(telefono)) return string.Empty;

            var cleanPhone = Regex.Replace(telefono, @"[^\d]", "");
            if (!cleanPhone.StartsWith("1") && cleanPhone.Length == 10)
            {
                cleanPhone = "1" + cleanPhone; // Código país República Dominicana +1
            }

            var encodedMsg = Uri.EscapeDataString(mensaje ?? string.Empty);
            return $"https://wa.me/{cleanPhone}?text={encodedMsg}";
        }
    }
}
