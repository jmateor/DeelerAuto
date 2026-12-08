using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;

namespace Facturapro.Services.Vehiculos
{
    public interface IVehiculoCustodiaService
    {
        Task<CustodiaDashboardViewModel> ObtenerDashboardAsync(int? financieraId, int? almacenId, string? estado, string? busqueda);
        Task<VehiculoCustodiaRegistro?> ObtenerPorIdAsync(int id);
        Task<VehiculoCustodiaRegistro> RegistrarRecepcionCustodiaAsync(CustodiaRecepcionViewModel model, string userId);
        Task<bool> PasarAVentaAsync(int custodiaId, decimal precioVenta, decimal? precioCompra, string userId);
        Task<bool> RegistrarDevolucionAsync(int custodiaId, string? observaciones, string userId);
        Task<bool> ReubicarPatioAsync(int custodiaId, int almacenId, string? fila, string? posicion, string userId);
        Task<List<VehiculoCustodiaRegistro>> ObtenerReporteAsync(int? financieraId, DateTime? desde, DateTime? hasta, string? estado);
    }
}
