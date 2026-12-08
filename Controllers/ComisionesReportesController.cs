using Facturapro.Services.Comisiones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Reportes de comisiones (vista imprimible y exportación CSV).
    /// </summary>
    [Authorize(Roles = "Admin,Gerente")]
    public class ComisionesReportesController : Controller
    {
        private readonly IComisionService _comisionService;
        private readonly IComisionReporteService _reporteService;

        public ComisionesReportesController(IComisionService comisionService, IComisionReporteService reporteService)
        {
            _comisionService = comisionService;
            _reporteService = reporteService;
        }

        public async Task<IActionResult> PorVendedor(DateTime? desde, DateTime? hasta)
        {
            var d = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var h = hasta ?? DateTime.Today;
            var vm = await _comisionService.GenerarReportePorVendedorAsync(d, h);
            return View(vm);
        }

        public async Task<IActionResult> ExportarCsv(DateTime? desde, DateTime? hasta, string? vendedorUsuarioId)
        {
            var d = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var h = hasta ?? DateTime.Today;
            var bytes = await _reporteService.ExportarCsvAsync(d, h, vendedorUsuarioId);
            var filename = $"Comisiones_{d:yyyyMMdd}_{h:yyyyMMdd}.csv";
            return File(bytes, "text/csv; charset=utf-8", filename);
        }
    }
}
