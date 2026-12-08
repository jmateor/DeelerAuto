using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para los formularios Create/Edit de Cliente con todas las secciones del KYC.
    /// </summary>
    public class ClienteKycViewModel
    {
        public int Id { get; set; }

        /// <summary>Imagen o PDF del frente de la cédula, adjunto durante el alta.</summary>
        [Display(Name = "Cédula de identidad · frente")]
        public IFormFile? CedulaFrente { get; set; }

        /// <summary>Imagen o PDF del reverso de la cédula, adjunto durante el alta.</summary>
        [Display(Name = "Cédula de identidad · reverso")]
        public IFormFile? CedulaReverso { get; set; }

        /// <summary>Imagen o PDF del frente de la licencia de conducir.</summary>
        [Display(Name = "Licencia de conducir · frente")]
        public IFormFile? LicenciaFrente { get; set; }

        /// <summary>Imagen o PDF del reverso de la licencia de conducir.</summary>
        [Display(Name = "Licencia de conducir · reverso")]
        public IFormFile? LicenciaReverso { get; set; }

        /// <summary>Permite registrar los datos sin completar todavía todos los archivos de identidad.</summary>
        [Display(Name = "Registrar cliente y completar los documentos después")]
        public bool CompletarDocumentosDespues { get; set; }

        // === Identidad ===
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(200)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(30)]
        [Display(Name = "Apellido")]
        public string? Apellido { get; set; }

        [StringLength(150)]
        [EmailAddress]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [StringLength(11)]
        [Display(Name = "RNC / Cédula")]
        [RegularExpression(@"^\d{9}(\d{2})?$", ErrorMessage = "9 dígitos (persona) u 11 (empresa)")]
        public string? RNC { get; set; }

        [StringLength(20)]
        [Display(Name = "NIF / CIF")]
        public string? NIF { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono")]
        public string? Telefono { get; set; }

        // === Ubicación ===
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

        // === Tipo ===
        [Display(Name = "Tipo de Cliente (rol)")]
        public int TipoCliente { get; set; } = 1;

        [Display(Name = "Tipo de Persona")]
        public TipoPersonaCliente TipoPersona { get; set; } = TipoPersonaCliente.PersonaNatural;

        // === Persona Natural ===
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

        // === Persona Jurídica ===
        [StringLength(50)]
        [Display(Name = "Razón Social")]
        public string? RazonSocial { get; set; }

        [StringLength(30)]
        [Display(Name = "Registro Mercantil")]
        public string? RegistroMercantil { get; set; }

        [StringLength(50)]
        [Display(Name = "Nombre del Representante Legal")]
        public string? NombreRepresentanteLegal { get; set; }

        [StringLength(11)]
        [Display(Name = "RNC del Representante")]
        public string? RNCRepresentanteLegal { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono del Representante")]
        public string? TelefonoRepresentante { get; set; }

        [StringLength(150)]
        [EmailAddress]
        [Display(Name = "Email del Representante")]
        public string? EmailRepresentante { get; set; }

        // === Licencia de Conducir ===
        [StringLength(20)]
        [Display(Name = "Número de Licencia")]
        public string? NumeroLicencia { get; set; }

        [Display(Name = "Categoría INTRANT")]
        public CategoriaLicenciaINTRANT? CategoriaLicencia { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Emisión")]
        public DateTime? FechaEmisionLicencia { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Vencimiento")]
        public DateTime? FechaVencimientoLicencia { get; set; }

        [StringLength(50)]
        [Display(Name = "Restricciones")]
        public string? RestriccionesLicencia { get; set; }

        // === Contacto de Emergencia ===
        [StringLength(150)]
        [Display(Name = "Nombre del Contacto")]
        public string? NombreContactoEmergencia { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono del Contacto")]
        public string? TelefonoContactoEmergencia { get; set; }

        [StringLength(50)]
        [Display(Name = "Relación")]
        public string? RelacionContactoEmergencia { get; set; }

        // === Riesgo ===
        [Range(0, 1000)]
        [Display(Name = "Score Crediticio (0-1000)")]
        public int? ScoreCrediticio { get; set; }

        [Display(Name = "Perfil de Riesgo")]
        public PerfilRiesgoCliente? PerfilRiesgo { get; set; }

        [StringLength(500)]
        [Display(Name = "Notas de Riesgo")]
        public string? NotasRiesgo { get; set; }

        [Display(Name = "En Lista de Riesgo")]
        public bool ListaRiesgo { get; set; } = false;

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        // === Mapeo a entidad ===
        public Cliente ToEntity(Cliente? existing = null)
        {
            var c = existing ?? new Cliente();
            c.Nombre = Nombre;
            c.Apellido = Apellido;
            c.Email = Email;
            c.RNC = RNC;
            c.NIF = NIF;
            c.Telefono = Telefono;
            c.Direccion = Direccion;
            c.Ciudad = Ciudad;
            c.CodigoPostal = CodigoPostal;
            c.Pais = Pais;
            c.TipoCliente = TipoCliente;
            c.TipoPersona = TipoPersona;
            c.FechaNacimiento = FechaNacimiento;
            c.EstadoCivil = EstadoCivil;
            c.ProfesionOficio = ProfesionOficio;
            c.Genero = Genero;
            c.Nacionalidad = Nacionalidad;
            c.RazonSocial = RazonSocial;
            c.RegistroMercantil = RegistroMercantil;
            c.NombreRepresentanteLegal = NombreRepresentanteLegal;
            c.RNCRepresentanteLegal = RNCRepresentanteLegal;
            c.TelefonoRepresentante = TelefonoRepresentante;
            c.EmailRepresentante = EmailRepresentante;
            c.NumeroLicencia = NumeroLicencia;
            c.CategoriaLicencia = CategoriaLicencia;
            c.FechaEmisionLicencia = FechaEmisionLicencia;
            c.FechaVencimientoLicencia = FechaVencimientoLicencia;
            c.RestriccionesLicencia = RestriccionesLicencia;
            c.NombreContactoEmergencia = NombreContactoEmergencia;
            c.TelefonoContactoEmergencia = TelefonoContactoEmergencia;
            c.RelacionContactoEmergencia = RelacionContactoEmergencia;
            c.ScoreCrediticio = ScoreCrediticio;
            c.PerfilRiesgo = PerfilRiesgo;
            c.NotasRiesgo = NotasRiesgo;
            c.ListaRiesgo = ListaRiesgo;
            c.Activo = Activo;
            return c;
        }

        public static ClienteKycViewModel FromEntity(Cliente c) => new()
        {
            Id = c.Id,
            Nombre = c.Nombre,
            Apellido = c.Apellido,
            Email = c.Email,
            RNC = c.RNC,
            NIF = c.NIF,
            Telefono = c.Telefono,
            Direccion = c.Direccion,
            Ciudad = c.Ciudad,
            CodigoPostal = c.CodigoPostal,
            Pais = c.Pais,
            TipoCliente = c.TipoCliente,
            TipoPersona = c.TipoPersona,
            FechaNacimiento = c.FechaNacimiento,
            EstadoCivil = c.EstadoCivil,
            ProfesionOficio = c.ProfesionOficio,
            Genero = c.Genero,
            Nacionalidad = c.Nacionalidad,
            RazonSocial = c.RazonSocial,
            RegistroMercantil = c.RegistroMercantil,
            NombreRepresentanteLegal = c.NombreRepresentanteLegal,
            RNCRepresentanteLegal = c.RNCRepresentanteLegal,
            TelefonoRepresentante = c.TelefonoRepresentante,
            EmailRepresentante = c.EmailRepresentante,
            NumeroLicencia = c.NumeroLicencia,
            CategoriaLicencia = c.CategoriaLicencia,
            FechaEmisionLicencia = c.FechaEmisionLicencia,
            FechaVencimientoLicencia = c.FechaVencimientoLicencia,
            RestriccionesLicencia = c.RestriccionesLicencia,
            NombreContactoEmergencia = c.NombreContactoEmergencia,
            TelefonoContactoEmergencia = c.TelefonoContactoEmergencia,
            RelacionContactoEmergencia = c.RelacionContactoEmergencia,
            ScoreCrediticio = c.ScoreCrediticio,
            PerfilRiesgo = c.PerfilRiesgo,
            NotasRiesgo = c.NotasRiesgo,
            ListaRiesgo = c.ListaRiesgo,
            Activo = c.Activo,
        };
    }

    /// <summary>
    /// Resultado del checklist de KYC al intentar generar un documento de venta.
    /// </summary>
    public class KycChecklistViewModel
    {
        public int ClienteId { get; set; }
        public int VehiculoId { get; set; }
        public TipoDocumentoExpediente TipoDocumento { get; set; }
        public string TipoDocumentoNombre { get; set; } = string.Empty;
        public bool EsValido { get; set; }
        public List<string> Faltantes { get; set; } = new();
        public List<string> Advertencias { get; set; } = new();
        public List<TipoDocumentoCliente> DocumentosRequeridos { get; set; } = new();
        public List<TipoDocumentoCliente> DocumentosSubidos { get; set; } = new();
        public string ClienteNombre { get; set; } = string.Empty;
        public string VehiculoDescripcion { get; set; } = string.Empty;
        public int DocumentosObligatoriosCount => DocumentosRequeridos.Count;
        public int DocumentosSubidosCount => DocumentosSubidos.Count;

        public static KycChecklistViewModel Invalido(string motivo) => new()
        {
            EsValido = false,
            Faltantes = new List<string> { motivo }
        };
    }

    /// <summary>
    /// ViewModel para la vista Details del cliente con 5 tabs y sidebar de KYC.
    /// </summary>
    public class ClienteDetalleViewModel
    {
        public Cliente Cliente { get; set; } = new();
        public List<ClienteDocumento> Documentos { get; set; } = new();
        public List<ClienteNota> Notas { get; set; } = new();
        public List<ClienteEvento> Eventos { get; set; } = new();
        public List<Factura> Facturas { get; set; } = new();
        public List<VehiculoDocumento> DocumentosDeVenta { get; set; } = new();
        public List<SolicitudFinanciamiento> SolicitudesFinanciamiento { get; set; } = new();
        public string TabActivo { get; set; } = "resumen";

        // Stats para sidebar
        public int TotalFacturas => Facturas.Count;
        public decimal TotalFacturado => Facturas.Where(f => f.Estado == "Pagada").Sum(f => f.Total);
        public int TotalDocumentos => Documentos.Count;
        public int TotalNotas => Notas.Count;
        public int TotalEventos => Eventos.Count;
        public int TotalSolicitudesFinanciamiento => SolicitudesFinanciamiento.Count;
    }

    /// <summary>
    /// ViewModel para upload de un documento del cliente.
    /// </summary>
    public class ClienteDocumentoUploadViewModel
    {
        [Required]
        [Display(Name = "Tipo de Documento")]
        public TipoDocumentoCliente TipoDocumento { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Emisión")]
        public DateTime? FechaEmision { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de Vencimiento")]
        public DateTime? FechaVencimiento { get; set; }

        [StringLength(500)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        [Required(ErrorMessage = "Selecciona un archivo")]
        [Display(Name = "Archivo")]
        public IFormFile? Archivo { get; set; }
    }

    /// <summary>
    /// Resultado del OCR de licencia (respuesta JSON del endpoint /api/Ocr/Licencia).
    /// </summary>
    public class OcrLicenciaResult
    {
        public bool Exito { get; set; }
        public string? Mensaje { get; set; }
        public string? NumeroLicencia { get; set; }
        public CategoriaLicenciaINTRANT? Categoria { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public string? NombreExtraido { get; set; }
        public string? TextoCrudo { get; set; }
    }
}
