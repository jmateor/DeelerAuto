using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    /// <summary>
    /// CONTROLADOR OBSOLETO — Solo conserva compatibilidad con enlaces antiguos.
    /// Las acciones de Acto de Venta y Contrato Compra-Venta han sido migradas a:
    ///   • <c>VehiculosExpedienteActoVentaController</c>
    ///   • <c>VehiculosExpedienteContratoController</c>
    /// Mantener este controller por bookmarks antiguos y por la acción <see cref="Historial"/>.
    /// </summary>
    [Authorize]
    [System.Obsolete("Use VehiculosExpedienteActoVenta or VehiculosExpedienteContrato")]
    public class VehiculosContratosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IGeneradorActoVentaService _actoVentaGen;
        private readonly IGeneradorContratoCompraventaService _contratoGen;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosContratosController(
            ApplicationDbContext context,
            IGeneradorActoVentaService actoVentaGen,
            IGeneradorContratoCompraventaService contratoGen,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _actoVentaGen = actoVentaGen;
            _contratoGen = contratoGen;
            _userManager = userManager;
        }

        // GET: /VehiculosContratos/ActoVenta?vehiculoId=...
        // Redirige al nuevo módulo.
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public IActionResult ActoVenta(int? vehiculoId)
        {
            return RedirectToAction("Generar", "VehiculosExpedienteActoVenta", new { vehiculoId });
        }

        // POST: /VehiculosContratos/GenerarActoVenta
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> GenerarActoVenta(int vehiculoId, int clienteId, decimal precio, string metodoPago)
        {
            // Delegamos a la nueva ruta
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            try
            {
                var bytes = await _actoVentaGen.GenerarAsync(vehiculoId, clienteId, precio, metodoPago, userId);
                return File(bytes, "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    $"ActoDeVenta_{vehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Generar", "VehiculosExpedienteActoVenta", new { vehiculoId });
            }
        }

        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public IActionResult ContratoCompraventa(int? vehiculoId)
        {
            return RedirectToAction("Generar", "VehiculosExpedienteContrato", new { vehiculoId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> GenerarContrato(int vehiculoId, int clienteId, decimal precio, decimal reservaMonto, string metodoPago, DateTime fechaEntrega)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            try
            {
                var bytes = await _contratoGen.GenerarAsync(vehiculoId, clienteId, precio, reservaMonto, metodoPago, fechaEntrega, userId);
                return File(bytes, "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    $"ContratoCompraventa_{vehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx");
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Generar", "VehiculosExpedienteContrato", new { vehiculoId });
            }
        }

        // Historial: por simplicidad mostrar vehículos con estado Vendido/Entregado
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Historial()
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca).Include(v => v.Modelo)
                .Where(v => v.Estado == "Vendido" || v.Estado == "Entregado")
                .OrderByDescending(v => v.FechaVenta ?? v.FechaCreacion)
                .Take(100)
                .ToListAsync();
            return View(vehiculos);
        }
    }
}
