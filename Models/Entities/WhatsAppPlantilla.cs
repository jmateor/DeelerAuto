using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public static class CodigosPlantillasWhatsApp
    {
        public const string BienvenidaLead = "BienvenidaLead";
        public const string RecordatorioCita = "RecordatorioCita";
        public const string ConfirmacionTestDrive = "ConfirmacionTestDrive";
        public const string EnvioCotizacion = "EnvioCotizacion";
        public const string FelicidadesEntrega = "FelicidadesEntrega";
        public const string RecordatorioMarbeteMantenimiento = "RecordatorioMarbeteMantenimiento";
    }

    /// <summary>
    /// Plantilla de mensaje automatizado de WhatsApp con variables dinámicas de reemplazo.
    /// </summary>
    public class WhatsAppPlantilla
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Código Único")]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Nombre de la Plantilla")]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "Categoría")]
        public string Categoria { get; set; } = "CRM"; // CRM, Ventas, PostVenta, Gestoria

        [Required]
        [Column(TypeName = "nvarchar(max)")]
        [Display(Name = "Cuerpo del Mensaje")]
        public string ContenidoMensaje { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Variables Disponibles")]
        public string VariablesDisponibles { get; set; } = "{NombreCliente}, {Marca}, {Modelo}, {Anio}, {Precio}, {Vendedor}, {TelefonoDealer}, {LinkPortal}";

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;
    }
}
