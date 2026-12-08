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
    public class VehiculosSeparacionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoSeparacionService _separacionService;
        private readonly IVehiculoService _vehiculoService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosSeparacionController(
            ApplicationDbContext context,
            IVehiculoSeparacionService separacionService,
            IVehiculoService vehiculoService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _separacionService = separacionService;
            _vehiculoService = vehiculoService;
            _userManager = userManager;
        }

        // GET: /VehiculosSeparacion
        public async Task<IActionResult> Index(string? estado, int? vehiculoId)
        {
            var separaciones = await _separacionService.ListarAsync(vehiculoId: vehiculoId, estado: estado);
            ViewBag.Estado = estado;
            ViewBag.TotalActivas = separaciones.Count(s => s.Estado == "Activa");
            ViewBag.MontoReservadoActivo = separaciones.Where(s => s.Estado == "Activa").Sum(s => s.MontoAbono);
            ViewBag.TotalAplicadas = separaciones.Count(s => s.Estado == "AplicadaAVenta");
            return View(separaciones);
        }

        // GET: /VehiculosSeparacion/Crear?vehiculoId=5
        public async Task<IActionResult> Crear(int? vehiculoId)
        {
            var clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
            var vm = new VehiculoSeparacionCrearViewModel
            {
                ClientesDisponibles = clientes,
                FechaLimite = DateTime.Today.AddDays(7)
            };

            if (vehiculoId.HasValue)
            {
                var veh = await _vehiculoService.ObtenerPorIdAsync(vehiculoId.Value);
                if (veh != null)
                {
                    vm.VehiculoId = veh.Id;
                    vm.VehiculoResumen = $"{veh.Marca?.Nombre} {veh.Modelo?.Nombre} {veh.Anio}";
                    vm.VIN = veh.VIN;
                    vm.PrecioVentaPublico = veh.PrecioVentaPublico ?? veh.PrecioLista ?? 0m;
                    vm.PrecioTotalPactado = vm.PrecioVentaPublico;
                    vm.MontoAbono = Math.Round(vm.PrecioTotalPactado * 0.10m, 2); // 10% sugerido
                }
            }

            ViewBag.VehiculosDisponibles = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Where(v => v.Activo && v.Estado != "Vendido" && v.Estado != "Entregado" && v.Estado != "Reservado")
                .OrderBy(v => v.Marca!.Nombre)
                .ToListAsync();

            return View(vm);
        }

        // POST: /VehiculosSeparacion/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(VehiculoSeparacionCrearViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.ClientesDisponibles = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.VehiculosDisponibles = await _context.Vehiculos
                    .Include(v => v.Marca)
                    .Include(v => v.Modelo)
                    .Where(v => v.Activo && v.Estado != "Vendido" && v.Estado != "Entregado" && v.Estado != "Reservado")
                    .ToListAsync();
                return View(model);
            }

            var userId = _userManager.GetUserId(User) ?? string.Empty;
            try
            {
                var separacion = await _separacionService.RegistrarSeparacionAsync(model, userId);
                TempData["Success"] = $"¡Vehículo apartado con éxito! Recibo {separacion.NumeroRecibo} generado.";
                return RedirectToAction(nameof(Recibo), new { id = separacion.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                model.ClientesDisponibles = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
                ViewBag.VehiculosDisponibles = await _context.Vehiculos
                    .Include(v => v.Marca)
                    .Include(v => v.Modelo)
                    .Where(v => v.Activo && (v.Estado == "Disponible" || v.Estado == "ListoParaVenta"))
                    .ToListAsync();
                return View(model);
            }
        }

        // GET: /VehiculosSeparacion/Recibo/5
        public async Task<IActionResult> Recibo(int id)
        {
            var separacion = await _separacionService.ObtenerPorIdAsync(id);
            if (separacion == null) return NotFound();

            var configEmpresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            ViewBag.Empresa = configEmpresa;
            return View(separacion);
        }

        // POST: /VehiculosSeparacion/Cancelar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancelar(int id, string motivo)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var ok = await _separacionService.CancelarSeparacionAsync(id, motivo ?? "Cancelado por el cliente", userId);
            if (ok)
                TempData["Success"] = "Separación cancelada y vehículo liberado a estado Disponible.";
            else
                TempData["Error"] = "No se pudo cancelar la separación.";

            return RedirectToAction(nameof(Index));
        }
    }
}
