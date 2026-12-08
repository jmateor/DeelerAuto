using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    public class PeriodoStatsViewModel
    {
        public int TotalAbiertos { get; set; }
        public int TotalCerrados { get; set; }
        public int TotalReabiertos { get; set; }
        public int? AnioFiltro { get; set; }
        public Dictionary<int, List<PeriodoContable>> PeriodosPorAnio { get; set; } = new();
    }

    public class CerrarPeriodoViewModel
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string Periodo { get; set; } = "";
        public List<ChecklistItemViewModel> Checklist { get; set; } = new();
        public bool PuedeCerrar { get; set; }
        public string? Motivo { get; set; }
    }

    public class ChecklistItemViewModel
    {
        public string Descripcion { get; set; } = "";
        public bool Cumple { get; set; }
        public string Detalle { get; set; } = "";
        public string Icono { get; set; } = "ri-checkbox-circle-line";
    }
}