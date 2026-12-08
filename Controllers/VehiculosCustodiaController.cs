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
    public class VehiculosCustodiaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoCustodiaService _custodiaService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosCustodiaController(
            ApplicationDbContext context,
            IVehiculoCustodiaService custodiaService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _custodiaService = custodiaService;
            _userManager = userManager;
        }

        // GET: /VehiculosCustodia
        public async Task<IActionResult> Index(int? financieraId, int? almacenId, string? estado, string? busqueda)
        {
            var vm = await _custodiaService.ObtenerDashboardAsync(financieraId, almacenId, estado, busqueda);
            return View(vm);
        }

        // GET: /VehiculosCustodia/Recepcion
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Recepcion(int? vehiculoId)
        {
            var model = new CustodiaRecepcionViewModel
            {
                FechaIngreso = DateTime.Now,
                FechaVencimientoGracia = DateTime.Now.AddDays(15),
                MotorEnciende = true,
                CondicionMecanica = "Operativo",
                NivelCombustible = "UnCuarto",
                TieneLlaveOriginal = true
            };

            if (vehiculoId.HasValue)
            {
                var vehiculo = await _context.Vehiculos
                    .Include(v => v.Marca)
                    .Include(v => v.Modelo)
                    .Include(v => v.Color)
                    .Include(v => v.Almacen)
                    .FirstOrDefaultAsync(v => v.Id == vehiculoId.Value);

                if (vehiculo != null)
                {
                    model.VehiculoExistenteId = vehiculo.Id;
                    model.VIN = vehiculo.VIN;
                    model.Placa = vehiculo.Placa;
                    model.MarcaId = vehiculo.MarcaId;
                    model.ModeloId = vehiculo.ModeloId;
                    model.Anio = vehiculo.Anio;
                    model.ColorId = vehiculo.ColorId;
                    model.Transmision = vehiculo.Transmision;
                    model.Combustible = vehiculo.Combustible;
                    model.Kilometraje = vehiculo.Kilometraje;
                    model.AlmacenId = vehiculo.AlmacenId;
                    model.Fila = vehiculo.Fila;
                    model.Posicion = vehiculo.Posicion;
                }
            }

            await CargarListasAuxiliaresAsync(model);
            return View(model);
        }

        // POST: /VehiculosCustodia/Recepcion
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        [RequestSizeLimit(45 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 45 * 1024 * 1024)]
        public async Task<IActionResult> Recepcion(CustodiaRecepcionViewModel model)
        {
            var camposFotos = new Dictionary<string, string>
            {
                ["Frente"] = nameof(model.FotoExteriorFrenteFile), ["Trasera"] = nameof(model.FotoExteriorTraseraFile),
                ["LateralIzquierdo"] = nameof(model.FotoExteriorLateralIzqFile), ["LateralDerecho"] = nameof(model.FotoExteriorLateralDerFile),
                ["Tablero"] = nameof(model.FotoInteriorTableroFile), ["Asientos"] = nameof(model.FotoInteriorAsientosFile), ["Motor"] = nameof(model.FotoMotorFile)
            };
            foreach (var error in model.FotosCondicion().Validar())
                ModelState.AddModelError(camposFotos[error.Campo], error.Error);
            if (model.FechaVencimientoGracia.Date < model.FechaIngreso.Date)
                ModelState.AddModelError(nameof(model.FechaVencimientoGracia), "La fecha límite no puede ser anterior al ingreso.");
            if (string.IsNullOrWhiteSpace(model.VIN) || model.VIN.Trim().Length != 17)
            {
                ModelState.AddModelError("VIN", "El VIN debe tener exactamente 17 caracteres.");
            }

            if (model.FinancieraId <= 0)
            {
                ModelState.AddModelError("FinancieraId", "Debe seleccionar una financiera.");
            }

            if (model.AlmacenId <= 0)
            {
                ModelState.AddModelError("AlmacenId", "Debe seleccionar un patio/almacén.");
            }

            if (!ModelState.IsValid)
            {
                await CargarListasAuxiliaresAsync(model);
                return View(model);
            }

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var registro = await _custodiaService.RegistrarRecepcionCustodiaAsync(model, userId);
                TempData["Success"] = $"Vehículo en custodia registrado exitosamente. Número de Caso: {registro.NumeroCasoExpediente ?? "S/N"}.";
                return RedirectToAction(nameof(Details), new { id = registro.Id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al registrar vehículo en custodia: {ex.Message}";
                await CargarListasAuxiliaresAsync(model);
                return View(model);
            }
        }

        // GET: /VehiculosCustodia/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var registro = await _custodiaService.ObtenerPorIdAsync(id);
            if (registro == null) return NotFound();

            ViewBag.Almacenes = await _context.Almacenes.Where(a => a.Activo).ToListAsync();
            return View(registro);
        }

        // POST: /VehiculosCustodia/PasarAVenta
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> PasarAVenta(int custodiaId, decimal precioVenta, decimal? precioCompra)
        {
            if (precioVenta <= 0)
            {
                TempData["Error"] = "El precio de venta debe ser mayor a 0.";
                return RedirectToAction(nameof(Details), new { id = custodiaId });
            }

            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var ok = await _custodiaService.PasarAVentaAsync(custodiaId, precioVenta, precioCompra, userId);
            if (ok)
            {
                TempData["Success"] = "¡El vehículo ha sido liberado de custodia y puesto a la venta en el dealer con éxito!";
            }
            else
            {
                TempData["Error"] = "No se pudo realizar el pase a venta.";
            }

            return RedirectToAction(nameof(Details), new { id = custodiaId });
        }

        // POST: /VehiculosCustodia/Devolver
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Devolver(int custodiaId, string? observaciones)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var ok = await _custodiaService.RegistrarDevolucionAsync(custodiaId, observaciones, userId);
            if (ok)
            {
                TempData["Success"] = "Devolución del vehículo al propietario registrada exitosamente.";
            }
            else
            {
                TempData["Error"] = "No se pudo registrar la devolución.";
            }

            return RedirectToAction(nameof(Details), new { id = custodiaId });
        }

        // POST: /VehiculosCustodia/ReubicarPatio
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> ReubicarPatio(int custodiaId, int almacenId, string? fila, string? posicion)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var ok = await _custodiaService.ReubicarPatioAsync(custodiaId, almacenId, fila, posicion, userId);
            if (ok)
            {
                TempData["Success"] = "Ubicación en patio actualizada.";
            }
            else
            {
                TempData["Error"] = "No se pudo actualizar la ubicación.";
            }

            return RedirectToAction(nameof(Details), new { id = custodiaId });
        }

        // GET: /VehiculosCustodia/ActaRecepcion/5
        public async Task<IActionResult> ActaRecepcion(int id)
        {
            var registro = await _custodiaService.ObtenerPorIdAsync(id);
            if (registro == null) return NotFound();

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            ViewBag.Empresa = empresa;
            return View(registro);
        }

        private async Task CargarListasAuxiliaresAsync(CustodiaRecepcionViewModel model)
        {
            model.MarcasDisponibles = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            model.ModelosDisponibles = await _context.Modelos.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            model.ColoresDisponibles = await _context.Colores.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
            model.FinancierasDisponibles = await _context.Financieras.Where(f => f.Activo).OrderBy(f => f.Nombre).ToListAsync();
            model.AlmacenesDisponibles = await _context.Almacenes.Where(a => a.Activo).OrderBy(a => a.Nombre).ToListAsync();
        }
    }
}
