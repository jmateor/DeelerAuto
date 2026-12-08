using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Clientes;
using Facturapro.Services.Financieras;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Facturapro.Controllers
{
    [Authorize]
    public class ClientesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IClienteDocumentoService _docService;
        private readonly IClienteTimelineService _timeline;
        private readonly IClienteKycValidator _kyc;
        private readonly IClienteService _clienteService;
        private readonly ISolicitudFinanciamientoService _solicitudService;
        private readonly ILogger<ClientesController> _logger;

        public ClientesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IClienteDocumentoService docService,
            IClienteTimelineService timeline,
            IClienteKycValidator kyc,
            IClienteService clienteService,
            ISolicitudFinanciamientoService solicitudService,
            ILogger<ClientesController> logger)
        {
            _context = context;
            _userManager = userManager;
            _docService = docService;
            _timeline = timeline;
            _kyc = kyc;
            _clienteService = clienteService;
            _solicitudService = solicitudService;
            _logger = logger;
        }

        // GET: Clientes
        public async Task<IActionResult> Index()
        {
            var clientes = await _context.Clientes
                .Include(c => c.Facturas)
                .Include(c => c.Documentos)
                .OrderBy(c => c.Nombre)
                .Take(500)
                .ToListAsync();

            return View(clientes);
        }

        // GET: Clientes/Details/5
        public async Task<IActionResult> Details(int? id, string? tab)
        {
            if (id == null) return NotFound();

            var cliente = await _context.Clientes
                .Include(c => c.Facturas)
                .Include(c => c.Documentos)
                .Include(c => c.Notas)
                .Include(c => c.Eventos)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (cliente == null) return NotFound();

            var documentosDeVenta = await _context.VehiculoDocumentos
                .Where(d => d.ClienteId == id
                         || (d.Vehiculo != null && d.Vehiculo.ClientePropietarioId == id)
                         || (d.Factura != null && d.Factura.ClienteId == id)
                         || (d.Vehiculo != null && d.Vehiculo.FacturaVenta != null && d.Vehiculo.FacturaVenta.ClienteId == id)
                         || _context.FacturaLineas.Any(fl => fl.VehiculoId == d.VehiculoId && fl.Factura != null && fl.Factura.ClienteId == id))
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(d => d.Vehiculo!).ThenInclude(v => v.Color)
                .OrderByDescending(d => d.FechaSubida)
                .ToListAsync();

            var solicitudesFinanciamiento = await _solicitudService.ListarPorClienteAsync(id.Value);

            var vm = new ClienteDetalleViewModel
            {
                Cliente = cliente,
                Documentos = cliente.Documentos.OrderByDescending(d => d.FechaSubida).ToList(),
                Notas = cliente.Notas.OrderByDescending(n => n.Fecha).ToList(),
                Eventos = cliente.Eventos.OrderByDescending(e => e.Fecha).ToList(),
                Facturas = (cliente.Facturas ?? []).OrderByDescending(f => f.FechaEmision).ToList(),
                DocumentosDeVenta = documentosDeVenta,
                SolicitudesFinanciamiento = solicitudesFinanciamiento,
                TabActivo = tab ?? "resumen"
            };
            return View(vm);
        }

        // GET: Clientes/Create
        public IActionResult Create()
        {
            return View(new ClienteKycViewModel());
        }

        // POST: Clientes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClienteKycViewModel vm)
        {
            var documentos = vm.TipoPersona == TipoPersonaCliente.PersonaNatural
                ? new[]
                {
                    (Campo: nameof(vm.CedulaFrente), Archivo: vm.CedulaFrente, Tipo: TipoDocumentoCliente.CedulaAnverso),
                    (Campo: nameof(vm.CedulaReverso), Archivo: vm.CedulaReverso, Tipo: TipoDocumentoCliente.CedulaReverso),
                    (Campo: nameof(vm.LicenciaFrente), Archivo: vm.LicenciaFrente, Tipo: TipoDocumentoCliente.LicenciaAnverso),
                    (Campo: nameof(vm.LicenciaReverso), Archivo: vm.LicenciaReverso, Tipo: TipoDocumentoCliente.LicenciaReverso)
                }
                : Array.Empty<(string Campo, IFormFile? Archivo, TipoDocumentoCliente Tipo)>();

            foreach (var documento in documentos)
            {
                if (documento.Archivo == null)
                {
                    if (!vm.CompletarDocumentosDespues)
                        ModelState.AddModelError(documento.Campo, "Adjunte este documento o elija completar los documentos después.");
                    continue;
                }
                try
                {
                    ClienteDocumentoService.ValidarArchivo(documento.Archivo);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(documento.Campo, ex.Message);
                }
            }
            if (!ModelState.IsValid && documentos.Any(d => d.Archivo != null))
                ModelState.AddModelError(string.Empty, "Los documentos todavía no se guardaron. Corrija los datos y vuelva a seleccionar los archivos antes de enviar el formulario.");

            if (ModelState.IsValid)
            {
                var cliente = vm.ToEntity();
                cliente.FechaAlta = DateTime.Now;
                cliente.UsuarioAltaId = _userManager.GetUserId(User);
                _context.Add(cliente);
                await _context.SaveChangesAsync();

                await _timeline.RegistrarAsync(cliente.Id, ClienteEvento.Tipos.Alta, cliente.UsuarioAltaId,
                    $"Cliente creado: {cliente.NombreCompleto}");

                var erroresDocumentos = new List<string>();
                var documentosGuardados = 0;
                foreach (var documento in documentos.Where(d => d.Archivo != null))
                {
                    try
                    {
                        var esLicencia = documento.Tipo is TipoDocumentoCliente.LicenciaAnverso or TipoDocumentoCliente.LicenciaReverso;
                        await _docService.SubirAsync(cliente.Id, documento.Archivo!, documento.Tipo,
                            esLicencia ? vm.FechaEmisionLicencia : null,
                            esLicencia ? vm.FechaVencimientoLicencia : null,
                            null, cliente.UsuarioAltaId ?? string.Empty, HttpContext.RequestAborted);
                        documentosGuardados++;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or DbUpdateException)
                    {
                        // El cliente ya existe: continuar desde su ficha evita duplicarlo al reenviar el alta.
                        _logger.LogError(ex, "No se pudo adjuntar {TipoDocumento} al cliente {ClienteId} durante el alta", documento.Tipo, cliente.Id);
                        erroresDocumentos.Add(documento.Tipo.ToString());
                    }
                }
                if (erroresDocumentos.Count > 0)
                    TempData["ErrorMessage"] = $"El cliente se registró, pero no se pudieron guardar estos documentos: {string.Join(", ", erroresDocumentos)}. Cárguelos desde esta ficha; no necesita crear el cliente de nuevo.";
                TempData["SuccessMessage"] = documentosGuardados > 0
                    ? $"Cliente creado. Se guardaron {documentosGuardados} documentos en su expediente; están pendientes de revisión."
                    : "Cliente creado. Puede completar su expediente desde Documentos y Expediente.";
                return RedirectToAction(nameof(Details), new { id = cliente.Id, tab = "documentos" });
            }
            return View(vm);
        }

        // GET: Clientes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound();
            return View(ClienteKycViewModel.FromEntity(cliente));
        }

        // POST: Clientes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ClienteKycViewModel vm)
        {
            if (id != vm.Id) return NotFound();
            if (!ModelState.IsValid) return View(vm);

            try
            {
                var cliente = await _context.Clientes.FindAsync(id);
                if (cliente == null) return NotFound();
                vm.ToEntity(cliente);
                cliente.FechaModificacion = DateTime.Now;
                cliente.UsuarioModificacionId = _userManager.GetUserId(User);
                _context.Update(cliente);
                await _context.SaveChangesAsync();

                await _timeline.RegistrarAsync(cliente.Id, ClienteEvento.Tipos.Modificacion,
                    cliente.UsuarioModificacionId, $"Cliente modificado: {cliente.NombreCompleto}");

                TempData["SuccessMessage"] = "Cliente actualizado correctamente.";
                return RedirectToAction(nameof(Details), new { id = cliente.Id });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ClienteExists(vm.Id)) return NotFound();
                throw;
            }
        }

        // GET: Clientes/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var cliente = await _context.Clientes.FirstOrDefaultAsync(m => m.Id == id);
            if (cliente == null) return NotFound();
            return View(cliente);
        }

        // POST: Clientes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente != null)
            {
                _context.Clientes.Remove(cliente);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Cliente eliminado correctamente.";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ClienteExists(int id) => _context.Clientes.Any(e => e.Id == id);

        // ====================================================================
        // ENDPOINTS: DOCUMENTOS DEL CLIENTE (KYC)
        // ====================================================================

        // POST: Clientes/SubirDocumento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubirDocumento(int clienteId, IFormFile archivo, TipoDocumentoCliente tipo,
            DateTime? fechaEmision, DateTime? fechaVencimiento, string? notas)
        {
            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _docService.SubirAsync(clienteId, archivo, tipo, fechaEmision, fechaVencimiento, notas, userId);
                TempData["SuccessMessage"] = $"Documento '{tipo}' subido correctamente.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id = clienteId, tab = "documentos" });
        }

        // POST: Clientes/EliminarDocumento/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> EliminarDocumento(int documentoId, int clienteId)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            await _docService.EliminarAsync(documentoId, userId);
            TempData["SuccessMessage"] = "Documento eliminado.";
            return RedirectToAction(nameof(Details), new { id = clienteId, tab = "documentos" });
        }

        // GET: Clientes/DescargarDocumento/5
        public async Task<IActionResult> DescargarDocumento(int documentoId)
        {
            var doc = await _docService.ObtenerPorIdAsync(documentoId);
            if (doc == null) return NotFound();
            var bytes = await _docService.ObtenerBytesAsync(documentoId);
            if (bytes.Length == 0) return NotFound("Archivo no encontrado en disco.");
            return File(bytes, doc.TipoMime ?? "application/octet-stream", doc.NombreArchivo);
        }

        // POST: Clientes/MarcarDocumentoValido/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> MarcarDocumentoValido(int documentoId, int clienteId)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            await _docService.MarcarValidoAsync(documentoId, userId);
            TempData["SuccessMessage"] = "Documento marcado como válido.";
            return RedirectToAction(nameof(Details), new { id = clienteId, tab = "documentos" });
        }

        // POST: Clientes/MarcarDocumentoRechazado/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> MarcarDocumentoRechazado(int documentoId, int clienteId, string? motivo)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            await _docService.MarcarRechazadoAsync(documentoId, userId, motivo ?? string.Empty);
            TempData["SuccessMessage"] = "Documento rechazado.";
            return RedirectToAction(nameof(Details), new { id = clienteId, tab = "documentos" });
        }

        // ====================================================================
        // ENDPOINTS: KYC (Checklist)
        // ====================================================================

        // GET: Clientes/ValidarKyc?clienteId=...&vehiculoId=...&tipoDocumento=...
        [HttpGet]
        public async Task<IActionResult> ValidarKyc(int clienteId, int vehiculoId, TipoDocumentoExpediente tipoDocumento)
        {
            var checklist = await _kyc.ValidarAsync(clienteId, vehiculoId, tipoDocumento);
            return Json(checklist);
        }

        // GET: Clientes/ObtenerChecklistHtml?clienteId=...&vehiculoId=...&tipoDocumento=...
        // Devuelve el partial _KycChecklist.cshtml renderizado como HTML para AJAX.
        [HttpGet]
        public async Task<IActionResult> ObtenerChecklistHtml(int clienteId, int vehiculoId, TipoDocumentoExpediente tipoDocumento)
        {
            var checklist = await _kyc.ValidarAsync(clienteId, vehiculoId, tipoDocumento);
            return PartialView("~/Views/Clientes/_KycChecklist.cshtml", checklist);
        }

        // GET: Clientes/KycStatus/5  (resumen JSON)
        [HttpGet]
        public async Task<IActionResult> KycStatus(int id)
        {
            var status = await _clienteService.ObtenerKycStatusAsync(id);
            return Json(status);
        }

        // ====================================================================
        // ENDPOINTS: JSON (compatibilidad)
        // ====================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearRapido([Bind("Nombre,Email,NIF,Direccion,Ciudad,Telefono")] Cliente cliente)
        {
            if (string.IsNullOrEmpty(cliente.Nombre))
                return BadRequest(new { success = false, message = "El nombre es obligatorio" });

            cliente.FechaAlta = DateTime.Now;
            cliente.Activo = true;
            _context.Add(cliente);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Cliente creado correctamente",
                cliente = new
                {
                    Id = cliente.Id,
                    Nombre = cliente.Nombre,
                    RNC = cliente.RNC,
                    Direccion = cliente.Direccion,
                    Telefono = cliente.Telefono,
                    Email = cliente.Email
                }
            });
        }

        [HttpGet]
        public async Task<IActionResult> BuscarPorRNC(string rnc)
        {
            if (string.IsNullOrWhiteSpace(rnc))
                return BadRequest(new { mensaje = "RNC requerido" });

            rnc = rnc.Trim();
            var contribuyente = await _context.RegistrosContribuyentes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.RNC == rnc);

            if (contribuyente == null && rnc.Length == 9)
            {
                var rncPadded = rnc.PadLeft(11, '0');
                contribuyente = await _context.RegistrosContribuyentes
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.RNC == rncPadded);
            }

            if (contribuyente == null)
                return NotFound(new { mensaje = "Contribuyente no encontrado en la base local" });

            return Json(new
            {
                rnc = contribuyente.RNC,
                nombre = contribuyente.RazonSocial,
                actividad = contribuyente.ActividadEconomica,
                estado = contribuyente.Estado,
                regimen = contribuyente.RegimenPago,
                fechaInicio = contribuyente.FechaInicioOperaciones
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetClientesJson(string? q, string? estado, string? kycStatus)
        {
            var query = _context.Clientes
                .Include(c => c.Facturas)
                .Include(c => c.Documentos)
                .AsQueryable();

            if (!string.IsNullOrEmpty(q))
            {
                q = q.ToLower();
                query = query.Where(c => c.Nombre.ToLower().Contains(q) ||
                                         (c.RNC != null && c.RNC.Contains(q)) ||
                                         (c.Email != null && c.Email.ToLower().Contains(q)));
            }

            if (!string.IsNullOrEmpty(estado))
            {
                bool activo = estado == "activo";
                query = query.Where(c => c.Activo == activo);
            }

            var clientes = await query.OrderBy(c => c.Nombre).Take(500).ToListAsync();

            if (!string.IsNullOrEmpty(kycStatus))
            {
                clientes = clientes.Where(c => string.Equals(c.KycStatus, kycStatus, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return Json(clientes.Select(c => new
            {
                c.Id,
                c.Nombre,
                c.Email,
                c.RNC,
                c.NIF,
                c.Telefono,
                c.Ciudad,
                c.TipoPersona,
                c.Activo,
                c.KycStatus,
                KYC = c.KycStatus,
                c.LicenciaVigente,
                c.DiasParaVencimientoLicencia,
                c.ListaRiesgo,
                TotalFacturas = c.Facturas?.Count ?? 0,
                TotalFacturado = c.Facturas?.Where(f => f.Estado == "Pagada").Sum(f => f.Total) ?? 0
            }));
        }

        /// <summary>
        /// Obtiene los vehículos asociados a un cliente (comprados, asignados o facturados).
        /// Si el cliente no tiene compras, retorna una lista de vehículos disponibles en inventario
        /// con una indicación clara para la interfaz de usuario.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ObtenerVehiculosPorCliente(int clienteId)
        {
            if (clienteId <= 0)
            {
                return Json(new { tieneVehiculos = false, mensaje = "Cliente no especificado.", vehiculos = new List<object>() });
            }

            var cliente = await _context.Clientes.FindAsync(clienteId);
            if (cliente == null)
            {
                return Json(new { tieneVehiculos = false, mensaje = "Cliente no encontrado.", vehiculos = new List<object>() });
            }

            // 1. Buscar vehículos comprados o asignados directamente a este cliente
            var vehiculosCliente = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Almacen)
                .Where(v => v.Activo && (
                    v.ClientePropietarioId == clienteId ||
                    (v.FacturaVenta != null && v.FacturaVenta.ClienteId == clienteId) ||
                    _context.FacturaLineas.Any(fl => fl.VehiculoId == v.Id && fl.Factura != null && fl.Factura.ClienteId == clienteId)
                ))
                .OrderByDescending(v => v.FechaVenta ?? v.FechaIngreso)
                .ToListAsync();

            if (vehiculosCliente.Any())
            {
                var preciosMap = await Facturapro.Services.Vehiculos.VehiculoPrecioResolver.ObtenerPreciosYMetodosMapAsync(_context, vehiculosCliente.Select(v => v.Id), clienteId);

                var lista = vehiculosCliente.Select(v =>
                {
                    var (prc, met) = preciosMap.TryGetValue(v.Id, out var pm) ? pm : (v.PrecioVentaPublico ?? v.PrecioLista ?? 0m, "Contado");
                    return new
                    {
                        id = v.Id,
                        descripcion = $"{v.Marca?.Nombre} {v.Modelo?.Nombre} {v.Anio}".Trim(),
                        vin = v.NumeroChasis ?? v.VIN ?? "S/N",
                        placa = string.IsNullOrWhiteSpace(v.Placa) ? "En Trámite" : v.Placa,
                        color = v.Color?.Nombre ?? "N/A",
                        anio = v.Anio,
                        precioVenta = prc,
                        metodoPago = met,
                        estado = v.Estado,
                        almacen = v.Almacen != null ? $"{v.Almacen.Nombre} (Fila: {v.Fila ?? "-"}, Pos: {v.Posicion ?? "-"})" : "Patio Central",
                        esCompraCliente = true
                    };
                }).ToList();

                return Json(new
                {
                    tieneVehiculos = true,
                    mensaje = $"Se encontró {(lista.Count == 1 ? "1 vehículo registrado/comprado" : $"{lista.Count} vehículos registrados/comprados")} por {cliente.Nombre}.",
                    vehiculos = lista
                });
            }
            else
            {
                // El cliente NO tiene compras de vehículos en el sistema.
                // Proporcionamos los vehículos disponibles en concesionario como alternativa.
                var vehiculosDisponibles = await _context.Vehiculos
                    .Include(v => v.Marca)
                    .Include(v => v.Modelo)
                    .Include(v => v.Color)
                    .Include(v => v.Almacen)
                    .Where(v => v.Activo && (v.Estado == "Disponible" || v.Estado == "ListoParaVenta" || v.Estado == "Reservado" || v.Estado == "EnNegociacion"))
                    .OrderBy(v => v.Marca!.Nombre)
                    .ThenBy(v => v.Modelo!.Nombre)
                    .Take(150)
                    .ToListAsync();

                var preciosDisponiblesMap = await Facturapro.Services.Vehiculos.VehiculoPrecioResolver.ObtenerPreciosYMetodosMapAsync(_context, vehiculosDisponibles.Select(v => v.Id));

                var listaDisponibles = vehiculosDisponibles.Select(v =>
                {
                    var (prc, met) = preciosDisponiblesMap.TryGetValue(v.Id, out var pm) ? pm : (v.PrecioVentaPublico ?? v.PrecioLista ?? 0m, "Contado");
                    return new
                    {
                        id = v.Id,
                        descripcion = $"{v.Marca?.Nombre} {v.Modelo?.Nombre} {v.Anio}".Trim(),
                        vin = v.NumeroChasis ?? v.VIN ?? "S/N",
                        placa = string.IsNullOrWhiteSpace(v.Placa) ? "Sin Placa" : v.Placa,
                        color = v.Color?.Nombre ?? "N/A",
                        anio = v.Anio,
                        precioVenta = prc,
                        metodoPago = met,
                        estado = v.Estado,
                        almacen = v.Almacen != null ? $"{v.Almacen.Nombre} (Fila: {v.Fila ?? "-"}, Pos: {v.Posicion ?? "-"})" : "Patio Central",
                        esCompraCliente = false
                    };
                }).ToList();

                return Json(new
                {
                    tieneVehiculos = false,
                    mensaje = $"⚠️ Aviso: El cliente {cliente.Nombre} no tiene compras de vehículos registradas en el sistema. Puedes seleccionar un vehículo disponible en inventario.",
                    vehiculos = listaDisponibles
                });
            }
        }
    }
}
