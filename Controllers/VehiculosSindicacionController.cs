using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VehiculosSindicacionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IRadarPreciosMercadoService _radarService;
        private readonly IVehiculoSindicacionService _sindicacionService;
        private readonly IWhatsAppAutomacionService _whatsAppService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosSindicacionController(
            ApplicationDbContext context,
            IRadarPreciosMercadoService radarService,
            IVehiculoSindicacionService sindicacionService,
            IWhatsAppAutomacionService whatsAppService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _radarService = radarService;
            _sindicacionService = sindicacionService;
            _whatsAppService = whatsAppService;
            _userManager = userManager;
        }

        // GET: /VehiculosSindicacion (Radar de Precios & Benchmark de Mercado)
        public async Task<IActionResult> Index(
            string? buscar = null,
            int? marcaId = null,
            int? anio = null,
            string? competitividad = null)
        {
            var model = await _radarService.ObtenerRadarCompletoAsync(buscar, marcaId, anio, competitividad);
            return View(model);
        }

        // POST: /VehiculosSindicacion/AjustarPrecio
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> AjustarPrecio(AjustarPrecioMercadoRequest request)
        {
            if (request.VehiculoId <= 0 || request.NuevoPrecioVenta <= 0)
            {
                TempData["Error"] = "Los datos del precio proporcionado no son válidos.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var ok = await _radarService.AjustarPrecioAsync(request, userId);

                if (ok)
                {
                    TempData["Success"] = $"Precio de venta actualizado exitosamente a RD$ {request.NuevoPrecioVenta:N0} y sincronizado con el inventario y POS.";
                }
                else
                {
                    TempData["Error"] = "No se pudo actualizar el precio del vehículo solicitado.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al modificar el precio: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /VehiculosSindicacion/SimularTasacion (AJAX endpoint para el simulador de retoma)
        [HttpPost]
        public IActionResult SimularTasacion([FromBody] TasadorMercadoSimuladorRequest request)
        {
            if (request == null) return BadRequest("Solicitud vacía");

            var resultado = _radarService.SimularTasacion(request);
            return Json(resultado);
        }

        // GET: /VehiculosSindicacion/WhatsApp
        public async Task<IActionResult> WhatsApp(int? vehiculoId = null, int? leadId = null, string? codigoPlantilla = null)
        {
            var plantillas = await _whatsAppService.ListarPlantillasAsync();
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Where(v => v.Activo && v.Estado != "Vendido" && v.Estado != "Entregado")
                .OrderBy(v => v.Marca!.Nombre)
                .ThenBy(v => v.Modelo!.Nombre)
                .ToListAsync();

            var leads = await _context.LeadsVehiculos
                .Where(l => l.Activo)
                .OrderByDescending(l => l.FechaCreacion)
                .ToListAsync();

            ViewBag.Plantillas = plantillas;
            ViewBag.Vehiculos = vehiculos;
            ViewBag.Leads = leads;
            ViewBag.VehiculoSeleccionado = vehiculoId;
            ViewBag.LeadSeleccionado = leadId;
            ViewBag.CodigoSeleccionado = codigoPlantilla ?? CodigosPlantillasWhatsApp.BienvenidaLead;

            return View();
        }
    }
}
