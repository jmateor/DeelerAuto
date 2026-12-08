using Facturapro.Data;
using Facturapro.Models.ViewModels;
using Facturapro.Services.DGII;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Validación offline de XML e-CF DGII (Sub-fase 2).
    /// Acceso Admin, Gerente.
    /// </summary>
    [Authorize(Roles = "Admin,Gerente")]
    public class DGIIValidacionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly FacturacionElectronicaService _facturacionService;
        private readonly IFacturacionElectronicaAPIService _apiService;
        private readonly DGIISmokeTestService _smokeTestService;
        private readonly UserManager<Facturapro.Models.ApplicationUser> _userManager;
        private readonly ILogger<DGIIValidacionController> _logger;

        public DGIIValidacionController(
            ApplicationDbContext context,
            FacturacionElectronicaService facturacionService,
            IFacturacionElectronicaAPIService apiService,
            DGIISmokeTestService smokeTestService,
            UserManager<Facturapro.Models.ApplicationUser> userManager,
            ILogger<DGIIValidacionController> logger)
        {
            _context = context;
            _facturacionService = facturacionService;
            _apiService = apiService;
            _smokeTestService = smokeTestService;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: /DGIIValidacion/Validar?facturaId=123
        public async Task<IActionResult> Validar(int facturaId)
        {
            var validator = new DGIIXmlOfflineValidator(_context, _facturacionService);
            var vm = await validator.ValidarAsync(facturaId);
            return View(vm);
        }

        // GET: /DGIIValidacion/DescargarXml?facturaId=123
        [HttpGet]
        public async Task<IActionResult> DescargarXml(int facturaId)
        {
            var validator = new DGIIXmlOfflineValidator(_context, _facturacionService);
            var vm = await validator.ValidarAsync(facturaId);

            var bytes = System.Text.Encoding.UTF8.GetBytes(vm.XmlGenerado);
            var filename = $"ECF_{vm.TipoECF}_{vm.eNCF}.xml";
            return File(bytes, "application/xml", filename);
        }

        // GET: /DGIIValidacion?facturaId=123 — selector de facturas
        public async Task<IActionResult> Index(int? facturaId)
        {
            ViewBag.FacturasRecientes = await _context.Facturas
                .Where(f => f.eNCF != null)
                .OrderByDescending(f => f.FechaEmision)
                .Take(20)
                .Select(f => new { f.Id, f.eNCF, f.TipoECF, f.TipoECFTexto, f.Total, f.EstadoDGII, f.FechaEmision })
                .ToListAsync();

            if (facturaId.HasValue)
                return RedirectToAction(nameof(Validar), new { facturaId = facturaId.Value });

            return View();
        }

        // ====================================================================
        // SMOKE TEST E2E contra TesteCF
        // ====================================================================

        // GET: /DGIIValidacion/SmokeTest
        public IActionResult SmokeTest()
        {
            return View();
        }

        // GET: /DGIIValidacion/Dashboard
        // P0#2-E — Tablero consolidado de resultados de certificación.
        public async Task<IActionResult> Dashboard()
        {
            var vm = new SmokeTestDashboardViewModel();

            // Ambiente activo (snapshot desde ConfiguracionEmpresa)
            var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            vm.AmbienteActivo = config?.AmbienteDGII ?? "Test";

            // KPI: ejecuciones totales
            vm.EjecucionesTotales = await _context.SmokeTestEjecucions.CountAsync();

            // KPI: tasa de éxito global sobre TODOS los casos (incluye precondiciones)
            var totalCasos = await _context.SmokeTestEjecucionDetalles.CountAsync();
            var exitososCasos = await _context.SmokeTestEjecucionDetalles.CountAsync(d => d.Exitoso);
            vm.TasaExitoGlobal = totalCasos == 0 ? 0 :
                Math.Round((double)exitososCasos / totalCasos * 100, 1);

            // KPI: última ejecución
            vm.UltimaEjecucionFecha = await _context.SmokeTestEjecucions
                .OrderByDescending(e => e.FechaInicio)
                .Select(e => (DateTime?)e.FechaInicio)
                .FirstOrDefaultAsync();

            // Lista: últimas 20 ejecuciones
            vm.UltimasEjecuciones = await _context.SmokeTestEjecucions
                .OrderByDescending(e => e.FechaInicio)
                .Take(20)
                .Select(e => new SmokeTestEjecucionResumen
                {
                    Id = e.Id,
                    FechaInicio = e.FechaInicio,
                    Ambiente = e.Ambiente,
                    CasosTotales = e.CasosTotales,
                    CasosExitosos = e.CasosExitosos,
                    CasosFallidos = e.CasosFallidos,
                    DuracionTicks = e.DuracionTicks,
                    UsuarioId = e.UsuarioId
                })
                .ToListAsync();

            // Lista: distribución por tipo de e-CF (excluye precondiciones TipoECF="00")
            var agrupado = await _context.SmokeTestEjecucionDetalles
                .Where(d => d.TipoECF != "00")
                .GroupBy(d => d.TipoECF)
                .Select(g => new
                {
                    TipoECF = g.Key,
                    Total = g.Count(),
                    Exitosos = g.Sum(x => x.Exitoso ? 1 : 0),
                    DuracionPromedioTicks = (long)g.Average(x => (double)x.DuracionTicks)
                })
                .ToListAsync();

            vm.DistribucionPorTipo = agrupado
                .Select(a => new SmokeTestTipoResumen
                {
                    TipoECF = a.TipoECF,
                    Total = a.Total,
                    Exitosos = a.Exitosos,
                    Fallidos = a.Total - a.Exitosos,
                    DuracionPromedioTicks = a.DuracionPromedioTicks
                })
                .OrderBy(t => t.TipoECF)
                .ToList();

            return View(vm);
        }

        // GET: /DGIIValidacion/ExportarCsv
        // P0#2-E — Descarga el histórico de ejecuciones para auditoría externa.
        // UTF-8 con BOM (ADR-005) para que Excel muestre tildes/ñ correctas.
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExportarCsv()
        {
            var ejecuciones = await _context.SmokeTestEjecucions
                .OrderByDescending(e => e.FechaInicio)
                .Take(500)
                .ToListAsync();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Fecha,Ambiente,CasosTotales,CasosExitosos,CasosFallidos,TasaExito,DuracionSeg,Notas");
            foreach (var e in ejecuciones)
            {
                var tasa = e.CasosTotales == 0 ? 0 : Math.Round((double)e.CasosExitosos / e.CasosTotales * 100, 2);
                var durSeg = Math.Round(e.Duracion.TotalSeconds, 2);
                sb.AppendLine($"{e.FechaInicio:yyyy-MM-dd HH:mm:ss},{e.Ambiente},{e.CasosTotales},{e.CasosExitosos},{e.CasosFallidos},{tasa},{durSeg},\"{(e.Notas ?? "").Replace("\"", "\"\"")}\"");
            }

            var utf8WithBom = new System.Text.UTF8Encoding(true);
            var bytes = utf8WithBom.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"smoketest-certificaciones-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        }

        // POST: /DGIIValidacion/RunSmokeTest
        // Ejecuta los 4 casos del set oficial DGII (E31, E32, E33, E34).
        // Solo Admin.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RunSmokeTest()
        {
            try
            {
                var usuarioId = _userManager.GetUserId(User) ?? "";
                var reporte = await _smokeTestService.EjecutarAsync(usuarioId);
                // P0#2-E: persistir para el tablero de certificación.
                // Si falla, el reporte igual se muestra al usuario (no rompe UX).
                var ejecucionId = await _smokeTestService.PersistirReporteAsync(reporte, usuarioId);
                return Json(new { ok = true, reporte, ejecucionId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ejecutando smoke test DGII");
                return Json(new { ok = false, error = ex.Message });
            }
        }

        // GET: /DGIIValidacion/SmokeTestHistory
        // Lista facturas creadas durante smoke tests (identificables por "[SMOKE-TEST]" en la línea)
        [HttpGet]
        public async Task<IActionResult> SmokeTestHistory()
        {
            var smokeFacturas = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .Where(f => f.Lineas != null && f.Lineas.Any(l => l.Descripcion.Contains("[SMOKE-TEST]")))
                .OrderByDescending(f => f.FechaEmision)
                .Take(50)
                .Select(f => new
                {
                    f.Id,
                    f.eNCF,
                    f.TipoECF,
                    f.TipoECFTexto,
                    f.Total,
                    f.EstadoDGII,
                    f.MensajeDGII,
                    f.FechaEmision,
                    ClienteNombre = f.Cliente!.Nombre
                })
                .ToListAsync();

            return Json(new { ok = true, count = smokeFacturas.Count, facturas = smokeFacturas });
        }
    }
}
