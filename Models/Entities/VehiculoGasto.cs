using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Tipos de gastos y reacondicionamiento aplicables a un vehículo en el dealer.
    /// </summary>
    public static class TiposGastoVehiculo
    {
        public const string Mecanica = "Mecanica";
        public const string PinturaDetailing = "PinturaDetailing";
        public const string NeumaticosBateria = "NeumaticosBateria";
        public const string PiezasRepuestos = "PiezasRepuestos";
        public const string FleteTransporte = "FleteTransporte";
        public const string AduanaDGA = "AduanaDGA";
        public const string PrimeraPlacaMarbete = "PrimeraPlacaMarbete";
        public const string NotariaTraspaso = "NotariaTraspaso";
        public const string LavadoEstetica = "LavadoEstetica";
        public const string Otros = "Otros";

        public static readonly Dictionary<string, (string Nombre, string Icono, string Color)> Catalogo = new()
        {
            { Mecanica, ("Mecánica General", "ri-tools-line", "warning") },
            { PinturaDetailing, ("Hojalatería, Pintura & Detailing", "ri-paint-brush-line", "primary") },
            { NeumaticosBateria, ("Neumáticos & Batería", "ri-disc-line", "info") },
            { PiezasRepuestos, ("Piezas & Repuestos", "ri-cpu-line", "secondary") },
            { FleteTransporte, ("Flete / Grúa / Transporte", "ri-truck-line", "dark") },
            { AduanaDGA, ("Aduana / DGA / Aranceles", "ri-ship-line", "danger") },
            { PrimeraPlacaMarbete, ("Primera Placa / Marbete", "ri-bank-card-2-line", "success") },
            { NotariaTraspaso, ("Gastos Notariales & Legal", "ri-file-shield-2-line", "purple") },
            { LavadoEstetica, ("Lavado & Preparación", "ri-sparkling-line", "teal") },
            { Otros, ("Otros Gastos", "ri-money-dollar-circle-line", "secondary") }
        };
    }

    /// <summary>
    /// Representa un gasto o costo de alistamiento/reacondicionamiento asociado a un vehículo.
    /// Si <see cref="EsCapitalizableAlCosto"/> es true, se suma al costo total real del vehículo (Landed Cost).
    /// </summary>
    public class VehiculoGasto
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required(ErrorMessage = "El tipo de gasto es obligatorio")]
        [StringLength(50)]
        [Display(Name = "Tipo de Gasto")]
        public string TipoGasto { get; set; } = TiposGastoVehiculo.Mecanica;

        [Required(ErrorMessage = "El concepto es obligatorio")]
        [StringLength(200)]
        [Display(Name = "Concepto / Descripción")]
        public string Concepto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El monto es obligatorio")]
        [Range(0.01, 100000000.00, ErrorMessage = "El monto debe ser mayor a 0")]
        [DataType(DataType.Currency)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monto")]
        public decimal Monto { get; set; }

        [Required]
        [StringLength(10)]
        [Display(Name = "Moneda")]
        public string Moneda { get; set; } = "DOP"; // DOP o USD

        [Column(TypeName = "decimal(18,4)")]
        [Display(Name = "Tasa de Cambio")]
        public decimal TasaCambio { get; set; } = 1.0m;

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monto en DOP")]
        public decimal MontoDOP { get; set; }

        /// <summary>
        /// Si es true, este gasto aumenta el costo contable del vehículo (Landed Cost).
        /// Si es false, se considera gasto operativo del período sin alterar el costo del inventario.
        /// </summary>
        [Display(Name = "¿Capitalizar al Costo del Vehículo?")]
        public bool EsCapitalizableAlCosto { get; set; } = true;

        [Display(Name = "Proveedor / Taller")]
        public int? ProveedorId { get; set; }
        public Proveedor? Proveedor { get; set; }

        [StringLength(150)]
        [Display(Name = "Taller / Tercero no registrado")]
        public string? TallerOTercero { get; set; }

        [StringLength(50)]
        [Display(Name = "Factura / NCF")]
        public string? NumeroFacturaNCF { get; set; }

        [Display(Name = "Fecha del Gasto")]
        public DateTime FechaGasto { get; set; } = DateTime.Now;

        [Display(Name = "Fecha de Registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        [StringLength(450)]
        [Display(Name = "Usuario que Registró")]
        public string? UsuarioRegistroId { get; set; }
        public ApplicationUser? UsuarioRegistro { get; set; }

        [StringLength(500)]
        [Display(Name = "Comprobante / Factura")]
        public string? ComprobanteUrl { get; set; }

        [StringLength(1000)]
        [Display(Name = "Notas Adicionales")]
        public string? Notas { get; set; }
    }
}
