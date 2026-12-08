using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities.Portal
{
    /// <summary>
    /// Configuración del portal web comercial
    /// </summary>
    public class ConfiguracionPortal
    {
        public int Id { get; set; }

        [StringLength(200)]
        [Display(Name = "Nombre del Dealer")]
        public string NombreDealer { get; set; } = "AutoDealer Pro";

        [StringLength(500)]
        [Display(Name = "Eslogan")]
        public string? Eslogan { get; set; }

        [StringLength(500)]
        [Display(Name = "Logo (ruta)")]
        public string? LogoRuta { get; set; }

        [StringLength(200)]
        [Display(Name = "Email de Contacto")]
        public string? EmailContacto { get; set; }

        [StringLength(20)]
        [Display(Name = "Teléfono de Contacto")]
        public string? TelefonoContacto { get; set; }

        [StringLength(500)]
        [Display(Name = "Dirección")]
        public string? Direccion { get; set; }

        [StringLength(100)]
        [Display(Name = "Ciudad")]
        public string? Ciudad { get; set; }

        [StringLength(100)]
        [Display(Name = "Provincia")]
        public string? Provincia { get; set; }

        [StringLength(2000)]
        [Display(Name = "Descripción (SEO)")]
        public string? Descripcion { get; set; }

        [StringLength(2000)]
        [Display(Name = "Palabras Clave (SEO)")]
        public string? PalabrasClave { get; set; }

        [Display(Name = "Colores del Tema")]
        [StringLength(50)]
        public string? ColorPrimario { get; set; } = "#2563eb";

        [StringLength(50)]
        public string? ColorSecundario { get; set; } = "#1e40af";

        [Display(Name = "Vehículos por página")]
        public int VehiculosPorPagina { get; set; } = 12;

        [Display(Name = "Portal Activo")]
        public bool Activo { get; set; } = true;

        [Display(Name = "Mostrar Precios")]
        public bool MostrarPrecios { get; set; } = true;

        [Display(Name = "Requiere Login para Ver Precios")]
        public bool PreciosSoloRegistrados { get; set; } = false;

        [Display(Name = "Habilitar Filtro por Marca")]
        public bool FiltroPorMarca { get; set; } = true;

        [Display(Name = "Habilitar Filtro por Modelo")]
        public bool FiltroPorModelo { get; set; } = true;

        [Display(Name = "Habilitar Filtro por Año")]
        public bool FiltroPorAnio { get; set; } = true;

        [Display(Name = "Habilitar Filtro por Precio")]
        public bool FiltroPorPrecio { get; set; } = true;

        [Display(Name = "Habilitar Filtro por Combustible")]
        public bool FiltroPorCombustible { get; set; } = true;

        [Display(Name = "Habilitar Filtro por Transmisión")]
        public bool FiltroPorTransmision { get; set; } = true;

        [Display(Name = "Habilitar Búsqueda por Texto")]
        public bool BusquedaTexto { get; set; } = true;

        [Display(Name = "Mostrar Formulario de Contacto")]
        public bool MostrarFormularioContacto { get; set; } = true;

        [Display(Name = "Mostrar Botón WhatsApp")]
        public bool MostrarBotonWhatsApp { get; set; } = true;

        [StringLength(20)]
        [Display(Name = "Número de WhatsApp")]
        public string? WhatsAppNumero { get; set; }

        [StringLength(200)]
        [Display(Name = "Mensaje WhatsApp por Defecto")]
        public string? WhatsAppMensaje { get; set; } = "Hola, estoy interesado en este vehículo";

        [Display(Name = "Fecha de Última Actualización")]
        public DateTime FechaActualizacion { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// Mensaje de contacto enviado desde el portal web
    /// </summary>
    public class ContactoWeb
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(200)]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Teléfono")]
        public string? Telefono { get; set; }

        [Required]
        [StringLength(2000)]
        [Display(Name = "Mensaje")]
        public string Mensaje { get; set; } = string.Empty;

        [Display(Name = "Vehículo de Interés")]
        public int? VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Display(Name = "Fecha de Envío")]
        public DateTime FechaEnvio { get; set; } = DateTime.Now;

        [Display(Name = "Leído")]
        public bool Leido { get; set; } = false;

        [Display(Name = "Fecha de Lectura")]
        public DateTime? FechaLectura { get; set; }

        [StringLength(450)]
        [Display(Name = "Enviado por IP")]
        public string? IpOrigen { get; set; }

        [Display(Name = "Spam")]
        public bool EsSpam { get; set; } = false;

        [StringLength(500)]
        [Display(Name = "Notas Internas")]
        public string? NotasInternas { get; set; }
    }

    /// <summary>
    /// Lead o interesado registrado desde el portal
    /// </summary>
    public class LeadWeb
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(200)]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Teléfono")]
        public string? Telefono { get; set; }

        [Display(Name = "Vehículo de Interés")]
        public int? VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Display(Name = "Tipo de Interés")]
        public string TipoInteres { get; set; } = "Compra"; // Compra, TestDrive, Cotizacion, Otro

        [Display(Name = "Fecha de Registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        [Display(Name = "Estado")]
        public string Estado { get; set; } = "Nuevo"; // Nuevo, Contactado, Calificado, Perdido, Cerrado

        [Display(Name = "Fecha de Última Actualización")]
        public DateTime FechaActualizacion { get; set; } = DateTime.Now;

        [StringLength(1000)]
        [Display(Name = "Notas")]
        public string? Notas { get; set; }

        [StringLength(450)]
        [Display(Name = "Asignado a Usuario")]
        public string? AsignadoAUserId { get; set; }
        public ApplicationUser? AsignadoA { get; set; }

        [Display(Name = "Origen")]
        public string Origen { get; set; } = "PortalWeb"; // PortalWeb, Facebook, Instagram, Google, Otro
    }
}
