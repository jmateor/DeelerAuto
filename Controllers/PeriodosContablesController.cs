using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Contabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Wizard de cierre mensual. Solo Admin/Gerente pueden cerrar o reabrir
    /// un período. Una vez cerrado, el sistema rechaza nuevos asientos en esa
    /// fecha (ver <see cref="PeriodoContableService.ValidarAsientoEnPeriodoAbiertoAsync"/>).
    /// </summary>
    [Authorize(Roles = "Admin,Gerente")]
    public class PeriodosContablesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPeriodoContableService _periodoService;
        private readonly UserManager<ApplicationUser> _userManager;

        public PeriodosContablesController(
            ApplicationDbContext context,
            IPeriodoContableService periodoService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _periodoService = periodoService;
            _userManager = userManager;
        }

        // GET: PeriodosContables
        public async Task<IActionResult> Index(int? anio)
        {
            var periodos = await _periodoService.ListarAsync(anio);

            // Agrupar por año para Bento Grid
            var agrupados = periodos
                .GroupBy(p => p.Anio)
                .OrderByDescending(g => g.Key)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.Mes).ToList());

            var stats = new PeriodoStatsViewModel
            {
                TotalAbiertos = periodos.Count(p => p.Estado == EstadoPeriodoContable.Abierto),
                TotalCerrados = periodos.Count(p => p.Estado == EstadoPeriodoContable.Cerrado),
                TotalReabiertos = periodos.Count(p => p.Estado == EstadoPeriodoContable.Reabierto),
                AnioFiltro = anio,
                PeriodosPorAnio = agrupados
            };

            return View(stats);
        }

        // GET: PeriodosContables/Cerrar/{anio}/{mes}
        public async Task<IActionResult> Cerrar(int anio, int mes)
        {
            var periodo = await _periodoService.ObtenerAsync(anio, mes);
            if (periodo == null) return NotFound();
            if (periodo.Estado == EstadoPeriodoContable.Cerrado)
            {
                TempData["ErrorMessage"] = "El período ya está cerrado.";
                return RedirectToAction(nameof(Index));
            }

            // Construir checklist pre-cierre
            var checklist = await GenerarChecklistAsync(anio, mes);
            var modelo = new CerrarPeriodoViewModel
            {
                Anio = anio,
                Mes = mes,
                Periodo = periodo.Periodo,
                Checklist = checklist,
                PuedeCerrar = checklist.All(c => c.Cumple)
            };

            return View(modelo);
        }

        // POST: PeriodosContables/Cerrar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cerrar(CerrarPeriodoViewModel modelo)
        {
            var userId = _userManager.GetUserId(User) ?? "sistema";
            var resultado = await _periodoService.CerrarAsync(modelo.Anio, modelo.Mes, userId, modelo.Motivo);

            if (resultado.Exito)
                TempData["SuccessMessage"] = resultado.Mensaje;
            else
                TempData["ErrorMessage"] = resultado.Mensaje;

            return RedirectToAction(nameof(Index));
        }

        // POST: PeriodosContables/Reabrir/{anio}/{mes}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reabrir(int anio, int mes, string motivo)
        {
            var userId = _userManager.GetUserId(User) ?? "sistema";
            var resultado = await _periodoService.ReabrirAsync(anio, mes, userId, motivo);

            if (resultado.Exito)
                TempData["SuccessMessage"] = resultado.Mensaje;
            else
                TempData["ErrorMessage"] = resultado.Mensaje;

            return RedirectToAction(nameof(Index));
        }

        // POST: PeriodosContables/Asegurar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Asegurar()
        {
            var creados = await _periodoService.AsegurarPeriodosExistentesAsync();
            TempData["SuccessMessage"] = $"Períodos asegurados. {creados} meses nuevos creados.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<List<ChecklistItemViewModel>> GenerarChecklistAsync(int anio, int mes)
        {
            var fechaInicio = new DateTime(anio, mes, 1);
            var fechaFin = fechaInicio.AddMonths(1).AddSeconds(-1);
            var checklist = new List<ChecklistItemViewModel>();

            // 1. Balanza cuadra (débitos = créditos en el mes)
            var debitos = await _context.AsientosContablesLineas
                .Where(l => l.AsientoContable!.Fecha >= fechaInicio && l.AsientoContable.Fecha <= fechaFin)
                .SumAsync(l => (decimal?)l.Debito) ?? 0m;
            var creditos = await _context.AsientosContablesLineas
                .Where(l => l.AsientoContable!.Fecha >= fechaInicio && l.AsientoContable.Fecha <= fechaFin)
                .SumAsync(l => (decimal?)l.Credito) ?? 0m;
            checklist.Add(new ChecklistItemViewModel
            {
                Descripcion = "La balanza del mes cuadra (Débitos = Créditos)",
                Cumple = Math.Abs(debitos - creditos) < 0.01m,
                Detalle = $"Débitos: RD${debitos:N2} · Créditos: RD${creditos:N2}",
                Icono = "ri-scales-2-line"
            });

            // 2. Facturas del mes firmadas
            var facturasMes = await _context.Facturas
                .Where(f => f.FechaEmision >= fechaInicio && f.FechaEmision <= fechaFin && f.TipoECF != "34")
                .ToListAsync();
            var pendientes = facturasMes.Count(f => f.EstadoDGII != "Aceptado");
            checklist.Add(new ChecklistItemViewModel
            {
                Descripcion = "Todas las e-CF del mes fueron aprobadas por DGII",
                Cumple = pendientes == 0 && facturasMes.Count > 0,
                Detalle = facturasMes.Count == 0
                    ? "No hay facturas en este mes"
                    : $"{facturasMes.Count - pendientes}/{facturasMes.Count} aprobadas · {pendientes} pendientes",
                Icono = "ri-government-line"
            });

            // 3. CxC cuadradas (no debería haber CxC con facturas pagadas parcialmente sin aplicación)
            // Simplificado: solo contamos cuántas CxC hay
            var cxcActivas = await _context.CuentasPorCobrar
                .Where(c => c.FechaEmision >= fechaInicio && c.FechaEmision <= fechaFin)
                .CountAsync();
            checklist.Add(new ChecklistItemViewModel
            {
                Descripcion = "Cuentas por Cobrar del mes registradas",
                Cumple = cxcActivas >= 0, // Siempre se cumple, es informativo
                Detalle = $"{cxcActivas} CxC generadas en el mes",
                Icono = "ri-money-receive-line"
            });

            // 4. CxP cuadradas
            var cxpActivas = await _context.CuentasPorPagar
                .Where(c => c.FechaEmision >= fechaInicio && c.FechaEmision <= fechaFin)
                .CountAsync();
            checklist.Add(new ChecklistItemViewModel
            {
                Descripcion = "Cuentas por Pagar del mes registradas",
                Cumple = cxpActivas >= 0,
                Detalle = $"{cxpActivas} CxP generadas en el mes",
                Icono = "ri-money-transfer-line"
            });

            // 5. Depreciación registrada (si hay activos fijos)
            var activosFijos = await _context.ActivosFijos.CountAsync(a => a.Activo);
            var depreciacionesMes = await _context.DepreciacionesMensuales
                .CountAsync(d => d.Anio == anio && d.Mes == mes);
            if (activosFijos > 0)
            {
                checklist.Add(new ChecklistItemViewModel
                {
                    Descripcion = "Depreciación del mes registrada",
                    Cumple = depreciacionesMes >= activosFijos,
                    Detalle = $"{depreciacionesMes} depreciaciones · {activosFijos} activos fijos",
                    Icono = "ri-tools-line"
                });
            }

            return checklist;
        }
    }

    // ViewModels movidos a Facturapro.Models.ViewModels.PeriodoContableViewModels
}