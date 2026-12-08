using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    public class VehiculoComercializacionViewModel
    {
        public int VehiculoId { get; set; }
        public string? VehiculoResumen { get; set; }

        [Display(Name = "Precio de Compra")]
        public decimal? PrecioCompra { get; set; }

        [Display(Name = "Precio de Lista")]
        public decimal? PrecioLista { get; set; }

        [Display(Name = "Precio Venta Público")]
        public decimal? PrecioVentaPublico { get; set; }

        [Display(Name = "% Comisión Vendedor")]
        public decimal? PorcentajeComisionVendedor { get; set; }

        [Display(Name = "Promoción vigente hasta")]
        public DateTime? PromocionVigenteHasta { get; set; }

        public string? Motivo { get; set; }
    }
}
