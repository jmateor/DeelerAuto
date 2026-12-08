using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Facturapro.Controllers
{
    [Authorize]
    public class ContabilidadController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Models.ApplicationUser> _userManager;

        public ContabilidadController(ApplicationDbContext context, UserManager<Models.ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Contabilidad/PlanCuentas
        public async Task<IActionResult> PlanCuentas()
        {
            var cuentas = await _context.CuentasContables
                .Include(c => c.CuentaPadre)
                .Where(c => c.Activo)
                .OrderBy(c => c.Codigo)
                .ToListAsync();

            return View(cuentas);
        }

        // GET: Contabilidad/CreateCuenta
        public async Task<IActionResult> CreateCuenta()
        {
            await CargarCuentasPadreAsync();
            return View(new CuentaContable { Activo = true });
        }

        // POST: Contabilidad/CreateCuenta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCuenta([Bind("Codigo,Nombre,Tipo,Nivel,CuentaPadreId,Saldo,Activo")] CuentaContable cuenta)
        {
            if (await _context.CuentasContables.AnyAsync(c => c.Codigo == cuenta.Codigo))
            {
                ModelState.AddModelError("Codigo", "Ya existe una cuenta con este código.");
            }

            if (ModelState.IsValid)
            {
                _context.CuentasContables.Add(cuenta);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Cuenta contable creada correctamente.";
                return RedirectToAction(nameof(PlanCuentas));
            }

            await CargarCuentasPadreAsync(cuenta.CuentaPadreId);
            return View(cuenta);
        }

        // GET: Contabilidad/EditCuenta/5
        public async Task<IActionResult> EditCuenta(int? id)
        {
            if (id == null) return NotFound();

            var cuenta = await _context.CuentasContables.FindAsync(id);
            if (cuenta == null) return NotFound();

            await CargarCuentasPadreAsync(cuenta.CuentaPadreId);
            return View(cuenta);
        }

        // POST: Contabilidad/EditCuenta/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCuenta(int id, [Bind("Id,Codigo,Nombre,Tipo,Nivel,CuentaPadreId,Saldo,Activo")] CuentaContable cuenta)
        {
            if (id != cuenta.Id) return NotFound();

            if (await _context.CuentasContables.AnyAsync(c => c.Codigo == cuenta.Codigo && c.Id != id))
            {
                ModelState.AddModelError("Codigo", "Ya existe otra cuenta con este código.");
            }

            if (ModelState.IsValid)
            {
                _context.Update(cuenta);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Cuenta contable actualizada correctamente.";
                return RedirectToAction(nameof(PlanCuentas));
            }

            await CargarCuentasPadreAsync(cuenta.CuentaPadreId);
            return View(cuenta);
        }

        // GET: Contabilidad/Diario
        public async Task<IActionResult> Diario(DateTime? desde, DateTime? hasta, TipoAsientoContable? tipo, string? buscar)
        {
            var query = _context.AsientosContables
                .Include(a => a.Lineas)
                .ThenInclude(l => l.CuentaContable)
                .AsNoTracking()
                .AsQueryable();

            if (desde.HasValue)
                query = query.Where(a => a.Fecha >= desde.Value);

            if (hasta.HasValue)
                query = query.Where(a => a.Fecha <= hasta.Value.AddDays(1).AddSeconds(-1));

            if (tipo.HasValue)
                query = query.Where(a => a.Tipo == tipo.Value);

            if (!string.IsNullOrEmpty(buscar))
                query = query.Where(a => a.Concepto.Contains(buscar) || a.NumeroAsiento.Contains(buscar));

            var asientos = await query.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id).ToListAsync();

            ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
            ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
            ViewBag.Tipo = tipo;
            ViewBag.Buscar = buscar;
            ViewBag.TotalDebito = asientos.Sum(a => a.TotalDebito);
            ViewBag.TotalCredito = asientos.Sum(a => a.TotalCredito);

            return View(asientos);
        }

        // GET: Contabilidad/Mayor
        public async Task<IActionResult> Mayor(int? cuentaId, DateTime? desde, DateTime? hasta)
        {
            if (cuentaId.HasValue)
            {
                var cuenta = await _context.CuentasContables
                    .Include(c => c.CuentaPadre)
                    .FirstOrDefaultAsync(c => c.Id == cuentaId.Value);

                if (cuenta == null) return NotFound();

                var lineasQuery = _context.AsientosContablesLineas
                    .Include(l => l.AsientoContable)
                    .Include(l => l.CuentaContable)
                    .Where(l => l.CuentaContableId == cuentaId.Value)
                    .AsNoTracking()
                    .AsQueryable();

                if (desde.HasValue)
                    lineasQuery = lineasQuery.Where(l => l.AsientoContable != null && l.AsientoContable.Fecha >= desde.Value);

                if (hasta.HasValue)
                    lineasQuery = lineasQuery.Where(l => l.AsientoContable != null && l.AsientoContable.Fecha <= hasta.Value.AddDays(1).AddSeconds(-1));

                var lineas = await lineasQuery.OrderBy(l => l.AsientoContable!.Fecha).ThenBy(l => l.Id).ToListAsync();

                decimal saldoAcumulado = 0;
                var lineasConSaldo = lineas.Select(l =>
                {
                    var movimiento = cuenta.Tipo switch
                    {
                        TipoCuentaContable.Activo or TipoCuentaContable.Gasto => l.Debito - l.Credito,
                        _ => l.Credito - l.Debito
                    };
                    saldoAcumulado += movimiento;
                    return new { Linea = l, Saldo = saldoAcumulado };
                }).ToList();

                ViewBag.Cuenta = cuenta;
                ViewBag.LineasConSaldo = lineasConSaldo;
                ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
                ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
                ViewBag.SaldoInicial = cuenta.Saldo - saldoAcumulado;

                return View("MayorDetalle");
            }
            else
            {
                // Resumen de todas las cuentas
                var cuentas = await _context.CuentasContables
                    .Where(c => c.Activo)
                    .OrderBy(c => c.Codigo)
                    .ToListAsync();

                var resumen = new List<MayorResumenItemViewModel>();
                foreach (var c in cuentas)
                {
                    var lineas = await _context.AsientosContablesLineas
                        .Where(l => l.CuentaContableId == c.Id)
                        .AsNoTracking()
                        .ToListAsync();

                    var totalDebito = lineas.Sum(l => l.Debito);
                    var totalCredito = lineas.Sum(l => l.Credito);

                    resumen.Add(new MayorResumenItemViewModel
                    {
                        Cuenta = c,
                        TotalDebito = totalDebito,
                        TotalCredito = totalCredito,
                        Movimiento = c.Tipo switch
                        {
                            TipoCuentaContable.Activo or TipoCuentaContable.Gasto => totalDebito - totalCredito,
                            _ => totalCredito - totalDebito
                        }
                    });
                }

                return View("MayorResumen", resumen);
            }
        }

        // GET: Contabilidad/AsientoCreate
        public async Task<IActionResult> AsientoCreate()
        {
            await CargarCuentasActivasAsync();
            return View(new AsientoContable { Fecha = DateTime.Now, Tipo = TipoAsientoContable.Manual });
        }

        // POST: Contabilidad/AsientoCreate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsientoCreate([Bind("Fecha,Concepto,Tipo")] AsientoContable asiento, string lineasJson)
        {
            var lineas = JsonSerializer.Deserialize<List<AsientoLineaViewModel>>(lineasJson) ?? new List<AsientoLineaViewModel>();

            if (!lineas.Any())
                ModelState.AddModelError("", "El asiento debe tener al menos una línea.");

            var totalDebito = lineas.Sum(l => l.Debito);
            var totalCredito = lineas.Sum(l => l.Credito);

            if (totalDebito != totalCredito)
                ModelState.AddModelError("", $"El asiento no cuadra. Débito: {totalDebito:C} | Crédito: {totalCredito:C}");

            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);

                var fechaHoy = DateTime.Now;
                var ultimo = await _context.AsientosContables
                    .Where(a => a.NumeroAsiento.StartsWith($"AST-{fechaHoy:yyyyMMdd}"))
                    .OrderByDescending(a => a.NumeroAsiento)
                    .Select(a => a.NumeroAsiento)
                    .FirstOrDefaultAsync();

                int secuencia = 1;
                if (ultimo != null)
                {
                    var partes = ultimo.Split('-');
                    if (partes.Length == 3 && int.TryParse(partes[2], out int ult))
                        secuencia = ult + 1;
                }

                asiento.NumeroAsiento = $"AST-{fechaHoy:yyyyMMdd}-{secuencia:D4}";
                asiento.TotalDebito = totalDebito;
                asiento.TotalCredito = totalCredito;
                asiento.UsuarioId = user?.Id;
                asiento.FechaCreacion = DateTime.Now;
                asiento.Lineas = lineas.Select(l => new AsientoContableLinea
                {
                    CuentaContableId = l.CuentaContableId,
                    Descripcion = l.Descripcion,
                    Debito = l.Debito,
                    Credito = l.Credito
                }).ToList();

                _context.AsientosContables.Add(asiento);
                await _context.SaveChangesAsync();

                // Actualizar saldos
                foreach (var linea in asiento.Lineas)
                {
                    var cuenta = await _context.CuentasContables.FindAsync(linea.CuentaContableId);
                    if (cuenta == null) continue;

                    cuenta.Saldo = cuenta.Tipo switch
                    {
                        TipoCuentaContable.Activo or TipoCuentaContable.Gasto => cuenta.Saldo + linea.Debito - linea.Credito,
                        TipoCuentaContable.Pasivo or TipoCuentaContable.Patrimonio or TipoCuentaContable.Ingreso => cuenta.Saldo + linea.Credito - linea.Debito,
                        _ => cuenta.Saldo
                    };
                    _context.CuentasContables.Update(cuenta);
                }
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Asiento contable creado correctamente.";
                return RedirectToAction(nameof(Diario));
            }

            await CargarCuentasActivasAsync();
            return View(asiento);
        }

        // GET: Contabilidad/AsientoEdit/5
        public async Task<IActionResult> AsientoEdit(int? id)
        {
            if (id == null) return NotFound();

            var asiento = await _context.AsientosContables
                .Include(a => a.Lineas)
                .ThenInclude(l => l.CuentaContable)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asiento == null) return NotFound();

            if (asiento.Tipo != TipoAsientoContable.Manual)
            {
                TempData["ErrorMessage"] = "Solo los asientos manuales pueden editarse.";
                return RedirectToAction(nameof(Diario));
            }

            await CargarCuentasActivasAsync();
            return View(asiento);
        }

        // POST: Contabilidad/AsientoEdit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsientoEdit(int id, [Bind("Id,Fecha,Concepto")] AsientoContable asiento, string lineasJson)
        {
            if (id != asiento.Id) return NotFound();

            var existente = await _context.AsientosContables
                .Include(a => a.Lineas)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (existente == null) return NotFound();
            if (existente.Tipo != TipoAsientoContable.Manual)
            {
                TempData["ErrorMessage"] = "Solo los asientos manuales pueden editarse.";
                return RedirectToAction(nameof(Diario));
            }

            var lineas = JsonSerializer.Deserialize<List<AsientoLineaViewModel>>(lineasJson) ?? new List<AsientoLineaViewModel>();

            if (!lineas.Any())
                ModelState.AddModelError("", "El asiento debe tener al menos una línea.");

            var totalDebito = lineas.Sum(l => l.Debito);
            var totalCredito = lineas.Sum(l => l.Credito);

            if (totalDebito != totalCredito)
                ModelState.AddModelError("", $"El asiento no cuadra. Débito: {totalDebito:C} | Crédito: {totalCredito:C}");

            if (ModelState.IsValid)
            {
                // Revertir saldos anteriores
                foreach (var linea in existente.Lineas)
                {
                    var cuenta = await _context.CuentasContables.FindAsync(linea.CuentaContableId);
                    if (cuenta == null) continue;

                    cuenta.Saldo = cuenta.Tipo switch
                    {
                        TipoCuentaContable.Activo or TipoCuentaContable.Gasto => cuenta.Saldo - linea.Debito + linea.Credito,
                        TipoCuentaContable.Pasivo or TipoCuentaContable.Patrimonio or TipoCuentaContable.Ingreso => cuenta.Saldo - linea.Credito + linea.Debito,
                        _ => cuenta.Saldo
                    };
                    _context.CuentasContables.Update(cuenta);
                }

                // Eliminar líneas viejas
                _context.AsientosContablesLineas.RemoveRange(existente.Lineas);

                existente.Fecha = asiento.Fecha;
                existente.Concepto = asiento.Concepto;
                existente.TotalDebito = totalDebito;
                existente.TotalCredito = totalCredito;
                existente.Lineas = lineas.Select(l => new AsientoContableLinea
                {
                    CuentaContableId = l.CuentaContableId,
                    Descripcion = l.Descripcion,
                    Debito = l.Debito,
                    Credito = l.Credito
                }).ToList();

                await _context.SaveChangesAsync();

                // Aplicar nuevos saldos
                foreach (var linea in existente.Lineas)
                {
                    var cuenta = await _context.CuentasContables.FindAsync(linea.CuentaContableId);
                    if (cuenta == null) continue;

                    cuenta.Saldo = cuenta.Tipo switch
                    {
                        TipoCuentaContable.Activo or TipoCuentaContable.Gasto => cuenta.Saldo + linea.Debito - linea.Credito,
                        TipoCuentaContable.Pasivo or TipoCuentaContable.Patrimonio or TipoCuentaContable.Ingreso => cuenta.Saldo + linea.Credito - linea.Debito,
                        _ => cuenta.Saldo
                    };
                    _context.CuentasContables.Update(cuenta);
                }
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Asiento contable actualizado correctamente.";
                return RedirectToAction(nameof(Diario));
            }

            await CargarCuentasActivasAsync();
            return View(existente);
        }

        // GET: Contabilidad/AsientoDetails/5
        public async Task<IActionResult> AsientoDetails(int? id)
        {
            if (id == null) return NotFound();

            var asiento = await _context.AsientosContables
                .Include(a => a.Lineas)
                .ThenInclude(l => l.CuentaContable)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asiento == null) return NotFound();
            return View(asiento);
        }

        private async Task CargarCuentasPadreAsync(int? seleccionada = null)
        {
            var cuentas = await _context.CuentasContables
                .Where(c => c.Activo && c.Nivel == 1)
                .OrderBy(c => c.Codigo)
                .Select(c => new { c.Id, Nombre = $"{c.Codigo} - {c.Nombre}" })
                .ToListAsync();

            ViewData["CuentaPadreId"] = new SelectList(cuentas, "Id", "Nombre", seleccionada);
        }

        private async Task CargarCuentasActivasAsync()
        {
            var cuentas = await _context.CuentasContables
                .Where(c => c.Activo)
                .OrderBy(c => c.Codigo)
                .Select(c => new { c.Id, Nombre = $"{c.Codigo} - {c.Nombre}" })
                .ToListAsync();

            ViewData["CuentasContables"] = new SelectList(cuentas, "Id", "Nombre");
        }
    }

    public class AsientoLineaViewModel
    {
        public int CuentaContableId { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public decimal Debito { get; set; }
        public decimal Credito { get; set; }
    }
}
