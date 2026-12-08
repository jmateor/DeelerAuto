using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Mapeo parametrizable de un evento contable (TipoAsiento) a la cuenta
    /// del Plan de Cuentas DGII que se usará como contrapartida.
    /// Por ejemplo: el evento "VentaProductos" puede mapearse a la cuenta
    /// 4101.01 "Ventas de Vehículos" o a "4101.02 Ventas de Repuestos" según
    /// el tipo de producto vendido. El contable edita este mapeo desde
    /// <c>Configuracion/Contable</c>.
    /// </summary>
    public class ConfiguracionContable
    {
        public int Id { get; set; }

        /// <summary>
        /// Clave canónica del evento. Valores: VentaContado, VentaCredito,
        /// DevolucionVenta, NotaCredito, CobranzaCxC, PagoCxP, Compra,
        /// PagoComision, GastoOperativo, ProvisionGarantia, ReversoProvision,
        /// Depreciacion, ISRRetenido, ITBISPercibido, ITBISCréditoFiscal.
        /// </summary>
        [Required]
        [StringLength(50)]
        public string TipoAsiento { get; set; } = string.Empty;

        /// <summary>
        /// Cuenta destino (generalmente una subcuenta nivel 2). Nullable para
        /// soportar fallback al default si no se ha personalizado.
        /// </summary>
        public int? CuentaContableId { get; set; }
        public CuentaContable? CuentaContable { get; set; }

        [StringLength(200)]
        public string? Descripcion { get; set; }

        public bool Activo { get; set; } = true;

        public DateTime FechaModificacion { get; set; } = DateTime.Now;

        [StringLength(450)]
        public string? ModificadoPorId { get; set; }
    }
}