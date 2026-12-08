using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin,Gerente")]
    public class ModelosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ModelosController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string buscar, int? marcaId)
        {
            var query = _context.Modelos
                .Include(m => m.Marca)
                .Include(m => m.CategoriaVehiculo)
                .AsQueryable();

            if (!string.IsNullOrEmpty(buscar))
                query = query.Where(m => m.Nombre.Contains(buscar));
            if (marcaId.HasValue)
                query = query.Where(m => m.MarcaId == marcaId.Value);

            ViewBag.Buscar = buscar;
            ViewBag.MarcaId = marcaId;
            ViewBag.Marcas = await _context.Marcas.OrderBy(m => m.Nombre).ToListAsync();
            return View(await query.OrderBy(m => m.Marca!.Nombre).ThenBy(m => m.Nombre).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var modelo = await _context.Modelos
                .Include(m => m.Marca)
                .Include(m => m.CategoriaVehiculo)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (modelo == null) return NotFound();
            return View(modelo);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            ViewBag.Categorias = await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,MarcaId,AnioInicio,AnioFin,CategoriaVehiculoId,Activo")] Modelo modelo)
        {
            if (await _context.Modelos.AnyAsync(m => m.MarcaId == modelo.MarcaId && m.Nombre == modelo.Nombre))
                ModelState.AddModelError("Nombre", "Ya existe ese modelo para esta marca");

            if (ModelState.IsValid)
            {
                modelo.FechaCreacion = DateTime.Now;
                _context.Add(modelo);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Modelo creado";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            ViewBag.Categorias = await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync();
            return View(modelo);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var modelo = await _context.Modelos.FindAsync(id);
            if (modelo == null) return NotFound();
            ViewBag.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            ViewBag.Categorias = await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync();
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nombre,MarcaId,AnioInicio,AnioFin,CategoriaVehiculoId,Activo,FechaCreacion")] Modelo modelo)
        {
            if (id != modelo.Id) return NotFound();
            if (await _context.Modelos.AnyAsync(m => m.MarcaId == modelo.MarcaId && m.Nombre == modelo.Nombre && m.Id != modelo.Id))
                ModelState.AddModelError("Nombre", "Ya existe otro modelo con ese nombre para esa marca");

            if (ModelState.IsValid)
            {
                _context.Update(modelo);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Modelo actualizado";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            ViewBag.Categorias = await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync();
            return View(modelo);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var modelo = await _context.Modelos
                .Include(m => m.Marca)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (modelo == null) return NotFound();
            return View(modelo);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var modelo = await _context.Modelos.FindAsync(id);
            if (modelo != null)
            {
                var tieneVehiculos = await _context.Vehiculos.AnyAsync(v => v.ModeloId == id);
                if (tieneVehiculos)
                {
                    modelo.Activo = false;
                    TempData["Warning"] = "El modelo tiene vehículos asociados. Se desactivó.";
                }
                else
                {
                    _context.Modelos.Remove(modelo);
                    TempData["Success"] = "Modelo eliminado";
                }
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // AJAX: devuelve los modelos de una marca en JSON
        [HttpGet]
        public async Task<IActionResult> PorMarca(int marcaId)
        {
            var modelos = await _context.Modelos
                .Where(m => m.MarcaId == marcaId && m.Activo)
                .OrderBy(m => m.Nombre)
                .Select(m => new { id = m.Id, nombre = m.Nombre })
                .ToListAsync();
            return Json(modelos);
        }
    }
}
