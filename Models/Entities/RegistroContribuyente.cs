using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Cache local de contribuyentes consultados en la DGII. Permite evitar
    /// llamadas repetidas al directorio DGII dentro de la ventana de validez
    /// del cache (TTL 30 días por defecto, refrescable vía background service).
    /// </summary>
    public class RegistroContribuyente
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string RNC { get; set; } = string.Empty;

        [StringLength(300)]
        public string? RazonSocial { get; set; }

        [StringLength(300)]
        public string? ActividadEconomica { get; set; }

        [StringLength(20)]
        public string? FechaInicioOperaciones { get; set; }

        [StringLength(20)]
        public string? Estado { get; set; }

        [StringLength(50)]
        public string? RegimenPago { get; set; }

        /// <summary>
        /// Última vez que se consultó este RNC en la DGII (o localmente).
        /// </summary>
        public DateTime? FechaConsulta { get; set; }

        /// <summary>
        /// Fecha a partir de la cual el cache se considera expirado y se
        /// refrescará en la próxima consulta. Default: FechaConsulta + 30 días.
        /// </summary>
        public DateTime? FechaExpiracionCache { get; set; }

        /// <summary>
        /// Cantidad de veces que se ha consultado este RNC (para que el job
        /// nocturno priorice los más consultados al refrescar).
        /// </summary>
        public int ContadorConsultas { get; set; }
    }
}
