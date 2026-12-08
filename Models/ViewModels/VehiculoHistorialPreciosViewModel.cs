namespace Facturapro.Models.ViewModels
{
    public class VehiculoHistorialPreciosViewModel
    {
        public int VehiculoId { get; set; }
        public string? VehiculoResumen { get; set; }
        public List<Entities.VehiculoPrecio> Historial { get; set; } = new();
    }
}
