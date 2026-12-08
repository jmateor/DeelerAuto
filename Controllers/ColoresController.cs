using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin,Gerente")]
    public class ColoresController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ColoresController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string buscar)
        {
            var query = _context.Colores.AsQueryable();
            if (!string.IsNullOrEmpty(buscar))
                query = query.Where(c => c.Nombre.Contains(buscar));
            ViewBag.Buscar = buscar;
            return View(await query.OrderBy(c => c.Nombre).ToListAsync());
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,CodigoHex,Activo")] Color color)
        {
            if (await _context.Colores.AnyAsync(c => c.Nombre == color.Nombre))
                ModelState.AddModelError("Nombre", "Ya existe un color con ese nombre");

            if (ModelState.IsValid)
            {
                _context.Add(color);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Color creado";
                return RedirectToAction(nameof(Index));
            }
            return View(color);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var color = await _context.Colores.FindAsync(id);
            if (color == null) return NotFound();
            return View(color);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nombre,CodigoHex,Activo")] Color color)
        {
            if (id != color.Id) return NotFound();
            if (await _context.Colores.AnyAsync(c => c.Nombre == color.Nombre && c.Id != color.Id))
                ModelState.AddModelError("Nombre", "Ya existe otro color con ese nombre");

            if (ModelState.IsValid)
            {
                _context.Update(color);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Color actualizado";
                return RedirectToAction(nameof(Index));
            }
            return View(color);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var color = await _context.Colores.FindAsync(id);
            if (color == null) return NotFound();
            return View(color);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var color = await _context.Colores.FindAsync(id);
            if (color != null)
            {
                var enUso = await _context.Vehiculos.AnyAsync(v => v.ColorId == id);
                if (enUso)
                {
                    color.Activo = false;
                    TempData["Warning"] = "El color está en uso. Se desactivó.";
                }
                else
                {
                    _context.Colores.Remove(color);
                    TempData["Success"] = "Color eliminado";
                }
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
