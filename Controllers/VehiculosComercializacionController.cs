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
    public class VehiculosComercializacionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoService _vehiculoService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosComercializacionController(
            ApplicationDbContext context,
            IVehiculoService vehiculoService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _vehiculoService = vehiculoService;
            _userManager = userManager;
        }

        // GET: VehiculosComercializacion
        public async Task<IActionResult> Index(string? estado, int? marcaId, int? anio, decimal? precioMin, decimal? precioMax, int? clienteId = null)
        {
            var vehiculos = await _vehiculoService.ListarAsync(
                estado: string.IsNullOrWhiteSpace(estado) ? null : estado,
                marcaId: marcaId,
                anio: anio,
                top: 300);

            if (precioMin.HasValue)
                vehiculos = vehiculos.Where(v => (v.PrecioVentaPublico ?? 0) >= precioMin.Value).ToList();
            if (precioMax.HasValue)
                vehiculos = vehiculos.Where(v => (v.PrecioVentaPublico ?? 0) <= precioMax.Value).ToList();

            var cliente = clienteId.HasValue
                ? await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clienteId.Value)
                : null;
            ViewBag.ClienteId = cliente?.Id;
            ViewBag.ClienteNombre = cliente?.NombreCompleto;
            ViewBag.Estado = estado;
            ViewBag.MarcaId = marcaId;
            ViewBag.Anio = anio;
            ViewBag.PrecioMin = precioMin;
            ViewBag.PrecioMax = precioMax;
            ViewBag.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            return View(vehiculos);
        }

        // GET: VehiculosComercializacion/Precios/5
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Precios(int? id)
        {
            if (id == null) return NotFound();
            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(id.Value, includeAll: true);
            if (vehiculo == null) return NotFound();

            var vm = new VehiculoComercializacionViewModel
            {
                VehiculoId = vehiculo.Id,
                VehiculoResumen = $"{vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio} (VIN: {vehiculo.VIN})",
                PrecioCompra = vehiculo.PrecioCompra,
                PrecioLista = vehiculo.PrecioLista,
                PrecioVentaPublico = vehiculo.PrecioVentaPublico,
                PorcentajeComisionVendedor = vehiculo.PorcentajeComisionVendedor,
                PromocionVigenteHasta = vehiculo.PromocionVigenteHasta
            };

            ViewBag.Vehiculo = vehiculo;
            return View(vm);
        }

        // POST: VehiculosComercializacion/Precios
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Precios(VehiculoComercializacionViewModel model)
        {
            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(model.VehiculoId, includeAll: true);
            if (vehiculo == null) return NotFound();

            var userId = _userManager.GetUserId(User) ?? string.Empty;

            // Si cambió el precio de venta al público, registrar en el historial
            if (model.PrecioVentaPublico != vehiculo.PrecioVentaPublico)
            {
                await _vehiculoService.RegistrarCambioPrecioAsync(
                    model.VehiculoId,
                    "PrecioVentaPublico",
                    model.PrecioVentaPublico ?? 0,
                    vehiculo.PrecioVentaPublico,
                    model.Motivo ?? "Actualización de precio de venta",
                    userId,
                    model.PromocionVigenteHasta);
            }

            vehiculo.PrecioCompra = model.PrecioCompra;
            vehiculo.PrecioLista = model.PrecioLista;
            vehiculo.PrecioVentaPublico = model.PrecioVentaPublico;
            vehiculo.PorcentajeComisionVendedor = model.PorcentajeComisionVendedor;
            vehiculo.PromocionVigenteHasta = model.PromocionVigenteHasta;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Precios del vehículo actualizados correctamente.";
            return RedirectToAction(nameof(Precios), new { id = model.VehiculoId });
        }

        // GET: VehiculosComercializacion/HistorialPrecios/5
        public async Task<IActionResult> HistorialPrecios(int? id)
        {
            if (id == null) return NotFound();
            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(id.Value, includeAll: true);
            if (vehiculo == null) return NotFound();

            var vm = new VehiculoHistorialPreciosViewModel
            {
                VehiculoId = vehiculo.Id,
                VehiculoResumen = $"{vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio} (VIN: {vehiculo.VIN})",
                Historial = vehiculo.HistorialPrecios.OrderByDescending(h => h.FechaCambio).ToList()
            };

            ViewBag.Vehiculo = vehiculo;
            return View(vm);
        }
    }
}
