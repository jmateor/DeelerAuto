using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Services.DGII;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class RangosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RangoNumeracionService _rangoService;
        private readonly ILogger<RangosController> _logger;

        public RangosController(
            ApplicationDbContext context,
            RangoNumeracionService rangoService,
            ILogger<RangosController> logger)
        {
            _context = context;
            _rangoService = rangoService;
            _logger = logger;
        }

        // GET: Rangos
        public async Task<IActionResult> Index()
        {
            var estadisticas = await _rangoService.ObtenerEstadisticasAsync();

            // Obtener lista detallada de rangos con porcentaje calculado en la entidad
            var rangos = await _context.RangoNumeraciones
                .OrderBy(r => r.TipoECF)
                .ThenBy(r => r.FechaVencimiento)
                .ToListAsync();

            var viewModel = new Facturapro.Models.ViewModels.RangosIndexViewModel
            {
                Estadisticas = estadisticas,
                Rangos = rangos
            };

            return View(viewModel);
        }

        // GET: Rangos/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Rangos/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RangoNumeracion rango)
        {
            if (ModelState.IsValid)
            {
                var resultado = await _rangoService.CrearRangoAsync(
                    rango.TipoECF,
                    rango.RangoDesde,
                    rango.RangoHasta,
                    rango.FechaVencimiento,
                    rango.Observaciones
                );

                if (resultado.Exito)
                {
                    TempData["SuccessMessage"] = resultado.Mensaje;
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    ModelState.AddModelError("", resultado.Mensaje);
                }
            }

            return View(rango);
        }

        // GET: Rangos/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var rango = await _context.RangoNumeraciones
                .FirstOrDefaultAsync(r => r.Id == id);

            if (rango == null) return NotFound();

            return View(rango);
        }

        // GET: Rangos/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var rango = await _context.RangoNumeraciones.FindAsync(id);
            if (rango == null) return NotFound();

            return View(rango);
        }

        // POST: Rangos/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,TipoECF,RangoDesde,RangoHasta,NumeroActual,FechaVencimiento,Observaciones,Activo")] RangoNumeracion rango)
        {
            if (id != rango.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var rangoExistente = await _context.RangoNumeraciones.FindAsync(id);
                    if (rangoExistente == null) return NotFound();

                    rangoExistente.TipoECF = rango.TipoECF;
                    rangoExistente.RangoDesde = rango.RangoDesde;
                    rangoExistente.RangoHasta = rango.RangoHasta;
                    rangoExistente.FechaVencimiento = rango.FechaVencimiento;
                    rangoExistente.Observaciones = rango.Observaciones;
                    rangoExistente.Activo = rango.Activo;

                    _context.Update(rangoExistente);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Rango actualizado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.RangoNumeraciones.Any(r => r.Id == rango.Id))
                        return NotFound();
                    throw;
                }
            }

            return View(rango);
        }

        // GET: Rangos/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var rango = await _context.RangoNumeraciones
                .FirstOrDefaultAsync(r => r.Id == id);

            if (rango == null) return NotFound();

            return View(rango);
        }

        // POST: Rangos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var rango = await _context.RangoNumeraciones.FindAsync(id);
            if (rango == null) return NotFound();

            _context.RangoNumeraciones.Remove(rango);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Rango eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Rangos/VerificarDisponibilidad/tipoECF
        public async Task<JsonResult> VerificarDisponibilidad(string tipoECF)
        {
            var disponible = await _rangoService.ExisteRangoDisponibleAsync(tipoECF);
            return Json(new { disponible });
        }

        // GET: Rangos/Solicitar
        public async Task<IActionResult> Solicitar()
        {
            var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var viewModel = new Facturapro.Models.ViewModels.SolicitudRangoViewModel
            {
                RNCEmisor = config?.RNCEmisor ?? "No configurado",
                RazonSocial = config?.RazonSocialEmisor ?? "No configurado",
                CorreoEmisor = config?.CorreoEmisor ?? "No configurado",
                TiposDisponibles = new List<Facturapro.Models.ViewModels.TipoComprobanteInfo>
                {
                    new() { Codigo = "31", NombreCorto = "Crédito Fiscal", Descripcion = "Para ventas a empresas con RNC" },
                    new() { Codigo = "32", NombreCorto = "Consumo", Descripcion = "Para ventas a consumidores finales" },
                    new() { Codigo = "33", NombreCorto = "Nota de Débito", Descripcion = "Ajustes que aumentan el valor" },
                    new() { Codigo = "34", NombreCorto = "Nota de Crédito", Descripcion = "Devoluciones o ajustes" },
                    new() { Codigo = "41", NombreCorto = "Compras", Descripcion = "Comprobantes de compras" },
                    new() { Codigo = "43", NombreCorto = "Gastos Menores", Descripcion = "Gastos menores" },
                    new() { Codigo = "44", NombreCorto = "Regímenes Especiales", Descripcion = "Operaciones especiales" },
                    new() { Codigo = "45", NombreCorto = "Gubernamental", Descripcion = "Operaciones con el Estado" },
                    new() { Codigo = "46", NombreCorto = "Exportaciones", Descripcion = "Ventas al exterior" },
                    new() { Codigo = "47", NombreCorto = "Pagos Exterior", Descripcion = "Pagos a proveedores extranjeros" }
                }
            };
            return View(viewModel);
        }

        // POST: Rangos/RegistrarRangoSolicitado
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarRangoSolicitado(Facturapro.Models.ViewModels.SolicitudRangoViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Guardar la solicitud en las observaciones del nuevo rango cuando se registre
                // Por ahora, solo redirigimos al Create con los datos pre-llenados
                TempData["InfoMessage"] = $"Solicitud de rango E{model.TipoECF} por {model.CantidadSolicitada} números registrada. Complete el proceso en el portal OFV de la DGII y luego registre el rango autorizado.";
                return RedirectToAction(nameof(Create), new
                {
                    tipoECF = model.TipoECF,
                    cantidad = model.CantidadSolicitada,
                    observaciones = $"Solicitud OFV: {model.CantidadSolicitada} números, vencimiento {model.FechaVencimientoDeseada:dd/MM/yyyy}. {model.Observaciones}"
                });
            }

            return View("Solicitar", model);
        }
    }
}
