using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VehiculosCrmController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoCrmService _crmService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VehiculosCrmController(
            ApplicationDbContext context,
            IVehiculoCrmService crmService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _crmService = crmService;
            _userManager = userManager;
        }

        // GET: /VehiculosCrm  (Pipeline Kanban)
        public async Task<IActionResult> Index(string? vendedorId = null, string? buscar = null)
        {
            var leads = await _crmService.ListarLeadsAsync(vendedorId: vendedorId, buscar: buscar);
            var resumen = await _crmService.ObtenerResumenCrmAsync();
            var vendedores = await _userManager.Users.ToListAsync();

            ViewBag.Resumen = resumen;
            ViewBag.Vendedores = vendedores;
            ViewBag.VendedorSeleccionado = vendedorId;
            ViewBag.Buscar = buscar;

            return View(leads);
        }

        // GET: /VehiculosCrm/NuevoLead
        public async Task<IActionResult> NuevoLead(int? vehiculoId = null)
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Where(v => v.Activo && v.Estado != "Vendido")
                .OrderBy(v => v.Marca!.Nombre)
                .ToListAsync();

            var vendedores = await _userManager.Users.ToListAsync();
            var userId = _userManager.GetUserId(User) ?? string.Empty;

            var lead = new LeadVehiculo
            {
                VehiculoInteresId = vehiculoId,
                VendedorAsignadoId = userId,
                CanalOrigen = CanalesOrigenLead.VisitaPatio,
                EtapaPipeline = EtapasPipelineLead.NuevoLead,
                ProximaAccionFecha = DateTime.Today.AddDays(1),
                ProximaAccionDetalle = "Llamada de seguimiento y presentación de opciones"
            };

            ViewBag.Vehiculos = vehiculos;
            ViewBag.Vendedores = vendedores;

            return View(lead);
        }

        // POST: /VehiculosCrm/NuevoLead
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NuevoLead(LeadVehiculo lead)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo && v.Estado != "Vendido").ToListAsync();
                ViewBag.Vendedores = await _userManager.Users.ToListAsync();
                return View(lead);
            }

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _crmService.CrearLeadAsync(lead, userId);

                TempData["Success"] = "Prospecto comercial registrado en el pipeline.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al registrar prospecto: {ex.Message}";
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo && v.Estado != "Vendido").ToListAsync();
                ViewBag.Vendedores = await _userManager.Users.ToListAsync();
                return View(lead);
            }
        }

        // POST: /VehiculosCrm/MoverEtapa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoverEtapa(int id, string nuevaEtapa, string? notas)
        {
            if (id <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _crmService.MoverEtapaLeadAsync(id, nuevaEtapa, notas, userId);

                TempData["Success"] = "Etapa del prospecto actualizada correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al actualizar etapa: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /VehiculosCrm/ConvertirACliente/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertirACliente(int id)
        {
            if (id <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var cliente = await _crmService.ConvertirAClienteAsync(id, userId);

                TempData["Success"] = $"¡Prospecto convertido a Cliente oficial ({cliente.NombreCompleto})!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al convertir prospecto: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: /VehiculosCrm/TestDrives
        public async Task<IActionResult> TestDrives(int? vehiculoId = null, string? estado = null)
        {
            var testDrives = await _crmService.ListarTestDrivesAsync(vehiculoId, estado);
            var resumen = await _crmService.ObtenerResumenCrmAsync();

            ViewBag.Resumen = resumen;
            ViewBag.EstadoSeleccionado = estado;

            return View(testDrives);
        }

        // GET: /VehiculosCrm/NuevoTestDrive?vehiculoId=5&leadId=12
        public async Task<IActionResult> NuevoTestDrive(int? vehiculoId = null, int? leadId = null)
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Where(v => v.Activo && v.Estado != "Vendido")
                .ToListAsync();

            var leads = await _context.LeadsVehiculos
                .Where(l => l.Activo && l.EtapaPipeline != EtapasPipelineLead.Ganado && l.EtapaPipeline != EtapasPipelineLead.Perdido)
                .ToListAsync();

            var vendedores = await _userManager.Users.ToListAsync();
            var userId = _userManager.GetUserId(User) ?? string.Empty;

            var testDrive = new VehiculoTestDrive
            {
                VehiculoId = vehiculoId ?? 0,
                LeadId = leadId,
                VendedorAcompananteId = userId,
                FechaHoraInicio = DateTime.Now,
                NivelCombustibleInicial = "1/2",
                CalificacionInteres = 5
            };

            if (leadId.HasValue && leadId.Value > 0)
            {
                var l = leads.FirstOrDefault(x => x.Id == leadId.Value);
                if (l != null)
                {
                    testDrive.NombreConductor = l.NombreCompleto;
                    if (l.VehiculoInteresId.HasValue) testDrive.VehiculoId = l.VehiculoInteresId.Value;
                }
            }

            ViewBag.Vehiculos = vehiculos;
            ViewBag.Leads = leads;
            ViewBag.Vendedores = vendedores;

            return View(testDrive);
        }

        // POST: /VehiculosCrm/NuevoTestDrive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NuevoTestDrive(VehiculoTestDrive testDrive, IFormFile? fotoLicenciaArchivo)
        {
            if (testDrive.VehiculoId <= 0)
            {
                ModelState.AddModelError("VehiculoId", "Debe seleccionar el vehículo a probar.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo && v.Estado != "Vendido").ToListAsync();
                ViewBag.Leads = await _context.LeadsVehiculos.Where(l => l.Activo).ToListAsync();
                ViewBag.Vendedores = await _userManager.Users.ToListAsync();
                return View(testDrive);
            }

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _crmService.IniciarTestDriveAsync(testDrive, fotoLicenciaArchivo, userId);

                TempData["Success"] = "Prueba de manejo (Test Drive) iniciada y registrada en el timeline del vehículo.";
                return RedirectToAction(nameof(TestDrives));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al registrar Test Drive: {ex.Message}";
                ViewBag.Vehiculos = await _context.Vehiculos.Include(v => v.Marca).Include(v => v.Modelo).Where(v => v.Activo && v.Estado != "Vendido").ToListAsync();
                ViewBag.Leads = await _context.LeadsVehiculos.Where(l => l.Activo).ToListAsync();
                ViewBag.Vendedores = await _userManager.Users.ToListAsync();
                return View(testDrive);
            }
        }

        // POST: /VehiculosCrm/FinalizarTestDrive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FinalizarTestDrive(int id, int kilometrajeFinal, int calificacionInteres, string? observaciones)
        {
            if (id <= 0) return NotFound();

            try
            {
                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _crmService.FinalizarTestDriveAsync(id, kilometrajeFinal, calificacionInteres, observaciones, userId);

                TempData["Success"] = "Test Drive finalizado con éxito y kilometraje actualizado.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error al finalizar Test Drive: {ex.Message}";
            }

            return RedirectToAction(nameof(TestDrives));
        }
    }
}
