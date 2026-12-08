using System.Text.Json;
using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class CotizacionesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Models.ApplicationUser> _userManager;
        private readonly Services.PDF.IPdfService _pdfService;
        private readonly Services.Currency.IExchangeRateService _exchangeRate;
        private readonly Services.Notifications.IEmailService _emailService;
        private readonly Services.Notifications.IWhatsAppService _whatsAppService;

        public CotizacionesController(
            ApplicationDbContext context,
            UserManager<Models.ApplicationUser> userManager,
            Services.PDF.IPdfService pdfService,
            Services.Currency.IExchangeRateService exchangeRate,
            Services.Notifications.IEmailService emailService,
            Services.Notifications.IWhatsAppService whatsAppService)
        {
            _context = context;
            _userManager = userManager;
            _pdfService = pdfService;
            _exchangeRate = exchangeRate;
            _emailService = emailService;
            _whatsAppService = whatsAppService;
        }

        // ===================== INDEX =====================
        public async Task<IActionResult> Index(string? estado, string? cliente, DateTime? desde, DateTime? hasta)
        {
            var query = _context.Cotizaciones
                .Include(c => c.Cliente)
                .Include(c => c.Factura)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(c => c.Estado == estado);

            if (!string.IsNullOrEmpty(cliente))
                query = query.Where(c => c.Cliente != null && c.Cliente.Nombre.Contains(cliente));

            if (desde.HasValue)
                query = query.Where(c => c.FechaEmision >= desde.Value);

            if (hasta.HasValue)
                query = query.Where(c => c.FechaEmision <= hasta.Value);

            var cotizaciones = await query.OrderByDescending(c => c.FechaEmision).ToListAsync();

            foreach (var c in cotizaciones.Where(c => c.Estado != "Facturada" && c.Estado != "Rechazada" && c.FechaVencimiento.Date < DateTime.Now.Date))
            {
                if (c.Estado != "Vencida")
                    c.Estado = "Vencida";
            }

            return View(cotizaciones);
        }

        // ===================== DETAILS =====================
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .Include(c => c.Factura)
                .Include(c => c.Lineas!)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cotizacion == null) return NotFound();
            return View(cotizacion);
        }

        // ===================== CREATE (LEGACY - redirige al Wizard) =====================
        // Mantenido por retro-compatibilidad con bookmarks y links antiguos.
        // El flujo real de creación ahora vive en /Cotizaciones/Wizard.
        public IActionResult Create() => RedirectToAction(nameof(Wizard));

        // ===================== WIZARD (GET) =====================
        public async Task<IActionResult> Wizard(int? id)
        {
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);

            if (almacen == null)
            {
                TempData["ErrorMessage"] = "No hay almacén principal configurado. Configure uno en Sucursales.";
                return RedirectToAction(nameof(Index));
            }

            var viewModel = new CotizacionWizardViewModel
            {
                Clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                AlmacenPrincipalId = almacen.Id,
                TasaUSD = (await _context.ConfiguracionIntegraciones.FirstOrDefaultAsync())?.TasaUSD ?? 58.50m,
                NumeroPreview = await GenerarNumeroPreviewAsync()
            };

            if (id.HasValue)
            {
                // Modo edición: cargar cotización existente
                var cot = await _context.Cotizaciones
                    .Include(c => c.Lineas!)
                        .ThenInclude(l => l.Producto)
                    .FirstOrDefaultAsync(c => c.Id == id.Value);

                if (cot == null) return NotFound();
                viewModel.Cotizacion = cot;
                viewModel.NumeroPreview = cot.NumeroCotizacion;

                if (cot.Lineas != null)
                {
                    viewModel.LineasTemporales = cot.Lineas.OrderBy(l => l.Orden).Select(l => new WizardLineaTemp
                    {
                        ProductoId = l.ProductoId,
                        Codigo = l.Producto?.Codigo ?? "",
                        Nombre = l.Descripcion,
                        Precio = l.PrecioUnitario,
                        Cantidad = l.Cantidad,
                        Descuento = l.Descuento,
                        IndicadorITBIS = l.IndicadorITBIS,
                        Icono = l.Producto?.Icono ?? "ri-box-3-line"
                    }).ToList();
                }
            }
            else
            {
                viewModel.Cotizacion.FechaEmision = DateTime.Now;
                viewModel.Cotizacion.FechaVencimiento = DateTime.Now.AddDays(15);
                viewModel.Cotizacion.Moneda = "DOP";
                viewModel.Cotizacion.TasaCambio = 1.0m;
            }

            // Cargar productos activos del almacén
            viewModel.ProductosAlmacen = await _context.StocksAlmacen
                .Include(s => s.Producto!)
                    .ThenInclude(p => p.Categoria)
                .Where(s => s.AlmacenId == almacen.Id && s.Producto!.Activo)
                .Select(s => s.Producto!)
                .OrderBy(p => p.Nombre)
                .Take(50)
                .ToListAsync();

            return View(viewModel);
        }

        // ===================== WIZARD (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Wizard(Cotizacion cotizacion, string? lineasJson)
        {
            // Limpiar el ModelState de campos autogenerados (que el form envía vacíos)
            ModelState.Remove(nameof(Cotizacion.NumeroCotizacion));
            ModelState.Remove(nameof(Cotizacion.UsuarioId));
            ModelState.Remove(nameof(Cotizacion.Subtotal));
            ModelState.Remove(nameof(Cotizacion.MontoITBIS));
            ModelState.Remove(nameof(Cotizacion.Total));
            ModelState.Remove(nameof(Cotizacion.TotalDOP));

            // Validación manual: solo validamos lo que viene del form
            // (NumeroCotizacion se genera en el controller, UsuarioId se setea aquí)
            if (cotizacion.ClienteId <= 0)
            {
                TempData["ErrorMessage"] = "Debe seleccionar un cliente.";
                return RedirectToAction(nameof(Wizard));
            }

            List<WizardLineaTemp> lineasTemporales;
            try
            {
                lineasTemporales = string.IsNullOrEmpty(lineasJson)
                    ? new List<WizardLineaTemp>()
                    : JsonSerializer.Deserialize<List<WizardLineaTemp>>(lineasJson, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<WizardLineaTemp>();
            }
            catch (JsonException ex)
            {
                TempData["ErrorMessage"] = $"Error al procesar las líneas: {ex.Message}";
                return RedirectToAction(nameof(Wizard));
            }

            var user = await _userManager.GetUserAsync(User);
            cotizacion.UsuarioId = user?.Id;

            // Generar número de cotización
            cotizacion.NumeroCotizacion = await GenerarNumeroCotizacionAsync();
            cotizacion.Estado = "Borrador";

            // Snapshot de la tasa vigente: capturamos la fecha-hora al crear.
            // El valor decimal ya viene en cotizacion.TasaCambio desde el form.
            // Si el usuario eligió USD y la tasa del form difiere de la vigente,
            // el controlador igual la respeta (el operador puede forzar una tasa
            // manual en casos justificados), pero dejamos la auditoría.
            cotizacion.TasaCambioFecha = DateTime.Now;

            // Inicializar líneas como vacías (las agregaremos en una segunda pasada)
            cotizacion.Lineas = new List<CotizacionLinea>();

            _context.Cotizaciones.Add(cotizacion);
            await _context.SaveChangesAsync(); // Genera el Id

            // Crear líneas a partir de las temporales
            int orden = 1;
            foreach (var temp in lineasTemporales)
            {
                var subtotal = temp.Precio * temp.Cantidad - temp.Descuento;
                var montoITBIS = temp.IndicadorITBIS == 1 ? Math.Round(subtotal * 0.18m, 4) : 0m;

                var linea = new CotizacionLinea
                {
                    CotizacionId = cotizacion.Id,
                    NumeroLinea = orden,
                    Descripcion = temp.Nombre,
                    Cantidad = temp.Cantidad,
                    PrecioUnitario = temp.Precio,
                    Descuento = temp.Descuento,
                    Subtotal = Math.Round(subtotal, 4),
                    MontoITBIS = montoITBIS,
                    IndicadorITBIS = temp.IndicadorITBIS,
                    IndicadorFacturacion = temp.IndicadorITBIS == 1 ? 1 : 3, // 1=ITBIS 18%, 3=Exento
                    ProductoId = temp.ProductoId,
                    Orden = orden
                };

                _context.CotizacionLineas.Add(linea);
                orden++;
            }

            await _context.SaveChangesAsync();
            await RecalcularTotales(cotizacion.Id);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Cotización {cotizacion.NumeroCotizacion} guardada con {lineasTemporales.Count} línea(s).";
            return RedirectToAction(nameof(Details), new { id = cotizacion.Id });
        }

        // ===================== EDIT (GET) =====================
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .Include(c => c.Lineas!)
                    .ThenInclude(l => l.Producto)
                .Include(c => c.Factura)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cotizacion == null) return NotFound();

            if (cotizacion.Estado == "Facturada")
            {
                TempData["ErrorMessage"] = "No se puede editar una cotización que ya fue convertida en factura.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewData["Clientes"] = new SelectList(
                await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", cotizacion.ClienteId);

            // Cargar productos del almacén principal para el modal
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen != null)
            {
                ViewData["ProductosAlmacen"] = await _context.StocksAlmacen
                    .Include(s => s.Producto!)
                        .ThenInclude(p => p.Categoria)
                    .Where(s => s.AlmacenId == almacen.Id && s.Producto!.Activo)
                    .Select(s => s.Producto!)
                    .OrderBy(p => p.Nombre)
                    .Take(100)
                    .ToListAsync();
            }

            return View(cotizacion);
        }

        // ===================== EDIT (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,ClienteId,FechaEmision,FechaVencimiento,Moneda,TasaCambio,Notas")] Cotizacion cotizacion)
        {
            if (id != cotizacion.Id) return NotFound();

            var existente = await _context.Cotizaciones.FindAsync(id);
            if (existente == null) return NotFound();

            if (existente.Estado == "Facturada")
            {
                TempData["ErrorMessage"] = "No se puede editar una cotización facturada.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (ModelState.IsValid)
            {
                var cambioMonedaOTasa = existente.Moneda != cotizacion.Moneda || existente.TasaCambio != cotizacion.TasaCambio;

                existente.ClienteId = cotizacion.ClienteId;
                existente.FechaEmision = cotizacion.FechaEmision;
                existente.FechaVencimiento = cotizacion.FechaVencimiento;
                existente.Moneda = cotizacion.Moneda;
                existente.TasaCambio = cotizacion.TasaCambio;
                existente.Notas = cotizacion.Notas;

                // Refrescar la fecha del snapshot solo si cambió moneda o tasa
                if (cambioMonedaOTasa)
                    existente.TasaCambioFecha = DateTime.Now;

                _context.Update(existente);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Cotización actualizada correctamente.";
                return RedirectToAction(nameof(Edit), new { id = cotizacion.Id });
            }

            ViewData["Clientes"] = new SelectList(
                await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", cotizacion.ClienteId);
            return View(cotizacion);
        }

        // ===================== AGREGAR LÍNEA (POST - desde Edit modal) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarLinea(int cotizacionId, int? productoId, string descripcion, decimal cantidad, decimal precioUnitario, int indicadorITBIS, decimal descuento)
        {
            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Lineas)
                .FirstOrDefaultAsync(c => c.Id == cotizacionId);

            if (cotizacion == null) return NotFound();
            if (cotizacion.Estado == "Facturada")
            {
                TempData["ErrorMessage"] = "No se pueden agregar líneas a una cotización facturada.";
                return RedirectToAction(nameof(Edit), new { id = cotizacionId });
            }

            if (string.IsNullOrWhiteSpace(descripcion))
            {
                TempData["ErrorMessage"] = "La descripción es obligatoria.";
                return RedirectToAction(nameof(Edit), new { id = cotizacionId });
            }

            var orden = (cotizacion.Lineas?.Count ?? 0) + 1;
            var subtotal = cantidad * precioUnitario - descuento;
            var montoITBIS = indicadorITBIS == 1 ? Math.Round(subtotal * 0.18m, 4) : 0m;

            var linea = new CotizacionLinea
            {
                CotizacionId = cotizacionId,
                NumeroLinea = orden,
                Descripcion = descripcion,
                Cantidad = cantidad,
                PrecioUnitario = precioUnitario,
                Descuento = descuento,
                Subtotal = Math.Round(subtotal, 4),
                MontoITBIS = montoITBIS,
                IndicadorITBIS = indicadorITBIS,
                IndicadorFacturacion = indicadorITBIS == 1 ? 1 : 3,
                ProductoId = productoId,
                Orden = orden
            };

            _context.CotizacionLineas.Add(linea);
            await RecalcularTotales(cotizacionId);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Línea agregada correctamente.";
            return RedirectToAction(nameof(Edit), new { id = cotizacionId });
        }

        // ===================== ELIMINAR LÍNEA =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarLinea(int id)
        {
            var linea = await _context.CotizacionLineas.FindAsync(id);
            if (linea == null) return NotFound();

            var cotizacionId = linea.CotizacionId;
            _context.CotizacionLineas.Remove(linea);
            await _context.SaveChangesAsync();
            await RecalcularTotales(cotizacionId);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Línea eliminada correctamente.";
            return RedirectToAction(nameof(Edit), new { id = cotizacionId });
        }

        // ===================== CAMBIAR ESTADO =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado)
        {
            var cotizacion = await _context.Cotizaciones.FindAsync(id);
            if (cotizacion == null) return NotFound();

            var estadosValidos = new[] { "Borrador", "Enviada", "Aprobada", "Rechazada", "Vencida", "Facturada" };
            if (!estadosValidos.Contains(nuevoEstado))
            {
                TempData["ErrorMessage"] = "Estado no válido.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (cotizacion.Estado == "Facturada")
            {
                TempData["ErrorMessage"] = "No se puede cambiar el estado de una cotización facturada.";
                return RedirectToAction(nameof(Details), new { id });
            }

            cotizacion.Estado = nuevoEstado;
            _context.Update(cotizacion);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Estado actualizado a '{nuevoEstado}'.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // ===================== CONVERTIR A FACTURA =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertirAFactura(int id)
        {
            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .Include(c => c.Lineas)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cotizacion == null) return NotFound();

            if (cotizacion.Estado != "Aprobada")
            {
                TempData["ErrorMessage"] = "Solo las cotizaciones aprobadas pueden convertirse en factura.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (cotizacion.FacturaId.HasValue)
            {
                TempData["ErrorMessage"] = "Esta cotización ya fue convertida en factura.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var user = await _userManager.GetUserAsync(User);
            var factura = new Factura
            {
                ClienteId = cotizacion.ClienteId,
                NumeroFactura = cotizacion.NumeroCotizacion.Replace("COT-", "FAC-"),
                FechaEmision = DateTime.Now,
                Subtotal = cotizacion.Subtotal,
                MontoITBIS = cotizacion.MontoITBIS,
                Total = cotizacion.Total,
                TotalDOP = cotizacion.TotalDOP,
                Moneda = cotizacion.Moneda,
                TasaCambio = cotizacion.TasaCambio,
                Estado = "Pendiente",
                EstadoDGII = "Pendiente",
                TipoECF = "32", // Factura de Consumo por defecto
                Lineas = cotizacion.Lineas?.Select(l => new FacturaLinea
                {
                    NumeroLinea = l.NumeroLinea,
                    Descripcion = l.Descripcion,
                    NombreItem = l.Descripcion.Length > 80 ? l.Descripcion[..80] : l.Descripcion,
                    Cantidad = l.Cantidad,
                    PrecioUnitario = l.PrecioUnitario,
                    Descuento = l.Descuento,
                    Subtotal = l.Subtotal,
                    MontoITBIS = l.MontoITBIS,
                    IndicadorFacturacion = l.IndicadorFacturacion <= 0 ? 1 : l.IndicadorFacturacion, // Legacy 0 → gravado 18%
                    IndicadorBienoServicio = 1,
                    UnidadMedida = "14", // FIX B4: 14 = unidad genérica según catálogo DGII v1.0
                    Orden = l.Orden
                }).ToList() ?? new List<FacturaLinea>()
            };

            _context.Facturas.Add(factura);
            await _context.SaveChangesAsync();

            cotizacion.FacturaId = factura.Id;
            cotizacion.Estado = "Facturada";
            _context.Update(cotizacion);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Cotización convertida en factura {factura.NumeroFactura}. Ir a POS para facturar al cliente.";
            return RedirectToAction("Details", "Facturas", new { id = factura.Id });
        }

        // ===================== AJAX: GET CATEGORÍAS =====================
        [HttpGet]
        public async Task<JsonResult> GetCategorias()
        {
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null) return Json(new List<object>());

            var categorias = await _context.Categorias
                .Where(c => c.Activo)
                .Select(c => new
                {
                    c.Id,
                    c.Nombre,
                    CantidadProductos = _context.StocksAlmacen.Count(s =>
                        s.AlmacenId == almacen.Id &&
                        s.Producto!.CategoriaId == c.Id &&
                        s.Producto.Activo)
                })
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            return Json(categorias);
        }

        // ===================== AJAX: BUSCAR PRODUCTOS =====================
        [HttpGet]
        public async Task<JsonResult> BuscarProductos(int? categoriaId, string? termino)
        {
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null) return Json(new List<object>());

            var query = _context.StocksAlmacen
                .Include(s => s.Producto!)
                    .ThenInclude(p => p.Categoria)
                .Where(s => s.AlmacenId == almacen.Id && s.Producto!.Activo);

            if (categoriaId.HasValue && categoriaId.Value > 0)
            {
                query = query.Where(s => s.Producto!.CategoriaId == categoriaId.Value);
            }

            if (!string.IsNullOrEmpty(termino))
            {
                var t = termino.Trim();
                query = query.Where(s =>
                    s.Producto!.Nombre.Contains(t) ||
                    s.Producto!.Codigo.Contains(t) ||
                    (s.Producto!.Categoria != null && s.Producto.Categoria.Nombre.Contains(t)));
            }

            var productos = await query
                .OrderBy(s => s.Producto!.Nombre)
                .Take(50)
                .ToListAsync();

            return Json(productos.Select(s => new
            {
                id = s.Producto!.Id,
                codigo = s.Producto.Codigo,
                codigoBarras = s.Producto.CodigoBarras,
                nombre = s.Producto.Nombre,
                precio = s.Producto.Precio,
                stock = s.Cantidad,
                categoria = s.Producto.Categoria?.Nombre,
                icono = string.IsNullOrEmpty(s.Producto.Icono) ? "ri-box-3-line" : s.Producto.Icono,
                controlaStock = s.Producto.ControlaStock
            }));
        }

        // ===================== AJAX: GET PRODUCTO POR ID =====================
        [HttpGet]
        public async Task<JsonResult> GetProducto(int id)
        {
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null) return Json(new { success = false, message = "Sin almacén principal" });

            var stock = await _context.StocksAlmacen
                .Include(s => s.Producto!)
                    .ThenInclude(p => p.Categoria)
                .FirstOrDefaultAsync(s => s.ProductoId == id && s.AlmacenId == almacen.Id);

            if (stock?.Producto == null) return Json(new { success = false, message = "Producto no encontrado en el almacén" });

            return Json(new
            {
                success = true,
                producto = new
                {
                    id = stock.Producto.Id,
                    codigo = stock.Producto.Codigo,
                    codigoBarras = stock.Producto.CodigoBarras,
                    nombre = stock.Producto.Nombre,
                    precio = stock.Producto.Precio,
                    stock = stock.Cantidad,
                    categoria = stock.Producto.Categoria?.Nombre,
                    icono = string.IsNullOrEmpty(stock.Producto.Icono) ? "ri-box-3-line" : stock.Producto.Icono,
                    controlaStock = stock.Producto.ControlaStock
                }
            });
        }

        // ===================== DESCARGAR PDF =====================
        public async Task<IActionResult> DescargarPDF(int id)
        {
            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .Include(c => c.Lineas!)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cotizacion == null) return NotFound();

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (empresa == null)
            {
                TempData["ErrorMessage"] = "Configure los datos de la empresa primero.";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                var bytes = _pdfService.GenerarCotizacionPDF(cotizacion, empresa);
                var filename = $"Cotizacion_{cotizacion.NumeroCotizacion}_{DateTime.Now:yyyyMMdd}.pdf";
                return File(bytes, "application/pdf", filename);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error al generar el PDF: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // ===================== ENVIAR (GET: muestra formulario) =====================
        [HttpGet]
        public async Task<IActionResult> Enviar(int id, string? canal = "email")
        {
            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cotizacion == null) return NotFound();

            var vm = new CotizacionEnvioViewModel
            {
                CotizacionId = cotizacion.Id,
                NumeroCotizacion = cotizacion.NumeroCotizacion,
                MontoTotal = cotizacion.Total,
                Moneda = cotizacion.Moneda,
                ClienteId = cotizacion.ClienteId,
                ClienteNombre = cotizacion.Cliente?.Nombre,
                ClienteEmail = cotizacion.Cliente?.Email,
                ClienteTelefono = cotizacion.Cliente?.Telefono,
                DestinatarioNombre = cotizacion.Cliente?.Nombre ?? "",
                DestinatarioEmail = cotizacion.Cliente?.Email,
                DestinatarioTelefono = cotizacion.Cliente?.Telefono,
                AdjuntarPdf = true,
                Canal = string.IsNullOrEmpty(canal) ? "email" : canal,
                Mensaje = "Le hacemos llegar la cotización adjunta. Cualquier consulta, no dude en contactarnos."
            };

            return View(vm);
        }

        // ===================== ENVIAR EMAIL (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnviarEmail(CotizacionEnvioViewModel vm)
        {
            if (string.IsNullOrWhiteSpace(vm.DestinatarioEmail))
            {
                vm.MensajeResultado = "Debe indicar un email para enviar.";
                return View("Enviar", vm);
            }

            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .Include(c => c.Lineas!)
                    .ThenInclude(l => l.Producto)
                .FirstOrDefaultAsync(c => c.Id == vm.CotizacionId);

            if (cotizacion == null) return NotFound();

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (empresa == null)
            {
                vm.MensajeResultado = "Configure los datos de la empresa primero.";
                return View("Enviar", vm);
            }

            byte[]? pdfAdjunto = null;
            if (vm.AdjuntarPdf)
            {
                pdfAdjunto = _pdfService.GenerarCotizacionPDF(cotizacion, empresa);
            }

            var resultado = await _emailService.SendCotizacionAsync(
                cotizacion, empresa, vm.DestinatarioEmail,
                vm.DestinatarioNombre, vm.Mensaje, pdfAdjunto ?? Array.Empty<byte>());

            vm.Exito = resultado.Exito;

            if (!resultado.Exito)
            {
                // Fallback: armar mailto: para que el cliente pueda abrir su cliente
                var subject = $"Cotización {cotizacion.NumeroCotizacion}";
                var body = vm.Mensaje ?? "Le hacemos llegar la cotización adjunta.";
                var cultura = new System.Globalization.CultureInfo("es-DO");
                body += $"\n\nCotización: {cotizacion.NumeroCotizacion}\n";
                body += $"Monto: {cotizacion.Total.ToString("C", cultura)}\n";
                body += $"\n(Adjunte el PDF manualmente. Motivo: {resultado.Error})";

                vm.LinkFallback = $"mailto:{vm.DestinatarioEmail}?subject={System.Net.WebUtility.UrlEncode(subject)}&body={System.Net.WebUtility.UrlEncode(body)}";
                vm.MensajeResultado = $"No se pudo enviar con PDF adjunto ({resultado.Error}). Use el enlace para abrir su cliente de correo.";
            }
            else
            {
                vm.MensajeResultado = $"Cotización enviada a {vm.DestinatarioEmail} con PDF adjunto.";

                // Si la petición vino de la vista Details (no del form Enviar), redirigir
                if (Request.Headers["Referer"].ToString().Contains("/Cotizaciones/Details", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["SuccessMessage"] = vm.MensajeResultado;
                    return RedirectToAction(nameof(Details), new { id = cotizacion.Id });
                }
            }

            return View("Enviar", vm);
        }

        // ===================== ENVIAR WHATSAPP (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnviarWhatsApp(CotizacionEnvioViewModel vm)
        {
            if (string.IsNullOrWhiteSpace(vm.DestinatarioTelefono))
            {
                vm.MensajeResultado = "Debe indicar un teléfono para enviar por WhatsApp.";
                return View("Enviar", vm);
            }

            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .FirstOrDefaultAsync(c => c.Id == vm.CotizacionId);

            if (cotizacion == null) return NotFound();

            // Si la API está configurada, intentamos enviar; si no, armamos link wa.me
            byte[]? pdfAdjunto = null;
            if (vm.AdjuntarPdf)
            {
                var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                if (empresa != null) pdfAdjunto = _pdfService.GenerarCotizacionPDF(cotizacion, empresa);
            }

            var ok = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .FirstOrDefaultAsync(_context.ConfiguracionIntegraciones) is { } config
                && config.WhatsAppHabilitado
                && !string.IsNullOrEmpty(config.WhatsAppApiKey);

            var enviado = false;
            if (ok)
            {
                enviado = await _whatsAppService.SendCotizacionNotificationAsync(cotizacion, pdfAdjunto);
            }

            // Construir el link wa.me (siempre, como fallback o para abrir manualmente)
            var telefono = LimpiarTelefono(vm.DestinatarioTelefono!);
            var cultura = new System.Globalization.CultureInfo("es-DO");
            var mensaje =
                $"Hola *{vm.DestinatarioNombre}*, le hacemos llegar la cotización *{cotizacion.NumeroCotizacion}* de AutoDealer Pro.\n\n" +
                $"*Monto:* {cotizacion.Total.ToString("C", cultura)}\n" +
                $"*Válida hasta:* {cotizacion.FechaVencimiento:dd/MM/yyyy}\n\n" +
                (string.IsNullOrEmpty(vm.Mensaje) ? string.Empty : $"{vm.Mensaje}\n\n") +
                "¡Gracias por su interés!";

            vm.LinkFallback = $"https://wa.me/{telefono}?text={System.Net.WebUtility.UrlEncode(mensaje)}";
            vm.Exito = enviado;

            if (enviado)
            {
                vm.MensajeResultado = $"Cotización enviada por WhatsApp a {vm.DestinatarioTelefono}.";
            }
            else
            {
                vm.MensajeResultado = "El envío automático por WhatsApp no está disponible. Use el enlace wa.me para abrir WhatsApp con el mensaje pre-armado.";
            }

            return View("Enviar", vm);
        }

        // ===================== COMPARTIR ENLACE DIRECTO (GET) =====================
        // Usado por el botón "Compartir WhatsApp" en Details. Genera el link
        // wa.me y redirige para abrirlo en nueva pestaña.
        [HttpGet]
        public async Task<IActionResult> CompartirLink(int id, string canal = "whatsapp", string? telefono = null, string? email = null, string? mensaje = null)
        {
            var cotizacion = await _context.Cotizaciones
                .Include(c => c.Cliente)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cotizacion == null) return NotFound();

            if (canal == "whatsapp")
            {
                var tel = LimpiarTelefono(telefono ?? cotizacion.Cliente?.Telefono ?? "");
                if (string.IsNullOrEmpty(tel))
                {
                    TempData["ErrorMessage"] = "El cliente no tiene teléfono. Indique uno manualmente.";
                    return RedirectToAction(nameof(Enviar), new { id, canal = "whatsapp" });
                }

                var cultura = new System.Globalization.CultureInfo("es-DO");
                var msg =
                    $"Hola *{cotizacion.Cliente?.Nombre ?? "cliente"}*, le hacemos llegar la cotización *{cotizacion.NumeroCotizacion}* de AutoDealer Pro.\n\n" +
                    $"*Monto:* {cotizacion.Total.ToString("C", cultura)}\n" +
                    $"*Válida hasta:* {cotizacion.FechaVencimiento:dd/MM/yyyy}";

                if (!string.IsNullOrEmpty(mensaje))
                    msg += $"\n\n{mensaje}";

                var url = $"https://wa.me/{tel}?text={System.Net.WebUtility.UrlEncode(msg)}";
                return Redirect(url);
            }
            else if (canal == "email")
            {
                var mailto = cotizacion.Cliente?.Email ?? email ?? "";
                if (string.IsNullOrEmpty(mailto))
                {
                    TempData["ErrorMessage"] = "El cliente no tiene email. Indique uno manualmente.";
                    return RedirectToAction(nameof(Enviar), new { id, canal = "email" });
                }
                var subject = $"Cotización {cotizacion.NumeroCotizacion}";
                var body = string.IsNullOrEmpty(mensaje)
                    ? "Le hacemos llegar la cotización adjunta."
                    : mensaje;
                return Redirect($"mailto:{mailto}?subject={System.Net.WebUtility.UrlEncode(subject)}&body={System.Net.WebUtility.UrlEncode(body)}");
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        private static string LimpiarTelefono(string telefono)
        {
            var limpio = telefono
                .Replace("-", "").Replace(" ", "")
                .Replace("(", "").Replace(")", "")
                .Replace("+", "");
            if (limpio.Length == 10) limpio = "1" + limpio;
            return limpio;
        }

        // ===================== HELPERS PRIVADOS =====================
        private async Task<string> GenerarNumeroCotizacionAsync()
        {
            var prefijo = "COT-" + DateTime.Now.ToString("yyyyMMdd");
            var ultima = await _context.Cotizaciones
                .Where(c => c.NumeroCotizacion.StartsWith(prefijo))
                .OrderByDescending(c => c.NumeroCotizacion)
                .Select(c => c.NumeroCotizacion)
                .FirstOrDefaultAsync();

            int secuencia = 1;
            if (ultima != null)
            {
                var partes = ultima.Split('-');
                if (partes.Length == 3 && int.TryParse(partes[2], out int ult))
                    secuencia = ult + 1;
            }

            return $"{prefijo}-{secuencia:D4}";
        }

        private async Task<string> GenerarNumeroPreviewAsync()
        {
            // Para mostrar en el header antes de guardar
            return await GenerarNumeroCotizacionAsync();
        }

        private async Task RecalcularTotales(int cotizacionId)
        {
            var lineas = await _context.CotizacionLineas
                .Where(l => l.CotizacionId == cotizacionId)
                .ToListAsync();

            var cotizacion = await _context.Cotizaciones.FindAsync(cotizacionId);
            if (cotizacion == null) return;

            cotizacion.Subtotal = lineas.Sum(l => l.Subtotal);
            cotizacion.MontoITBIS = lineas.Sum(l => l.MontoITBIS);
            cotizacion.Total = cotizacion.Subtotal + cotizacion.MontoITBIS;
            cotizacion.TotalDOP = cotizacion.Moneda == "USD" ? cotizacion.Total * cotizacion.TasaCambio : cotizacion.Total;

            _context.Update(cotizacion);
        }

        private bool CotizacionExists(int id) => _context.Cotizaciones.Any(e => e.Id == id);
    }
}
