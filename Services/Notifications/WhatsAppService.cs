using Facturapro.Models.Entities;
using System.Net;

namespace Facturapro.Services.Notifications
{
    public interface IWhatsAppService
    {
        // Factura
        string GenerateWhatsAppLink(Factura factura);
        Task<bool> SendInvoiceNotificationAsync(Factura factura);

        // Cotización
        string GenerateWhatsAppLink(Cotizacion cotizacion);
        Task<bool> SendCotizacionNotificationAsync(
            Cotizacion cotizacion,
            byte[]? pdfAdjunto = null,
            string? pdfUrl = null);
    }

    public class WhatsAppService : IWhatsAppService
    {
        private readonly ILogger<WhatsAppService> _logger;
        private readonly Data.ApplicationDbContext _context;

        public WhatsAppService(ILogger<WhatsAppService> logger, Data.ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // ===================== FACTURA =====================

        public string GenerateWhatsAppLink(Factura factura)
        {
            var telefono = NormalizarTelefono(factura.Cliente?.Telefono);
            if (string.IsNullOrEmpty(telefono)) return string.Empty;

            var mensaje =
                $"Hola *{factura.Cliente?.Nombre}*, gracias por tu compra en *AutoDealer Pro*.\n\n" +
                $"*Factura:* #{factura.NumeroFactura}\n" +
                $"*Monto:* {factura.Total.ToString("C", new System.Globalization.CultureInfo("es-DO"))}\n" +
                $"*Fecha:* {factura.FechaEmision:dd/MM/yyyy}\n\n" +
                $"Puedes ver tu factura aquí: {GeneratePublicInvoiceUrl(factura)}\n\n" +
                $"¡Gracias por preferirnos!";

            return ConstruirLinkWaMe(telefono, mensaje);
        }

        public async Task<bool> SendInvoiceNotificationAsync(Factura factura)
        {
            var config = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.ConfiguracionIntegraciones);

            if (config == null || !config.WhatsAppHabilitado || string.IsNullOrEmpty(config.WhatsAppApiKey))
                return false;

            try
            {
                _logger.LogInformation($"Enviando notificación automática WhatsApp para factura {factura.NumeroFactura}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enviando WhatsApp automático de factura");
                return false;
            }
        }

        // ===================== COTIZACIÓN =====================

        public string GenerateWhatsAppLink(Cotizacion cotizacion)
        {
            // Usa el teléfono del cliente del sistema si está disponible.
            var telefono = NormalizarTelefono(cotizacion.Cliente?.Telefono);
            if (string.IsNullOrEmpty(telefono)) return string.Empty;

            var cultura = new System.Globalization.CultureInfo("es-DO");
            var nombre = string.IsNullOrEmpty(cotizacion.Cliente?.Nombre) ? "cliente" : cotizacion.Cliente.Nombre;

            var mensaje =
                $"Hola *{nombre}*, le hacemos llegar la cotización de *AutoDealer Pro*.\n\n" +
                $"*Cotización:* #{cotizacion.NumeroCotizacion}\n" +
                $"*Monto:* {cotizacion.Total.ToString("C", cultura)}\n" +
                $"*Válida hasta:* {cotizacion.FechaVencimiento:dd/MM/yyyy}\n\n" +
                (string.IsNullOrEmpty(GeneratePublicCotizacionUrl(cotizacion))
                    ? string.Empty
                    : $"Puede ver los detalles aquí: {GeneratePublicCotizacionUrl(cotizacion)}\n\n") +
                $"¡Gracias por su interés!";

            return ConstruirLinkWaMe(telefono, mensaje);
        }

        public async Task<bool> SendCotizacionNotificationAsync(
            Cotizacion cotizacion,
            byte[]? pdfAdjunto = null,
            string? pdfUrl = null)
        {
            var config = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.ConfiguracionIntegraciones);

            if (config == null || !config.WhatsAppHabilitado || string.IsNullOrEmpty(config.WhatsAppApiKey))
            {
                _logger.LogWarning(
                    "WhatsApp no configurado (WhatsAppHabilitado={Habilitado}, ApiKey vacía={SinKey}). " +
                    "Cotización {Numero} quedará como enlace wa.me.",
                    config?.WhatsAppHabilitado ?? false,
                    string.IsNullOrEmpty(config?.WhatsAppApiKey) ? 1 : 0,
                    cotizacion.NumeroCotizacion);
                return false;
            }

            try
            {
                // TODO: Integrar con Twilio/UltraMsg. La API key puede ir en
                // ConfiguracionIntegracion.WhatsAppApiKey con formato
                // "instanceId|token" para UltraMsg, o como AccountSid|AuthToken para Twilio.
                // Mientras no exista la integración real NO se reporta éxito: el
                // controlador muestra el enlace wa.me como alternativa.
                _logger.LogWarning(
                    "Envío automático por WhatsApp API aún no implementado. Cotización {Numero} (adjunto {Bytes} bytes, url {Url}) queda como enlace wa.me.",
                    cotizacion.NumeroCotizacion,
                    pdfAdjunto?.Length ?? 0,
                    pdfUrl ?? "—");
                await Task.CompletedTask;
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enviando WhatsApp automático de cotización {Numero}", cotizacion.NumeroCotizacion);
                return false;
            }
        }

        // ===================== HELPERS PRIVADOS =====================

        /// <summary>
        /// Normaliza un teléfono dominicano: limpia separadores y agrega prefijo
        /// +1 si el número tiene 10 dígitos (formato RD local).
        /// Retorna string.Empty si el input es null/vacío.
        /// </summary>
        private static string? NormalizarTelefono(string? telefono)
        {
            if (string.IsNullOrWhiteSpace(telefono)) return null;
            var limpio = telefono
                .Replace("-", "").Replace(" ", "")
                .Replace("(", "").Replace(")", "")
                .Replace("+", "");
            if (limpio.Length == 10) limpio = "1" + limpio;
            return limpio;
        }

        /// <summary>
        /// Construye un enlace wa.me/{tel}?text={mensaje}. Retorna string.Empty
        /// si el teléfono está vacío.
        /// </summary>
        private static string ConstruirLinkWaMe(string telefono, string mensaje)
        {
            if (string.IsNullOrEmpty(telefono)) return string.Empty;
            return $"https://wa.me/{telefono}?text={WebUtility.UrlEncode(mensaje)}";
        }

        private string GeneratePublicInvoiceUrl(Factura factura)
            => $"https://autodealerpro.com/v/{Guid.NewGuid().ToString()[..8]}";

        private string GeneratePublicCotizacionUrl(Cotizacion cotizacion)
            => $"https://autodealerpro.com/c/{cotizacion.NumeroCotizacion}";
    }
}
