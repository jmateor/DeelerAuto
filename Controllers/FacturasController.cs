using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Services.Comisiones;
using Facturapro.Services.Contabilidad;
using Facturapro.Services.DGII;
using Facturapro.Services.PDF;
using Facturapro.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Xml.Linq;

namespace Facturapro.Controllers
{
    [Authorize]
    public class FacturasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RangoNumeracionService _rangoService;
        private readonly FacturacionElectronicaService _facturacionService;
        private readonly IFacturacionElectronicaAPIService _apiService;
        private readonly IPdfService _pdfService;
        private readonly ILogger<FacturasController> _logger;
        private readonly Services.Notifications.IWhatsAppService _whatsappService;
        private readonly IComisionService _comisionService;
        private readonly ICertificadoProtector _certificadoProtector;
        private readonly IAsientoExtendidoService _asientoExtService;

        public FacturasController(
            ApplicationDbContext context,
            RangoNumeracionService rangoService,
            FacturacionElectronicaService facturacionService,
            IFacturacionElectronicaAPIService apiService,
            IPdfService pdfService,
            ILogger<FacturasController> logger,
            Services.Notifications.IWhatsAppService whatsappService,
            IComisionService comisionService,
            ICertificadoProtector certificadoProtector,
            IAsientoExtendidoService asientoExtService)
        {
            _context = context;
            _rangoService = rangoService;
            _facturacionService = facturacionService;
            _apiService = apiService;
            _pdfService = pdfService;
            _logger = logger;
            _whatsappService = whatsappService;
            _comisionService = comisionService;
            _certificadoProtector = certificadoProtector;
            _asientoExtService = asientoExtService;
        }

        // GET: Facturas
        public async Task<IActionResult> Index(string? tipoECF, string? estadoDGII)
        {
            var query = _context.Facturas
                .Include(f => f.Cliente)
                .AsQueryable();

            if (!string.IsNullOrEmpty(tipoECF))
            {
                query = query.Where(f => f.TipoECF == tipoECF);
            }

            if (!string.IsNullOrEmpty(estadoDGII))
            {
                query = query.Where(f => f.EstadoDGII == estadoDGII);
            }

            var facturas = await query.OrderByDescending(f => f.FechaEmision).ToListAsync();
            return View(facturas);
        }

        // GET: Facturas/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (factura == null) return NotFound();

