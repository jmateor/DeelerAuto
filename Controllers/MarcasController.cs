using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin,Gerente")]
    public class MarcasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MarcasController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Marcas
        public async Task<IActionResult> Index(string buscar)
        {
            var query = _context.Marcas.AsQueryable();
            if (!string.IsNullOrEmpty(buscar))
                query = query.Where(m => m.Nombre.Contains(buscar) || (m.PaisOrigen != null && m.PaisOrigen.Contains(buscar)));

            ViewBag.Buscar = buscar;
            return View(await query.OrderBy(m => m.Nombre).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var marca = await _context.Marcas
                .Include(m => m.Modelos)
                .Include(m => m.Vehiculos)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null) return NotFound();
            return View(marca);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,PaisOrigen,LogoUrl,Activo")] Marca marca)
        {
            if (await _context.Marcas.AnyAsync(m => m.Nombre == marca.Nombre))
                ModelState.AddModelError("Nombre", "Ya existe una marca con ese nombre");

            if (ModelState.IsValid)
            {
                marca.FechaCreacion = DateTime.Now;
                _context.Add(marca);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Marca creada correctamente";
                return RedirectToAction(nameof(Index));
            }
            return View(marca);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var marca = await _context.Marcas.FindAsync(id);
            if (marca == null) return NotFound();
            return View(marca);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nombre,PaisOrigen,LogoUrl,Activo,FechaCreacion")] Marca marca)
        {
            if (id != marca.Id) return NotFound();
            if (await _context.Marcas.AnyAsync(m => m.Nombre == marca.Nombre && m.Id != marca.Id))
                ModelState.AddModelError("Nombre", "Ya existe otra marca con ese nombre");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(marca);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Marca actualizada";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Marcas.AnyAsync(e => e.Id == marca.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(marca);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var marca = await _context.Marcas
                .Include(m => m.Modelos)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (marca == null) return NotFound();
            return View(marca);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var marca = await _context.Marcas.FindAsync(id);
            if (marca != null)
            {
                // Verificar si tiene vehículos
                var tieneVehiculos = await _context.Vehiculos.AnyAsync(v => v.MarcaId == id);
                if (tieneVehiculos)
                {
                    marca.Activo = false;
                    TempData["Warning"] = "La marca tiene vehículos asociados. Se desactivó en lugar de eliminar.";
                }
                else
                {
                    _context.Marcas.Remove(marca);
                    TempData["Success"] = "Marca eliminada";
                }
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
