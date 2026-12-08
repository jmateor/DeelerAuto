using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class ComprasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Services.Intelligence.IOcrService _ocrService;
        private readonly Services.Contabilidad.IContabilidadService _contabilidadService;

        public ComprasController(ApplicationDbContext context, Services.Intelligence.IOcrService ocrService, Services.Contabilidad.IContabilidadService contabilidadService)
        {
            _context = context;
            _ocrService = ocrService;
            _contabilidadService = contabilidadService;
        }

        [HttpPost]
        public async Task<IActionResult> AnalizarFactura(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No se ha subido ningún archivo");

            using var stream = file.OpenReadStream();
            var result = await _ocrService.ProcessInvoiceAsync(stream);

            return Json(result);
        }

        // GET: Compras
        public async Task<IActionResult> Index(string buscar, EstadoCompra? estado)
        {
            var query = _context.Compras
                .Include(c => c.Proveedor)
                .AsQueryable();

            if (!string.IsNullOrEmpty(buscar))
            {
                query = query.Where(c => c.NumeroFactura.Contains(buscar) ||
                                        c.Proveedor!.Nombre.Contains(buscar));
            }

            if (estado.HasValue)
            {
                query = query.Where(c => c.Estado == estado.Value);
            }

            ViewData["Estados"] = Enum.GetValues(typeof(EstadoCompra))
                .Cast<EstadoCompra>()
                .ToList();

            return View(await query.OrderByDescending(c => c.FechaCompra).ToListAsync());
        }

        // GET: Compras/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Lineas)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (compra == null)
            {
                return NotFound();
            }

            return View(compra);
        }

        // GET: Compras/Create
        public async Task<IActionResult> Create()
        {
            await CargarProveedoresAsync();
            await CargarProductosAsync();
            return View();
        }

        // POST: Compras/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("NumeroFactura,ProveedorId,FechaCompra,Notas,SubTotal,ITBIS,Descuento,Total,NCF,TipoGasto,FechaPago,MontoITBISRetenido,MontoISRRetenido,MontoServicios,MontoBienes,NCFModificado,ITBISProporcionalidad,ITBISCosto,ITBISPercibido,TipoRetencionISR,ISRPercibido,ISC,OtrosImpuestos,PropinaLegal,FormaPago")] Compra compra, List<CompraLineaViewModel> lineas)
        {
            if (await _context.Compras.AnyAsync(c => c.NumeroFactura == compra.NumeroFactura))
            {
                ModelState.AddModelError("NumeroFactura", "Ya existe una compra con este número de factura");
            }

            if (lineas == null || !lineas.Any())
            {
                ModelState.AddModelError("", "Debe agregar al menos un producto a la compra");
            }

            if (ModelState.IsValid && lineas != null)
            {
                compra.Estado = EstadoCompra.Pendiente;
                compra.FechaCreacion = DateTime.Now;

                _context.Add(compra);
                await _context.SaveChangesAsync();

                // Agregar líneas
                foreach (var lineaVm in lineas)
                {
                    var linea = new CompraLinea
                    {
                        CompraId = compra.Id,
                        ProductoId = lineaVm.ProductoId,
                        Descripcion = lineaVm.Descripcion,
                        Cantidad = lineaVm.Cantidad,
                        PrecioUnitario = lineaVm.PrecioUnitario,
                        DescuentoLinea = lineaVm.Descuento,
                        PorcentajeITBIS = lineaVm.ITBIS,
                        TotalLinea = lineaVm.Total
                    };
                    _context.CompraLineas.Add(linea);
                }

                await _context.SaveChangesAsync();

                // Crear Cuenta por Pagar automaticamente
                var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                var diasPlazo = config?.DiasPlazoCredito > 0 ? config.DiasPlazoCredito : 30;
                _context.CuentasPorPagar.Add(new CuentaPorPagar
                {
                    CompraId = compra.Id,
                    ProveedorId = compra.ProveedorId,
                    NumeroFactura = compra.NumeroFactura,
                    MontoOriginal = compra.Total,
                    MontoPagado = 0,
                    FechaEmision = compra.FechaCompra,
                    FechaVencimiento = compra.FechaCompra.AddDays(diasPlazo),
                    Estado = "Pendiente",
                    Notas = compra.Notas
                });
                await _context.SaveChangesAsync();

                await _contabilidadService.GenerarAsientoDeCompraAsync(compra.Id);

                TempData["SuccessMessage"] = "Compra registrada correctamente.";
                return RedirectToAction(nameof(Details), new { id = compra.Id });
            }

            await CargarProveedoresAsync(compra.ProveedorId);
            await CargarProductosAsync();
            return View(compra);
        }

        // POST: Compras/Recibir/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Recibir(int id)
        {
            var compra = await _context.Compras
                .Include(c => c.Lineas)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
            {
                return NotFound();
            }

            if (compra.Estado != EstadoCompra.Pendiente)
            {
                TempData["ErrorMessage"] = "Solo se pueden recibir compras pendientes.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Recibir la compra y actualizar inventario
            compra.Estado = EstadoCompra.Recibida;
            compra.FechaRecepcion = DateTime.Now;

            // Obtener el almacén principal para acreditar stock
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);

            foreach (var linea in compra.Lineas)
            {
                if (linea.Producto != null)
                {
                    var stockAnterior = linea.Producto.Stock;
                    linea.Producto.Stock += linea.Cantidad;

                    // Actualizar StockAlmacen si existe el almacén
                    if (almacen != null)
                    {
                        var stockAlmacen = await _context.StocksAlmacen
                            .FirstOrDefaultAsync(s => s.ProductoId == linea.ProductoId && s.AlmacenId == almacen.Id);
                        if (stockAlmacen != null)
                        {
                            stockAlmacen.Cantidad += linea.Cantidad;
                            stockAlmacen.UltimaActualizacion = DateTime.Now;
                        }
                        else
                        {
                            // Crear registro si no existe (nuevo producto)
                            _context.StocksAlmacen.Add(new StockAlmacen
                            {
                                ProductoId = linea.ProductoId,
                                AlmacenId = almacen.Id,
                                Cantidad = linea.Cantidad,
                                UltimaActualizacion = DateTime.Now
                            });
                        }
                    }

                    // Registrar movimiento de inventario
                    var movimiento = new MovimientoInventario
                    {
                        ProductoId = linea.ProductoId,
                        TipoMovimiento = TipoMovimiento.EntradaCompra,
                        Cantidad = linea.Cantidad,
                        StockAnterior = stockAnterior,
                        StockNuevo = linea.Producto.Stock,
                        Motivo = $"Compra #{compra.NumeroFactura}" + (almacen != null ? $" - Almacén: {almacen.Nombre}" : ""),
                        CompraId = compra.Id,
                        CostoUnitario = linea.PrecioUnitario,
                        FechaMovimiento = DateTime.Now,
                        UsuarioRegistro = User.Identity?.Name ?? "Sistema"
                    };
                    _context.MovimientosInventario.Add(movimiento);
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Compra recibida correctamente. El inventario ha sido actualizado.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Compras/Cancelar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancelar(int id)
        {
            var compra = await _context.Compras
                .Include(c => c.Lineas)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
            {
                return NotFound();
            }

            if (compra.Estado == EstadoCompra.Cancelada)
            {
                TempData["ErrorMessage"] = "La compra ya está cancelada.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Si ya fue recibida, devolver el stock
            if (compra.Estado == EstadoCompra.Recibida)
            {
                foreach (var linea in compra.Lineas)
                {
                    if (linea.Producto != null)
                    {
                        var stockAnterior = linea.Producto.Stock;
                        linea.Producto.Stock -= linea.Cantidad;

                        // Registrar movimiento de inventario (salida)
                        var movimiento = new MovimientoInventario
                        {
                            ProductoId = linea.ProductoId,
                            TipoMovimiento = TipoMovimiento.SalidaAjuste,
                            Cantidad = linea.Cantidad,
                            StockAnterior = stockAnterior,
                            StockNuevo = linea.Producto.Stock,
                            Motivo = $"Cancelación de compra #{compra.NumeroFactura}",
                            CompraId = compra.Id,
                            FechaMovimiento = DateTime.Now,
                            UsuarioRegistro = User.Identity?.Name ?? "Sistema"
                        };
                        _context.MovimientosInventario.Add(movimiento);
                    }
                }
            }

            compra.Estado = EstadoCompra.Cancelada;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Compra cancelada correctamente.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Compras/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Lineas)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
            {
                return NotFound();
            }

            if (compra.Estado != EstadoCompra.Pendiente)
            {
                TempData["ErrorMessage"] = "Solo se pueden editar compras pendientes.";
                return RedirectToAction(nameof(Details), new { id });
            }

            await CargarProveedoresAsync(compra.ProveedorId);
            await CargarProductosAsync();
            return View(compra);
        }

        // POST: Compras/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,NumeroFactura,ProveedorId,FechaCompra,Notas,SubTotal,ITBIS,Descuento,Total,NCF,TipoGasto,FechaPago,MontoITBISRetenido,MontoISRRetenido,MontoServicios,MontoBienes,NCFModificado,ITBISProporcionalidad,ITBISCosto,ITBISPercibido,TipoRetencionISR,ISRPercibido,ISC,OtrosImpuestos,PropinaLegal,FormaPago")] Compra compra, List<CompraLineaViewModel> lineas)
        {
            if (id != compra.Id)
            {
                return NotFound();
            }

            var compraExistente = await _context.Compras
                .Include(c => c.Lineas)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compraExistente == null)
            {
                return NotFound();
            }

            if (compraExistente.Estado != EstadoCompra.Pendiente)
            {
                ModelState.AddModelError("", "Solo se pueden editar compras pendientes.");
            }

            if (lineas == null || !lineas.Any())
            {
                ModelState.AddModelError("", "Debe agregar al menos un producto a la compra");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Actualizar datos de la compra
                    compraExistente.NumeroFactura = compra.NumeroFactura;
                    compraExistente.ProveedorId = compra.ProveedorId;
                    compraExistente.FechaCompra = compra.FechaCompra;
                    compraExistente.Notas = compra.Notas;
                    compraExistente.SubTotal = compra.SubTotal;
                    compraExistente.ITBIS = compra.ITBIS;
                    compraExistente.Descuento = compra.Descuento;
                    compraExistente.Total = compra.Total;
                    compraExistente.NCF = compra.NCF;
                    compraExistente.TipoGasto = compra.TipoGasto;
                    compraExistente.FechaPago = compra.FechaPago;
                    compraExistente.MontoITBISRetenido = compra.MontoITBISRetenido;
                    compraExistente.MontoISRRetenido = compra.MontoISRRetenido;
                    compraExistente.MontoServicios = compra.MontoServicios;
                    compraExistente.MontoBienes = compra.MontoBienes;
                    compraExistente.NCFModificado = compra.NCFModificado;
                    compraExistente.ITBISProporcionalidad = compra.ITBISProporcionalidad;
                    compraExistente.ITBISCosto = compra.ITBISCosto;
                    compraExistente.ITBISPercibido = compra.ITBISPercibido;
                    compraExistente.TipoRetencionISR = compra.TipoRetencionISR;
                    compraExistente.ISRPercibido = compra.ISRPercibido;
                    compraExistente.ISC = compra.ISC;
                    compraExistente.OtrosImpuestos = compra.OtrosImpuestos;
                    compraExistente.PropinaLegal = compra.PropinaLegal;
                    compraExistente.FormaPago = compra.FormaPago;

                    // Eliminar líneas antiguas
                    _context.CompraLineas.RemoveRange(compraExistente.Lineas);

                    // Agregar nuevas líneas
                    if (lineas != null)
                    {
                        foreach (var lineaVm in lineas)
                        {
                            var linea = new CompraLinea
                            {
                                CompraId = compra.Id,
                                ProductoId = lineaVm.ProductoId,
                                Descripcion = lineaVm.Descripcion,
                                Cantidad = lineaVm.Cantidad,
                                PrecioUnitario = lineaVm.PrecioUnitario,
                                DescuentoLinea = lineaVm.Descuento,
                                PorcentajeITBIS = lineaVm.ITBIS,
                                TotalLinea = lineaVm.Total
                            };
                            _context.CompraLineas.Add(linea);
                        }
                    }

                    _context.Update(compraExistente);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Compra actualizada correctamente.";
                    return RedirectToAction(nameof(Details), new { id = compra.Id });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Compras.AnyAsync(c => c.Id == compra.Id))
                    {
                        return NotFound();
                    }
                    throw;
                }
            }

            await CargarProveedoresAsync(compra.ProveedorId);
            await CargarProductosAsync();
            return View(compra);
        }

        // GET: Compras/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Lineas)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
            {
                return NotFound();
            }

            return View(compra);
        }

        // POST: Compras/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var compra = await _context.Compras
                .Include(c => c.Lineas)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (compra == null)
            {
                return NotFound();
            }

            if (compra.Estado == EstadoCompra.Recibida)
            {
                TempData["ErrorMessage"] = "No se puede eliminar una compra ya recibida. Cancele la compra primero.";
                return RedirectToAction(nameof(Details), new { id });
            }

            _context.CompraLineas.RemoveRange(compra.Lineas);
            _context.Compras.Remove(compra);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Compra eliminada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        private async Task CargarProveedoresAsync(int? proveedorSeleccionado = null)
        {
            var proveedores = await _context.Proveedores
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            ViewData["ProveedorId"] = new SelectList(proveedores, "Id", "Nombre", proveedorSeleccionado);
        }

        private async Task CargarProductosAsync()
        {
            var productos = await _context.Productos
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            ViewData["Productos"] = productos;
        }
    }

    public class CompraLineaViewModel
    {
        public int ProductoId { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Descuento { get; set; }
        public decimal ITBIS { get; set; }
        public decimal Total { get; set; }
    }
}
