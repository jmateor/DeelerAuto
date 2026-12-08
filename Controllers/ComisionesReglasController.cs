using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Comisiones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    /// <summary>
    /// CRUD de reglas de porcentaje de comisión por vendedor.
    /// </summary>
    [Authorize(Roles = "Admin,Gerente")]
    public class ComisionesReglasController : Controller
    {
        private readonly IComisionReglaService _reglaService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ComisionesReglasController(IComisionReglaService reglaService, UserManager<ApplicationUser> userManager)
        {
            _reglaService = reglaService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var todas = await _reglaService.ListarReglasAsync(soloVigentes: false);
            var vm = new ComisionReglaListViewModel();

            foreach (var r in todas)
            {
                var item = new ComisionReglaViewModel
                {
                    Id = r.Id,
                    UsuarioId = r.UsuarioId,
                    NombreVendedor = r.Usuario?.NombreCompleto,
                    Porcentaje = r.Porcentaje,
                    VigenteDesde = r.VigenteDesde,
                    VigenteHasta = r.VigenteHasta,
                    Activo = r.Activo,
                    Notas = r.Notas
                };
                if (r.EstaVigente) vm.ReglasVigentes.Add(item);
                else vm.ReglasHistoricas.Add(item);
            }
            return View(vm);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var vm = new ComisionReglaViewModel();
            vm.VendedoresDisponibles = await _reglaService.ListarVendedoresAsync();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(ComisionReglaViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                vm.VendedoresDisponibles = await _reglaService.ListarVendedoresAsync();
                return View(vm);
            }
            var userId = _userManager.GetUserId(User);
            var regla = new ComisionRegla
            {
                UsuarioId = vm.UsuarioId,
                Porcentaje = vm.Porcentaje,
                VigenteDesde = vm.VigenteDesde,
                VigenteHasta = vm.VigenteHasta,
                Activo = vm.Activo,
                Notas = vm.Notas
            };
            await _reglaService.CrearAsync(regla, userId);
            TempData["Success"] = $"Regla creada: {vm.Porcentaje:F2}% desde {vm.VigenteDesde:dd/MM/yyyy}.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var reglas = await _reglaService.ListarReglasPorVendedorAsync("__none__");
            // No hay ObtenerPorId directo, usamos la lista de todas y filtramos
            var todas = await _reglaService.ListarReglasAsync(soloVigentes: false);
            var regla = todas.FirstOrDefault(r => r.Id == id);
            if (regla == null) return NotFound();

            var vm = new ComisionReglaViewModel
            {
                Id = regla.Id,
                UsuarioId = regla.UsuarioId,
                NombreVendedor = regla.Usuario?.NombreCompleto,
                Porcentaje = regla.Porcentaje,
                VigenteDesde = regla.VigenteDesde,
                VigenteHasta = regla.VigenteHasta,
                Activo = regla.Activo,
                Notas = regla.Notas,
                VendedoresDisponibles = await _reglaService.ListarVendedoresAsync()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, ComisionReglaViewModel vm)
        {
            if (id != vm.Id) return NotFound();
            if (!ModelState.IsValid)
            {
                vm.VendedoresDisponibles = await _reglaService.ListarVendedoresAsync();
                return View(vm);
            }
            var userId = _userManager.GetUserId(User);
            var regla = new ComisionRegla
            {
                Id = vm.Id,
                UsuarioId = vm.UsuarioId,
                Porcentaje = vm.Porcentaje,
                VigenteDesde = vm.VigenteDesde,
                VigenteHasta = vm.VigenteHasta,
                Activo = vm.Activo,
                Notas = vm.Notas
            };
            await _reglaService.ActualizarAsync(regla, userId);
            TempData["Success"] = "Regla actualizada.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            await _reglaService.CerrarReglaAsync(id, DateTime.Today.AddDays(-1), userId);
            TempData["Success"] = "Regla cerrada.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Configuracion()
        {
            var config = await _reglaService.ObtenerConfiguracionAsync();
            return View(config);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Configuracion(ComisionConfiguracion model)
        {
            if (!ModelState.IsValid) return View(model);
            var userId = _userManager.GetUserId(User);
            await _reglaService.GuardarConfiguracionAsync(model, userId);
            TempData["Success"] = "Configuración guardada.";
            return RedirectToAction(nameof(Configuracion));
        }
    }
}
