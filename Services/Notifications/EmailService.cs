using Facturapro.Data;
using Facturapro.Models.Entities;
using MailKit.Net.Smtp;
using MimeKit;

namespace Facturapro.Services.Notifications
{
    /// <summary>
    /// Servicio para envío de emails transaccionales con soporte para adjuntos.
    /// Lee la configuración SMTP desde ConfiguracionIntegracion.
    ///
    /// Si el email no está configurado (EmailHabilitado=false, sin servidor, sin
    /// credenciales) el método retorna (false, mensaje). El caller (controller)
    /// decide el fallback (mailto: link en el cliente).
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Envía un email genérico con adjunto opcional.
        /// </summary>
        Task<(bool Exito, string? Error)> SendEmailAsync(
            string to,
            string subject,
            string bodyHtml,
            byte[]? attachment = null,
            string? attachmentName = null,
            string? attachmentMimeType = null);

        /// <summary>
        /// Helper específico para cotizaciones: arma el subject y body con la
        /// información de la cotización + empresa, y adjunta el PDF.
        /// </summary>
        Task<(bool Exito, string? Error)> SendCotizacionAsync(
            Cotizacion cotizacion,
            ConfiguracionEmpresa empresa,
            string toEmail,
            string destinatarioNombre,
            string? mensajeAdicional,
            byte[] pdfAdjunto);
    }

    public class EmailService : IEmailService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly ApplicationDbContext _context;

        public EmailService(ILogger<EmailService> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<(bool Exito, string? Error)> SendEmailAsync(
            string to,
            string subject,
            string bodyHtml,
            byte[]? attachment = null,
            string? attachmentName = null,
            string? attachmentMimeType = null)
        {
            // 1. Validar destinatario
            if (string.IsNullOrWhiteSpace(to))
                return (false, "Debe indicar un destinatario.");

            // 2. Leer config SMTP
            var config = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.ConfiguracionIntegraciones);

            if (config == null)
                return (false, "No hay configuración de integraciones.");

            if (!config.EmailHabilitado)
                return (false, "Email deshabilitado en Configuración → Integraciones.");

            if (string.IsNullOrEmpty(config.SmtpServer) ||
                string.IsNullOrEmpty(config.SmtpUser) ||
                string.IsNullOrEmpty(config.SmtpPassword))
            {
                return (false, "Faltan datos SMTP (servidor, usuario o contraseña).");
            }

            // 3. Construir mensaje
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(config.SmtpUser, config.SmtpUser));
            message.To.Add(new MailboxAddress(to, to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder { HtmlBody = bodyHtml };

            if (attachment != null && attachment.Length > 0)
            {
                var mimeType = string.IsNullOrEmpty(attachmentMimeType) ? "application/octet-stream" : attachmentMimeType;
                bodyBuilder.Attachments.Add(
                    attachmentName ?? "adjunto",
                    attachment,
                    ContentType.Parse(mimeType));
            }

            message.Body = bodyBuilder.ToMessageBody();

            // 4. Enviar
            try
            {
                using var client = new SmtpClient();
                await client.ConnectAsync(
                    config.SmtpServer,
                    config.SmtpPort,
                    config.SmtpUseSSL);

                await client.AuthenticateAsync(config.SmtpUser, config.SmtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation(
                    "Email enviado a {To} con asunto '{Subject}' (adjunto {AttachmentName}, {AttachmentSize} bytes)",
                    to, subject, attachmentName ?? "(ninguno)", attachment?.Length ?? 0);

                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enviando email a {To}", to);
                return (false, $"Error SMTP: {ex.Message}");
            }
        }

        public async Task<(bool Exito, string? Error)> SendCotizacionAsync(
            Cotizacion cotizacion,
            ConfiguracionEmpresa empresa,
            string toEmail,
            string destinatarioNombre,
            string? mensajeAdicional,
            byte[] pdfAdjunto)
        {
            var cultura = new System.Globalization.CultureInfo("es-DO");
            var empresaNombre = empresa.NombreComercial ?? empresa.RazonSocialEmisor ?? "AutoDealer Pro";

            var subject = $"Cotización {cotizacion.NumeroCotizacion} - {empresaNombre}";

            var bodyHtml = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
</head>
<body style='font-family: Arial, sans-serif; color: #333; line-height: 1.5;'>
    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
        <h2 style='color: #2563eb;'>{empresaNombre}</h2>
        <p>Estimado/a <strong>{System.Net.WebUtility.HtmlEncode(destinatarioNombre)}</strong>,</p>
        <p>Le hacemos llegar la cotización <strong>{cotizacion.NumeroCotizacion}</strong>
           con vigencia hasta el <strong>{cotizacion.FechaVencimiento:dd/MM/yyyy}</strong>.</p>

        <table style='width: 100%; border-collapse: collapse; margin: 20px 0;'>
            <tr style='background: #f8fafc;'>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'>Cliente</td>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'>{System.Net.WebUtility.HtmlEncode(cotizacion.Cliente?.Nombre ?? "—")}</td>
            </tr>
            <tr>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'>Fecha emisión</td>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'>{cotizacion.FechaEmision:dd/MM/yyyy HH:mm}</td>
            </tr>
            <tr style='background: #f8fafc;'>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'>Moneda</td>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'>{cotizacion.Moneda}</td>
            </tr>
            <tr>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'><strong>Total</strong></td>
                <td style='padding: 8px; border: 1px solid #e2e8f0;'><strong>{cotizacion.Total.ToString("C", cultura)}</strong></td>
            </tr>
        </table>

        {(string.IsNullOrEmpty(mensajeAdicional) ? "" : $"<p><em>{System.Net.WebUtility.HtmlEncode(mensajeAdicional)}</em></p>")}

        <p>Adjuntamos el PDF con el detalle de la cotización.</p>
        <p style='font-size: 12px; color: #64748b;'>
            Esta cotización no es un comprobante fiscal. Para consultas,
            no responda a este correo; contacte directamente a {empresaNombre}.
        </p>
    </div>
</body>
</html>";

            return await SendEmailAsync(
                toEmail,
                subject,
                bodyHtml,
                pdfAdjunto,
                $"Cotizacion_{cotizacion.NumeroCotizacion}_{DateTime.Now:yyyyMMdd}.pdf",
                "application/pdf");
        }
    }
}
