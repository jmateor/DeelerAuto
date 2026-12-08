using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Certificado de Garantía Notarial & Comercial emitido en la venta de un vehículo.
    /// </summary>
    public class VehiculoGarantia
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "No. de Póliza / Certificado")]
        public string NumeroCertificado { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [Display(Name = "Cliente Beneficiario")]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Display(Name = "Factura de Venta")]
        public int? FacturaVentaId { get; set; }
        public Factura? FacturaVenta { get; set; }

        [Required]
        [Display(Name = "Tipo de Cobertura")]
        [StringLength(100)]
        public string TipoCobertura { get; set; } = "Motor & Transmisión"; // Motor & Transmisión, Tren Delantero, Full Bumper-to-Bumper, Eléctrico

        [Required]
        [Display(Name = "Meses de Garantía")]
        public int MesesGarantia { get; set; } = 3;

        [Required]
        [Display(Name = "Límite Kilometraje (km)")]
        public int KilometrajeLimite { get; set; } = 5000;

        [Display(Name = "Kilometraje al Momento de Entrega")]
        public int KilometrajeInicial { get; set; }

        [Required]
        [Display(Name = "Fecha de Emisión / Inicio")]
        public DateTime FechaInicio { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Fecha de Vencimiento")]
        public DateTime FechaVencimiento { get; set; } = DateTime.Now.AddMonths(3);

        [Required]
        [StringLength(30)]
        [Display(Name = "Estado")]
        public string Estado { get; set; } = "Vigente"; // Vigente, Vencida, Anulada, EnReclamo

        [StringLength(2000)]
        [Display(Name = "Términos y Exclusiones Legales")]
        public string? ClausulasEspeciales { get; set; }

        [Required]
        [StringLength(450)]
        [Display(Name = "Usuario Emisor")]
        public string UsuarioEmisorId { get; set; } = string.Empty;
        public ApplicationUser? UsuarioEmisor { get; set; }

        // Reclamos / Órdenes de Servicio asociados a esta garantía
        public ICollection<VehiculoGarantiaReclamo> Reclamos { get; set; } = new List<VehiculoGarantiaReclamo>();
    }
}