            return View(factura);
        }

        // GET: Facturas/Create
        // Redirige al POS. La creación de facturas se hace exclusivamente desde el módulo POS
        // para garantizar: asignación correcta de NCF, control de caja, cálculo de ITBIS,
        // descuento de stock y registro de pagos en un solo flujo.
        public IActionResult Create()
        {
            return RedirectToAction("Index", "POS");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ClienteId,TipoECF,FechaEmision,FechaVencimiento,PorcentajeITBIS,TipoPago,Notas")] Factura factura)
        {
            // Seguridad: aunque alguien invoque el POST directamente, también redirigimos.
            // El POS es la única vía autorizada para crear facturas.
            return RedirectToAction("Index", "POS");
        }

        // GET: Facturas/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null) return NotFound();

            ViewData["Clientes"] = new SelectList(_context.Clientes.Where(c => c.Activo), "Id", "Nombre", factura.ClienteId);
            return View(factura);
        }

        // POST: Facturas/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,ClienteId,TipoECF,FechaEmision,FechaVencimiento,Estado,TipoPago,PorcentajeITBIS,Notas")] Factura factura)
        {
            if (id != factura.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(factura);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Factura actualizada correctamente.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FacturaExists(factura.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["Clientes"] = new SelectList(_context.Clientes.Where(c => c.Activo), "Id", "Nombre", factura.ClienteId);
            return View(factura);
        }

        // GET: Facturas/Firmar/5
        public async Task<IActionResult> Firmar(int id)
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null) return NotFound();

            if (factura.EstadoDGII != "Pendiente" && factura.EstadoDGII != "Rechazado")
            {
                TempData["ErrorMessage"] = "Esta factura ya ha sido procesada.";
                return RedirectToAction(nameof(Index));
            }

            if (factura.Lineas == null || !factura.Lineas.Any())
            {
                TempData["ErrorMessage"] = "La factura debe tener al menos una línea para firmar.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            // Verificar certificado configurado
            var certValido = await _apiService.ValidarCertificadoAsync();
            if (!certValido)
            {
                TempData["ErrorMessage"] = "No hay certificado digital válido configurado. Configure el certificado en Configuración > DGII.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Generar XML y firmar
                var xml = _facturacionService.GenerarXMLECF(factura, factura.Cliente!);

                var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                if (config != null && !string.IsNullOrEmpty(config.RutaCertificado))
                {
                    // Descifrar el password del certificado (DataProtection) antes de
                    // pasarlo al firmador. Compat con passwords antiguos en plano.
                    var passwordPlano = _certificadoProtector.Unprotect(config.PasswordCertificado ?? string.Empty);
                    var xmlFirmado = await _facturacionService.FirmarXMLAsync(xml, config.RutaCertificado, passwordPlano);

                    factura.XMLFirmado = xmlFirmado;
                    factura.FechaHoraFirma = DateTime.Now;
                    factura.EstadoDGII = "Firmado";

                    // Revertir stock si es una Nota de Crédito (E34)
                    if (factura.TipoECF == "34")
                    {
                        var almacenPrincipal = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
                        if (almacenPrincipal != null && factura.Lineas != null)
                        {
                            foreach (var linea in factura.Lineas)
                            {
                                // FIX B5: match por FK directa (linea.ProductoId) o por código.
                                // El match por nombre es solo último recurso y se loguea.
                                Producto? prod = null;

                                // 1) Match directo por FK si la línea tiene ProductoId
                                if (linea.ProductoId.HasValue)
                                {
                                    prod = await _context.Productos
                                        .FirstOrDefaultAsync(p => p.Id == linea.ProductoId.Value);
                                }

                                // 2) Fallback por código/SKU si no hay FK
                                if (prod == null && !string.IsNullOrEmpty(linea.CodigoItem))
                                {
                                    prod = await _context.Productos
                                        .FirstOrDefaultAsync(p => p.Codigo == linea.CodigoItem);
                                }

                                // 3) Fallback final por nombre (con warning) — solo legacy
                                if (prod == null)
                                {
                                    prod = await _context.Productos
                                        .FirstOrDefaultAsync(p => p.Nombre == linea.NombreItem || p.Nombre == linea.Descripcion);
                                    if (prod != null)
                                    {
                                        _logger.LogWarning(
                                            "NC stock reversal (FIX B5): fallback a match por nombre para línea {LineaId} de factura {FacturaId}. Producto: {ProductoNombre}",
                                            linea.Id, factura.Id, prod.Nombre);
                                    }
                                }
                                if (prod != null)
                                {
                                    var stockAnterior = prod.Stock;
                                    var cantidadEntera = (int)Math.Round(linea.Cantidad);
                                    prod.Stock += cantidadEntera;

                                    var stockAlm = await _context.StocksAlmacen.FirstOrDefaultAsync(s => s.ProductoId == prod.Id && s.AlmacenId == almacenPrincipal.Id);
                                    if (stockAlm != null)
                                    {
                                        stockAlm.Cantidad += cantidadEntera;
                                    }

                                    _context.MovimientosInventario.Add(new MovimientoInventario
                                    {
                                        ProductoId = prod.Id,
                                        TipoMovimiento = TipoMovimiento.EntradaDevolucion,
                                        Cantidad = cantidadEntera,
                                        StockAnterior = stockAnterior,
                                        StockNuevo = prod.Stock,
                                        Motivo = $"Nota de Crédito {factura.eNCF}",
                                        FacturaId = factura.Id,
                                        FechaMovimiento = DateTime.Now,
                                        UsuarioRegistro = User.Identity?.Name ?? "Sistema"
                                    });
                                }
                            }
                        }

                        // === REVERSIÓN AUTOMÁTICA DE COMISIONES ===
                        // Si la NC referencia una factura original con vehículos vendidos, cancelar las comisiones Pendientes
                        if (!string.IsNullOrEmpty(factura.NCFModificado))
                        {
                            var facturaOriginal = await _context.Facturas
                                .FirstOrDefaultAsync(f => f.eNCF == factura.NCFModificado);
                            if (facturaOriginal != null)
                            {
                                var motivo = $"Reversión por NC {factura.eNCF}";
                                await _comisionService.RevertirPorNotaCreditoAsync(
                                    facturaOriginal.Id, motivo, User.Identity?.Name);
                            }
                        }

                        // === ASIENTO CONTABLE DE NC (Fase 3 — Contabilidad autónoma) ===
                        // Genera el reverso contable: D Ventas / C CxC
                        try
                        {
                            await _asientoExtService.GenerarAsientoDeNotaCreditoAsync(factura.Id);
                        }
                        catch (Exception exAsiento)
                        {
                            _logger.LogWarning(exAsiento, "No se pudo generar el asiento contable de NC #{Id}", factura.Id);
                        }
                    }

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Factura {factura.eNCF} firmada digitalmente. Lista para enviar a la DGII.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Error: No se encontró certificado configurado.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al firmar factura {FacturaId}", id);
                TempData["ErrorMessage"] = $"Error al firmar: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Facturas/FirmarYEnviar/5
        /// <summary>
        /// Acción combinada: firma el XML con el certificado y envía a la DGII en
        /// una sola llamada. Si la factura ya está firmada, omite la firma y solo
        /// envía. Si la DGII devuelve error transitorio, el orquestador
        /// <see cref="FacturacionElectronicaAPIService"/> aplica reintentos con
        /// backoff exponencial antes de marcar como Rechazado.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FirmarYEnviar(int id)
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null)
                return NotFound();

            // Estados que NO permiten el flujo combinado.
            if (factura.EstadoDGII == "Aceptado")
            {
                TempData["ErrorMessage"] = $"La factura {factura.eNCF} ya fue aceptada por la DGII.";
                return RedirectToAction(nameof(Index));
            }

            if (factura.Lineas == null || !factura.Lineas.Any())
            {
                TempData["ErrorMessage"] = "La factura debe tener al menos una línea para firmar y enviar.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            if (string.IsNullOrEmpty(factura.eNCF))
            {
                TempData["ErrorMessage"] = "La factura no tiene número e-CF asignado.";
                return RedirectToAction(nameof(Index));
            }

            // 1. Validar certificado antes de empezar.
            var certValido = await _apiService.ValidarCertificadoAsync();
            if (!certValido)
            {
                TempData["ErrorMessage"] = "No hay certificado digital válido configurado. Configure el certificado en Configuración > DGII.";
                return RedirectToAction(nameof(Index));
            }

            // 2. Verificar servicios DGII antes de gastar tiempo en la firma.
            //    (Si están caídos, el usuario lo sabrá rápido y no quedará con un
            //     XML firmado que luego no pueda enviar.)
            var serviciosDisponibles = await _apiService.VerificarServiciosDGIIAsync();
            if (!serviciosDisponibles)
            {
                TempData["ErrorMessage"] = "Los servicios de la DGII no están disponibles en este momento. Puede firmar la factura y enviarla más tarde.";
                return RedirectToAction(nameof(Index));
            }

            // 3. Si todavía no está firmada, firmamos primero.
            if (factura.EstadoDGII != "Firmado" && factura.EstadoDGII != "EnProceso" && factura.EstadoDGII != "Enviado")
            {
                try
                {
                    var xml = _facturacionService.GenerarXMLECF(factura, factura.Cliente!);
                    var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                    if (config == null || string.IsNullOrEmpty(config.RutaCertificado))
                    {
                        TempData["ErrorMessage"] = "No hay certificado configurado.";
                        return RedirectToAction(nameof(Index));
                    }

                    // Descifrar el password del certificado (DataProtection) antes
                    // de pasarlo al firmador. Compat con passwords antiguos en plano.
                    var passwordPlano = _certificadoProtector.Unprotect(config.PasswordCertificado ?? string.Empty);
                    var xmlFirmado = await _facturacionService.FirmarXMLAsync(xml, config.RutaCertificado, passwordPlano);

                    if (string.IsNullOrEmpty(xmlFirmado))
                    {
                        TempData["ErrorMessage"] = "Error al firmar el XML de la factura.";
                        return RedirectToAction(nameof(Index));
                    }

                    factura.XMLFirmado = xmlFirmado;
                    factura.FechaHoraFirma = DateTime.Now;
                    factura.EstadoDGII = "Firmado";

                    // Revertir stock si es una Nota de Crédito (E34) — misma lógica
                    // que la acción Firmar.
                    if (factura.TipoECF == "34")
                    {
                        var almacenPrincipal = await _context.Almacenes
                            .FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
                        if (almacenPrincipal != null)
                        {
                            foreach (var linea in factura.Lineas)
                            {
                                // FIX B5: match por FK directa o código (ver bloque similar arriba).
                                Producto? prod = null;
                                if (linea.ProductoId.HasValue)
                                    prod = await _context.Productos.FirstOrDefaultAsync(p => p.Id == linea.ProductoId.Value);
                                if (prod == null && !string.IsNullOrEmpty(linea.CodigoItem))
                                    prod = await _context.Productos.FirstOrDefaultAsync(p => p.Codigo == linea.CodigoItem);
                                if (prod == null)
                                {
                                    prod = await _context.Productos
                                        .FirstOrDefaultAsync(p => p.Nombre == linea.NombreItem || p.Nombre == linea.Descripcion);
                                    if (prod != null)
                                        _logger.LogWarning("NC stock reversal (FIX B5): fallback por nombre en línea {LineaId}.", linea.Id);
                                }
                                if (prod != null)
                                {
                                    var stockAnterior = prod.Stock;
                                    var cantidadEntera = (int)Math.Round(linea.Cantidad);
                                    prod.Stock += cantidadEntera;

                                    var stockAlm = await _context.StocksAlmacen
                                        .FirstOrDefaultAsync(s => s.ProductoId == prod.Id && s.AlmacenId == almacenPrincipal.Id);
                                    if (stockAlm != null)
                                    {
                                        stockAlm.Cantidad += cantidadEntera;
                                    }

                                    _context.MovimientosInventario.Add(new MovimientoInventario
                                    {
                                        ProductoId = prod.Id,
                                        TipoMovimiento = TipoMovimiento.EntradaDevolucion,
                                        Cantidad = cantidadEntera,
                                        StockAnterior = stockAnterior,
                                        StockNuevo = prod.Stock,
                                        Motivo = $"Nota de Crédito {factura.eNCF}",
                                        FacturaId = factura.Id,
                                        FechaMovimiento = DateTime.Now,
                                        UsuarioRegistro = User.Identity?.Name ?? "Sistema"
                                    });
                                }
                            }
                        }

                        // Reversión automática de comisiones pendientes de la factura original.
                        if (!string.IsNullOrEmpty(factura.NCFModificado))
                        {
                            var facturaOriginal = await _context.Facturas
                                .FirstOrDefaultAsync(f => f.eNCF == factura.NCFModificado);
                            if (facturaOriginal != null)
                            {
                                var motivo = $"Reversión por NC {factura.eNCF}";
                                await _comisionService.RevertirPorNotaCreditoAsync(
                                    facturaOriginal.Id, motivo, User.Identity?.Name);
                            }
                        }
                    }

                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al firmar factura {FacturaId} en FirmarYEnviar", id);
                    TempData["ErrorMessage"] = $"Error al firmar: {ex.Message}";
                    return RedirectToAction(nameof(Index));
                }
            }

            // 4. Enviar a la DGII. El orquestador aplica reintentos automáticos.
            var resultado = await _apiService.EnviarFacturaADGIIAsync(id);

            if (resultado.Exitoso)
            {
                TempData["SuccessMessage"] =
                    $"Factura {resultado.ENCF} firmada y enviada a la DGII exitosamente. TrackId: {resultado.TrackId ?? "—"}. " +
                    "Puede demorar unos minutos en aparecer como Aceptada.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    $"La factura {factura.eNCF} quedó firmada pero NO se pudo enviar a la DGII: {resultado.Mensaje}. " +
                    "Use el botón 'Enviar a DGII' más tarde para reintentar.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Facturas/EnviarDGII/5
        public async Task<IActionResult> EnviarDGII(int id)
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null) return NotFound();

            if (factura.EstadoDGII != "Firmado" && factura.EstadoDGII != "Rechazado")
            {
                TempData["ErrorMessage"] = "La factura debe estar firmada o en estado Rechazado para reenviar.";
                return RedirectToAction(nameof(Index));
            }

            // Verificar servicios DGII disponibles
            var serviciosDisponibles = await _apiService.VerificarServiciosDGIIAsync();
            if (!serviciosDisponibles)
            {
                TempData["ErrorMessage"] = "Los servicios de la DGII no están disponibles en este momento. Intente más tarde.";
                return RedirectToAction(nameof(Index));
            }

            var resultado = await _apiService.EnviarFacturaADGIIAsync(id);

            if (resultado.Exitoso)
            {
                TempData["SuccessMessage"] = $"Factura {resultado.ENCF} enviada a la DGII exitosamente. TrackId: {resultado.TrackId}";
            }
            else
            {
                TempData["ErrorMessage"] = $"Error al enviar: {resultado.Mensaje}";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Facturas/ConsultarEstado/5
        public async Task<IActionResult> ConsultarEstado(int id)
        {
            await _apiService.ConsultarEstadoPendientesAsync();

            var factura = await _context.Facturas.FindAsync(id);
            if (factura != null)
            {
                TempData["SuccessMessage"] = $"Estado actualizado: {factura.EstadoDGII}. {factura.MensajeDGII}";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Facturas/ConsultarEstadoPendientes
        public async Task<IActionResult> ConsultarEstadoPendientes()
        {
            await _apiService.ConsultarEstadoPendientesAsync();

            TempData["SuccessMessage"] = "Estados de facturas pendientes actualizados correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Facturas/DescargarXML/5
        public async Task<IActionResult> DescargarXML(int id)
        {
            var factura = await _context.Facturas.FindAsync(id);
            if (factura == null || string.IsNullOrEmpty(factura.XMLFirmado))
            {
                return NotFound("XML no disponible");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(factura.XMLFirmado);
            return File(bytes, "application/xml", $"{factura.eNCF}.xml");
        }

        // GET: Facturas/DescargarPDF/5
        public async Task<IActionResult> DescargarPDF(int id)
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null) return NotFound();

            // Obtener configuración de la empresa
            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (empresa == null)
            {
                TempData["ErrorMessage"] = "No se ha configurado la empresa emisora. Configure la empresa en el módulo de Configuración.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // Generar PDF con la representación impresa
                var pdfBytes = _pdfService.GenerarFacturaPDF(factura, empresa);

                // Retornar el archivo para visualización directa en el navegador (inline)
                return File(pdfBytes, "application/pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al generar PDF para factura {FacturaId}", id);
                TempData["ErrorMessage"] = "Error al generar el PDF. Por favor, intente nuevamente.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Facturas/AgregarLinea
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarLinea(int facturaId, string descripcion, string? nombreItem, decimal cantidad, decimal precioUnitario, int indicadorFacturacion, int indicadorBienoServicio = 1, string? unidadMedida = null)
        {
            var factura = await _context.Facturas
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == facturaId);

            if (factura == null) return NotFound();

            // Calcular ITBIS por línea
            var itbisRate = indicadorFacturacion == 1 ? 0.18m : 0m;
            var subtotal = cantidad * precioUnitario;
            var montoITBIS = subtotal * itbisRate;

            var linea = new FacturaLinea
            {
                FacturaId = facturaId,
                NumeroLinea = (factura.Lineas?.Count ?? 0) + 1,
                Descripcion = descripcion,
                NombreItem = nombreItem ?? descripcion,
                IndicadorFacturacion = indicadorFacturacion,
                // 1=Bien, 2=Servicio. Antes hardcoded a 2 (servicio), ahora respeta el valor
                // enviado por la UI. Default 1 (Bien) para llamadas que no lo especifiquen.
                IndicadorBienoServicio = indicadorBienoServicio,
                Cantidad = cantidad,
                PrecioUnitario = precioUnitario,
                Subtotal = subtotal,
                MontoITBIS = montoITBIS,
                // FIX B4: UnidadMedida con códigos DGII controlados.
                // Si la UI no envía unidad, derivamos: Servicio=99, Bien=14.
                UnidadMedida = !string.IsNullOrEmpty(unidadMedida) ? unidadMedida : (indicadorBienoServicio == 2 ? "99" : "14")
            };

            _context.FacturaLineas.Add(linea);

            // Recalcular totales
            await RecalcularTotales(facturaId);

            return RedirectToAction(nameof(Edit), new { id = facturaId });
        }

        // POST: Facturas/EliminarLinea
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarLinea(int id)
        {
            var linea = await _context.FacturaLineas.FindAsync(id);
            if (linea == null) return NotFound();

            var facturaId = linea.FacturaId;
            _context.FacturaLineas.Remove(linea);

            await RecalcularTotales(facturaId);

            return RedirectToAction(nameof(Edit), new { id = facturaId });
        }

        // GET: Facturas/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (factura == null) return NotFound();

            return View(factura);
        }

        // POST: Facturas/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string tipoAnulacion, string? motivo)
        {
            var factura = await _context.Facturas.FindAsync(id);
            if (factura == null) return NotFound();

            if (factura.Estado == "Cancelada")
            {
                TempData["ErrorMessage"] = "Esta factura ya está cancelada.";
                return RedirectToAction(nameof(Index));
            }

            // Según la DGII, si ya fue aprobada y se cancela, debe reportarse en el 608.
            // Si no tiene NCF (ej. borrador), simplemente se marca como cancelada.
            
            factura.Estado = "Cancelada";
            factura.TipoAnulacion = tipoAnulacion;
            factura.MotivoAnulacion = motivo;
            
            // Revertir stock al anular
            var lineas = await _context.FacturaLineas.Where(l => l.FacturaId == id).ToListAsync();
            var almacenPrincipal = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacenPrincipal != null && lineas.Any())
            {
                foreach (var linea in lineas)
                {
                    // FIX B5: match por FK directa o código (ver bloques similares arriba).
                    Producto? prod = null;
                    if (linea.ProductoId.HasValue)
                        prod = await _context.Productos.FirstOrDefaultAsync(p => p.Id == linea.ProductoId.Value);
                    if (prod == null && !string.IsNullOrEmpty(linea.CodigoItem))
                        prod = await _context.Productos.FirstOrDefaultAsync(p => p.Codigo == linea.CodigoItem);
                    if (prod == null)
                    {
                        prod = await _context.Productos
                            .FirstOrDefaultAsync(p => p.Nombre == linea.NombreItem || p.Nombre == linea.Descripcion);
                        if (prod != null)
                            _logger.LogWarning("Devolución stock match (FIX B5): fallback por nombre en línea {LineaId}.", linea.Id);
                    }
                    if (prod != null)
                    {
                        var stockAnterior = prod.Stock;
                        var cantidadEntera = (int)Math.Round(linea.Cantidad);
                        prod.Stock += cantidadEntera;

                        var stockAlm = await _context.StocksAlmacen.FirstOrDefaultAsync(s => s.ProductoId == prod.Id && s.AlmacenId == almacenPrincipal.Id);
                        if (stockAlm != null)
                        {
                            stockAlm.Cantidad += cantidadEntera;
                        }

                        _context.MovimientosInventario.Add(new MovimientoInventario
                        {
                            ProductoId = prod.Id,
                            TipoMovimiento = TipoMovimiento.EntradaDevolucion,
                            Cantidad = cantidadEntera,
                            StockAnterior = stockAnterior,
                            StockNuevo = prod.Stock,
                            Motivo = $"Anulación de Factura {factura.eNCF ?? factura.NumeroFactura}",
                            FacturaId = factura.Id,
                            FechaMovimiento = DateTime.Now,
                            UsuarioRegistro = User.Identity?.Name ?? "Sistema"
                        });
                    }
                }
            }

            _context.Update(factura);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Factura {factura.eNCF} cancelada correctamente y marcada para el reporte 608.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Facturas/EmitirNotaCredito/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmitirNotaCredito(int id)
        {
            var original = await _context.Facturas
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (original == null || string.IsNullOrEmpty(original.eNCF))
            {
                TempData["ErrorMessage"] = "Factura original no encontrada o no tiene e-CF.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Estados válidos para emitir NC sobre una factura original:
            // - "Aceptado"        → la DGII ya validó el comprobante (FIX B1: antes era "Aprobado" que es dead state)
            // - "Firmado"         → firmado localmente pero aún no enviado
            // - "EnProceso"       → enviado, DGII está validándolo
            // - "Enviado"         → enviado pero aún no consultado
            // No se permite NC sobre "Pendiente", "Rechazado", "Emitida", "Cancelada" porque el comprobante
            // original no tiene un e-CF válido que se pueda referenciar.
            var estadosValidosParaNc = new[] { "Aceptado", "Firmado", "EnProceso", "Enviado" };
            if (!estadosValidosParaNc.Contains(original.EstadoDGII))
            {
                TempData["ErrorMessage"] = $"Solo se pueden emitir notas de crédito para facturas válidas ante la DGII. Estado actual: '{original.EstadoDGII ?? "sin asignar"}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Verificar rangos para E34 (Nota de Crédito)
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var resultadoRango = await _rangoService.ObtenerSiguienteNumeroAsync("34");
                if (!resultadoRango.Exito)
                {
                    TempData["ErrorMessage"] = "No hay secuencias disponibles para Notas de Crédito (E34). Configúrelas primero en Rangos DGII.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                var notaCredito = new Factura
                {
                    ClienteId = original.ClienteId,
                    TipoECF = "34",
                    NCFModificado = original.eNCF,
                    FechaModificacion = original.FechaEmision, // FIX B3: para <FechaNCFModificado> DGII v1.0
                    FechaEmision = DateTime.Now,
                    FechaVencimiento = DateTime.Now.AddDays(30),
                    eNCF = resultadoRango.Data?.ToString(),
                    Estado = "Pendiente",
                    EstadoDGII = "Pendiente",
                    TipoIngresos = original.TipoIngresos,
                    TipoPago = original.TipoPago,
                    PorcentajeITBIS = original.PorcentajeITBIS,
                    Subtotal = original.Subtotal, // En E34 los montos positivos actúan como crédito
                    MontoITBIS = original.MontoITBIS,
                    TotalITBIS = original.TotalITBIS,
                    Total = original.Total,
                    TotalDOP = original.TotalDOP,
                    Moneda = original.Moneda,
                    TasaCambio = original.TasaCambio,
                    Notas = $"Nota de Crédito que afecta a la factura {original.eNCF}"
                };

                notaCredito.NumeroFactura = notaCredito.eNCF ?? $"NC-{DateTime.Now:yyyyMMdd}-{original.Id}";

                _context.Facturas.Add(notaCredito);
                await _context.SaveChangesAsync();

                // Copiar líneas (idealmente el usuario debería poder borrar las que no aplican, pero las copiamos como base)
                if (original.Lineas != null)
                {
                    foreach (var linea in original.Lineas)
                    {
                        _context.FacturaLineas.Add(new FacturaLinea
                        {
                            FacturaId = notaCredito.Id,
                            NumeroLinea = linea.NumeroLinea,
                            Descripcion = linea.Descripcion,
                            NombreItem = linea.NombreItem,
                            IndicadorFacturacion = linea.IndicadorFacturacion,
                            IndicadorBienoServicio = linea.IndicadorBienoServicio,
                            Cantidad = linea.Cantidad,
                            PrecioUnitario = linea.PrecioUnitario,
                            Subtotal = linea.Subtotal,
                            MontoITBIS = linea.MontoITBIS
                        });
                    }
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Nota de Crédito {notaCredito.eNCF} creada en borrador. Revísela y fírmela.";
                return RedirectToAction(nameof(Edit), new { id = notaCredito.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error al generar Nota de Crédito para factura {Id}", id);
                TempData["ErrorMessage"] = "Ocurrió un error al generar la Nota de Crédito.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // POST: Facturas/EmitirNotaDebito/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmitirNotaDebito(int id)
        {
            var original = await _context.Facturas
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (original == null || string.IsNullOrEmpty(original.eNCF))
            {
                TempData["ErrorMessage"] = "Factura original no encontrada o no tiene e-CF.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Estados válidos para emitir ND sobre una factura original (mismo criterio que EmitirNotaCredito, fix B1):
            // - "Aceptado"  → la DGII ya validó el comprobante
            // - "Firmado"   → firmado localmente pero aún no enviado
            // - "EnProceso" → enviado, DGII está validándolo
            // - "Enviado"   → enviado pero aún no consultado
            var estadosValidosParaNd = new[] { "Aceptado", "Firmado", "EnProceso", "Enviado" };
            if (!estadosValidosParaNd.Contains(original.EstadoDGII))
            {
                TempData["ErrorMessage"] = $"Solo se pueden emitir notas de débito para facturas válidas ante la DGII. Estado actual: '{original.EstadoDGII ?? "sin asignar"}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var resultadoRango = await _rangoService.ObtenerSiguienteNumeroAsync("33"); // 33 = Nota de Débito
                if (!resultadoRango.Exito)
                {
                    TempData["ErrorMessage"] = "No hay secuencias disponibles para Notas de Débito (E33). Configúrelas primero en Rangos DGII.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                var notaDebito = new Factura
                {
                    ClienteId = original.ClienteId,
                    TipoECF = "33",
                    NCFModificado = original.eNCF,
                    FechaModificacion = original.FechaEmision, // FIX B3: para <FechaNCFModificado> DGII v1.0
                    FechaEmision = DateTime.Now,
                    FechaVencimiento = DateTime.Now.AddDays(30),
                    eNCF = resultadoRango.Data?.ToString(),
                    Estado = "Pendiente",
                    EstadoDGII = "Pendiente",
                    TipoIngresos = original.TipoIngresos,
                    TipoPago = original.TipoPago,
                    PorcentajeITBIS = original.PorcentajeITBIS,
                    Subtotal = 0, // Se inicializa en 0 para que el usuario agregue los cargos extra
                    MontoITBIS = 0,
                    TotalITBIS = 0,
                    Total = 0,
                    TotalDOP = 0,
                    Moneda = original.Moneda,
                    TasaCambio = original.TasaCambio,
                    Notas = $"Nota de Débito que afecta a la factura {original.eNCF}. Cargo por penalidad o diferencia."
                };

                notaDebito.NumeroFactura = notaDebito.eNCF ?? $"ND-{DateTime.Now:yyyyMMdd}-{original.Id}";

                _context.Facturas.Add(notaDebito);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Nota de Débito {notaDebito.eNCF} creada en borrador. Agregue los cargos y fírmela.";
                return RedirectToAction(nameof(Edit), new { id = notaDebito.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error al generar Nota de Débito para factura {Id}", id);
                TempData["ErrorMessage"] = "Ocurrió un error al generar la Nota de Débito.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        private async Task RecalcularTotales(int facturaId)
        {
            var factura = await _context.Facturas
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == facturaId);

            if (factura != null)
            {
                var subtotal = factura.Lineas?.Sum(l => l.Subtotal) ?? 0;
                var totalITBIS = factura.Lineas?.Sum(l => l.MontoITBIS) ?? 0;

                factura.Subtotal = subtotal;
                factura.TotalITBIS = totalITBIS;
                factura.MontoITBIS = totalITBIS;
                factura.Total = subtotal + totalITBIS;

                await _context.SaveChangesAsync();
            }
        }

        [HttpGet]
        public async Task<IActionResult> EnviarWhatsApp(int id)
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null) return NotFound();

            var link = _whatsappService.GenerateWhatsAppLink(factura);
            if (string.IsNullOrEmpty(link))
            {
                TempData["ErrorMessage"] = "El cliente no tiene un número de teléfono válido.";
                return RedirectToAction("Details", new { id = id });
            }

            return Redirect(link);
        }

        private bool FacturaExists(int id)
        {
            return _context.Facturas.Any(e => e.Id == id);
        }
        [HttpGet]
        public async Task<IActionResult> GetFacturasJson(string? tipoECF, string? estadoDGII, int page = 1, int pageSize = 10)
        {
            var query = _context.Facturas
                .Include(f => f.Cliente)
                .AsQueryable();

            if (!string.IsNullOrEmpty(tipoECF))
            {
                query = query.Where(f => f.TipoECF == tipoECF);
            }

            if (!string.IsNullOrEmpty(estadoDGII))
            {
                query = query.Where(f => f.EstadoDGII == estadoDGII);
            }

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var facturas = await query
                .OrderByDescending(f => f.FechaEmision)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(f => new
                {
                    id = f.Id,
                    numeroFactura = f.NumeroFactura,
                    eNCF = f.eNCF,
                    tipoECF = f.TipoECF,
                    clienteNombre = f.Cliente != null ? f.Cliente.Nombre : "Consumidor Final",
                    clienteTelefono = f.Cliente != null ? f.Cliente.Telefono : null,
                    fechaEmision = f.FechaEmision.ToString("dd/MM/yyyy"),
                    total = f.Total,
                    estadoDGII = f.EstadoDGII,
                    estado = f.Estado,
                    xmlFirmado = f.XMLFirmado
                })
                .ToListAsync();

            return Json(new
            {
                items = facturas,
                totalItems,
                totalPages,
                currentPage = page,
                pageSize
            });
        }
    }
}
