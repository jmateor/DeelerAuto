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
    [Authorize]
    public class VehiculosGarantiaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoGarantiaService _garantiaService;
        private readonly IVehiculoService _vehiculoService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosGarantiaController(
            ApplicationDbContext context,
            IVehiculoGarantiaService garantiaService,
            IVehiculoService vehiculoService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _garantiaService = garantiaService;
            _vehiculoService = vehiculoService;
            _userManager = userManager;
        }

        // GET: /VehiculosGarantia
        public async Task<IActionResult> Index(string? estado, int? vehiculoId)
        {
            var garantias = await _garantiaService.ListarAsync(vehiculoId: vehiculoId, estado: estado);
            ViewBag.Estado = estado;
            ViewBag.TotalVigentes = garantias.Count(g => g.Estado == "Vigente");
            ViewBag.TotalEnReclamo = garantias.Count(g => g.Estado == "EnReclamo");
            ViewBag.TotalVencidas = garantias.Count(g => g.Estado == "Vencida");
            return View(garantias);
        }

        // GET: /VehiculosGarantia/Emitir?vehiculoId=5
        public async Task<IActionResult> Emitir(int? vehiculoId)
        {
            var clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
            var vm = new VehiculoGarantiaEmitirViewModel
            {
                ClientesDisponibles = clientes,
                MesesGarantia = 3,
                KilometrajeLimite = 5000,
                FechaInicio = DateTime.Today
            };

            if (vehiculoId.HasValue)
            {
                var veh = await _vehiculoService.ObtenerPorIdAsync(vehiculoId.Value);
                if (veh != null)
                {
                    vm.VehiculoId = veh.Id;
                    vm.VehiculoResumen = $"{veh.Marca?.Nombre} {veh.Modelo?.Nombre} {veh.Anio}";
                    vm.VIN = veh.VIN;
                    vm.KilometrajeInicial = veh.Kilometraje;
                    if (veh.ClientePropietarioId.HasValue)
                    {
                        vm.ClienteId = veh.ClientePropietarioId.Value;
                    }
                }
            }

            ViewBag.Vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Where(v => v.Activo)
                .OrderBy(v => v.Marca!.Nombre)
                .ToListAsync();

            return View(vm);
        }

        // POST: /VehiculosGarantia/Emitir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Emitir(VehiculoGarantiaEmitirViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.ClientesDisponibles = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo).ToListAsync();
                return View(model);
            }

            var userId = _userManager.GetUserId(User) ?? string.Empty;
            try
            {
                var garantia = await _garantiaService.EmitirGarantiaAsync(model, userId);
                TempData["Success"] = $"¡Certificado de Garantía {garantia.NumeroCertificado} emitido correctamente!";
                return RedirectToAction(nameof(Certificado), new { id = garantia.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                model.ClientesDisponibles = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo).ToListAsync();
                return View(model);
            }
        }

        // GET: /VehiculosGarantia/Certificado/5
        public async Task<IActionResult> Certificado(int id)
        {
            var garantia = await _garantiaService.ObtenerPorIdAsync(id);
            if (garantia == null) return NotFound();

            var configEmpresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            ViewBag.Empresa = configEmpresa;
            return View(garantia);
        }

        // GET: /VehiculosGarantia/Reclamos
        public async Task<IActionResult> Reclamos(int? garantiaId, string? estado)
        {
            var reclamos = await _garantiaService.ListarReclamosAsync(garantiaId: garantiaId, estado: estado);
            ViewBag.GarantiaId = garantiaId;
            ViewBag.Estado = estado;
            return View(reclamos);
        }

        // POST: /VehiculosGarantia/RegistrarReclamo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarReclamo(VehiculoGarantiaReclamoViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Por favor completa la descripción de la falla.";
                return RedirectToAction(nameof(Certificado), new { id = model.VehiculoGarantiaId });
            }

            var userId = _userManager.GetUserId(User) ?? string.Empty;
            try
            {
                var reclamo = await _garantiaService.RegistrarReclamoAsync(model, userId);
                TempData["Success"] = $"Orden de reclamo {reclamo.NumeroOrden} creada exitosamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Certificado), new { id = model.VehiculoGarantiaId });
        }

        // POST: /VehiculosGarantia/ResolverReclamo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResolverReclamo(int reclamoId, string solucion, decimal costoFinal, int garantiaId)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var ok = await _garantiaService.ResolverReclamoAsync(reclamoId, solucion, costoFinal, userId);
            if (ok)
                TempData["Success"] = "Orden de garantía resuelta y cerrada correctamente.";
            else
                TempData["Error"] = "No se pudo cerrar la orden de garantía.";

            return RedirectToAction(nameof(Certificado), new { id = garantiaId });
        }
    }
}
