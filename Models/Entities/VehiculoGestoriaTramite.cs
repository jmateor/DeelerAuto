using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public static class TiposTramiteGestoria
    {
        public const string TraspasoMatricula = "TraspasoMatricula";
        public const string PrimeraPlaca = "PrimeraPlaca";
        public const string OposicionPrendaria = "OposicionPrendaria";
        public const string LevantamientoOposicion = "LevantamientoOposicion";
        public const string DuplicadoMatricula = "DuplicadoMatricula";
        public const string RenovacionMarbete = "RenovacionMarbete";
        public const string CambioColorOModificacion = "CambioColorOModificacion";

        public static readonly Dictionary<string, (string Nombre, string Icono, string Color)> Catalogo = new()
        {
            { TraspasoMatricula, ("Traspaso de Matrícula (2% DGII)", "ri-file-transfer-line", "primary") },
            { PrimeraPlaca, ("Primera Placa / Matrícula Original", "ri-car-card-line", "success") },
            { OposicionPrendaria, ("Colocación de Oposición / Gravamen", "ri-lock-2-line", "warning") },
            { LevantamientoOposicion, ("Levantamiento de Oposición / Carta Saldo", "ri-lock-unlock-line", "info") },
            { DuplicadoMatricula, ("Duplicado de Matrícula por Pérdida/Deterioro", "ri-file-copy-2-line", "secondary") },
            { RenovacionMarbete, ("Renovación de Marbete Anual", "ri-calendar-check-line", "dark") },
            { CambioColorOModificacion, ("Cambio de Color / Modificación Técnica", "ri-paint-brush-line", "purple") }
        };
    }

    public static class EstadosTramiteGestoria
    {
        public const string PendienteDocumentos = "PendienteDocumentos";
        public const string DepositadoDGII = "DepositadoDGII";
        public const string EnRevision = "EnRevision";
        public const string Completado = "Completado";
        public const string Rechazado = "Rechazado";

        public static readonly Dictionary<string, (string Nombre, string Icono, string BadgeClass)> Catalogo = new()
        {
            { PendienteDocumentos, ("Pendiente Documentos / Firmas", "ri-file-warning-line", "bg-warning-subtle text-warning-emphasis") },
            { DepositadoDGII, ("Depositado en DGII", "ri-send-plane-line", "bg-primary-subtle text-primary") },
            { EnRevision, ("En Revisión Técnica", "ri-time-line", "bg-info-subtle text-info") },
            { Completado, ("Completado / Matrícula Emitida", "ri-checkbox-circle-line", "bg-success-subtle text-success") },
            { Rechazado, ("Observado / Rechazado", "ri-close-circle-line", "bg-danger-subtle text-danger") }
        };
    }

    /// <summary>
    /// Trámite oficial ante la Dirección General de Impuestos Internos (DGII)
    /// para vehículos de motor (traspasos 2%, oposiciones, marbetes, placas, duplicados).
    /// </summary>
    public class VehiculoGestoriaTramite
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Display(Name = "Cliente / Comprador Solicitante")]
        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Tipo de Trámite")]
        public string TipoTramite { get; set; } = TiposTramiteGestoria.TraspasoMatricula;

        [Required]
        [StringLength(30)]
        [Display(Name = "Estado del Trámite")]
        public string EstadoTramite { get; set; } = EstadosTramiteGestoria.PendienteDocumentos;

        [StringLength(50)]
        [Display(Name = "Nº de Recibo / Trámite DGII")]
        public string? NumeroReciboDGII { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monto Impuesto DGII (RD$)")]
        public decimal MontoImpuestoDGII { get; set; } = 0m;

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Honorarios de Gestoría (RD$)")]
        public decimal HonorariosGestoria { get; set; } = 0m;

        [Display(Name = "Total Costo Trámite (RD$)")]
        public decimal TotalCosto => MontoImpuestoDGII + HonorariosGestoria;

        [Required]
        [Display(Name = "Fecha de Inicio")]
        [DataType(DataType.Date)]
        public DateTime FechaInicio { get; set; } = DateTime.Today;

        [Display(Name = "Fecha Estimada de Entrega")]
        [DataType(DataType.Date)]
        public DateTime? FechaEstimadaEntrega { get; set; }

        [Display(Name = "Fecha de Finalización")]
        [DataType(DataType.Date)]
        public DateTime? FechaFinalizacion { get; set; }

        [StringLength(100)]
        [Display(Name = "Gestor Responsable / Tramitador")]
        public string? GestorResponsable { get; set; }

        [StringLength(100)]
        [Display(Name = "Agencia o Administración Local DGII")]
        public string? AgenciaDGII { get; set; } = "DGII Local";

        [StringLength(500)]
        [Display(Name = "Ruta Matrícula Nueva / Comprobante Digital")]
        public string? MatriculaNuevaUrl { get; set; }

        [StringLength(1000)]
        [Display(Name = "Observaciones y Notas")]
        public string? Notas { get; set; }

        [Display(Name = "Fecha de Registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        [StringLength(450)]
        [Display(Name = "Usuario que Registró")]
        public string? UsuarioRegistroId { get; set; }
        public ApplicationUser? UsuarioRegistro { get; set; }
    }
}
