using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.Entities
{
    /// <summary>
    /// Período contable mensual. Estado Abierto permite crear/modificar
    /// asientos en esa fecha; Estado Cerrado los rechaza con excepción.
    /// Migración backwards-compatible: el seed crea un registro por cada
    /// mes/año desde la fecha de inicio del sistema hasta hoy, todos en
    /// estado <c>Abierto</c>.
    /// </summary>
    public class PeriodoContable
    {
        public int Id { get; set; }

        [Range(2000, 2100)]
        public int Anio { get; set; }

        [Range(1, 12)]
        public int Mes { get; set; }

        public EstadoPeriodoContable Estado { get; set; } = EstadoPeriodoContable.Abierto;

        public DateTime? FechaCierre { get; set; }

        [StringLength(450)]
        public string? UsuarioCierreId { get; set; }

        [StringLength(500)]
        public string? MotivoCierre { get; set; }

        public DateTime FechaApertura { get; set; } = DateTime.Now;

        /// <summary>Primer día del mes a las 00:00 (RD local).</summary>
        public DateTime FechaInicio => new DateTime(Anio, Mes, 1);

        /// <summary>Último día del mes a las 23:59:59.</summary>
        public DateTime FechaFin => FechaInicio.AddMonths(1).AddSeconds(-1);

        [StringLength(20)]
        public string Periodo => $"{Anio:0000}-{Mes:00}";
    }

    public enum EstadoPeriodoContable
    {
        Abierto = 1,
        Cerrado = 2,
        Reabierto = 3 // estado excepcional post-apertura administrativa
    }
}