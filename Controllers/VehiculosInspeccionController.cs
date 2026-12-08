using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VehiculosInspeccionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoInspeccionService _inspeccionService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosInspeccionController(
            ApplicationDbContext context,
            IVehiculoInspeccionService inspeccionService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _inspeccionService = inspeccionService;
            _userManager = userManager;
        }

        // GET: /VehiculosInspeccion
        public async Task<IActionResult> Index()
        {
            var inspecciones = await _context.VehiculoInspecciones
                .Include(i => i.Vehiculo)
                    .ThenInclude(v => v!.Marca)
                .Include(i => i.Vehiculo)
                    .ThenInclude(v => v!.Modelo)
                .Include(i => i.InspectorUsuario)
                .OrderByDescending(i => i.FechaInspeccion)
                .ToListAsync();

            return View(inspecciones);
        }

        // GET: /VehiculosInspeccion/PorVehiculo/5
        public async Task<IActionResult> PorVehiculo(int vehiculoId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);

            if (vehiculo == null) return NotFound();

            var inspecciones = await _inspeccionService.ListarPorVehiculoAsync(vehiculoId);
            ViewBag.Vehiculo = vehiculo;

            // No existe una vista propia "PorVehiculo": se reutiliza el listado general filtrado.
            return View("Index", inspecciones);
        }

        // GET: /VehiculosInspeccion/Nueva?vehiculoId=5&tipo=RecepcionCompra
        public async Task<IActionResult> Nueva(int vehiculoId, string tipo = "RecepcionCompra")
        {
            if (vehiculoId <= 0) return RedirectToAction("Index", "VehiculosExpediente");

            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);

            if (vehiculo == null) return NotFound();

            var userId = _userManager.GetUserId(User) ?? string.Empty;

            var modelo = new VehiculoInspeccion
            {
                VehiculoId = vehiculo.Id,
                Vehiculo = vehiculo,
                TipoInspeccion = tipo,
                FechaInspeccion = DateTime.Now,
                Kilometraje = vehiculo.Kilometraje,
                InspectorUsuarioId = userId,
                PuntuacionGeneral = 95,
                ResultadoAprobacion = ResultadosInspeccionVehiculo.Aprobado,
                NivelCombustible = "1/2",
                BateriaEstado = "Buena",
                NeumaticosEstado = "Bueno",
                TieneGatoYHerramientas = true,
                TieneGomaRepuesto = true,
                TieneBotiquinYTriangulo = true,
                TieneManualesYDosLlaves = true,
                TieneAlfombrasOriginales = true
            };

            ViewBag.Vehiculo = vehiculo;
            return View(modelo);
        }

        // POST: /VehiculosInspeccion/Nueva
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Nueva(VehiculoInspeccion inspeccion)
        {
            if (inspeccion.VehiculoId <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _inspeccionService.RegistrarInspeccionAsync(inspeccion, userId);

                TempData["Success"] = "Inspección pericial y digital guardada exitosamente en el expediente.";
                return RedirectToAction(nameof(Details), new { id = inspeccion.Id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al registrar inspección: {ex.Message}";
                var vehiculo = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).FirstOrDefaultAsync(v => v.Id == inspeccion.VehiculoId);
                ViewBag.Vehiculo = vehiculo;
                return View(inspeccion);
            }
        }

        // GET: /VehiculosInspeccion/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0) return NotFound();

            var inspeccion = await _inspeccionService.ObtenerPorIdAsync(id);
            if (inspeccion == null) return NotFound();

            return View(inspeccion);
        }

        // POST: /VehiculosInspeccion/Eliminar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id, int vehiculoId)
        {
            if (id <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _inspeccionService.EliminarInspeccionAsync(id, userId);

                TempData["Success"] = "Inspección eliminada correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al eliminar inspección: {ex.Message}";
            }

            return RedirectToAction("Details", "VehiculosExpediente", new { id = vehiculoId, tab = "resumen" });
        }
    }
}
