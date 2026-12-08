using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Financieras;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin,Gerente")]
    public class SolicitudesFinanciamientoController : Controller
    {
        private readonly ISolicitudFinanciamientoService _solicitudService;
        private readonly IFinancieraService _financieraService;
        private readonly IPaqueteFinanciamientoPdfService _pdfService;
        private readonly ApplicationDbContext _context;

        public SolicitudesFinanciamientoController(
            ISolicitudFinanciamientoService solicitudService,
            IFinancieraService financieraService,
            IPaqueteFinanciamientoPdfService pdfService,
            ApplicationDbContext context)
        {
            _solicitudService = solicitudService;
            _financieraService = financieraService;
            _pdfService = pdfService;
            _context = context;
        }

        // ============================================================
        // INDEX — LISTADO CON FILTROS
        // ============================================================

        public async Task<IActionResult> Index(
            EstadoSolicitudFinanciamiento? estado,
            int? clienteId, int? financieraId, int? vehiculoId,
            DateTime? desde, DateTime? hasta,
            string? busqueda, int pagina = 1)
        {
            ViewData["Title"] = "Solicitudes de Financiamiento";

            var (items, total) = await _solicitudService.ListarAsync(
                estado, clienteId, financieraId, vehiculoId, desde, hasta, busqueda, pagina, 20);

            var vm = new SolicitudFinanciamientoIndexViewModel
            {
                Solicitudes = items,
                EstadoFiltro = estado,
                ClienteId = clienteId,
                FinancieraId = financieraId,
                VehiculoId = vehiculoId,
                Desde = desde,
                Hasta = hasta,
                Busqueda = busqueda,
                Pagina = pagina,
                TamanoPagina = 20,
                Total = total
            };

            // Cargar dropdowns
            vm.Clientes = await _context.Clientes
                .Where(c => c.Activo)
                .OrderBy(c => c.Nombre)
                .Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.NombreCompleto
                })
                .Take(200)
                .ToListAsync();

            var financieras = await _financieraService.ListarActivasAsync();
            vm.Financieras = financieras.Select(f => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = f.Id.ToString(),
                Text = f.Nombre
            }).ToList();

            return View(vm);
        }

        // ============================================================
        // CREATE — CON PRELLENADO OPCIONAL DESDE FACTURA
        // ============================================================

        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Create(int? facturaId = null, int? clienteId = null, int? vehiculoId = null)
        {
            ViewData["Title"] = "Nueva Solicitud de Financiamiento";

            var vm = new SolicitudFinanciamientoCreateViewModel
            {
                FacturaId = facturaId,
                ClienteIdPreseleccionado = clienteId,
                VehiculoIdPreseleccionado = vehiculoId
            };

            // Si viene de una factura, prellenar
            if (facturaId.HasValue)
            {
                var factura = await _context.Facturas
                    .Include(f => f.Cliente)
                    .Include(f => f.Lineas)
                    .FirstOrDefaultAsync(f => f.Id == facturaId.Value);

                if (factura != null)
                {
                    vm.ClienteId = factura.ClienteId;
                    vm.ClienteIdPreseleccionado = factura.ClienteId;
                    vm.NombreClientePreseleccionado = factura.Cliente?.NombreCompleto;
                    vm.NumeroFacturaOrigen = factura.NumeroFactura;
                    vm.MontoSolicitado = factura.Total;
                    vm.FacturaId = facturaId;

                    // Si la factura tiene líneas con vehículos, tomar el primero
                    var primeraLineaConVehiculo = factura.Lineas?.FirstOrDefault(l => l.VehiculoId.HasValue);
                    if (primeraLineaConVehiculo?.VehiculoId != null)
                    {
                        vm.VehiculoId = primeraLineaConVehiculo.VehiculoId.Value;
                        vm.VehiculoIdPreseleccionado = vm.VehiculoId;
                    }
                }
            }
            else if (clienteId.HasValue)
            {
                vm.ClienteId = clienteId.Value;
                vm.ClienteIdPreseleccionado = clienteId;
            }
            else if (vehiculoId.HasValue)
            {
                vm.VehiculoId = vehiculoId.Value;
                vm.VehiculoIdPreseleccionado = vehiculoId;
            }

            await LlenarListasParaCreateAsync(vm);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Create(SolicitudFinanciamientoCreateViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await LlenarListasParaCreateAsync(vm);
                ViewData["Title"] = "Nueva Solicitud de Financiamiento";
                return View(vm);
            }

            var solicitud = new SolicitudFinanciamiento
            {
                ClienteId = vm.ClienteId,
                FinancieraId = vm.FinancieraId,
                VehiculoId = vm.VehiculoId,
                FacturaId = vm.FacturaId,
                MontoSolicitado = vm.MontoSolicitado,
                PlazoMeses = vm.PlazoMeses,
                TasaPropuesta = vm.TasaPropuesta,
                CuotaMensual = vm.CuotaMensual,
                Observaciones = vm.Observaciones
            };

            try
            {
                var s = await _solicitudService.CrearAsync(solicitud, User.Identity?.Name);

                // Si el usuario marcó documentos en el form, los persistimos en el JSON
                if (vm.DocumentosSeleccionados.Any())
                {
                    await _solicitudService.MarcarEnviadaAsync(s.Id, vm.DocumentosSeleccionados, User.Identity?.Name);
                    TempData["SuccessMessage"] = $"Solicitud #{s.Id:D6} creada y marcada como Enviada.";
                }
                else
                {
                    TempData["SuccessMessage"] = $"Solicitud #{s.Id:D6} creada en estado Borrador.";
                }

                return RedirectToAction(nameof(Details), new { id = s.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al crear la solicitud: " + ex.Message);
                await LlenarListasParaCreateAsync(vm);
                return View(vm);
            }
        }

        // ============================================================
        // DETAILS
        // ============================================================

        public async Task<IActionResult> Details(int id)
        {
            var s = await _solicitudService.ObtenerPorIdAsync(id);
            if (s == null) return NotFound();

            var vm = new SolicitudFinanciamientoDetailsViewModel
            {
                Solicitud = s
            };

            // Documentos incluidos
            var idsIncluidos = await _solicitudService.DeserializarDocumentosIncluidosAsync(s.DocumentosIncluidosJson);
            if (idsIncluidos.Any())
            {
                vm.DocumentosIncluidos = await _context.ClienteDocumentos
                    .Where(d => idsIncluidos.Contains(d.Id))
                    .OrderBy(d => d.TipoDocumento)
                    .ToListAsync();
            }

            // Todos los documentos del cliente para que el operador pueda agregar más
            vm.DocumentosDisponiblesCliente = await _context.ClienteDocumentos
                .Where(d => d.ClienteId == s.ClienteId)
                .OrderBy(d => d.TipoDocumento)
                .ToListAsync();

            ViewData["Title"] = $"Solicitud #{s.Id:D6}";
            return View(vm);
        }

        // ============================================================
        // ENVIAR (Borrador → Enviada)
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Enviar(int id, List<int> documentos)
        {
            try
            {
                await _solicitudService.MarcarEnviadaAsync(id, documentos ?? new List<int>(), User.Identity?.Name);
                TempData["SuccessMessage"] = "Solicitud marcada como Enviada.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // ============================================================
        // REGISTRAR RESPUESTA (Aprobada/Rechazada)
        // ============================================================

        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Respuesta(int id)
        {
            var s = await _solicitudService.ObtenerPorIdAsync(id);
            if (s == null) return NotFound();
            if (s.EstaCerrada)
            {
                TempData["ErrorMessage"] = "La solicitud ya está cerrada.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var vm = new SolicitudFinanciamientoRespuestaViewModel
            {
                SolicitudId = s.Id,
                ClienteNombre = s.Cliente?.NombreCompleto ?? "—",
                FinancieraNombre = s.Financiera?.Nombre ?? "—",
                MontoSolicitado = s.MontoSolicitado,
                PlazoMeses = s.PlazoMeses,
                MontoAprobado = s.MontoSolicitado,
                TasaAprobada = s.TasaPropuesta,
                PlazoAprobado = s.PlazoMeses,
                CuotaAprobada = s.CuotaMensual,
                FechaPrimerPago = DateTime.Now.AddMonths(1)
            };

            ViewData["Title"] = $"Registrar Respuesta — Solicitud #{s.Id:D6}";
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Respuesta(SolicitudFinanciamientoRespuestaViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Registrar Respuesta";
                return View(vm);
            }

            var (ok, mensaje, _) = await _solicitudService.RegistrarRespuestaAsync(
                vm.SolicitudId, vm.Aprobada,
                vm.MontoAprobado, vm.TasaAprobada, vm.PlazoAprobado,
                vm.CuotaAprobada, vm.FechaPrimerPago,
                vm.MotivoRechazo, User.Identity?.Name);

            if (ok)
                TempData["SuccessMessage"] = mensaje;
            else
                TempData["ErrorMessage"] = mensaje;

            return RedirectToAction(nameof(Details), new { id = vm.SolicitudId });
        }

        // ============================================================
        // DESISTIR
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Desistir(int id, string motivo)
        {
            if (string.IsNullOrWhiteSpace(motivo))
            {
                TempData["ErrorMessage"] = "Debe indicar un motivo de desistimiento.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var ok = await _solicitudService.DesistirAsync(id, motivo, User.Identity?.Name);
            if (ok)
                TempData["SuccessMessage"] = "Solicitud marcada como desistida.";
            else
                TempData["ErrorMessage"] = "No se pudo desistir de la solicitud.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // ============================================================
        // DESCARGAR PAQUETE PDF
        // ============================================================

        public async Task<IActionResult> DescargarPaquete(int id)
        {
            var s = await _solicitudService.ObtenerPorIdAsync(id);
            if (s == null) return NotFound();

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (empresa == null)
            {
                TempData["ErrorMessage"] = "Configure la empresa antes de generar PDFs.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var idsIncluidos = await _solicitudService.DeserializarDocumentosIncluidosAsync(s.DocumentosIncluidosJson);
            var documentos = idsIncluidos.Any()
                ? await _context.ClienteDocumentos.Where(d => idsIncluidos.Contains(d.Id)).ToListAsync()
                : new List<ClienteDocumento>();

            var bytes = _pdfService.GenerarPaquete(s, empresa, documentos);
            var filename = $"SolicitudFinanciamiento_{s.Id:D6}_{DateTime.Now:yyyyMMdd}.pdf";
            return File(bytes, "application/pdf", filename);
        }

        // ============================================================
        // AJAX: Documentos de un cliente (para cuando se selecciona)
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> ObtenerDocumentosCliente(int clienteId)
        {
            var docs = await _context.ClienteDocumentos
                .Where(d => d.ClienteId == clienteId)
                .OrderBy(d => d.TipoDocumento)
                .Select(d => new
                {
                    id = d.Id,
                    tipo = d.TipoDocumento.ToString(),
                    tipoDisplay = d.TipoDocumento.ToString(),
                    nombre = d.NombreArchivo,
                    estado = d.Estado.ToString()
                })
                .ToListAsync();
            return Json(docs);
        }

        // ============================================================
        // HELPERS
        // ============================================================

        private async Task LlenarListasParaCreateAsync(SolicitudFinanciamientoCreateViewModel vm)
        {
            vm.ClientesDisponibles = await _context.Clientes
                .Where(c => c.Activo)
                .OrderBy(c => c.Nombre)
                .Take(200)
                .ToListAsync();

            vm.FinancierasActivas = await _financieraService.ListarActivasAsync();

            vm.VehiculosDisponibles = await _context.Vehiculos
                .Where(v => v.Activo && (v.Estado == "Disponible" || v.Estado == "ListoParaVenta" || v.Estado == "EnNegociacion" || v.Estado == "Reservado"))
                .OrderByDescending(v => v.FechaIngreso)
                .Take(200)
                .ToListAsync();

            if (vm.ClienteId > 0)
            {
                vm.DocumentosDelCliente = await _context.ClienteDocumentos
                    .Where(d => d.ClienteId == vm.ClienteId)
                    .OrderBy(d => d.TipoDocumento)
                    .ToListAsync();
            }
        }

        // ============================================================
        // PRE-EVALUACIÓN Y CALCULADORA MULTIFINANCIERA
        // ============================================================

        // GET: /SolicitudesFinanciamiento/PreEvaluacion?vehiculoId=5&clienteId=12
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> PreEvaluacion(int? vehiculoId = null, int? clienteId = null, int? financieraId = null)
        {
            ViewData["Title"] = "Pre-Evaluación Crediticia & Calculadora de Financiamiento";
            var vm = await _solicitudService.PrepararPreEvaluacionAsync(vehiculoId, clienteId, financieraId);
            return View(vm);
        }

        // POST: /SolicitudesFinanciamiento/PreEvaluacion
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> PreEvaluacion(PreEvaluacionFinancieraViewModel vm, string accion = "Guardar")
        {
            if (!ModelState.IsValid)
            {
                var prep = await _solicitudService.PrepararPreEvaluacionAsync(vm.VehiculoId, vm.ClienteId, vm.FinancieraId);
                vm.ClientesList = prep.ClientesList;
                vm.FinancierasList = prep.FinancierasList;
                vm.VehiculosDisponibles = prep.VehiculosDisponibles;
                vm.ComparativaFinancieras = await _solicitudService.ObtenerComparativaFinancierasAsync(vm.MontoAFinanciar, vm.PlazoMeses);
                return View(vm);
            }

            try
            {
                var resultado = await _solicitudService.ProcesarPreEvaluacionAsync(vm, User.Identity?.Name);
                resultado.AccionEjecutada = accion;

                if (accion == "WhatsApp" && !string.IsNullOrEmpty(resultado.EnlaceWhatsAppGenerado))
                {
                    TempData["SuccessMessage"] = $"Pre-Evaluación generada con éxito. Redirigiendo a WhatsApp...";
                    return Redirect(resultado.EnlaceWhatsAppGenerado);
                }

                TempData["SuccessMessage"] = $"Pre-Evaluación crediticia procesada. Solicitud #{resultado.SolicitudIdCreada:D6} registrada en el sistema.";
                return RedirectToAction(nameof(Details), new { id = resultado.SolicitudIdCreada });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al procesar la pre-evaluación: " + ex.Message);
                var prep = await _solicitudService.PrepararPreEvaluacionAsync(vm.VehiculoId, vm.ClienteId, vm.FinancieraId);
                vm.ClientesList = prep.ClientesList;
                vm.FinancierasList = prep.FinancierasList;
                vm.VehiculosDisponibles = prep.VehiculosDisponibles;
                vm.ComparativaFinancieras = await _solicitudService.ObtenerComparativaFinancierasAsync(vm.MontoAFinanciar, vm.PlazoMeses);
                return View(vm);
            }
        }

        // GET: /SolicitudesFinanciamiento/CompararFinancieras?monto=750000&plazo=48
        [HttpGet]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> CompararFinancieras(decimal monto, int plazo = 48)
        {
            var comparativa = await _solicitudService.ObtenerComparativaFinancierasAsync(monto, plazo);
            return Json(comparativa);
        }
    }
}
