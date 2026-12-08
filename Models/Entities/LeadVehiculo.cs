using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public static class EtapasPipelineLead
    {
        public const string NuevoLead = "NuevoLead";
        public const string Contactado = "Contactado";
        public const string CitaVisita = "CitaVisita";
        public const string TestDrive = "TestDrive";
        public const string Negociacion = "Negociacion";
        public const string Ganado = "Ganado";
        public const string Perdido = "Perdido";

        public static readonly Dictionary<string, (string Nombre, string Icono, string Color, string BadgeClass)> Catalogo = new()
        {
            { NuevoLead, ("Nuevo Prospecto", "ri-user-add-line", "primary", "bg-primary-subtle text-primary") },
            { Contactado, ("Contactado / En Seguimiento", "ri-phone-line", "info", "bg-info-subtle text-info") },
            { CitaVisita, ("Cita en Patio / Demostración", "ri-calendar-event-line", "warning", "bg-warning-subtle text-warning-emphasis") },
            { TestDrive, ("Prueba de Manejo (Test Drive)", "ri-steering-2-line", "purple", "bg-purple-subtle text-purple") },
            { Negociacion, ("En Negociación / Oferta", "ri-exchange-dollar-line", "indigo", "bg-indigo-subtle text-indigo") },
            { Ganado, ("Venta Ganada / Cerrada", "ri-checkbox-circle-line", "success", "bg-success-subtle text-success") },
            { Perdido, ("Desistido / Perdido", "ri-close-circle-line", "danger", "bg-danger-subtle text-danger") }
        };
    }

    public static class CanalesOrigenLead
    {
        public const string SuperCarros = "SuperCarros";
        public const string Corotos = "Corotos";
        public const string Instagram = "Instagram";
        public const string Facebook = "Facebook";
        public const string SitioWeb = "SitioWeb";
        public const string WhatsApp = "WhatsApp";
        public const string Referido = "Referido";
        public const string VisitaPatio = "VisitaPatio";
        public const string Llamada = "Llamada";

        public static readonly Dictionary<string, (string Nombre, string Icono)> Catalogo = new()
        {
            { SuperCarros, ("SuperCarros.com", "ri-car-line") },
            { Corotos, ("Corotos", "ri-store-2-line") },
            { Instagram, ("Instagram Direct / Ads", "ri-instagram-line") },
            { Facebook, ("Facebook Marketplace / Ads", "ri-facebook-circle-line") },
            { SitioWeb, ("Portal Web AutoDealer", "ri-global-line") },
            { WhatsApp, ("WhatsApp Directo", "ri-whatsapp-line") },
            { Referido, ("Cliente Referido", "ri-user-shared-line") },
            { VisitaPatio, ("Visita Directa al Patio", "ri-walk-line") },
            { Llamada, ("Llamada Telefónica", "ri-phone-line") }
        };
    }

    /// <summary>
    /// Prospecto comercial automotriz (Lead) en el embudo o Pipeline de Ventas.
    /// </summary>
    public class LeadVehiculo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Apellido")]
        public string? Apellido { get; set; }

        public string NombreCompleto => string.IsNullOrEmpty(Apellido) ? Nombre : $"{Nombre} {Apellido}";

        [Required(ErrorMessage = "El teléfono o WhatsApp es obligatorio")]
        [StringLength(50)]
        [Display(Name = "Teléfono / WhatsApp")]
        public string Telefono { get; set; } = string.Empty;

        [StringLength(150)]
        [EmailAddress]
        [Display(Name = "Correo Electrónico")]
        public string? Email { get; set; }

        [StringLength(20)]
        [Display(Name = "Cédula / RNC")]
        public string? RncCedula { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Canal de Origen")]
        public string CanalOrigen { get; set; } = CanalesOrigenLead.VisitaPatio;

        [Required]
        [StringLength(30)]
        [Display(Name = "Etapa del Pipeline")]
        public string EtapaPipeline { get; set; } = EtapasPipelineLead.NuevoLead;

        [Display(Name = "Vehículo de Interés")]
        public int? VehiculoInteresId { get; set; }
        public Vehiculo? VehiculoInteres { get; set; }

        [StringLength(100)]
        [Display(Name = "Marca Buscada")]
        public string? MarcaInteres { get; set; }

        [StringLength(100)]
        [Display(Name = "Modelo Buscado")]
        public string? ModeloInteres { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Presupuesto Máximo (RD$)")]
        public decimal? PresupuestoMaximo { get; set; }

        [StringLength(450)]
        [Display(Name = "Vendedor Asignado")]
        public string? VendedorAsignadoId { get; set; }
        public ApplicationUser? VendedorAsignado { get; set; }

        [StringLength(500)]
        [Display(Name = "Motivo de Pérdida")]
        public string? MotivoPerdida { get; set; }

        [StringLength(1000)]
        [Display(Name = "Notas / Historial de Conversación")]
        public string? Notas { get; set; }

        [Display(Name = "Fecha de Creación")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        [Display(Name = "Último Contacto")]
        public DateTime? FechaUltimoContacto { get; set; }

        [Display(Name = "Fecha Próxima Acción")]
        public DateTime? ProximaAccionFecha { get; set; }

        [StringLength(250)]
        [Display(Name = "Detalle de Próxima Acción")]
        public string? ProximaAccionDetalle { get; set; }

        [Display(Name = "Cliente Convertido")]
        public int? ClienteConvertidoId { get; set; }
        public Cliente? ClienteConvertido { get; set; }

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;
    }
}
