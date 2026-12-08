using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Facturapro.Models.Entities.DGII
{
    /// <summary>
    /// Una corrida completa del smoke test DGII contra el ambiente activo.
    /// Header de la corrida + navega a N <see cref="SmokeTestEjecucionDetalle"/>
    /// (uno por cada caso del set oficial: E31, E32, E33, E34 + precondiciones).
    ///
    /// Tablero de certificación histórica (P0#2-E):
    /// cada Admin que ejecuta el smoke test persiste una fila acá para auditoría.
    /// NO se borra automáticamente (decisión consciente: histórico forense).
    /// </summary>
    public class SmokeTestEjecucion
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Fecha Inicio")]
        public DateTime FechaInicio { get; set; }

        [Display(Name = "Fecha Fin")]
        public DateTime? FechaFin { get; set; }

        /// <summary>
        /// "Test" | "Certificacion" | "Produccion".
        /// Snapshot del ambiente al momento de la corrida.
        /// </summary>
        [Required]
        [StringLength(20)]
        public string Ambiente { get; set; } = "Test";

        [Required]
        [Display(Name = "Casos Totales")]
        public int CasosTotales { get; set; }

        [Required]
        [Display(Name = "Casos Exitosos")]
        public int CasosExitosos { get; set; }

        [Required]
        [Display(Name = "Casos Fallidos")]
        public int CasosFallidos { get; set; }

        /// <summary>
        /// Duración total de la corrida en ticks (TimeSpan.Ticks).
        /// Evita problemas de precisión de double y se serializa
        /// limpiamente a JSON como entero.
        /// </summary>
        [Required]
        [Display(Name = "Duración (ticks)")]
        public long DuracionTicks { get; set; }

        /// <summary>
        /// Usuario Admin/Gerente que disparó la corrida (FK AspNetUsers).
        /// ON DELETE SET NULL para mantener histórico aunque el usuario se borre.
        /// </summary>
        [StringLength(450)]
        public string? UsuarioId { get; set; }

        [ForeignKey(nameof(UsuarioId))]
        public ApplicationUser? Usuario { get; set; }

        /// <summary>
        /// Notas libres (ej: "E33/E34 skipped", "Cert vigente 30 días", etc.).
        /// </summary>
        [StringLength(500)]
        public string? Notas { get; set; }

        [Required]
        [Display(Name = "Fecha Creación")]
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Casos de la corrida. Incluye precondiciones (TipoECF="00") y los
        /// 4 oficiales (E31, E32, E33, E34). Mapeo 1-N con cascade delete.
        /// </summary>
        public List<SmokeTestEjecucionDetalle> Detalles { get; set; } = new();

        // Propiedades calculadas para vistas (no persistidas).
        [NotMapped]
        public TimeSpan Duracion => TimeSpan.FromTicks(DuracionTicks);

        [NotMapped]
        public bool TodosExitosos => CasosTotales > 0 && CasosFallidos == 0;

        [NotMapped]
        public double TasaExito => CasosTotales == 0
            ? 0
            : Math.Round((double)CasosExitosos / CasosTotales * 100, 1);

        [NotMapped]
        public string AmbienteEtiqueta => Ambiente switch
        {
            "Produccion"    => "Producción (e-CF)",
            "Certificacion" => "Certificación (CerteCF)",
            _               => "Pruebas (TesteCF)"
        };
    }
}