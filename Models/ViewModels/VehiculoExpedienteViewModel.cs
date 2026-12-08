using System.ComponentModel.DataAnnotations;
using Facturapro.Models.Entities;

namespace Facturapro.Models.ViewModels
{
    /// <summary>
    /// ViewModel para el expediente digital de un vehículo (tabs: Resumen, Fotos, Documentos, Timeline).
    /// </summary>
    public class VehiculoExpedienteViewModel
    {
        public Vehiculo? Vehiculo { get; set; }
        public int VehiculoId => Vehiculo?.Id ?? 0;
        public string VIN => Vehiculo?.VIN ?? string.Empty;
        public string Placa => Vehiculo?.Placa ?? string.Empty;
        public string Marca => Vehiculo?.Marca?.Nombre ?? string.Empty;
        public string Modelo => Vehiculo?.Modelo?.Nombre ?? string.Empty;
        public int Anio => Vehiculo?.Anio ?? 0;
        public string Color => Vehiculo?.Color?.Nombre ?? string.Empty;
        public string Estado => Vehiculo?.Estado ?? string.Empty;
        public int Kilometraje => Vehiculo?.Kilometraje ?? 0;
        public string NumeroMotor => Vehiculo?.NumeroMotor ?? string.Empty;
        public string NumeroChasis => Vehiculo?.NumeroChasis ?? string.Empty;
        public string Cilindrada => Vehiculo?.Cilindrada ?? string.Empty;
        public string Transmision => Vehiculo?.Transmision ?? string.Empty;
        public string Combustible => Vehiculo?.Combustible ?? string.Empty;
        public string Traccion => Vehiculo?.Traccion ?? string.Empty;
        public int DiasEnInventario => Vehiculo?.DiasEnInventario ?? 0;
        public decimal? PrecioCompra => Vehiculo?.PrecioCompra;
        public decimal? PrecioLista => Vehiculo?.PrecioLista;
        public decimal? PrecioVentaPublico => Vehiculo?.PrecioVentaPublico;
        public decimal? MargenPorcentaje => Vehiculo?.MargenPorcentaje;
        public decimal TotalGastosCapitalizables => Vehiculo?.TotalGastosCapitalizables ?? 0m;
        public decimal TotalGastosNoCapitalizables => Vehiculo?.TotalGastosNoCapitalizables ?? 0m;
        public decimal TotalGastos => Vehiculo?.TotalGastos ?? 0m;
        public decimal CostoTotalReal => Vehiculo?.CostoTotalReal ?? (Vehiculo?.PrecioCompra ?? 0m);
        public decimal? MargenNetoReal => Vehiculo?.MargenNetoReal;
        public decimal? MargenNetoPorcentaje => Vehiculo?.MargenNetoPorcentaje;

        public List<VehiculoFoto> Fotos { get; set; } = new();
        public List<VehiculoDocumento> Documentos { get; set; } = new();
        public List<VehiculoEvento> Eventos { get; set; } = new();
        public List<VehiculoPrecio> HistorialPrecios { get; set; } = new();
        public List<VehiculoGasto> Gastos { get; set; } = new();
        public VehiculoConsignacion? Consignacion { get; set; }
        public VehiculoTradeIn? TradeIn { get; set; }
        public List<Proveedor> ProveedoresDisponibles { get; set; } = new();

        public string TabActivo { get; set; } = "resumen";
    }
}
