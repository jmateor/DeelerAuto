using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel del formulario "Compartir cotización" en /Cotizaciones/Enviar/{id}.
    /// Soporta cliente del sistema o prospecto libre. La validación del POST
    /// exige al menos un canal de contacto (email O teléfono).
    /// </summary>
    public class CotizacionEnvioViewModel
    {
        public int CotizacionId { get; set; }
        public string NumeroCotizacion { get; set; } = "";
        public decimal MontoTotal { get; set; }
        public string Moneda { get; set; } = "DOP";

        // Cliente del sistema (opcional, autocompletado en el GET)
        public int? ClienteId { get; set; }
        public string? ClienteNombre { get; set; }
        public string? ClienteEmail { get; set; }
        public string? ClienteTelefono { get; set; }

        // Destinatario final: cliente del sistema O prospecto libre
        [Required(ErrorMessage = "Indique el nombre del destinatario")]
        [Display(Name = "Nombre del destinatario")]
        public string DestinatarioNombre { get; set; } = "";

        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email (opcional si va por WhatsApp)")]
        public string? DestinatarioEmail { get; set; }

        [Display(Name = "Teléfono (opcional si va por Email)")]
        public string? DestinatarioTelefono { get; set; }

        [Display(Name = "Mensaje adicional (opcional)")]
        public string? Mensaje { get; set; }

        [Display(Name = "Adjuntar PDF")]
        public bool AdjuntarPdf { get; set; } = true;

        /// <summary>Canal preferido: "email" | "whatsapp"</summary>
        public string Canal { get; set; } = "email";

        /// <summary>Resultado de la última acción (solo en JSON response)</summary>
        public bool Exito { get; set; }
        public string? MensajeResultado { get; set; }

        /// <summary>Si el envío real falló, el cliente puede abrir este link manualmente</summary>
        public string? LinkFallback { get; set; }
    }
}
