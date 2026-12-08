using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public static class PortalesSindicacion
    {
        public const string SuperCarros = "SuperCarros";
        public const string Corotos = "Corotos";
        public const string MetaMarketplace = "MetaMarketplace";
        public const string AutoTraderRD = "AutoTraderRD";

        public static readonly Dictionary<string, (string Nombre, string Icono, string Color, string FeedUrl)> Catalogo = new()
        {
            { SuperCarros, ("SuperCarros.com", "ri-car-line", "danger", "/api/sindicacion/supercarros.xml") },
            { Corotos, ("Corotos República Dominicana", "ri-store-2-line", "warning", "/api/sindicacion/corotos.json") },
            { MetaMarketplace, ("Meta Catalog (Facebook / Instagram Ads)", "ri-facebook-circle-line", "primary", "/api/sindicacion/facebook-catalog.xml") },
            { AutoTraderRD, ("AutoTrader RD", "ri-roadster-line", "success", "/api/sindicacion/autotrader.xml") }
        };
    }

    public static class EstadosSindicacion
    {
        public const string Borrador = "Borrador";
        public const string Sincronizado = "Sincronizado";
        public const string Publicado = "Publicado";
        public const string Pausado = "Pausado";
        public const string Error = "Error";
    }

    /// <summary>
    /// Registro de sindicación y sincronización multicanal de un vehículo con portales externos.
    /// </summary>
    public class VehiculoSindicacion
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Portal de Sindicación")]
        public string Portal { get; set; } = PortalesSindicacion.SuperCarros;

        [Required]
        [StringLength(30)]
        [Display(Name = "Estado de Publicación")]
        public string EstadoPublicacion { get; set; } = EstadosSindicacion.Sincronizado;

        [StringLength(500)]
        [Display(Name = "URL de la Publicación Externa")]
        public string? UrlPublicacionExterna { get; set; }

        [StringLength(100)]
        [Display(Name = "ID Externo en el Portal")]
        public string? IdPublicacionExterna { get; set; }

        [Display(Name = "Fecha Última Sincronización")]
        public DateTime? FechaUltimaSincronizacion { get; set; }

        [StringLength(500)]
        [Display(Name = "Mensaje de Respuesta API / Feed")]
        public string? MensajeRespuestaApi { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Precio Publicado")]
        public decimal PrecioPublicado { get; set; }

        [Required]
        [StringLength(10)]
        [Display(Name = "Moneda")]
        public string Moneda { get; set; } = "USD"; // USD o DOP

        [Display(Name = "Sincronización Automática Activa")]
        public bool HabilitarAutoSync { get; set; } = true;

        [Display(Name = "Fecha de Creación")]
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }
}
