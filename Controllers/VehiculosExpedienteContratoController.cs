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
    /// <summary>
    /// Subcontrolador de la categoría "Contrato Compra-Venta".
    /// </summary>
    [Authorize]
    public class VehiculosExpedienteContratoController : VehiculosExpedienteCategoriaController
    {
        private readonly IGeneradorContratoCompraventaService _generador;
        private readonly IClienteKycValidator _kyc;

        protected override string SlugCategoria => "ContratoCompraventa";
        protected override string NombreCategoria => "Contrato Compra-Venta";
        protected override string IconoCategoria => "ri-contract-line";
        protected override string ColorCategoria => "primary";
        protected override string NombreVista => "Contrato";

        public VehiculosExpedienteContratoController(
            ApplicationDbContext context,
            IGeneradorContratoCompraventaService generador,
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
            var queryVehiculos = _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Almacen)
                .Where(v => v.Activo);

            if (clienteId.HasValue && clienteId.Value > 0 && !vehiculoId.HasValue)
            {
                var vCliente = await queryVehiculos
                    .Where(v => v.ClientePropietarioId == clienteId.Value ||
                                (v.FacturaVenta != null && v.FacturaVenta.ClienteId == clienteId.Value) ||
                                _context.FacturaLineas.Any(fl => fl.VehiculoId == v.Id && fl.Factura != null && fl.Factura.ClienteId == clienteId.Value))
                    .OrderByDescending(v => v.FechaVenta ?? v.FechaIngreso)
                    .FirstOrDefaultAsync();

                if (vCliente != null)
                {
                    vehiculoId = vCliente.Id;
                }
            }

            var vm = new VehiculoContratoViewModel
            {
                Vehiculos = await queryVehiculos
                    .OrderBy(v => v.Marca!.Nombre).ThenBy(v => v.Modelo!.Nombre)
                    .Take(300).ToListAsync(),
                Clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).Take(300).ToListAsync(),
                VehiculoId = vehiculoId ?? 0,
                ClienteId = clienteId ?? 0
            };

            var preciosMap = await Facturapro.Services.Vehiculos.VehiculoPrecioResolver.ObtenerPreciosMapAsync(_context, vm.Vehiculos.Select(v => v.Id), clienteId);
            ViewData["PreciosVehiculos"] = preciosMap;

            if (vehiculoId.HasValue && vehiculoId.Value > 0)
            {
                vm.VehiculoSeleccionado = await queryVehiculos
                    .FirstOrDefaultAsync(v => v.Id == vehiculoId.Value);

                var (precioReal, metodoReal) = await Facturapro.Services.Vehiculos.VehiculoPrecioResolver
                    .ObtenerPrecioYMetodoPagoAsync(_context, vehiculoId.Value, clienteId);

                vm.PrecioVenta = precioReal;
                if (!string.IsNullOrEmpty(metodoReal))
                    vm.MetodoPago = metodoReal;
            }

            if (clienteId.HasValue && vehiculoId.HasValue && clienteId.Value > 0 && vehiculoId.Value > 0)
            {
                var checklist = await _kyc.ValidarAsync(clienteId.Value, vehiculoId.Value, TipoDocumentoExpediente.ContratoCompraventa);
                ViewData["KycChecklist"] = checklist;
            }

            ViewData["Slug"] = SlugCategoria;
            ViewData["NombreCategoria"] = NombreCategoria;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Generar(VehiculoContratoViewModel vm, decimal? precio, bool forzarKyc = true)
        {
            try
            {
                var vehiculoId = vm.VehiculoId;
                var clienteId = vm.ClienteId;
                var precioFinal = vm.PrecioVenta > 0 ? vm.PrecioVenta : (precio ?? 0m);
                var reservaMonto = vm.ReservaMonto;
                var metodoPago = !string.IsNullOrEmpty(vm.MetodoPago) ? vm.MetodoPago : "Contado";
                var fechaEntrega = vm.FechaEntrega != default ? vm.FechaEntrega : DateTime.Now.AddDays(7);

                if (vehiculoId <= 0 || clienteId <= 0)
                {
                    TempData["Error"] = "Debe seleccionar un cliente y un vehículo válidos.";
                    return RedirectToAction(nameof(Generar), new { vehiculoId, clienteId });
                }

                var checklist = await _kyc.ValidarAsync(clienteId, vehiculoId, TipoDocumentoExpediente.ContratoCompraventa);
                if (!checklist.EsValido)
                {
                    TempData["Warning"] = $"Contrato generado. Aviso: El cliente tiene {checklist.Faltantes.Count} requisito(s) KYC pendiente(s).";
                }
                else
                {
                    TempData["Success"] = "Contrato de Compra-Venta generado exitosamente.";
                }

                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var bytes = await _generador.GenerarAsync(vehiculoId, clienteId, precioFinal, reservaMonto, metodoPago, fechaEntrega, userId);
                var nombreArchivo = $"ContratoCompraventa_{vehiculoId}_{DateTime.Now:yyyyMMddHHmmss}.docx";
                var docId = await PersistirDocumentoAsync(vehiculoId, bytes, nombreArchivo, userId, notas: vm.Observaciones, clienteId: clienteId);

                return RedirectToAction(nameof(Imprimir), new { id = docId, autoPrint = true });
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al generar el Contrato: {ex.Message}";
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
            var doc = await _context.VehiculoDocumentos.FindAsync(documentoId);
            var vehiculoId = doc?.VehiculoId;
            await EliminarDocumentoAsync(documentoId, userId);
            TempData["Success"] = "Documento eliminado.";
            return RedirectToAction(nameof(Index), new { vehiculoId });
        }
    }
}
