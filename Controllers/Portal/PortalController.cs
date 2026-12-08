using Facturapro.Data;
using Facturapro.Models.Entities.Portal;
using Facturapro.Services.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers.Portal
{
    [Route("Portal")]
    public class PortalController : Controller
    {
        private readonly IPortalWebService _portalService;
        private readonly ApplicationDbContext _context;

        public PortalController(IPortalWebService portalService, ApplicationDbContext context)
        {
            _portalService = portalService;
            _context = context;
        }

        // GET: /Portal
        [HttpGet]
        [HttpGet("[action]")]
        public async Task<IActionResult> Index()
        {
            var config = await _portalService.ObtenerConfiguracionAsync();
            if (!config.Activo)
            {
                return View("Mantenimiento");
            }

            var vehiculos = await _portalService.ObtenerVehiculosDisponiblesAsync(pagina: 1, cantidad: 6);
            ViewBag.Marcas = await _portalService.ObtenerMarcasAsync();
            ViewBag.Configuracion = config;
            return View(vehiculos);
        }

        // GET: /Portal/Catalogo
        [HttpGet("[action]")]
        public async Task<IActionResult> Catalogo(
            int pagina = 1,
            int? marcaId = null,
            int? modeloId = null,
            int? anioDesde = null,
            int? anioHasta = null,
            decimal? precioMin = null,
            decimal? precioMax = null,
            string? combustible = null,
            string? transmision = null,
            string? busqueda = null)
        {
            var config = await _portalService.ObtenerConfiguracionAsync();
            if (!config.Activo)
            {
                return View("Mantenimiento");
            }

            var cantidad = config.VehiculosPorPagina > 0 ? config.VehiculosPorPagina : 12;
            var vehiculos = await _portalService.ObtenerVehiculosDisponiblesAsync(
                pagina: pagina,
                cantidad: cantidad,
                marcaId: marcaId,
                modeloId: modeloId,
                anioDesde: anioDesde,
                anioHasta: anioHasta,
                precioMin: precioMin,
                precioMax: precioMax,
                combustible: combustible,
                transmision: transmision,
                busqueda: busqueda);

            var total = await _portalService.ObtenerTotalVehiculosAsync(
                marcaId: marcaId,
                modeloId: modeloId,
                anioDesde: anioDesde,
                anioHasta: anioHasta,
                precioMin: precioMin,
                precioMax: precioMax,
                combustible: combustible,
                transmision: transmision,
                busqueda: busqueda);

            var marcas = await _portalService.ObtenerMarcasAsync();
            var anios = await _portalService.ObtenerAniosDisponiblesAsync();

            ViewBag.Configuracion = config;
            ViewBag.PaginaActual = pagina;
            ViewBag.TotalPaginas = (int)Math.Ceiling(total / (double)cantidad);
            ViewBag.TotalVehiculos = total;
            ViewBag.Marcas = marcas;
            ViewBag.Anios = anios;
            ViewBag.FiltroMarcaId = marcaId;
            ViewBag.FiltroModeloId = modeloId;
            ViewBag.FiltroAnioDesde = anioDesde;
            ViewBag.FiltroAnioHasta = anioHasta;
            ViewBag.FiltroPrecioMin = precioMin;
            ViewBag.FiltroPrecioMax = precioMax;
            ViewBag.FiltroCombustible = combustible;
            ViewBag.FiltroTransmision = transmision;
            ViewBag.FiltroBusqueda = busqueda;

            return View(vehiculos);
        }

        // GET: /Portal/Detalle/5
        [HttpGet("[action]/{id:int}")]
        public async Task<IActionResult> Detalle(int id)
        {
            var config = await _portalService.ObtenerConfiguracionAsync();
            if (!config.Activo)
            {
                return View("Mantenimiento");
            }

            var vehiculo = await _portalService.ObtenerVehiculoPorIdAsync(id);
            if (vehiculo == null)
            {
                return NotFound();
            }

            if (vehiculo.Estado != "Disponible" && vehiculo.Estado != "ListoParaVenta")
            {
                return NotFound();
            }

            ViewBag.Configuracion = config;
            return View(vehiculo);
        }

        // POST: /Portal/Contacto
        [HttpPost("[action]")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contacto(string nombre, string email, string? telefono, string mensaje, int? vehiculoId)
        {
            var ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            await _portalService.EnviarContactoAsync(nombre, email, telefono, mensaje, vehiculoId, ipOrigen);

            TempData["Success"] = "Mensaje enviado correctamente. Nos pondremos en contacto pronto.";
            return vehiculoId.HasValue
                ? RedirectToAction(nameof(Detalle), new { id = vehiculoId.Value })
                : RedirectToAction(nameof(Index));
        }

        // POST: /Portal/Lead
        [HttpPost("[action]")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lead(string nombre, string email, string? telefono, int? vehiculoId, string tipoInteres)
        {
            await _portalService.RegistrarLeadAsync(nombre, email, telefono, vehiculoId, tipoInteres);
            TempData["Success"] = "¡Gracias por tu interés! Un asesor te contactará pronto.";
            return vehiculoId.HasValue
                ? RedirectToAction(nameof(Detalle), new { id = vehiculoId.Value })
                : RedirectToAction(nameof(Index));
        }

        // GET: /Portal/Configuracion (solo Admin)
        [HttpGet("[action]")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public async Task<IActionResult> Configuracion()
        {
            var config = await _portalService.ObtenerConfiguracionAsync();
            var noLeidos = await _context.ContactosWeb.CountAsync(c => !c.Leido && !c.EsSpam);
            ViewBag.NoLeidos = noLeidos;
            ViewBag.Configuracion = config;
            return View(config);
        }

        // POST: /Portal/Configuracion
        [HttpPost("[action]")]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public async Task<IActionResult> Configuracion(ConfiguracionPortal config)
        {
            await _portalService.GuardarConfiguracionAsync(config);
            TempData["Success"] = "Configuración guardada correctamente";
            return RedirectToAction(nameof(Configuracion));
        }

        // GET: /Portal/Contactos (solo Admin)
        [HttpGet("[action]")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Contactos()
        {
            var contactos = await _portalService.ObtenerTodosContactosAsync();
            var noLeidos = contactos.Count(c => !c.Leido && !c.EsSpam);
            ViewBag.NoLeidos = noLeidos;
            return View(contactos);
        }

        // POST: /Portal/MarcarLeido
        [HttpPost("[action]")]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> MarcarLeido(int id)
        {
            await _portalService.MarcarContactoLeidoAsync(id);
            return Ok();
        }
    }
}
