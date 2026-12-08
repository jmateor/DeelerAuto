using Facturapro.Models.ViewModels;
using Facturapro.Services.Financieras;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin,Gerente")]
    public class FinancierasController : Controller
    {
        private readonly IFinancieraService _service;

        public FinancierasController(IFinancieraService service)
        {
            _service = service;
        }

        // GET: /Financieras
        public async Task<IActionResult> Index(string? busqueda, bool? soloActivas, int pagina = 1)
        {
            ViewData["Title"] = "Financieras";
            var tamanoPagina = 20;
            var (items, total) = await _service.ListarAsync(busqueda, soloActivas ?? true, pagina, tamanoPagina);

            var vm = new FinancieraIndexViewModel
            {
                Financieras = items,
                Busqueda = busqueda,
                SoloActivas = soloActivas ?? true,
                Pagina = pagina,
                TamanoPagina = tamanoPagina,
                Total = total
            };
            return View(vm);
        }

        // GET: /Financieras/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewData["Title"] = "Nueva Financiera";
            return View("Edit", new FinancieraEditViewModel { Activo = true });
        }

        // GET: /Financieras/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var f = await _service.ObtenerPorIdAsync(id);
            if (f == null) return NotFound();
            ViewData["Title"] = $"Editar {f.Nombre}";
            return View(FinancieraEditViewModel.FromEntity(f));
        }

        // POST: /Financieras/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(FinancieraEditViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Nueva Financiera";
                return View("Edit", vm);
            }

            try
            {
                var entity = vm.ToEntity();
                await _service.CrearAsync(entity, User.Identity?.Name);
                TempData["SuccessMessage"] = $"Financiera {entity.Nombre} creada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al crear la financiera: " + ex.Message);
                ViewData["Title"] = "Nueva Financiera";
                return View("Edit", vm);
            }
        }

        // POST: /Financieras/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(FinancieraEditViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = $"Editar #{vm.Id}";
                return View(vm);
            }

            try
            {
                var entity = vm.ToEntity();
                await _service.ActualizarAsync(entity, User.Identity?.Name);
                TempData["SuccessMessage"] = "Financiera actualizada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al actualizar: " + ex.Message);
                ViewData["Title"] = $"Editar #{vm.Id}";
                return View(vm);
            }
        }

        // POST: /Financieras/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var ok = await _service.DesactivarAsync(id, User.Identity?.Name);
            if (ok)
                TempData["SuccessMessage"] = "Financiera desactivada.";
            else
                TempData["ErrorMessage"] = "No se pudo desactivar la financiera.";
            return RedirectToAction(nameof(Index));
        }
    }
}
