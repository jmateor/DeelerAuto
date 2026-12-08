using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Services.Contabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin,Gerente")]
    public class ActivosFijosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IDepreciacionService _depreciacion;

        public ActivosFijosController(ApplicationDbContext context, IDepreciacionService depreciacion)
        {
            _context = context;
            _depreciacion = depreciacion;
        }

        // GET: ActivosFijos
        public async Task<IActionResult> Index()
        {
            var activos = await _context.ActivosFijos
                .Include(a => a.Depreciaciones)
                .OrderByDescending(a => a.Activo)
                .ThenByDescending(a => a.Id)
                .ToListAsync();
            return View(activos);
        }

        // GET: ActivosFijos/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var activo = await _context.ActivosFijos
                .Include(a => a.Depreciaciones.OrderByDescending(d => d.Anio).ThenByDescending(d => d.Mes))
                .Include(a => a.CuentaActivo)
                .Include(a => a.CuentaDepreciacionAcumulada)
                .Include(a => a.CuentaGastoDepreciacion)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (activo == null) return NotFound();
            return View(activo);
        }

        // GET: ActivosFijos/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Cuentas = await _context.CuentasContables
                .Where(c => c.Activo)
                .OrderBy(c => c.Codigo)
                .ToListAsync();
            return View(new ActivoFijo
            {
                FechaAdquisicion = DateTime.Now,
                VidaUtilAnios = 5,
                ValorResidual = 0
            });
        }

        // POST: ActivosFijos/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ActivoFijo model)
        {
            if (ModelState.IsValid)
            {
                model.FechaCreacion = DateTime.Now;
                _context.ActivosFijos.Add(model);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Activo '{model.Nombre}' creado.";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Cuentas = await _context.CuentasContables.Where(c => c.Activo).ToListAsync();
            return View(model);
        }

        // GET: ActivosFijos/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var activo = await _context.ActivosFijos.FindAsync(id);
            if (activo == null) return NotFound();
            ViewBag.Cuentas = await _context.CuentasContables
                .Where(c => c.Activo)
                .OrderBy(c => c.Codigo)
                .ToListAsync();
            return View(activo);
        }

        // POST: ActivosFijos/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ActivoFijo modelo)
        {
            if (id != modelo.Id) return NotFound();
            if (ModelState.IsValid)
            {
                var activo = await _context.ActivosFijos.FindAsync(id);
                if (activo == null) return NotFound();

                activo.Nombre = modelo.Nombre;
                activo.Codigo = modelo.Codigo;
                activo.Categoria = modelo.Categoria;
                activo.FechaAdquisicion = modelo.FechaAdquisicion;
                activo.CostoAdquisicion = modelo.CostoAdquisicion;
                activo.ValorResidual = modelo.ValorResidual;
                activo.VidaUtilAnios = modelo.VidaUtilAnios;
                activo.Metodo = modelo.Metodo;
                activo.CuentaActivoId = modelo.CuentaActivoId;
                activo.CuentaDepreciacionAcumuladaId = modelo.CuentaDepreciacionAcumuladaId;
                activo.CuentaGastoDepreciacionId = modelo.CuentaGastoDepreciacionId;
                activo.Activo = modelo.Activo;
                activo.Notas = modelo.Notas;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Activo actualizado.";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Cuentas = await _context.CuentasContables.Where(c => c.Activo).ToListAsync();
            return View(modelo);
        }

        // POST: ActivosFijos/GenerarDepreciacion/5?anio=&mes=
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerarDepreciacion(int id, int anio, int mes)
        {
            var dep = await _depreciacion.RegistrarDepreciacionAsync(id, anio, mes);
            if (dep == null)
                TempData["ErrorMessage"] = "No se pudo generar la depreciación.";
            else
                TempData["SuccessMessage"] = $"Depreciación de RD${dep.MontoDepreciado:N2} registrada.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
