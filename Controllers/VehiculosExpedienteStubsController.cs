using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Clientes;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    // ========================================================================
    // CARTA DE RUTA
    // ========================================================================
    [Authorize]
    public class VehiculosExpedienteCartaRutaController : VehiculosExpedienteCategoriaController
    {
        private readonly IGeneradorCartaRutaService _generador;
        private readonly IClienteKycValidator _kyc;

        protected override string SlugCategoria => "CartaRuta";
        protected override string NombreCategoria => "Carta de Ruta";
        protected override string IconoCategoria => "ri-route-line";
        protected override string ColorCategoria => "warning";
        protected override string NombreVista => "CartaRuta";

        public VehiculosExpedienteCartaRutaController(
            ApplicationDbContext context,
            IGeneradorCartaRutaService generador,
            IClienteKycValidator kyc,
            UserManager<ApplicationUser> userManager)
            : base(context, userManager)
        {
            _generador = generador;
            _kyc = kyc;
        }

        public async Task<IActionResult> Index(int? vehiculoId)
        {
            ViewData["Slug"] = SlugCategoria;
            ViewData["NombreCategoria"] = NombreCategoria;
            ViewData["Icono"] = IconoCategoria;
            ViewData["Color"] = ColorCategoria;
            var (docs, total) = await ListarDocumentosAsync(vehiculoId);
            ViewData["Documentos"] = docs;
            ViewData["TotalDocumentos"] = total;
            ViewData["Page"] = 1;
            ViewData["PageSize"] = 50;
            ViewData["VehiculoId"] = vehiculoId;
            return View();
        }

        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Generar(int? vehiculoId, int? clienteId)
        {
            var vm = new VehiculoCartaRutaViewModel
            {
                Vehiculos = await ListarVehiculosAsync(vehiculoId),
                Clientes = await ListarClientesAsync(),
                Fecha = DateTime.Today,
                VehiculoId = vehiculoId ?? 0,
                ClienteId = clienteId ?? 0
            };
            if (clienteId.HasValue && vehiculoId.HasValue)
            {
                var checklist = await _kyc.ValidarAsync(clienteId.Value, vehiculoId.Value, TipoDocumentoExpediente.CartaRuta);
                ViewData["KycChecklist"] = checklist;
            }
            ViewData["Slug"] = SlugCategoria;
            ViewData["NombreCategoria"] = NombreCategoria;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Generar(VehiculoCartaRutaViewModel vm, bool forzarKyc = true)
        {
            try
            {
                if (!vm.ClienteId.HasValue || vm.ClienteId.Value <= 0 || vm.VehiculoId <= 0)
                {
                    TempData["Error"] = "Debe seleccionar un cliente y un vehículo válidos.";
                    return RedirectToAction(nameof(Generar), new { vehiculoId = vm.VehiculoId, clienteId = vm.ClienteId });
                }

                var checklist = await _kyc.ValidarAsync(vm.ClienteId.Value, vm.VehiculoId, TipoDocumentoExpediente.CartaRuta);
                if (!checklist.EsValido)
                {
                    TempData["Warning"] = $"Carta de Ruta generada. Aviso: El cliente tiene {checklist.Faltantes.Count} requisito(s) KYC pendiente(s).";
                }
                else
                {
                    TempData["Success"] = "Carta de Ruta generada exitosamente.";
                }

                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var bytes = await _generador.GenerarAsync(
                    vm.VehiculoId, vm.ClienteId, vm.RutaDescripcion, vm.Paradas,
                    vm.KmSalida, vm.KmLlegada, vm.Fecha, vm.Nota, userId);
                var nombreArchivo = $"CartaRuta_{vm.VehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";
                var docId = await PersistirDocumentoAsync(vm.VehiculoId, bytes, nombreArchivo, userId, clienteId: vm.ClienteId);

                return RedirectToAction(nameof(Imprimir), new { id = docId, autoPrint = true });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al generar la Carta de Ruta: {ex.Message}";
                return RedirectToAction(nameof(Generar), new { vehiculoId = vm.VehiculoId, clienteId = vm.ClienteId });
            }
        }

        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Descargar(int documentoId)
        {
            var doc = await LeerDocumentoAsync(documentoId);
            if (doc == null) return NotFound();
            return File(doc.Value.Bytes, doc.Value.Mime, doc.Value.Nombre);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Eliminar(int documentoId)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var d = await _context.VehiculoDocumentos.FindAsync(documentoId);
            var vehiculoId = d?.VehiculoId;
            await EliminarDocumentoAsync(documentoId, userId);
            TempData["Success"] = "Documento eliminado.";
            return RedirectToAction(nameof(Index), new { vehiculoId });
        }
    }

    // ========================================================================
    // CARTA COMPROMISO
    // ========================================================================
    [Authorize]
    public class VehiculosExpedienteCartaCompromisoController : VehiculosExpedienteCategoriaController
    {
        private readonly IGeneradorCartaCompromisoService _generador;
        private readonly IClienteKycValidator _kyc;

        protected override string SlugCategoria => "CartaCompromiso";
        protected override string NombreCategoria => "Carta Compromiso";
        protected override string IconoCategoria => "ri-hand-heart-line";
        protected override string ColorCategoria => "purple";
        protected override string NombreVista => "CartaCompromiso";

        public VehiculosExpedienteCartaCompromisoController(
            ApplicationDbContext context,
            IGeneradorCartaCompromisoService generador,
            IClienteKycValidator kyc,
            UserManager<ApplicationUser> userManager)
            : base(context, userManager)
        {
            _generador = generador;
            _kyc = kyc;
        }

        public async Task<IActionResult> Index(int? vehiculoId)
        {
            ViewData["Slug"] = SlugCategoria;
            ViewData["NombreCategoria"] = NombreCategoria;
            ViewData["Icono"] = IconoCategoria;
            ViewData["Color"] = ColorCategoria;
            var (docs, total) = await ListarDocumentosAsync(vehiculoId);
            ViewData["Documentos"] = docs;
            ViewData["TotalDocumentos"] = total;
            ViewData["Page"] = 1;
            ViewData["PageSize"] = 50;
            ViewData["VehiculoId"] = vehiculoId;
            return View();
        }

        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Generar(int? vehiculoId, int? clienteId)
        {
            var vm = new VehiculoCartaCompromisoViewModel
            {
                Vehiculos = await ListarVehiculosAsync(vehiculoId),
                Clientes = await ListarClientesAsync(),
                Fecha = DateTime.Today,
                FechaCumplimiento = DateTime.Today.AddDays(15),
                VehiculoId = vehiculoId ?? 0,
                ClienteId = clienteId ?? 0
            };
            if (clienteId.HasValue && vehiculoId.HasValue)
            {
                var checklist = await _kyc.ValidarAsync(clienteId.Value, vehiculoId.Value, TipoDocumentoExpediente.CartaCompromiso);
                ViewData["KycChecklist"] = checklist;
            }
            ViewData["Slug"] = SlugCategoria;
            ViewData["NombreCategoria"] = NombreCategoria;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Generar(VehiculoCartaCompromisoViewModel vm, bool forzarKyc = true)
        {
            try
            {
                if (vm.VehiculoId <= 0 || vm.ClienteId <= 0)
                {
                    TempData["Error"] = "Debe seleccionar un cliente y un vehículo válidos.";
                    return RedirectToAction(nameof(Generar), new { vehiculoId = vm.VehiculoId, clienteId = vm.ClienteId });
                }

                var checklist = await _kyc.ValidarAsync(vm.ClienteId, vm.VehiculoId, TipoDocumentoExpediente.CartaCompromiso);
                if (!checklist.EsValido)
                {
                    TempData["Warning"] = $"Carta Compromiso generada. Aviso: El cliente tiene {checklist.Faltantes.Count} requisito(s) KYC pendiente(s).";
                }
                else
                {
                    TempData["Success"] = "Carta Compromiso generada exitosamente.";
                }

                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var bytes = await _generador.GenerarAsync(
                    vm.VehiculoId, vm.ClienteId, vm.CompromisoDescripcion,
                    vm.FechaCumplimiento, vm.Condiciones, vm.Fecha, vm.Nota, userId);
                var nombreArchivo = $"CartaCompromiso_{vm.VehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";
                var docId = await PersistirDocumentoAsync(vm.VehiculoId, bytes, nombreArchivo, userId, clienteId: vm.ClienteId);

                return RedirectToAction(nameof(Imprimir), new { id = docId, autoPrint = true });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al generar la Carta Compromiso: {ex.Message}";
                return RedirectToAction(nameof(Generar), new { vehiculoId = vm.VehiculoId, clienteId = vm.ClienteId });
            }
        }

        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Descargar(int documentoId)
        {
            var doc = await LeerDocumentoAsync(documentoId);
            if (doc == null) return NotFound();
            return File(doc.Value.Bytes, doc.Value.Mime, doc.Value.Nombre);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Eliminar(int documentoId)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var d = await _context.VehiculoDocumentos.FindAsync(documentoId);
            var vehiculoId = d?.VehiculoId;
            await EliminarDocumentoAsync(documentoId, userId);
            TempData["Success"] = "Documento eliminado.";
            return RedirectToAction(nameof(Index), new { vehiculoId });
        }
    }

    // ========================================================================
    // ACUERDO DE PAGO
    // ========================================================================
    [Authorize]
    public class VehiculosExpedienteAcuerdoPagoController : VehiculosExpedienteCategoriaController
    {
        private readonly IGeneradorAcuerdoPagoService _generador;
        private readonly IClienteKycValidator _kyc;

        protected override string SlugCategoria => "AcuerdoPago";
        protected override string NombreCategoria => "Acuerdo de Pago";
        protected override string IconoCategoria => "ri-money-dollar-box-line";
        protected override string ColorCategoria => "info";
        protected override string NombreVista => "AcuerdoPago";

        public VehiculosExpedienteAcuerdoPagoController(
            ApplicationDbContext context,
            IGeneradorAcuerdoPagoService generador,
            IClienteKycValidator kyc,
            UserManager<ApplicationUser> userManager)
            : base(context, userManager)
        {
            _generador = generador;
            _kyc = kyc;
        }

        public async Task<IActionResult> Index(int? vehiculoId)
        {
            ViewData["Slug"] = SlugCategoria;
            ViewData["NombreCategoria"] = NombreCategoria;
            ViewData["Icono"] = IconoCategoria;
            ViewData["Color"] = ColorCategoria;
            var (docs, total) = await ListarDocumentosAsync(vehiculoId);
            ViewData["Documentos"] = docs;
            ViewData["TotalDocumentos"] = total;
            ViewData["Page"] = 1;
            ViewData["PageSize"] = 50;
            ViewData["VehiculoId"] = vehiculoId;
            return View();
        }

        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Generar(int? vehiculoId, int? clienteId)
        {
            var vm = new VehiculoAcuerdoPagoViewModel
            {
                Vehiculos = await ListarVehiculosAsync(vehiculoId),
                Clientes = await ListarClientesAsync(),
                Frecuencia = "Mensual",
                NumeroCuotas = 12,
                DiasGracia = 10,
                PorcentajeMora = 5m,
                FechaPrimeraCuota = DateTime.Today.AddMonths(1),
                VehiculoId = vehiculoId ?? 0,
                ClienteId = clienteId ?? 0
            };
            if (vehiculoId.HasValue && vehiculoId.Value > 0)
            {
                var (precioReal, _) = await Facturapro.Services.Vehiculos.VehiculoPrecioResolver.ObtenerPrecioYMetodoPagoAsync(_context, vehiculoId.Value, clienteId);
                if (precioReal > 0)
                {
                    vm.MontoTotal = precioReal;
                    vm.MontoCuota = Math.Round(precioReal / vm.NumeroCuotas, 2);
                }
            }

            var preciosMap = await Facturapro.Services.Vehiculos.VehiculoPrecioResolver.ObtenerPreciosMapAsync(_context, vm.Vehiculos.Select(v => v.Id), clienteId);
            ViewData["PreciosVehiculos"] = preciosMap;

            if (clienteId.HasValue && vehiculoId.HasValue)
            {
                var checklist = await _kyc.ValidarAsync(clienteId.Value, vehiculoId.Value, TipoDocumentoExpediente.AcuerdoPago);
                ViewData["KycChecklist"] = checklist;
            }
            ViewData["Slug"] = SlugCategoria;
            ViewData["NombreCategoria"] = NombreCategoria;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Generar(VehiculoAcuerdoPagoViewModel vm, bool forzarKyc = true)
        {
            try
            {
                if (vm.VehiculoId <= 0 || vm.ClienteId <= 0)
                {
                    TempData["Error"] = "Debe seleccionar un cliente y un vehículo válidos.";
                    return RedirectToAction(nameof(Generar), new { vehiculoId = vm.VehiculoId, clienteId = vm.ClienteId });
                }

                var checklist = await _kyc.ValidarAsync(vm.ClienteId, vm.VehiculoId, TipoDocumentoExpediente.AcuerdoPago);
                if (!checklist.EsValido)
                {
                    TempData["Warning"] = $"Acuerdo de Pago generado. Aviso: El cliente tiene {checklist.Faltantes.Count} requisito(s) KYC pendiente(s).";
                }
                else
                {
                    TempData["Success"] = "Acuerdo de Pago generado exitosamente.";
                }

                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var bytes = await _generador.GenerarAsync(
                    vm.VehiculoId, vm.ClienteId, vm.MontoTotal, vm.NumeroCuotas, vm.MontoCuota,
                    vm.Frecuencia, vm.FechaPrimeraCuota, vm.Garantia,
                    vm.DiasGracia, vm.PorcentajeMora, vm.Nota, userId);
                var nombreArchivo = $"AcuerdoPago_{vm.VehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";
                var docId = await PersistirDocumentoAsync(vm.VehiculoId, bytes, nombreArchivo, userId, clienteId: vm.ClienteId);

                return RedirectToAction(nameof(Imprimir), new { id = docId, autoPrint = true });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al generar el Acuerdo de Pago: {ex.Message}";
                return RedirectToAction(nameof(Generar), new { vehiculoId = vm.VehiculoId, clienteId = vm.ClienteId });
            }
        }

        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Descargar(int documentoId)
        {
            var doc = await LeerDocumentoAsync(documentoId);
            if (doc == null) return NotFound();
            return File(doc.Value.Bytes, doc.Value.Mime, doc.Value.Nombre);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Eliminar(int documentoId)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            var d = await _context.VehiculoDocumentos.FindAsync(documentoId);
            var vehiculoId = d?.VehiculoId;
            await EliminarDocumentoAsync(documentoId, userId);
            TempData["Success"] = "Documento eliminado.";
            return RedirectToAction(nameof(Index), new { vehiculoId });
        }
    }
}
