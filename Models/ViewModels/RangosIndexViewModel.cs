using Facturapro.Models.Entities;
using Facturapro.Services.DGII;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para la vista principal de Rangos de Numeración.
    /// Combina las estadísticas agregadas con la lista detallada de rangos.
    /// </summary>
    public class RangosIndexViewModel
    {
        /// <summary>
        /// Estadísticas agregadas (totales, alertas, distribución por tipo)
        /// </summary>
        public EstadisticasRangos Estadisticas { get; set; } = new();

        /// <summary>
        /// Lista detallada de rangos. Cada item ya tiene PorcentajeUsado calculado
        /// desde la entidad RangoNumeracion.
        /// </summary>
        public List<RangoNumeracion> Rangos { get; set; } = new();
    }
}
