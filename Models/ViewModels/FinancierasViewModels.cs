using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Facturapro.Models.ViewModels
{
    // ========================================================================
    // FINANCIERAS
    // ========================================================================

    public class FinancieraIndexViewModel
    {
        public List<Financiera> Financieras { get; set; } = new();
        public string? Busqueda { get; set; }
        public bool? SoloActivas { get; set; } = true;
        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
        public int Total { get; set; }
    }

    public class FinancieraEditViewModel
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
        [EmailAddress]
        [Display(Name = "Email del Contacto")]
        public string? EmailContacto { get; set; }

        [StringLength(500)]
        [Display(Name = "Requisitos / Notas")]
        public string? Requisitos { get; set; }

        [Display(Name = "Activa")]
        public bool Activo { get; set; } = true;

        // Mapeo desde la entidad
        public static FinancieraEditViewModel FromEntity(Financiera f) => new()
        {
            Id = f.Id,
            Nombre = f.Nombre,
            RNC = f.RNC,
            Telefono = f.Telefono,
            Email = f.Email,
            Direccion = f.Direccion,
            Contacto = f.Contacto,
            TelefonoContacto = f.TelefonoContacto,
            EmailContacto = f.EmailContacto,
            Requisitos = f.Requisitos,
            Activo = f.Activo
        };

        public Financiera ToEntity() => new()
        {
            Id = Id,
            Nombre = Nombre,
            RNC = RNC,
            Telefono = Telefono,
            Email = Email,
            Direccion = Direccion,
            Contacto = Contacto,
            TelefonoContacto = TelefonoContacto,
            EmailContacto = EmailContacto,
            Requisitos = Requisitos,
            Activo = Activo
        };
    }

    // ========================================================================
    // SOLICITUDES DE FINANCIAMIENTO
    // ========================================================================

    public class SolicitudFinanciamientoIndexViewModel
    {
        public List<SolicitudFinanciamiento> Solicitudes { get; set; } = new();
        public EstadoSolicitudFinanciamiento? EstadoFiltro { get; set; }
        public int? ClienteId { get; set; }
        public int? FinancieraId { get; set; }
        public int? VehiculoId { get; set; }
        public DateTime? Desde { get; set; }
        public DateTime? Hasta { get; set; }
        public string? Busqueda { get; set; }

        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
        public int Total { get; set; }

        public List<SelectListItem> Clientes { get; set; } = new();
        public List<SelectListItem> Financieras { get; set; } = new();
        public List<SelectListItem> Vehiculos { get; set; } = new();
    }

    public class SolicitudFinanciamientoCreateViewModel
    {
        /// <summary>Pre-llenado desde Factura/Details: cliente y vehículo ya están fijados.</summary>
        public int? FacturaId { get; set; }
        public int? ClienteIdPreseleccionado { get; set; }
        public int? VehiculoIdPreseleccionado { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }

        [Required]
        [Display(Name = "Financiera")]
        public int FinancieraId { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0")]
        [Display(Name = "Monto Solicitado")]
        public decimal MontoSolicitado { get; set; }

        [Required]
        [Range(1, 84, ErrorMessage = "El plazo debe estar entre 1 y 84 meses")]
        [Display(Name = "Plazo (meses)")]
        public int PlazoMeses { get; set; } = 36;

        [Column(TypeName = "decimal(8,4)")]
        [Range(0, 100, ErrorMessage = "La tasa debe estar entre 0% y 100%")]
        [Display(Name = "Tasa Propuesta (% anual)")]
        public decimal? TasaPropuesta { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Cuota Mensual (referencia)")]
        public decimal? CuotaMensual { get; set; }

        [StringLength(500)]
        [Display(Name = "Observaciones del Solicitante")]
        public string? Observaciones { get; set; }

        /// <summary>IDs de ClienteDocumento a incluir en el paquete.</summary>
        public List<int> DocumentosSeleccionados { get; set; } = new();

        // Para dropdowns
        public List<Cliente> ClientesDisponibles { get; set; } = new();
        public List<Financiera> FinancierasActivas { get; set; } = new();
        public List<Vehiculo> VehiculosDisponibles { get; set; } = new();
        public List<ClienteDocumento> DocumentosDelCliente { get; set; } = new();
        public string? NombreClientePreseleccionado { get; set; }
        public string? NombreVehiculoPreseleccionado { get; set; }
        public string? NumeroFacturaOrigen { get; set; }
    }

    public class SolicitudFinanciamientoDetailsViewModel
    {
        public SolicitudFinanciamiento Solicitud { get; set; } = null!;
        public List<ClienteDocumento> DocumentosIncluidos { get; set; } = new();
        public List<ClienteDocumento> DocumentosDisponiblesCliente { get; set; } = new();
        public List<EstadoSolicitudFinanciamiento> EstadosPermitidos { get; set; } = new();
    }

    public class SolicitudFinanciamientoRespuestaViewModel
    {
        public int SolicitudId { get; set; }
        public string ClienteNombre { get; set; } = string.Empty;
        public string FinancieraNombre { get; set; } = string.Empty;
        public decimal MontoSolicitado { get; set; }
        public int PlazoMeses { get; set; }

        [Required]
        [Display(Name = "Decisión de la Financiera")]
        public bool Aprobada { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0")]
        [Display(Name = "Monto Aprobado")]
        public decimal? MontoAprobado { get; set; }

        [Column(TypeName = "decimal(8,4)")]
        [Range(0, 100)]
        [Display(Name = "Tasa Aprobada (% anual)")]
        public decimal? TasaAprobada { get; set; }

        [Range(1, 84)]
        [Display(Name = "Plazo Aprobado (meses)")]
        public int? PlazoAprobado { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Cuota Aprobada")]
        public decimal? CuotaAprobada { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha del Primer Pago")]
        public DateTime? FechaPrimerPago { get; set; }

        [StringLength(500)]
        [Display(Name = "Motivo de Rechazo (si aplica)")]
        public string? MotivoRechazo { get; set; }
    }
}
