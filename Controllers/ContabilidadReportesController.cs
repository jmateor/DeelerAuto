using Facturapro.Models.ViewModels;
using Facturapro.Services.Contabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Reportes contables: Balanza de Comprobación, Balance General y Flujo
    /// de Efectivo. Solo Admin/Gerente pueden consultarlos.
    /// </summary>
    [Authorize(Roles = "Admin,Gerente")]
    public class ContabilidadReportesController : Controller
    {
        private readonly IReportesContablesService _reportes;

        public ContabilidadReportesController(IReportesContablesService reportes)
        {
            _reportes = reportes;
        }

        // GET: ContabilidadReportes
        public IActionResult Index()
        {
            return View();
        }

        // GET: ContabilidadReportes/Balanza?anio=2026&mes=7
        public async Task<IActionResult> Balanza(int? anio, int? mes)
        {
            var hoy = DateTime.Now;
            var a = anio ?? hoy.Year;
            var m = mes ?? hoy.Month;
            var modelo = await _reportes.GenerarBalanzaAsync(a, m);
            return View(modelo);
        }

        // GET: ContabilidadReportes/BalanceGeneral?fecha=2026-07-31
        public async Task<IActionResult> BalanceGeneral(DateTime? fecha)
        {
            var f = fecha ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).AddDays(-1);
            var modelo = await _reportes.GenerarBalanceGeneralAsync(f);
            return View(modelo);
        }

        // GET: ContabilidadReportes/FlujoEfectivo?anio=2026&mes=7
        public async Task<IActionResult> FlujoEfectivo(int? anio, int? mes)
        {
            var hoy = DateTime.Now;
            var a = anio ?? hoy.Year;
            var m = mes ?? hoy.Month;
            var modelo = await _reportes.GenerarFlujoEfectivoAsync(a, m);
            return View(modelo);
        }
    }
}