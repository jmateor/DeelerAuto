using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Comisiones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Listado de comisiones calculadas con filtros.
    /// </summary>
    [Authorize(Roles = "Admin,Gerente,Vendedor")]
    public class ComisionesCalculosController : Controller
    {
        private readonly IComisionService _comisionService;
        private readonly IComisionReglaService _reglaService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ComisionesCalculosController(
            IComisionService comisionService,
            IComisionReglaService reglaService,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _comisionService = comisionService;
            _reglaService = reglaService;
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index(ComisionFiltroViewModel filtro)
        {
            if (filtro.Page < 1) filtro.Page = 1;
            if (filtro.PageSize < 1) filtro.PageSize = 50;

            // Vendedor: solo ve sus propias comisiones
            var user = await _userManager.GetUserAsync(User);
            var esVendedor = User.IsInRole("Vendedor") && !User.IsInRole("Admin") && !User.IsInRole("Gerente");
            string? vendedorRestringido = null;
            if (esVendedor && user != null)
            {
                vendedorRestringido = user.Id;
                filtro.VendedorUsuarioId = user.Id;
            }
            filtro.EsVendedor = esVendedor;
            filtro.Vendedores = await _reglaService.ListarVendedoresAsync();

            // Total (para paginación)
            var qCount = _context.ComisionCalculos.AsQueryable();
            if (!string.IsNullOrEmpty(vendedorRestringido)) qCount = qCount.Where(c => c.VendedorUsuarioId == vendedorRestringido);
            else if (!string.IsNullOrEmpty(filtro.VendedorUsuarioId)) qCount = qCount.Where(c => c.VendedorUsuarioId == filtro.VendedorUsuarioId);
            if (filtro.Estado.HasValue) qCount = qCount.Where(c => c.Estado == filtro.Estado.Value);
            if (filtro.Desde.HasValue) qCount = qCount.Where(c => c.FechaCalculo >= filtro.Desde.Value);
            if (filtro.Hasta.HasValue) qCount = qCount.Where(c => c.FechaCalculo < filtro.Hasta.Value.Date.AddDays(1));
            filtro.Total = await qCount.CountAsync();

            var calculos = await _comisionService.ListarCalculosAsync(filtro, vendedorRestringido);
            filtro.Calculos = calculos.Select(c => new ComisionCalculoViewModel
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
                FechaCalculo = c.FechaCalculo,
                FechaCancelacion = c.FechaCancelacion,
                MotivoCancelacion = c.MotivoCancelacion,
                DetalleCalculo = c.DetalleCalculo
            }).ToList();

            return View(filtro);
        }

        public async Task<IActionResult> Details(int id)
        {
            var calc = await _comisionService.ObtenerCalculoAsync(id);
            if (calc == null) return NotFound();

            var vm = new ComisionCalculoViewModel
            {
                Id = calc.Id,
                FacturaId = calc.FacturaId,
                NumeroFactura = calc.Factura?.NumeroFactura,
                Ecnf = calc.Factura?.eNCF,
                VehiculoId = calc.VehiculoId,
                VehiculoResumen = calc.Vehiculo != null
                    ? $"{calc.Vehiculo.Marca?.Nombre} {calc.Vehiculo.Modelo?.Nombre} {calc.Vehiculo.Anio} (VIN: {calc.Vehiculo.VIN})"
                    : null,
                VendedorUsuarioId = calc.VendedorUsuarioId,
                VendedorNombre = calc.Vendedor?.NombreCompleto ?? calc.VendedorUsuarioId,
                PrecioBase = calc.PrecioBase,
                PorcentajeAplicado = calc.PorcentajeAplicado,
                MontoComision = calc.MontoComision,
                Estado = calc.Estado,
                FechaCalculo = calc.FechaCalculo,
                FechaCancelacion = calc.FechaCancelacion,
                MotivoCancelacion = calc.MotivoCancelacion,
                DetalleCalculo = calc.DetalleCalculo
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Recalcular(int facturaId)
        {
            var userId = _userManager.GetUserId(User);
            var calculos = await _comisionService.CalcularParaFacturaAsync(facturaId, userId);
            TempData["Success"] = $"Se recalcularon {calculos.Count} comisión(es).";
            return RedirectToAction(nameof(Index));
        }
    }
}
