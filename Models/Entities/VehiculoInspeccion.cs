using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities
{
    public static class TiposInspeccionVehiculo
    {
        public const string RecepcionCompra = "RecepcionCompra";
        public const string IngresoTradeIn = "IngresoTradeIn";
        public const string EntregaCliente = "EntregaCliente";
        public const string SalidaTaller = "SalidaTaller";
        public const string AuditoriaPatio = "AuditoriaPatio";

        public static readonly Dictionary<string, (string Nombre, string Icono, string Color)> Catalogo = new()
        {
            { RecepcionCompra, ("Recepción por Compra / Importación", "ri-truck-line", "primary") },
            { IngresoTradeIn, ("Recepción por Trade-In (Auto Usado)", "ri-swap-box-line", "warning") },
            { EntregaCliente, ("Acta de Entrega Final al Cliente", "ri-key-line", "success") },
            { SalidaTaller, ("Salida de Taller / Reacondicionamiento", "ri-tools-line", "info") },
            { AuditoriaPatio, ("Auditoría Periódica de Patio", "ri-clipboard-line", "secondary") }
        };
    }

    public static class ResultadosInspeccionVehiculo
    {
        public const string Aprobado = "Aprobado";
        public const string AprobadoConDetalles = "AprobadoConDetalles";
        public const string Rechazado = "Rechazado";

        public static readonly Dictionary<string, (string Nombre, string BadgeClass)> Catalogo = new()
        {
            { Aprobado, ("Excelente / 100% Aprobado", "bg-success-subtle text-success") },
            { AprobadoConDetalles, ("Aprobado con Detalles Menores", "bg-warning-subtle text-warning-emphasis") },
            { Rechazado, ("Rechazado / Requiere Reparación Mayor", "bg-danger-subtle text-danger") }
        };
    }

    /// <summary>
    /// Item de daño marcado sobre el diagrama SVG del vehículo.
    /// </summary>
    public class DanoDiagramaItem
    {
        public string Vista { get; set; } = "Frente"; // Frente, Posterior, LateralIzquierdo, LateralDerecho, Techo
        public double X { get; set; }
        public double Y { get; set; }
        public string TipoDano { get; set; } = "Rayon"; // Rayon, Abolladura, Golpe, Roto, PinturaDanada, Desgaste
        public string Severidad { get; set; } = "Leve"; // Leve, Moderado, Grave
        public string? Descripcion { get; set; }
    }

    /// <summary>
    /// Inspección digital pericial y física realizada a un vehículo en patio.
    /// </summary>
    public class VehiculoInspeccion
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Vehículo")]
        public int VehiculoId { get; set; }
        public Vehiculo? Vehiculo { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Tipo de Inspección")]
        public string TipoInspeccion { get; set; } = TiposInspeccionVehiculo.RecepcionCompra;

        [Required]
        [Display(Name = "Fecha y Hora")]
        public DateTime FechaInspeccion { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Kilometraje Actual")]
        public int Kilometraje { get; set; }

        [StringLength(20)]
        [Display(Name = "Nivel de Combustible")]
        public string NivelCombustible { get; set; } = "1/2"; // 1/4, 1/2, 3/4, Full

        [StringLength(30)]
        [Display(Name = "Estado de Batería")]
        public string BateriaEstado { get; set; } = "Buena"; // Buena, Regular, RequiereReemplazo

        [StringLength(30)]
        [Display(Name = "Estado de Neumáticos")]
        public string NeumaticosEstado { get; set; } = "Bueno"; // Excelente, Bueno, Desgastado, RequiereCambio

        // Equipamiento y Accesorios
        [Display(Name = "¿Tiene Gato y Llave de Ruedas?")]
        public bool TieneGatoYHerramientas { get; set; } = true;

        [Display(Name = "¿Tiene Neumático de Repuesto?")]
        public bool TieneGomaRepuesto { get; set; } = true;

        [Display(Name = "¿Tiene Botiquín y Triángulo?")]
        public bool TieneBotiquinYTriangulo { get; set; } = true;

        [Display(Name = "¿Tiene Manuales y 2 Juegos de Llaves?")]
        public bool TieneManualesYDosLlaves { get; set; } = true;

        [Display(Name = "¿Tiene Alfombras Originales?")]
        public bool TieneAlfombrasOriginales { get; set; } = true;

        [Display(Name = "¿Tiene Tuerca de Seguridad?")]
        public bool TieneTuercaSeguridad { get; set; } = false;

        [Range(1, 100)]
        [Display(Name = "Puntuación de Calidad (1-100 Puntos)")]
        public int PuntuacionGeneral { get; set; } = 90;

        [Required]
        [StringLength(30)]
        [Display(Name = "Resultado General")]
        public string ResultadoAprobacion { get; set; } = ResultadosInspeccionVehiculo.Aprobado;

        /// <summary>
        /// JSON array serializado de los pines de daños sobre el diagrama SVG del vehículo.
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        [Display(Name = "Diagrama de Daños (JSON)")]
        public string? DiagramaDanosJson { get; set; }

        /// <summary>
        /// JSON serializado con los 50 puntos técnicos del checklist.
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        [Display(Name = "Checklist Técnico (JSON)")]
        public string? ChecklistJson { get; set; }

        [StringLength(500)]
        [Display(Name = "Firma Digital Inspector (DataURL)")]
        public string? FirmaInspectorUrl { get; set; }

        [StringLength(500)]
        [Display(Name = "Firma Digital Cliente / Conductor (DataURL)")]
        public string? FirmaClienteUrl { get; set; }

        [StringLength(1000)]
        [Display(Name = "Observaciones y Dictamen del Peritaje")]
        public string? ObservacionesGenerales { get; set; }

        [StringLength(450)]
        [Display(Name = "Inspector Responsable")]
        public string? InspectorUsuarioId { get; set; }
        public ApplicationUser? InspectorUsuario { get; set; }

        [Display(Name = "Fecha de Registro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}
