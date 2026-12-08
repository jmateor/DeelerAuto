using System.ComponentModel.DataAnnotations;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel del Tablero de Certificación DGII (P0#2-E).
    /// Patrón: ComisionDashboardViewModel.
    /// Vista: Views/DGIIValidacion/Dashboard.cshtml
    /// </summary>
    public class SmokeTestDashboardViewModel
    {
        // === KPI tiles (4) ===

        [Display(Name = "Ejecuciones Totales")]
        public int EjecucionesTotales { get; set; }

        [Display(Name = "Casos Totales")]
        public int CasosTotales => DistribucionPorTipo.Sum(d => d.Total);

        [Display(Name = "Tasa de Éxito Global")]
        public double TasaExitoGlobal { get; set; }

        [Display(Name = "Última Ejecución")]
        public DateTime? UltimaEjecucionFecha { get; set; }

        [Display(Name = "Ambiente Activo")]
        public string AmbienteActivo { get; set; } = "Test";

        // === Listas para charts y tablas ===

        /// <summary>Últimas 20 corridas para tabla principal + chart de línea.</summary>
        public List<SmokeTestEjecucionResumen> UltimasEjecuciones { get; set; } = new();

        /// <summary>Distribución agregada por tipo de e-CF para chart de barras.</summary>
        public List<SmokeTestTipoResumen> DistribucionPorTipo { get; set; } = new();
    }

    /// <summary>Fila resumen para la tabla "Últimas ejecuciones".</summary>
    public class SmokeTestEjecucionResumen
    {
        public int Id { get; set; }
        public DateTime FechaInicio { get; set; }
        public string Ambiente { get; set; } = "";
        public int CasosTotales { get; set; }
        public int CasosExitosos { get; set; }
        public int CasosFallidos { get; set; }
        public long DuracionTicks { get; set; }
        public string? UsuarioId { get; set; }

        public TimeSpan Duracion => TimeSpan.FromTicks(DuracionTicks);
        public bool TodosExitosos => CasosFallidos == 0 && CasosTotales > 0;
        public double TasaExito => CasosTotales == 0
            ? 0
            : Math.Round((double)CasosExitosos / CasosTotales * 100, 1);
        public string AmbienteEtiqueta => Ambiente switch
        {
            "Produccion"    => "Producción",
            "Certificacion" => "Certificación",
            _               => "Pruebas"
        };
    }

    /// <summary>Agrupación por TipoECF para el chart de barras.</summary>
    public class SmokeTestTipoResumen
    {
        public string TipoECF { get; set; } = "";
        public int Total { get; set; }
        public int Exitosos { get; set; }
        public int Fallidos { get; set; }
        public long DuracionPromedioTicks { get; set; }

        public TimeSpan DuracionPromedio => TimeSpan.FromTicks(DuracionPromedioTicks);
        public string Etiqueta => TipoECF == "00" ? "Precondiciones" : $"E{TipoECF}";
        public double TasaExito => Total == 0
            ? 0
            : Math.Round((double)Exitosos / Total * 100, 1);
    }
}