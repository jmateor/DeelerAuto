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
    public class VehiculosExpedienteController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoService _vehiculoService;
        private readonly IVehiculoFotoService _fotoService;
        private readonly IVehiculoDocumentoService _documentoService;
        private readonly IVehiculoTimelineService _timelineService;
        private readonly IVehiculoExpedienteService _expedienteService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosExpedienteController(
            ApplicationDbContext context,
            IVehiculoService vehiculoService,
            IVehiculoFotoService fotoService,
            IVehiculoDocumentoService documentoService,
            IVehiculoTimelineService timelineService,
            IVehiculoExpedienteService expedienteService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _vehiculoService = vehiculoService;
            _fotoService = fotoService;
            _documentoService = documentoService;
            _timelineService = timelineService;
            _expedienteService = expedienteService;
            _userManager = userManager;
        }

        // GET: /VehiculosExpediente  →  Dashboard de categorías
        public async Task<IActionResult> Index()
        {
            var dashboard = await _expedienteService.ObtenerDashboardAsync();
            return View(dashboard);
        }

        // GET: /VehiculosExpediente/Details/5  →  Expediente de un vehículo (con tabs)
        public async Task<IActionResult> Details(int id, string tab = "resumen")
        {
            if (id <= 0) return RedirectToAction(nameof(Index));

            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(id, includeAll: true);
            if (vehiculo == null) return NotFound();

            var vm = new VehiculoExpedienteViewModel
            {
                Vehiculo = vehiculo,
                Fotos = vehiculo.Fotos.OrderBy(f => f.Orden).ToList(),
                Documentos = vehiculo.Documentos.OrderByDescending(d => d.FechaSubida).ToList(),
                Eventos = vehiculo.Eventos.OrderByDescending(e => e.Fecha).ToList(),
                HistorialPrecios = vehiculo.HistorialPrecios.OrderByDescending(p => p.FechaCambio).ToList(),
                Gastos = vehiculo.Gastos.OrderByDescending(g => g.FechaGasto).ToList(),
                Consignacion = vehiculo.Consignacion,
                TradeIn = vehiculo.TradeIn,
                ProveedoresDisponibles = await _context.Proveedores.OrderBy(p => p.Nombre).ToListAsync(),
                TabActivo = tab
            };
            return View(vm);
        }

        // POST: Subir foto
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubirFoto(int id, List<IFormFile> archivos, string? descripcion)
        {
            if (id <= 0) return NotFound();
            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                if (archivos != null && archivos.Any())
                {
                    foreach (var archivo in archivos)
                    {
                        if (archivo != null && archivo.Length > 0)
                            await _fotoService.SubirAsync(id, archivo, descripcion, userId);
                    }
                    TempData["Success"] = $"{archivos.Count} foto(s) subida(s)";
                }
                else
                {
                    TempData["Error"] = "No se seleccionaron archivos";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id, tab = "fotos" });
        }

        // POST: Eliminar foto
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarFoto(int fotoId, int id)
        {
            if (id <= 0) return NotFound();
            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _fotoService.EliminarAsync(fotoId, userId);
                TempData["Success"] = "Foto eliminada";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id, tab = "fotos" });
        }

        // POST: Establecer portada
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EstablecerPortada(int fotoId, int id)
        {
            if (id <= 0) return NotFound();
            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _fotoService.EstablecerPortadaAsync(fotoId, userId);
                TempData["Success"] = "Portada actualizada";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id, tab = "fotos" });
        }

        // POST: Subir documento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubirDocumento(int id, IFormFile archivo, string tipoDocumento, string? notas, DateTime? fechaEmision, DateTime? fechaVencimiento)
        {
            if (id <= 0) return NotFound();
            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                if (archivo != null && archivo.Length > 0)
                {
                    await _documentoService.SubirAsync(id, archivo, tipoDocumento, notas, fechaEmision, fechaVencimiento, userId);
                    TempData["Success"] = "Documento subido";
                }
                else
                {
                    TempData["Error"] = "No se seleccionó archivo";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id, tab = "documentos" });
        }

        // POST: Eliminar documento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarDocumento(int documentoId, int id)
        {
            if (id <= 0) return NotFound();
            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _documentoService.EliminarAsync(documentoId, userId);
                TempData["Success"] = "Documento eliminado";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id, tab = "documentos" });
        }

        // GET: Descargar foto
        public async Task<IActionResult> DescargarFoto(int id)
        {
            if (id <= 0) return NotFound();
            var foto = await _fotoService.ObtenerPorIdAsync(id);
            if (foto == null) return NotFound();
            var bytes = await _fotoService.ObtenerBytesAsync(id);
            return File(bytes, foto.TipoMime ?? "image/jpeg", foto.NombreOriginal ?? $"foto_{id}.jpg");
        }

        // GET: Descargar documento
        public async Task<IActionResult> DescargarDocumento(int id)
        {
            if (id <= 0) return NotFound();
            var doc = await _documentoService.ObtenerPorIdAsync(id);
            if (doc == null) return NotFound();
            var bytes = await _documentoService.ObtenerBytesAsync(id);
            return File(bytes, doc.TipoMime ?? "application/octet-stream", doc.NombreArchivo);
        }

        // GET: Imprimir documento
        public async Task<IActionResult> ImprimirDocumento(int id, bool autoPrint = false)
        {
            if (id <= 0) return NotFound();
            var doc = await _context.VehiculoDocumentos
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Color)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Sucursal)
                .Include(d => d.Cliente)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doc == null) return NotFound();

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

            string htmlContenido = string.Empty;
            if (!string.IsNullOrEmpty(doc.RutaArchivo))
            {
                var rutaFisica = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    doc.RutaArchivo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                if (System.IO.File.Exists(rutaFisica))
                {
                    var bytes = await System.IO.File.ReadAllBytesAsync(rutaFisica);
                    htmlContenido = Facturapro.Services.Vehiculos.DocumentoHtmlRenderer.ConvertDocxToHtml(bytes);
                }
            }

            var vm = new Facturapro.Models.ViewModels.DocumentoExpedientePrintViewModel
            {
                Documento = doc,
                Vehiculo = doc.Vehiculo,
                Cliente = doc.Cliente,
                Empresa = empresa,
                TituloDocumento = doc.TipoDocumento,
                SlugCategoria = doc.TipoDocumento,
                ColorCategoria = "primary",
                IconoCategoria = "ri-file-text-line",
                HtmlContenido = htmlContenido,
                AutoPrint = autoPrint,
                UrlVolver = Url.Action("Details", new { id = doc.VehiculoId, tab = "documentos" })
            };

            return View("~/Views/VehiculosExpediente/Imprimir.cshtml", vm);
        }

        // POST: Agregar nota
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarNota(int id, string descripcion)
        {
            if (id <= 0) return NotFound();
            if (string.IsNullOrWhiteSpace(descripcion))
            {
                TempData["Error"] = "La nota no puede estar vacía";
                return RedirectToAction(nameof(Details), new { id, tab = "timeline" });
            }
            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _timelineService.RegistrarAsync(
                    id, TipoEventoVehiculo.Nota, userId, descripcion);
                TempData["Success"] = "Nota agregada";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id, tab = "timeline" });
        }
    }
}
