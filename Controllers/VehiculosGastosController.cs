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
    public class VehiculosGastosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoGastoService _gastoService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosGastosController(
            ApplicationDbContext context,
            IVehiculoGastoService gastoService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _gastoService = gastoService;
            _userManager = userManager;
        }

        // GET: /VehiculosGastos/PorVehiculo/5
        public async Task<IActionResult> PorVehiculo(int vehiculoId)
        {
            var existe = await _context.Vehiculos.AnyAsync(v => v.Id == vehiculoId);
            if (!existe) return NotFound();

            // Los gastos de un vehículo se gestionan en la pestaña "Costeo & Gastos" del expediente.
            return RedirectToAction("Details", "VehiculosExpediente", new { id = vehiculoId, tab = "gastos" });
        }

        // POST: /VehiculosGastos/Registrar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar(VehiculoGasto gasto, IFormFile? comprobanteArchivo)
        {
            if (gasto.VehiculoId <= 0) return NotFound();

            try
            {
                if (string.IsNullOrWhiteSpace(gasto.Concepto))
                {
                    TempData["Error"] = "El concepto del gasto es obligatorio.";
                    return RedirectToAction("Details", "VehiculosExpediente", new { id = gasto.VehiculoId, tab = "gastos" });
                }

                if (gasto.Monto <= 0)
                {
                    TempData["Error"] = "El monto debe ser mayor a 0.";
                    return RedirectToAction("Details", "VehiculosExpediente", new { id = gasto.VehiculoId, tab = "gastos" });
                }

                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _gastoService.RegistrarGastoAsync(gasto, comprobanteArchivo, userId);

                TempData["Success"] = "Gasto y costo de reacondicionamiento registrado exitosamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al registrar gasto: {ex.Message}";
            }

            return RedirectToAction("Details", "VehiculosExpediente", new { id = gasto.VehiculoId, tab = "gastos" });
        }

        // POST: /VehiculosGastos/Editar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(VehiculoGasto gasto, IFormFile? comprobanteArchivo)
        {
            if (gasto.Id <= 0 || gasto.VehiculoId <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _gastoService.ActualizarGastoAsync(gasto, comprobanteArchivo, userId);

                TempData["Success"] = "Gasto actualizado exitosamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al actualizar gasto: {ex.Message}";
            }

            return RedirectToAction("Details", "VehiculosExpediente", new { id = gasto.VehiculoId, tab = "gastos" });
        }

        // POST: /VehiculosGastos/Eliminar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id, int vehiculoId)
        {
            if (id <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _gastoService.EliminarGastoAsync(id, userId);

                TempData["Success"] = "Gasto eliminado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al eliminar gasto: {ex.Message}";
            }

            return RedirectToAction("Details", "VehiculosExpediente", new { id = vehiculoId, tab = "gastos" });
        }

        // GET: /VehiculosGastos/ResumenJson/5
        [HttpGet]
        public async Task<IActionResult> ResumenJson(int vehiculoId)
        {
            try
            {
                var resumen = await _gastoService.ObtenerResumenCosteoAsync(vehiculoId);
                return Json(new { success = true, data = resumen });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
