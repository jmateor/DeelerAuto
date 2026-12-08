using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Catálogo de instituciones financieras con las que el dealer trabaja
    /// para enviar solicitudes de financiamiento vehicular.
    ///
    /// Es una entidad independiente de Cliente (donde existe el TipoCliente = Financiera)
    /// porque acá se modela el socio comercial (Popular, BHD, Scotia, etc.) con sus
    /// datos de contacto y configuración de tasas. Cliente.TipoCliente=Financiera
    /// queda reservado para el caso de usar un Cliente-financiera sin cargarlo acá.
    /// </summary>
    public class Financiera
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(150)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(11)]
        [Display(Name = "RNC")]
        [RegularExpression(@"^\d{9}(\d{2})?$", ErrorMessage = "El RNC debe tener 9 dígitos (cédula) u 11 (empresa), sin guiones")]
        public string? RNC { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono")]
        public string? Telefono { get; set; }

        [StringLength(150)]
        [EmailAddress]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [StringLength(200)]
        [Display(Name = "Dirección")]
        public string? Direccion { get; set; }

        [StringLength(100)]
        [Display(Name = "Persona de Contacto")]
        public string? Contacto { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono del Contacto")]
        public string? TelefonoContacto { get; set; }

        [StringLength(100)]
        [Display(Name = "Email del Contacto")]
        [EmailAddress]
        public string? EmailContacto { get; set; }

        [StringLength(500)]
        [Display(Name = "Requisitos / Notas")]
        public string? Requisitos { get; set; }

        [Display(Name = "Activa")]
        public bool Activo { get; set; } = true;

        [Display(Name = "Fecha de Alta")]
        public DateTime FechaAlta { get; set; } = DateTime.Now;

        // Configuración de Tasas y Plazos Comerciales
        [Display(Name = "Tasa Mensual Habitual (%)")]
        public decimal TasaInteresMensualPorDefecto { get; set; } = 1.30m; // Ej: 1.30% mensual

        [Display(Name = "Tasa Anual Habitual (%)")]
        public decimal TasaInteresAnualPorDefecto { get; set; } = 15.60m; // Ej: 15.60% anual

        [Display(Name = "Plazo Máximo (Meses)")]
        public int PlazoMaximoMesesPorDefecto { get; set; } = 60; // 60 meses

        [Display(Name = "% Financiamiento Máximo")]
        public decimal PorcentajeFinanciamientoMaximo { get; set; } = 85.0m; // Hasta 85%

        [Display(Name = "% Inicial Mínimo")]
        public decimal PorcentajeInicialMinimo { get; set; } = 15.0m; // Mínimo 15%

        // Propiedades calculadas
        public int TotalSolicitudes { get; set; }
    }
}
