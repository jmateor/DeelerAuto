namespace Facturapro.Models.ViewModels
{
    public class VehiculoTimelineViewModel
    {
        public int VehiculoId { get; set; }
        public string? VehiculoResumen { get; set; }
        public List<Entities.VehiculoEvento> Eventos { get; set; } = new();
    }
}
