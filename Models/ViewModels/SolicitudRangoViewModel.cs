using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    public class SolicitudRangoViewModel
    {
        // Paso 1
        [Required(ErrorMessage = "Debe seleccionar un tipo de comprobante")]
        [Display(Name = "Tipo de Comprobante")]
        public string TipoECF { get; set; } = string.Empty;

        // Paso 2
        [Required(ErrorMessage = "La cantidad es obligatoria")]
        [Range(1, 9999999, ErrorMessage = "La cantidad debe estar entre 1 y 9,999,999")]
        [Display(Name = "Cantidad Solicitada")]
        public int CantidadSolicitada { get; set; } = 1000;

        [Required(ErrorMessage = "La fecha de vencimiento es obligatoria")]
        [DataType(DataType.Date)]
        [Display(Name = "Vencimiento Deseado")]
        public DateTime FechaVencimientoDeseada { get; set; } = DateTime.Now.AddYears(1);

        // Paso 3
        [StringLength(500)]
        [Display(Name = "Observaciones")]
        public string? Observaciones { get; set; }

        // Datos de la empresa (solo lectura, vienen de ConfiguracionEmpresa)
        public string RNCEmisor { get; set; } = string.Empty;
        public string RazonSocial { get; set; } = string.Empty;
        public string CorreoEmisor { get; set; } = string.Empty;

        // Lista de tipos disponibles
        public List<TipoComprobanteInfo> TiposDisponibles { get; set; } = new();
    }

    public class TipoComprobanteInfo
    {
        public string Codigo { get; set; } = string.Empty;
        public string NombreCorto { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
    }
}
