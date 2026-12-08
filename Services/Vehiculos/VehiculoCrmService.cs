using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Facturapro.Services.Vehiculos
{
    public class ResumenCrmDto
    {
        public int TotalLeads { get; set; }
        public int LeadsNuevos { get; set; }
        public int LeadsContactados { get; set; }
        public int LeadsCitas { get; set; }
        public int LeadsTestDrive { get; set; }
        public int LeadsNegociacion { get; set; }
        public int LeadsGanados { get; set; }
        public int LeadsPerdidos { get; set; }
        public decimal TasaConversion => TotalLeads > 0
            ? Math.Round(((decimal)LeadsGanados / TotalLeads) * 100m, 1) : 0m;
        public int TestDrivesActivos { get; set; }
        public int TestDrivesTotalMes { get; set; }
    }

    public interface IVehiculoCrmService
    {
        Task<List<LeadVehiculo>> ListarLeadsAsync(string? etapa = null, string? vendedorId = null, string? buscar = null);
        Task<LeadVehiculo?> ObtenerLeadPorIdAsync(int id);
        Task<LeadVehiculo> CrearLeadAsync(LeadVehiculo lead, string usuarioId);
        Task<LeadVehiculo> ActualizarLeadAsync(LeadVehiculo lead, string usuarioId);
        Task<LeadVehiculo> MoverEtapaLeadAsync(int leadId, string nuevaEtapa, string? notas, string usuarioId);
        Task<Cliente> ConvertirAClienteAsync(int leadId, string usuarioId);
        Task EliminarLeadAsync(int id, string usuarioId);

        Task<List<VehiculoTestDrive>> ListarTestDrivesAsync(int? vehiculoId = null, string? estado = null);
        Task<VehiculoTestDrive?> ObtenerTestDrivePorIdAsync(int id);
        Task<VehiculoTestDrive> IniciarTestDriveAsync(VehiculoTestDrive testDrive, IFormFile? fotoLicencia, string usuarioId);
        Task<VehiculoTestDrive> FinalizarTestDriveAsync(int id, int kilometrajeFinal, int calificacion, string? observaciones, string usuarioId);

        Task<ResumenCrmDto> ObtenerResumenCrmAsync();
    }

    public class VehiculoCrmService : IVehiculoCrmService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<VehiculoCrmService> _logger;

        public VehiculoCrmService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            IWebHostEnvironment env,
            ILogger<VehiculoCrmService> logger)
        {
            _context = context;
            _timeline = timeline;
            _env = env;
            _logger = logger;
        }

        public async Task<List<LeadVehiculo>> ListarLeadsAsync(string? etapa = null, string? vendedorId = null, string? buscar = null)
        {
            var query = _context.LeadsVehiculos
                .Include(l => l.VehiculoInteres).ThenInclude(v => v!.Marca)
                .Include(l => l.VehiculoInteres).ThenInclude(v => v!.Modelo)
                .Include(l => l.VendedorAsignado)
                .Include(l => l.ClienteConvertido)
                .Where(l => l.Activo)
                .AsQueryable();

            if (!string.IsNullOrEmpty(etapa))
                query = query.Where(l => l.EtapaPipeline == etapa);

            if (!string.IsNullOrEmpty(vendedorId))
                query = query.Where(l => l.VendedorAsignadoId == vendedorId);

            if (!string.IsNullOrEmpty(buscar))
            {
                buscar = buscar.ToLower().Trim();
                query = query.Where(l =>
                    l.Nombre.ToLower().Contains(buscar) ||
                    (l.Apellido != null && l.Apellido.ToLower().Contains(buscar)) ||
                    l.Telefono.ToLower().Contains(buscar) ||
                    (l.Email != null && l.Email.ToLower().Contains(buscar)) ||
                    (l.VehiculoInteres != null && l.VehiculoInteres.VIN.ToLower().Contains(buscar)));
            }

            return await query.OrderByDescending(l => l.FechaCreacion).ToListAsync();
        }

        public async Task<LeadVehiculo?> ObtenerLeadPorIdAsync(int id)
        {
            return await _context.LeadsVehiculos
                .Include(l => l.VehiculoInteres).ThenInclude(v => v!.Marca)
                .Include(l => l.VehiculoInteres).ThenInclude(v => v!.Modelo)
                .Include(l => l.VendedorAsignado)
                .Include(l => l.ClienteConvertido)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task<LeadVehiculo> CrearLeadAsync(LeadVehiculo lead, string usuarioId)
        {
            lead.FechaCreacion = DateTime.Now;
            lead.FechaUltimoContacto = DateTime.Now;
            lead.Activo = true;

            if (string.IsNullOrEmpty(lead.VendedorAsignadoId))
                lead.VendedorAsignadoId = usuarioId;

            _context.LeadsVehiculos.Add(lead);
            await _context.SaveChangesAsync();

            if (lead.VehiculoInteresId.HasValue && lead.VehiculoInteresId.Value > 0)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: lead.VehiculoInteresId.Value,
                    tipoEvento: TipoEventoVehiculo.Nota,
                    usuarioId: usuarioId,
                    descripcion: $"Nuevo prospecto interesado: {lead.NombreCompleto} ({lead.Telefono}) vía {lead.CanalOrigen}.");
            }

            return lead;
        }

        public async Task<LeadVehiculo> ActualizarLeadAsync(LeadVehiculo lead, string usuarioId)
        {
            var existente = await _context.LeadsVehiculos.FirstOrDefaultAsync(l => l.Id == lead.Id)
                ?? throw new InvalidOperationException($"Lead {lead.Id} no encontrado.");

            existente.Nombre = lead.Nombre;
            existente.Apellido = lead.Apellido;
            existente.Telefono = lead.Telefono;
            existente.Email = lead.Email;
            existente.RncCedula = lead.RncCedula;
            existente.CanalOrigen = lead.CanalOrigen;
            existente.EtapaPipeline = lead.EtapaPipeline;
            existente.VehiculoInteresId = lead.VehiculoInteresId;
            existente.MarcaInteres = lead.MarcaInteres;
            existente.ModeloInteres = lead.ModeloInteres;
            existente.PresupuestoMaximo = lead.PresupuestoMaximo;
            existente.VendedorAsignadoId = lead.VendedorAsignadoId;
            existente.Notas = lead.Notas;
            existente.ProximaAccionFecha = lead.ProximaAccionFecha;
            existente.ProximaAccionDetalle = lead.ProximaAccionDetalle;
            existente.FechaUltimoContacto = DateTime.Now;

            await _context.SaveChangesAsync();
            return existente;
        }

        public async Task<LeadVehiculo> MoverEtapaLeadAsync(int leadId, string nuevaEtapa, string? notas, string usuarioId)
        {
            var lead = await _context.LeadsVehiculos.FirstOrDefaultAsync(l => l.Id == leadId)
                ?? throw new InvalidOperationException($"Lead {leadId} no encontrado.");

            var etapaAnterior = lead.EtapaPipeline;
            lead.EtapaPipeline = nuevaEtapa;
            lead.FechaUltimoContacto = DateTime.Now;

            if (!string.IsNullOrWhiteSpace(notas))
            {
                lead.Notas = string.IsNullOrEmpty(lead.Notas)
                    ? $"[{DateTime.Now:dd/MM/yyyy HH:mm}] {notas}"
                    : $"{lead.Notas}\n[{DateTime.Now:dd/MM/yyyy HH:mm}] {notas}";
            }

            await _context.SaveChangesAsync();

            if (lead.VehiculoInteresId.HasValue && lead.VehiculoInteresId.Value > 0)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: lead.VehiculoInteresId.Value,
                    tipoEvento: TipoEventoVehiculo.CambioEstado,
                    usuarioId: usuarioId,
                    descripcion: $"Prospecto {lead.NombreCompleto} avanzó a etapa: '{nuevaEtapa}' (antes '{etapaAnterior}').");
            }

            return lead;
        }

        public async Task<Cliente> ConvertirAClienteAsync(int leadId, string usuarioId)
        {
            var lead = await _context.LeadsVehiculos.FirstOrDefaultAsync(l => l.Id == leadId)
                ?? throw new InvalidOperationException($"Lead {leadId} no encontrado.");

            var cliente = new Cliente
            {
                Nombre = lead.Nombre,
                Apellido = lead.Apellido ?? string.Empty,
                Telefono = lead.Telefono,
                Email = lead.Email,
                RNC = lead.RncCedula,
                NIF = lead.RncCedula,
                TipoCliente = 1, // Comprador
                FechaAlta = DateTime.Now,
                Activo = true
            };

            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();

            lead.ClienteConvertidoId = cliente.Id;
            lead.EtapaPipeline = EtapasPipelineLead.Ganado;
            await _context.SaveChangesAsync();

            return cliente;
        }

        public async Task EliminarLeadAsync(int id, string usuarioId)
        {
            var lead = await _context.LeadsVehiculos.FirstOrDefaultAsync(l => l.Id == id);
            if (lead == null) return;

            lead.Activo = false;
            await _context.SaveChangesAsync();
        }

        public async Task<List<VehiculoTestDrive>> ListarTestDrivesAsync(int? vehiculoId = null, string? estado = null)
        {
            var query = _context.VehiculoTestDrives
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(t => t.Lead)
                .Include(t => t.Cliente)
                .Include(t => t.VendedorAcompanante)
                .AsQueryable();

            if (vehiculoId.HasValue && vehiculoId.Value > 0)
                query = query.Where(t => t.VehiculoId == vehiculoId.Value);

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(t => t.Estado == estado);

            return await query.OrderByDescending(t => t.FechaHoraInicio).ToListAsync();
        }

        public async Task<VehiculoTestDrive?> ObtenerTestDrivePorIdAsync(int id)
        {
            return await _context.VehiculoTestDrives
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(t => t.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(t => t.Lead)
                .Include(t => t.Cliente)
                .Include(t => t.VendedorAcompanante)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<VehiculoTestDrive> IniciarTestDriveAsync(VehiculoTestDrive testDrive, IFormFile? fotoLicencia, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.Id == testDrive.VehiculoId)
                ?? throw new InvalidOperationException($"Vehículo con ID {testDrive.VehiculoId} no encontrado.");

            testDrive.FechaRegistro = DateTime.Now;
            testDrive.FechaHoraInicio = DateTime.Now;
            testDrive.Estado = EstadosTestDrive.EnCurso;
            testDrive.KilometrajeInicial = vehiculo.Kilometraje;

            if (fotoLicencia != null && fotoLicencia.Length > 0)
            {
                testDrive.FotoLicenciaUrl = await GuardarArchivoTestDriveAsync(vehiculo.VIN, fotoLicencia);
            }

            _context.VehiculoTestDrives.Add(testDrive);
            await _context.SaveChangesAsync();

            // Si el test drive viene de un lead, mover etapa a TestDrive
            if (testDrive.LeadId.HasValue && testDrive.LeadId.Value > 0)
            {
                var lead = await _context.LeadsVehiculos.FirstOrDefaultAsync(l => l.Id == testDrive.LeadId.Value);
                if (lead != null)
                {
                    lead.EtapaPipeline = EtapasPipelineLead.TestDrive;
                    lead.FechaUltimoContacto = DateTime.Now;
                }
            }

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculo.Id,
                tipoEvento: TipoEventoVehiculo.Nota,
                usuarioId: usuarioId,
                descripcion: $"Test Drive INICIADO con conductor {testDrive.NombreConductor} (Lic: {testDrive.NumeroLicencia}). Km Inicial: {testDrive.KilometrajeInicial:N0} km.");

            return testDrive;
        }

        public async Task<VehiculoTestDrive> FinalizarTestDriveAsync(int id, int kilometrajeFinal, int calificacion, string? observaciones, string usuarioId)
        {
            var testDrive = await _context.VehiculoTestDrives
                .Include(t => t.Vehiculo)
                .FirstOrDefaultAsync(t => t.Id == id)
                ?? throw new InvalidOperationException($"Test Drive con ID {id} no encontrado.");

            testDrive.Estado = EstadosTestDrive.Finalizado;
            testDrive.FechaHoraFin = DateTime.Now;
            testDrive.KilometrajeFinal = kilometrajeFinal;
            testDrive.CalificacionInteres = calificacion;
            if (!string.IsNullOrWhiteSpace(observaciones))
                testDrive.Observaciones = observaciones;

            // Actualizar odómetro del vehículo si el recorrido es mayor
            if (testDrive.Vehiculo != null && kilometrajeFinal > testDrive.Vehiculo.Kilometraje)
            {
                testDrive.Vehiculo.Kilometraje = kilometrajeFinal;
            }

            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: testDrive.VehiculoId,
                tipoEvento: TipoEventoVehiculo.Nota,
                usuarioId: usuarioId,
                descripcion: $"Test Drive FINALIZADO. Km Final: {kilometrajeFinal:N0} km (Recorridos: {testDrive.KilometrosRecorridos} km). Calificación de Interés: {calificacion}/5 ★.");

            return testDrive;
        }

        public async Task<ResumenCrmDto> ObtenerResumenCrmAsync()
        {
            var leads = await _context.LeadsVehiculos.Where(l => l.Activo).ToListAsync();
            var inicioMes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var testDrivesMes = await _context.VehiculoTestDrives
                .Where(t => t.FechaHoraInicio >= inicioMes)
                .ToListAsync();

            return new ResumenCrmDto
            {
                TotalLeads = leads.Count,
                LeadsNuevos = leads.Count(l => l.EtapaPipeline == EtapasPipelineLead.NuevoLead),
                LeadsContactados = leads.Count(l => l.EtapaPipeline == EtapasPipelineLead.Contactado),
                LeadsCitas = leads.Count(l => l.EtapaPipeline == EtapasPipelineLead.CitaVisita),
                LeadsTestDrive = leads.Count(l => l.EtapaPipeline == EtapasPipelineLead.TestDrive),
                LeadsNegociacion = leads.Count(l => l.EtapaPipeline == EtapasPipelineLead.Negociacion),
                LeadsGanados = leads.Count(l => l.EtapaPipeline == EtapasPipelineLead.Ganado),
                LeadsPerdidos = leads.Count(l => l.EtapaPipeline == EtapasPipelineLead.Perdido),
                TestDrivesActivos = await _context.VehiculoTestDrives.CountAsync(t => t.Estado == EstadosTestDrive.EnCurso),
                TestDrivesTotalMes = testDrivesMes.Count
            };
        }

        private async Task<string> GuardarArchivoTestDriveAsync(string vin, IFormFile archivo)
        {
            var carpeta = Path.Combine(_env.WebRootPath, "uploads", "vehiculos", "testdrives", vin);
            if (!Directory.Exists(carpeta))
                Directory.CreateDirectory(carpeta);

            var extension = Path.GetExtension(archivo.FileName);
            var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }

            return $"/uploads/vehiculos/testdrives/{vin}/{nombreArchivo}";
        }
    }
}
