using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Orden de servicio o reclamo post-venta bajo una garantía emitida.
    /// </summary>
    public class VehiculoGarantiaReclamo
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Garantía")]
        public int VehiculoGarantiaId { get; set; }
        public VehiculoGarantia? VehiculoGarantia { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "No. de Orden de Servicio")]
        public string NumeroOrden { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Fecha del Reclamo")]
        public DateTime FechaReclamo { get; set; } = DateTime.Now;

        [Display(Name = "Kilometraje al Presentar Reclamo")]
        public int KilometrajeActual { get; set; }

        [Required]
        [StringLength(1000)]
        [Display(Name = "Falla Reportada por el Cliente")]
        public string FallaReportada { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Diagnóstico Técnico del Taller")]
        public string? DiagnosticoTecnico { get; set; }

        [StringLength(150)]
        [Display(Name = "Taller Asignado / Mecánico")]
        public string? TallerAsignado { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Costo de Reparación (DOP)")]
        public decimal CostoReparacion { get; set; } = 0m;

        [Required]
        [StringLength(50)]
        [Display(Name = "Imputación del Gasto")]
        public string ImputacionGasto { get; set; } = "GastoDealer"; // GastoDealer, ReclamoAProveedor, NoAplicaCliente

        [Required]
        [StringLength(30)]
        [Display(Name = "Estado de la Orden")]
        public string Estado { get; set; } = "Abierto"; // Abierto, EnDiagnostico, EnReparacion, Resuelto, Rechazado

        [StringLength(1000)]
        [Display(Name = "Solución Aplicada / Notas")]
        public string? SolucionAplicada { get; set; }

        [Display(Name = "Fecha de Resolución / Entrega")]
        public DateTime? FechaResolucion { get; set; }

        [Required]
        [StringLength(450)]
        [Display(Name = "Usuario que Registró")]
        public string UsuarioRegistroId { get; set; } = string.Empty;
        public ApplicationUser? UsuarioRegistro { get; set; }
    }
}
