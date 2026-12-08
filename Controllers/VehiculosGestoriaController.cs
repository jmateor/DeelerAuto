using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VehiculosGestoriaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoGestoriaService _gestoriaService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosGestoriaController(
            ApplicationDbContext context,
            IVehiculoGestoriaService gestoriaService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _gestoriaService = gestoriaService;
            _userManager = userManager;
        }

        // GET: /VehiculosGestoria
        public async Task<IActionResult> Index(string? estado = null, string? tipo = null, string? buscar = null)
        {
            var tramites = await _gestoriaService.ListarTramitesAsync(estado, tipo, buscar);
            var resumen = await _gestoriaService.ObtenerResumenGestoriaAsync();

            ViewBag.Resumen = resumen;
            ViewBag.EstadoSeleccionado = estado;
            ViewBag.TipoSeleccionado = tipo;
            ViewBag.Buscar = buscar;

            return View(tramites);
        }

        // GET: /VehiculosGestoria/Nuevo?vehiculoId=5
        public async Task<IActionResult> Nuevo(int? vehiculoId = null)
        {
            var vehiculosDisponibles = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Where(v => v.Activo)
                .OrderBy(v => v.Marca!.Nombre)
                .ToListAsync();

            var clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();

            var modelo = new VehiculoGestoriaTramite
            {
                VehiculoId = vehiculoId ?? 0,
                FechaInicio = DateTime.Today,
                FechaEstimadaEntrega = DateTime.Today.AddDays(7),
                EstadoTramite = EstadosTramiteGestoria.PendienteDocumentos,
                AgenciaDGII = "DGII San Carlos (Vehículos de Motor)"
            };

            // Si hay vehículo seleccionado, sugerir monto de impuesto 2% DGII
            if (vehiculoId.HasValue && vehiculoId.Value > 0)
            {
                var v = vehiculosDisponibles.FirstOrDefault(x => x.Id == vehiculoId.Value);
                if (v != null)
                {
                    var precioRef = v.PrecioVentaPublico ?? v.PrecioCompra ?? 0m;
                    modelo.MontoImpuestoDGII = Math.Round(precioRef * 0.02m, 2);
                    modelo.HonorariosGestoria = 5000m; // Honorarios estándar sugeridos
                    modelo.ClienteId = v.ClientePropietarioId;
                }
            }

            ViewBag.Vehiculos = vehiculosDisponibles;
            ViewBag.Clientes = clientes;

            return View(modelo);
        }

        // POST: /VehiculosGestoria/Nuevo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Nuevo(VehiculoGestoriaTramite tramite, IFormFile? comprobanteArchivo)
        {
            if (tramite.VehiculoId <= 0)
            {
                ModelState.AddModelError("VehiculoId", "Debe seleccionar el vehículo objeto del trámite.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo).ToListAsync();
                ViewBag.Clientes = await _context.Clientes.Where(c => c.Activo).ToListAsync();
                return View(tramite);
            }

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _gestoriaService.IniciarTramiteAsync(tramite, comprobanteArchivo, userId);

                TempData["Success"] = "Trámite de gestoría DGII iniciado exitosamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al registrar trámite: {ex.Message}";
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo).ToListAsync();
                ViewBag.Clientes = await _context.Clientes.Where(c => c.Activo).ToListAsync();
                return View(tramite);
            }
        }

        // POST: /VehiculosGestoria/ActualizarEstado
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarEstado(int id, string nuevoEstado, string? numeroReciboDGII, string? notas, IFormFile? matriculaNuevaArchivo)
        {
            if (id <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _gestoriaService.ActualizarEstadoAsync(id, nuevoEstado, numeroReciboDGII, notas, matriculaNuevaArchivo, userId);

                TempData["Success"] = "Estado del trámite DGII actualizado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al actualizar estado: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: /VehiculosGestoria/Details/5
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0) return NotFound();

            var tramite = await _gestoriaService.ObtenerPorIdAsync(id);
            if (tramite == null) return NotFound();

            return View(tramite);
        }

        // POST: /VehiculosGestoria/Eliminar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            if (id <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _gestoriaService.EliminarTramiteAsync(id, userId);

                TempData["Success"] = "Trámite de gestoría eliminado.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al eliminar trámite: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
