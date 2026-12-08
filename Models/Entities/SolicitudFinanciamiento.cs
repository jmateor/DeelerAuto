using Facturapro.Models.Entities.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Workflow de una solicitud de financiamiento vehicular enviada a una financiera.
    /// Se crea a partir de una factura a crédito (TipoPago=2) y permite hacer
    /// seguimiento del estado (Borrador → Enviada → Aprobada/Rechazada) hasta que
    /// la financiera responde. Al aprobarse, se crea automáticamente la
    /// CuentaPorCobrar con las condiciones aprobadas y se generan los documentos
    /// del expediente del vehículo (Carta Compromiso, Acuerdo de Pago).
    /// </summary>
    public class SolicitudFinanciamiento
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        [Required]
        [Display(Name = "Financiera")]
        public int FinancieraId { get; set; }
        public Financiera? Financiera { get; set; }

        /// <summary>
        /// Vehículo objeto de la solicitud. Requerido: la financiera evalúa
        /// el vehículo como garantía prendaria.
        /// </summary>
        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        /// <summary>
        /// Factura a crédito que origina la solicitud. Opcional: una solicitud
        /// puede existir sin factura (caso pre-aprobación) o estar vinculada
        /// a una factura existente.
        /// </summary>
        [Display(Name = "Factura")]
        public int? FacturaId { get; set; }
        public Factura? Factura { get; set; }

        [Required]
        [Display(Name = "Estado")]
        public EstadoSolicitudFinanciamiento Estado { get; set; } = EstadoSolicitudFinanciamiento.Borrador;

        // ============================================================
        // CONDICIONES SOLICITADAS Y PRE-EVALUACIÓN
        // ============================================================

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Precio del Vehículo")]
        public decimal? PrecioVehiculo { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monto de Inicial Aportado")]
        public decimal? MontoInicial { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        [Display(Name = "% de Inicial")]
        public decimal? PorcentajeInicial { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monto Solicitado a Financiar")]
        public decimal MontoSolicitado { get; set; }

        [Required]
        [Range(1, 84, ErrorMessage = "El plazo debe estar entre 1 y 84 meses")]
        [Display(Name = "Plazo (meses)")]
        public int PlazoMeses { get; set; }

        [Column(TypeName = "decimal(8,4)")]
        [Display(Name = "Tasa Mensual Propuesta (%)")]
        public decimal? TasaInteresMensual { get; set; }

        [Column(TypeName = "decimal(8,4)")]
        [Display(Name = "Tasa Propuesta (% anual)")]
        public decimal? TasaPropuesta { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Cuota Mensual (referencia)")]
        public decimal? CuotaMensual { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Ingresos Mensuales del Cliente")]
        public decimal? IngresosMensualesCliente { get; set; }

        [StringLength(200)]
        [Display(Name = "Lugar de Trabajo / Empresa")]
        public string? LugarTrabajoCliente { get; set; }

        [Display(Name = "¿Es Pre-Evaluación Inicial?")]
        public bool EsPreEvaluacion { get; set; } = false;

        [StringLength(500)]
        [Display(Name = "Observaciones del Solicitante")]
        public string? Observaciones { get; set; }

        // ============================================================
        // FECHAS Y SEGUIMIENTO
        // ============================================================

        [Display(Name = "Fecha de Solicitud")]
        public DateTime FechaSolicitud { get; set; } = DateTime.Now;

        [Display(Name = "Fecha de Envío")]
        public DateTime? FechaEnvio { get; set; }

        [Display(Name = "Fecha de Respuesta")]
        public DateTime? FechaRespuesta { get; set; }

        [StringLength(500)]
        [Display(Name = "Motivo de Rechazo")]
        public string? MotivoRechazo { get; set; }

        // ============================================================
        // CONDICIONES APROBADAS (cuando la financiera responde)
        // ============================================================

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Monto Aprobado")]
        public decimal? MontoAprobado { get; set; }

        [Column(TypeName = "decimal(8,4)")]
        [Display(Name = "Tasa Aprobada (% anual)")]
        public decimal? TasaAprobada { get; set; }

        [Display(Name = "Plazo Aprobado (meses)")]
        public int? PlazoAprobado { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Cuota Aprobada")]
        public decimal? CuotaAprobada { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Primer Pago")]
        public DateTime? FechaPrimerPago { get; set; }

        // ============================================================
        // AUDITORÍA
        // ============================================================

        [StringLength(450)]
        [Display(Name = "Solicitante")]
        public string? UsuarioSolicitanteId { get; set; }
        public ApplicationUser? UsuarioSolicitante { get; set; }

        [StringLength(450)]
        [Display(Name = "Procesado por")]
        public string? UsuarioRespuestaId { get; set; }
        public ApplicationUser? UsuarioRespuesta { get; set; }

        // ============================================================
        // CxC GENERADA (cuando se aprueba)
        // ============================================================

        [Display(Name = "Cuenta por Cobrar Generada")]
        public int? CuentaPorCobrarId { get; set; }
        public CuentaPorCobrar? CuentaPorCobrar { get; set; }

        // ============================================================
        // CHECKLIST DE DOCUMENTOS INCLUIDOS
        // Se almacena como JSON con la lista de ClienteDocumento.Id seleccionados
        // al momento de enviar el paquete. Permite reconstruir exactamente qué
        // se envió, aunque los documentos cambien después.
        // ============================================================

        [Display(Name = "Documentos Incluidos (JSON)")]
        public string? DocumentosIncluidosJson { get; set; }

        // ============================================================
        // PROPIEDADES CALCULADAS
        // ============================================================

        public bool EstaAbierta =>
            Estado == EstadoSolicitudFinanciamiento.Borrador ||
            Estado == EstadoSolicitudFinanciamiento.Enviada ||
            Estado == EstadoSolicitudFinanciamiento.EnRevision;

        public bool FueAprobada => Estado == EstadoSolicitudFinanciamiento.Aprobada;
        public bool FueRechazada => Estado == EstadoSolicitudFinanciamiento.Rechazada;
        public bool EstaCerrada => FueAprobada || FueRechazada || Estado == EstadoSolicitudFinanciamiento.Desistida;
    }
}
