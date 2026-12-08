using Facturapro.Models.Entities.Enums;
using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    public class Cliente
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(200, ErrorMessage = "El nombre no puede exceder 200 caracteres")]
        [Display(Name = "Nombre / Razón Social")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(150)]
        [EmailAddress(ErrorMessage = "El formato del email no es válido")]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [StringLength(11)]
        [Display(Name = "RNC/Cédula")]
        [RegularExpression(@"^\d{9}(\d{2})?$", ErrorMessage = "El RNC debe tener 9 dígitos (cédula) u 11 (empresa), sin guiones")]
        public string? RNC { get; set; }

        [StringLength(20)]
        [Display(Name = "NIF/CIF")]
        public string? NIF { get; set; }

        [StringLength(200)]
        [Display(Name = "Dirección")]
        public string? Direccion { get; set; }

        [StringLength(50)]
        [Display(Name = "Ciudad")]
        public string? Ciudad { get; set; }

        [StringLength(10)]
        [Display(Name = "Código Postal")]
        public string? CodigoPostal { get; set; }

        [StringLength(50)]
        [Display(Name = "País")]
        public string? Pais { get; set; } = "República Dominicana";

        [StringLength(20)]
        [Display(Name = "Teléfono")]
        public string? Telefono { get; set; }

        [Display(Name = "Fecha de alta")]
        public DateTime FechaAlta { get; set; } = DateTime.Now;

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        /// <summary>
        /// Tipo de cliente para un dealer de vehículos (rol de negocio).
        /// 1=Comprador, 2=Vendedor, 3=Consignatario, 4=Financiera, 5=Notario, 6=Perito, 7=Gestor, 8=Transportista.
        /// Default 1=Comprador (preserva compatibilidad con clientes existentes).
        /// </summary>
        [Display(Name = "Tipo de Cliente")]
        public int TipoCliente { get; set; } = 1;

        // ================================================================
        // KYC — TIPO DE PERSONA (NUEVO)
        // ================================================================

        /// <summary>
        /// Tipo de persona: Persona Natural (9 dígitos) o Persona Jurídica (11 dígitos).
        /// Se infiere del RNC pero el usuario puede override.
        /// </summary>
        [Display(Name = "Tipo de Persona")]
        public TipoPersonaCliente TipoPersona { get; set; } = TipoPersonaCliente.PersonaNatural;

        // ================================================================
        // KYC — PERSONA NATURAL (NUEVO)
        // ================================================================

        [StringLength(30)]
        [Display(Name = "Apellido")]
        public string? Apellido { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Nacimiento")]
        public DateTime? FechaNacimiento { get; set; }

        [Display(Name = "Estado Civil")]
        public EstadoCivilCliente? EstadoCivil { get; set; }

        [StringLength(60)]
        [Display(Name = "Profesión / Oficio")]
        public string? ProfesionOficio { get; set; }

        [Display(Name = "Género")]
        public GeneroCliente? Genero { get; set; }

        [StringLength(20)]
        [Display(Name = "Nacionalidad")]
        public string? Nacionalidad { get; set; } = "Dominicana";

        // ================================================================
        // KYC — PERSONA JURÍDICA (NUEVO)
        // ================================================================

        [StringLength(50)]
        [Display(Name = "Razón Social (si difiere de Nombre)")]
        public string? RazonSocial { get; set; }

        [StringLength(30)]
        [Display(Name = "Registro Mercantil")]
        public string? RegistroMercantil { get; set; }   // "1-234567-8"

        [StringLength(50)]
        [Display(Name = "Nombre del Representante Legal")]
        public string? NombreRepresentanteLegal { get; set; }

        [StringLength(11)]
        [Display(Name = "RNC del Representante Legal")]
        public string? RNCRepresentanteLegal { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono del Representante")]
        public string? TelefonoRepresentante { get; set; }

        [StringLength(150)]
        [EmailAddress]
        [Display(Name = "Email del Representante")]
        public string? EmailRepresentante { get; set; }

        // ================================================================
        // KYC — LICENCIA DE CONDUCIR (NUEVO)
        // ================================================================

        [StringLength(20)]
        [Display(Name = "Número de Licencia")]
        public string? NumeroLicencia { get; set; }

        [Display(Name = "Categoría INTRANT")]
        public CategoriaLicenciaINTRANT? CategoriaLicencia { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Emisión de Licencia")]
        public DateTime? FechaEmisionLicencia { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Vencimiento de Licencia")]
        public DateTime? FechaVencimientoLicencia { get; set; }

        [StringLength(50)]
        [Display(Name = "Restricciones de Licencia")]
        public string? RestriccionesLicencia { get; set; }   // "Lentes", "Transmisión manual", etc.

        // ================================================================
        // KYC — CONTACTO DE EMERGENCIA (NUEVO)
        // ================================================================

        [StringLength(150)]
        [Display(Name = "Nombre de Contacto de Emergencia")]
        public string? NombreContactoEmergencia { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono de Contacto de Emergencia")]
        public string? TelefonoContactoEmergencia { get; set; }

        [StringLength(50)]
        [Display(Name = "Relación del Contacto")]
        public string? RelacionContactoEmergencia { get; set; }

        // ================================================================
        // KYC — SCORING Y RIESGO (NUEVO)
        // ================================================================

        [Range(0, 1000)]
        [Display(Name = "Score Crediticio")]
        public int? ScoreCrediticio { get; set; }

        [Display(Name = "Perfil de Riesgo")]
        public PerfilRiesgoCliente? PerfilRiesgo { get; set; }

        [StringLength(500)]
        [Display(Name = "Notas de Riesgo")]
        public string? NotasRiesgo { get; set; }

        /// <summary>
        /// Marca al cliente en lista de riesgo (no vender / escalar a Gerencia).
        /// Se valida en el checklist KYC al generar documentos de venta.
        /// </summary>
        [Display(Name = "En Lista de Riesgo")]
        public bool ListaRiesgo { get; set; } = false;

        // ================================================================
        // AUDITORÍA (NUEVO)
        // ================================================================

        [StringLength(450)]
        [Display(Name = "Usuario que dio de Alta")]
        public string? UsuarioAltaId { get; set; }

        [Display(Name = "Fecha de Última Modificación")]
        public DateTime? FechaModificacion { get; set; }

        [StringLength(450)]
        [Display(Name = "Usuario que Modificó")]
        public string? UsuarioModificacionId { get; set; }

        // ================================================================
        // NAVEGACIÓN
        // ================================================================

        public ICollection<Factura>? Facturas { get; set; }

        public ICollection<ClienteDocumento> Documentos { get; set; } = new List<ClienteDocumento>();
        public ICollection<ClienteNota> Notas { get; set; } = new List<ClienteNota>();
        public ICollection<ClienteEvento> Eventos { get; set; } = new List<ClienteEvento>();

        // ================================================================
        // PROPIEDADES CALCULADAS
        // ================================================================

        /// <summary>Edad en años. 0 si no tiene fecha de nacimiento.</summary>
        public int Edad => FechaNacimiento.HasValue
            ? (int)((DateTime.Today - FechaNacimiento.Value).TotalDays / 365.25)
            : 0;

        /// <summary>True si la licencia está vigente (no vencida).</summary>
        public bool LicenciaVigente => FechaVencimientoLicencia.HasValue
            && FechaVencimientoLicencia.Value > DateTime.Today;

        /// <summary>Días hasta el vencimiento de la licencia. Negativo si está vencida.</summary>
        public int? DiasParaVencimientoLicencia => FechaVencimientoLicencia.HasValue
            ? (int)(FechaVencimientoLicencia.Value - DateTime.Today).TotalDays
            : (int?)null;

        /// <summary>Nombre completo (concatenando Nombre + Apellido si hay).</summary>
        public string NombreCompleto => string.IsNullOrEmpty(Apellido)
            ? Nombre
            : $"{Nombre} {Apellido}";

        /// <summary>
        /// Score KYC global: cuenta cuántos documentos requeridos (los 4 básicos) están subidos.
        /// 0 = sin docs, 4 = KYC completo.
        /// </summary>
        public int DocumentosObligatoriosSubidos
        {
            get
            {
                int n = 0;
                if (Documentos.Any(d => d.TipoDocumento == TipoDocumentoCliente.CedulaAnverso && d.Estado != EstadoDocumentoCliente.Vencido && d.Estado != EstadoDocumentoCliente.Rechazado)) n++;
                if (Documentos.Any(d => d.TipoDocumento == TipoDocumentoCliente.CedulaReverso && d.Estado != EstadoDocumentoCliente.Vencido && d.Estado != EstadoDocumentoCliente.Rechazado)) n++;
                if (Documentos.Any(d => d.TipoDocumento == TipoDocumentoCliente.LicenciaAnverso && d.Estado != EstadoDocumentoCliente.Vencido && d.Estado != EstadoDocumentoCliente.Rechazado)) n++;
                if (Documentos.Any(d => d.TipoDocumento == TipoDocumentoCliente.LicenciaReverso && d.Estado != EstadoDocumentoCliente.Vencido && d.Estado != EstadoDocumentoCliente.Rechazado)) n++;
                return n;
            }
        }

        /// <summary>
        /// Status KYC agregado: "Completo" (4/4), "Parcial" (1-3/4), "Incompleto" (0/4), "En Riesgo" (ListaRiesgo=true).
        /// </summary>
        public string KycStatus
        {
            get
            {
                if (ListaRiesgo) return "En Riesgo";
                int total = DocumentosObligatoriosSubidos;
                if (total >= 4) return "Completo";
                if (total >= 1) return "Parcial";
                return "Incompleto";
            }
        }
    }
}
