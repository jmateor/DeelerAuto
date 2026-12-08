using Facturapro.Data;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin,Gerente")]
    public class VehiculosReportesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoReporteDocumentalService _reporteService;

        public VehiculosReportesController(
            ApplicationDbContext context,
            IVehiculoReporteDocumentalService reporteService)
        {
            _context = context;
            _reporteService = reporteService;
        }

        // GET: /VehiculosReportes/Index
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Inventario));
        }

        // GET: /VehiculosReportes/Inventario
        public async Task<IActionResult> Inventario()
        {
            // Redirige al reporte de inventario existente (si existe) o al documental
            return RedirectToAction(nameof(Documental));
        }

        // GET: /VehiculosReportes/Documental
        public async Task<IActionResult> Documental(
            DateTime? desde, DateTime? hasta, string? tipoDocumento, int? vehiculoId, int? sucursalId)
        {
            // Valores por defecto: último mes
            if (!desde.HasValue)
                desde = DateTime.Now.AddMonths(-1);
            if (!hasta.HasValue)
                hasta = DateTime.Now;

            var modelo = await _reporteService.ObtenerReporteAsync(desde, hasta, tipoDocumento, vehiculoId, sucursalId);
            return View(modelo);
        }

        // GET: /VehiculosReportes/ExportarDocumentalCsv
        public async Task<IActionResult> ExportarDocumentalCsv(
            DateTime? desde, DateTime? hasta, string? tipoDocumento, int? vehiculoId, int? sucursalId)
        {
            var bytes = await _reporteService.ExportarCsvAsync(desde, hasta, tipoDocumento, vehiculoId, sucursalId);
            var fileName = $"Reporte_Documental_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            return File(bytes, "text/csv", fileName);
        }

        // GET: /VehiculosReportes/Custodia
        public async Task<IActionResult> Custodia(
            [FromServices] IVehiculoCustodiaService custodiaService,
            int? financieraId, DateTime? desde, DateTime? hasta, string? estado)
        {
            var registros = await custodiaService.ObtenerReporteAsync(financieraId, desde, hasta, estado);
            ViewBag.Financieras = await _context.Financieras.Where(f => f.Activo).OrderBy(f => f.Nombre).ToListAsync();
            ViewBag.FinancieraId = financieraId;
            ViewBag.Desde = desde;
            ViewBag.Hasta = hasta;
            ViewBag.Estado = estado;
            return View(registros);
        }
    }
}
