using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VehiculosVentaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoVentaWizardService _wizardService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<VehiculosVentaController> _logger;

        public VehiculosVentaController(
            ApplicationDbContext context,
            IVehiculoVentaWizardService wizardService,
            UserManager<ApplicationUser> userManager,
            ILogger<VehiculosVentaController> logger)
        {
            _context = context;
            _wizardService = wizardService;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>Presenta el recorrido de venta y los accesos a cada etapa.</summary>
        public IActionResult Index() => View();

        // GET: /VehiculosVenta/Cerrar/5
        public async Task<IActionResult> Cerrar(int id, int? clienteId = null)
        {
            if (id <= 0) return RedirectToAction("Index", "VehiculosComercializacion");

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var vm = await _wizardService.PrepararWizardAsync(id, userId);
                if (clienteId.HasValue && vm.ClientesDisponibles.Any(c => c.Id == clienteId.Value))
                    vm.ClienteId = clienteId.Value;
                return View(vm);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Index", "VehiculosComercializacion");
            }
        }

        // POST: /VehiculosVenta/Cerrar
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(45 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 45 * 1024 * 1024)]
        public async Task<IActionResult> Cerrar(VehiculoVentaWizardViewModel model)
        {
            if (model.VehiculoId <= 0) return NotFound();

            var userId = _userManager.GetUserId(User) ?? string.Empty;

            if (model.TieneTradeIn)
            {
                foreach (var error in model.FotosTradeIn.Validar())
                    ModelState.AddModelError($"FotosTradeIn.{error.Campo}", error.Error);
            }
            if (model.PrecioAcordado <= 0)
            {
                ModelState.AddModelError("PrecioAcordado", "El precio de venta acordado debe ser mayor a 0.");
            }

            if (!ModelState.IsValid)
            {
                if (model.TieneTradeIn)
                    ModelState.AddModelError(string.Empty, "Corrige los datos y vuelve a seleccionar las fotos de la parte de pago antes de confirmar.");
                // Recargar listas para la vista
                var recargado = await _wizardService.PrepararWizardAsync(model.VehiculoId, userId);
                model.ClientesDisponibles = recargado.ClientesDisponibles;
                model.VendedoresDisponibles = recargado.VendedoresDisponibles;
                model.FinancierasDisponibles = recargado.FinancierasDisponibles;
                model.MarcasDisponibles = recargado.MarcasDisponibles;
                model.ModelosTradeInDisponibles = recargado.ModelosTradeInDisponibles;
                return View(model);
            }

            var resultado = await _wizardService.ProcesarCierreVentaAsync(model, userId);

            if (!resultado.Success)
            {
                TempData["Error"] = resultado.Mensaje;
                var recargado = await _wizardService.PrepararWizardAsync(model.VehiculoId, userId);
                model.ClientesDisponibles = recargado.ClientesDisponibles;
                model.VendedoresDisponibles = recargado.VendedoresDisponibles;
                model.FinancierasDisponibles = recargado.FinancierasDisponibles;
                model.MarcasDisponibles = recargado.MarcasDisponibles;
                model.ModelosTradeInDisponibles = recargado.ModelosTradeInDisponibles;
                return View(model);
            }

            TempData["Success"] = "¡Venta vehicular formalizada y registrada exitosamente!";
            return RedirectToAction(nameof(Exito), new { facturaId = resultado.FacturaId });
        }

        // GET: /VehiculosVenta/Exito?facturaId=12
        public async Task<IActionResult> Exito(int facturaId)
        {
            if (facturaId <= 0) return RedirectToAction("Index", "VehiculosComercializacion");

            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas).ThenInclude(l => l.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(f => f.Lineas).ThenInclude(l => l.Vehiculo).ThenInclude(v => v!.Modelo)
                .FirstOrDefaultAsync(f => f.Id == facturaId);

            if (factura == null) return NotFound();

            var lineaVehiculo = factura.Lineas?.FirstOrDefault(l => l.VehiculoId.HasValue);
            var vehiculo = lineaVehiculo?.Vehiculo;

            List<VehiculoDocumento> documentos = new();
            if (vehiculo != null)
            {
                documentos = await _context.VehiculoDocumentos
                    .Where(d => d.VehiculoId == vehiculo.Id)
                    .OrderByDescending(d => d.FechaSubida)
                    .ToListAsync();
            }

            // Buscar si hubo trade-in asociado
            var tradeIn = vehiculo != null
                ? await _context.VehiculoTradeIns
                    .Include(t => t.Vehiculo)
                    .FirstOrDefaultAsync(t => t.AplicadoAVehiculoNuevoId == vehiculo.Id)
                : null;

            ViewBag.Factura = factura;
            ViewBag.Vehiculo = vehiculo;
            ViewBag.Documentos = documentos;
            ViewBag.TradeIn = tradeIn;

            return View();
        }
    }
}
