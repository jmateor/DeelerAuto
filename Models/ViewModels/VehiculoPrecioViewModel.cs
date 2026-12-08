namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// Wrapper de la entidad Vehiculo con la tasa de cambio vigente al momento
    /// de cargar la vista, para mostrar conversión en vivo DOP ↔ USD en
    /// /Vehiculos/Details.
    ///
    /// La entidad Vehiculo sigue expresando precios en DOP (catálogo local).
    /// Esta envoltura no migra ni persiste; sólo se usa para presentación.
    /// </summary>
    public class VehiculoPrecioViewModel
    {
        public Models.Entities.Vehiculo Vehiculo { get; set; } = null!;

        /// <summary>RD$ por 1 USD (vigente al cargar la vista)</summary>
        public decimal TasaUSD { get; set; }

        /// <summary>Fecha/hora en que se consultó la tasa</summary>
        public DateTime FechaTasa { get; set; }

        // Helpers de conversión
        public decimal? PrecioVentaUSD =>
            Vehiculo?.PrecioVentaPublico.HasValue == true && TasaUSD > 0
                ? Math.Round(Vehiculo.PrecioVentaPublico.Value / TasaUSD, 2)
                : (decimal?)null;

        public decimal? PrecioPromocionUSD =>
            Vehiculo?.PrecioPromocion.HasValue == true && TasaUSD > 0
                ? Math.Round(Vehiculo.PrecioPromocion.Value / TasaUSD, 2)
                : (decimal?)null;

        public decimal? PrecioListaUSD =>
            Vehiculo?.PrecioLista.HasValue == true && TasaUSD > 0
                ? Math.Round(Vehiculo.PrecioLista.Value / TasaUSD, 2)
                : (decimal?)null;

        public decimal? PrecioCompraUSD =>
            Vehiculo?.PrecioCompra.HasValue == true && TasaUSD > 0
                ? Math.Round(Vehiculo.PrecioCompra.Value / TasaUSD, 2)
                : (decimal?)null;

        public bool TienePromocion =>
            Vehiculo?.PrecioPromocion.HasValue == true
            && Vehiculo.PrecioPromocion > 0
            && Vehiculo.PrecioPromocion < Vehiculo.PrecioVentaPublico;
    }
}
