using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Comisiones;
using Facturapro.Services.Contabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Pagos en lote de comisiones.
    /// </summary>
    [Authorize(Roles = "Admin,Gerente")]
    public class ComisionesPagosController : Controller
    {
        private readonly IComisionPagoService _pagoService;
        private readonly IComisionService _comisionService;
        private readonly IComisionReglaService _reglaService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IAsientoExtendidoService _asientoExt;
        private readonly ILogger<ComisionesPagosController> _logger;

        public ComisionesPagosController(
            IComisionPagoService pagoService,
            IComisionService comisionService,
            IComisionReglaService reglaService,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IAsientoExtendidoService asientoExt,
            ILogger<ComisionesPagosController> logger)
        {
            _pagoService = pagoService;
            _comisionService = comisionService;
            _reglaService = reglaService;
            _userManager = userManager;
            _context = context;
            _asientoExt = asientoExt;
            _logger = logger;
        }

        public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta, string? vendedorUsuarioId)
        {
            var pagos = await _pagoService.ListarPagosAsync(desde, hasta, vendedorUsuarioId);
            var vm = new ComisionPagoListViewModel
            {
                Pagos = pagos.Select(p => new ComisionPagoViewModel
                {
                    Id = p.Id,
                    FechaPago = p.FechaPago,
                    MetodoPago = p.MetodoPago,
                    Referencia = p.Referencia,
                    VendedorUsuarioId = p.VendedorUsuarioId,
                    VendedorNombre = p.Vendedor?.NombreCompleto ?? p.VendedorUsuarioId,
                    MontoTotal = p.MontoTotal,
                    CantidadComisiones = p.Comisiones?.Count ?? 0
                }).ToList(),
                Desde = desde,
                Hasta = hasta,
                VendedorUsuarioId = vendedorUsuarioId,
                MontoTotalPeriodo = pagos.Sum(p => p.MontoTotal)
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Create([FromForm] string ids)
        {
            var listaIds = (ids ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .ToList();
            if (!listaIds.Any())
            {
                TempData["Error"] = "Debe seleccionar al menos una comisión.";
                return RedirectToAction("Index", "ComisionesCalculos");
            }

            // Traer las comisiones para mostrar el form
            var calculos = await _context.ComisionCalculos
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(c => c.Factura)
                .Include(c => c.Vendedor)
                .Where(c => listaIds.Contains(c.Id) && c.Estado == EstadoComision.Pendiente)
                .ToListAsync();

            if (!calculos.Any())
            {
                TempData["Error"] = "Ninguna de las comisiones seleccionadas está en estado Pendiente.";
                return RedirectToAction("Index", "ComisionesCalculos");
            }

            var vendedorId = calculos.First().VendedorUsuarioId;
            if (calculos.Any(c => c.VendedorUsuarioId != vendedorId))
            {
                TempData["Error"] = "Todas las comisiones del pago deben ser del mismo vendedor.";
                return RedirectToAction("Index", "ComisionesCalculos");
            }

            var vm = new ComisionPagoViewModel
            {
                FechaPago = DateTime.Today,
                MetodoPago = "Transferencia",
                VendedorUsuarioId = vendedorId,
                VendedorNombre = calculos.First().Vendedor?.NombreCompleto ?? vendedorId,
                MontoTotal = calculos.Sum(c => c.MontoComision),
                CantidadComisiones = calculos.Count,
                ComisionCalculoIds = listaIds,
                ComisionesSeleccionadas = calculos.Select(c => new ComisionCalculoViewModel
                {
                    Id = c.Id,
                    FacturaId = c.FacturaId,
                    NumeroFactura = c.Factura?.NumeroFactura,
                    Ecnf = c.Factura?.eNCF,
                    VehiculoId = c.VehiculoId,
                    VehiculoResumen = c.Vehiculo != null ? $"{c.Vehiculo.Marca?.Nombre} {c.Vehiculo.Modelo?.Nombre} {c.Vehiculo.Anio}" : null,
                    VendedorUsuarioId = c.VendedorUsuarioId,
                    VendedorNombre = c.Vendedor?.NombreCompleto ?? c.VendedorUsuarioId,
                    PrecioBase = c.PrecioBase,
                    PorcentajeAplicado = c.PorcentajeAplicado,
                    MontoComision = c.MontoComision,
                    Estado = c.Estado,
                    FechaCalculo = c.FechaCalculo
                }).ToList()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Create(ComisionPagoViewModel vm)
        {
            if (!vm.ComisionCalculoIds.Any())
            {
                TempData["Error"] = "Debe seleccionar al menos una comisión.";
                return RedirectToAction("Index", "ComisionesCalculos");
            }
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                TempData["Error"] = "Usuario no identificado.";
                return RedirectToAction("Index", "ComisionesCalculos");
            }
            try
            {
                var pago = new ComisionPago
                {
                    FechaPago = vm.FechaPago,
                    MetodoPago = vm.MetodoPago,
                    Referencia = vm.Referencia,
                    Notas = vm.Notas
                };
                var pagoCreado = await _comisionService.PagarLoteAsync(vm.ComisionCalculoIds, pago, userId);

                // Hook contable: genera el asiento D Gasto Comisión / C Caja-Banco
                try
                {
                    await _asientoExt.GenerarAsientoDeComisionAsync(pagoCreado.Id);
                }
                catch (Exception exAsiento)
                {
                    _logger.LogWarning(exAsiento, "No se pudo generar el asiento contable del pago de comisión #{Id}", pagoCreado.Id);
                }

                TempData["Success"] = $"Pago #{pagoCreado.Id} registrado por RD${pagoCreado.MontoTotal:N2}.";
                return RedirectToAction(nameof(Details), new { id = pagoCreado.Id });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Create), new { ids = string.Join(",", vm.ComisionCalculoIds) });
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            var pago = await _pagoService.ObtenerPagoAsync(id);
            if (pago == null) return NotFound();

            var comisiones = await _pagoService.ObtenerComisionesDelPagoAsync(id);
            var vm = new ComisionPagoViewModel
            {
                Id = pago.Id,
                FechaPago = pago.FechaPago,
                MetodoPago = pago.MetodoPago,
                Referencia = pago.Referencia,
                Notas = pago.Notas,
                VendedorUsuarioId = pago.VendedorUsuarioId,
                VendedorNombre = pago.Vendedor?.NombreCompleto ?? pago.VendedorUsuarioId,
                MontoTotal = pago.MontoTotal,
                CantidadComisiones = pago.Comisiones?.Count ?? 0,
                ComisionesSeleccionadas = comisiones.Select(c => new ComisionCalculoViewModel
                {
                    Id = c.Id,
                    FacturaId = c.FacturaId,
                    NumeroFactura = c.Factura?.NumeroFactura,
                    Ecnf = c.Factura?.eNCF,
                    VehiculoId = c.VehiculoId,
                    VehiculoResumen = c.Vehiculo != null ? $"{c.Vehiculo.Marca?.Nombre} {c.Vehiculo.Modelo?.Nombre} {c.Vehiculo.Anio}" : null,
                    PrecioBase = c.PrecioBase,
                    PorcentajeAplicado = c.PorcentajeAplicado,
                    MontoComision = c.MontoComision,
                    Estado = c.Estado,
                    FechaCalculo = c.FechaCalculo
                }).ToList()
            };
            return View(vm);
        }
    }
}
