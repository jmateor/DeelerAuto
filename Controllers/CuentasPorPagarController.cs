using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class CuentasPorPagarController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Models.ApplicationUser> _userManager;
        private readonly Services.Contabilidad.IContabilidadService _contabilidadService;

        public CuentasPorPagarController(ApplicationDbContext context, UserManager<Models.ApplicationUser> userManager, Services.Contabilidad.IContabilidadService contabilidadService)
        {
            _context = context;
            _userManager = userManager;
            _contabilidadService = contabilidadService;
        }

        public async Task<IActionResult> Index(string? estado, string? proveedor, DateTime? desde, DateTime? hasta)
        {
            var query = _context.CuentasPorPagar
                .Include(c => c.Proveedor)
                .Include(c => c.Compra)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(c => c.Estado == estado);

            if (!string.IsNullOrEmpty(proveedor))
                query = query.Where(c => c.Proveedor != null && c.Proveedor.Nombre.Contains(proveedor));

            if (desde.HasValue)
                query = query.Where(c => c.FechaEmision >= desde.Value);

            if (hasta.HasValue)
                query = query.Where(c => c.FechaEmision <= hasta.Value);

            var cuentas = await query.OrderByDescending(c => c.FechaEmision).ToListAsync();

            // Actualizar estados vencidos
            foreach (var c in cuentas.Where(c => c.Estado != "Pagado" && c.FechaVencimiento.Date < DateTime.Now.Date))
            {
                c.Estado = "Vencido";
            }

            ViewBag.TotalPendiente = cuentas.Where(c => c.Estado == "Pendiente" || c.Estado == "Parcial").Sum(c => c.SaldoPendiente);
            ViewBag.TotalVencido = cuentas.Where(c => c.Estado == "Vencido").Sum(c => c.SaldoPendiente);
            ViewBag.TotalPagado = cuentas.Where(c => c.Estado == "Pagado").Sum(c => c.MontoPagado);

            return View(cuentas);
        }

        public async Task<IActionResult> Details(int id)
        {
            var cuenta = await _context.CuentasPorPagar
                .Include(c => c.Proveedor)
                .Include(c => c.Compra)
                .Include(c => c.Pagos)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cuenta == null) return NotFound();
            return View(cuenta);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarPago(int cuentaId, decimal monto, string metodoPago, string? numeroReferencia, string? notas)
        {
            if (monto <= 0)
            {
                TempData["ErrorMessage"] = "El monto del pago debe ser mayor a cero.";
                return RedirectToAction(nameof(Details), new { id = cuentaId });
            }

            var cuenta = await _context.CuentasPorPagar
                .Include(c => c.Pagos)
                .FirstOrDefaultAsync(c => c.Id == cuentaId);

            if (cuenta == null) return NotFound();

            if (monto > cuenta.SaldoPendiente)
            {
                TempData["ErrorMessage"] = $"El monto excede el saldo pendiente ({cuenta.SaldoPendiente:C}).";
                return RedirectToAction(nameof(Details), new { id = cuentaId });
            }

            var user = await _userManager.GetUserAsync(User);

            var pago = new PagoCuentaPorPagar
            {
                CuentaPorPagarId = cuentaId,
                Monto = monto,
                MetodoPago = metodoPago,
                NumeroReferencia = numeroReferencia,
                Notas = notas,
                FechaPago = DateTime.Now,
                UsuarioId = user?.Id ?? string.Empty
            };

            cuenta.MontoPagado += monto;
            cuenta.Estado = cuenta.SaldoPendiente <= 0 ? "Pagado" : "Parcial";

            _context.PagosCuentasPorPagar.Add(pago);
            await _context.SaveChangesAsync();

            await _contabilidadService.GenerarAsientoDePagoAsync(cuentaId, monto);

            TempData["SuccessMessage"] = "Pago registrado correctamente.";
            return RedirectToAction(nameof(Details), new { id = cuentaId });
        }
    }
}
