using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para el Wizard unificado de Cotizaciones (estilo POS).
    /// Permite crear una cotización completa con búsqueda de productos y carrito
    /// en una sola pantalla.
    /// </summary>
    public class CotizacionWizardViewModel
    {
        public Cotizacion Cotizacion { get; set; } = new();

        public List<Cliente> Clientes { get; set; } = new();

        /// <summary>
        /// Productos activos del almacén principal, usados para poblar el grid inicial.
        /// Se complementa con AJAX via BuscarProductos.
        /// </summary>
        public List<Producto> ProductosAlmacen { get; set; } = new();

        public List<Categoria> Categorias { get; set; } = new();

        /// <summary>
        /// Líneas pre-existentes cuando el wizard se abre en modo edición.
        /// Vacío al crear.
        /// </summary>
        public List<WizardLineaTemp> LineasTemporales { get; set; } = new();

        public decimal TasaUSD { get; set; } = 1.0m;
        public int AlmacenPrincipalId { get; set; }
        public string NumeroPreview { get; set; } = string.Empty;
    }

    /// <summary>
    /// Línea temporal del carrito en el wizard (no se persiste hasta el submit).
    /// </summary>
    public class WizardLineaTemp
    {
        public int? ProductoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public decimal Cantidad { get; set; } = 1;
        public decimal Descuento { get; set; } = 0;
        public int StockDisponible { get; set; }
        public string Icono { get; set; } = "ri-box-3-line";

        /// <summary>1 = Gravado 18%, 2 = Exento</summary>
        public int IndicadorITBIS { get; set; } = 1;

        public decimal SubTotal => Precio * Cantidad;
        public decimal MontoITBIS => IndicadorITBIS == 1 ? SubTotal * 0.18m : 0m;
        public decimal Total => SubTotal + MontoITBIS - Descuento;
    }
}
