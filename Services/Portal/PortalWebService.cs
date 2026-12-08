using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Portal;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Portal
{
    /// <summary>
    /// Servicio para la gestión del portal web comercial
    /// </summary>
    public interface IPortalWebService
    {
        Task<ConfiguracionPortal> ObtenerConfiguracionAsync();
        Task GuardarConfiguracionAsync(ConfiguracionPortal configuracion);
        Task<List<Vehiculo>> ObtenerVehiculosDisponiblesAsync(int pagina = 1, int cantidad = 12, int? marcaId = null, int? modeloId = null, int? anioDesde = null, int? anioHasta = null, decimal? precioMin = null, decimal? precioMax = null, string? combustible = null, string? transmision = null, string? busqueda = null);
        Task<int> ObtenerTotalVehiculosAsync(int? marcaId = null, int? modeloId = null, int? anioDesde = null, int? anioHasta = null, decimal? precioMin = null, decimal? precioMax = null, string? combustible = null, string? transmision = null, string? busqueda = null);
        Task<Vehiculo?> ObtenerVehiculoPorIdAsync(int id);
        Task<List<Marca>> ObtenerMarcasAsync();
        Task<List<Modelo>> ObtenerModelosAsync(int? marcaId = null);
        Task<List<int>> ObtenerAniosDisponiblesAsync();
        Task<ContactoWeb> EnviarContactoAsync(string nombre, string email, string? telefono, string mensaje, int? vehiculoId, string ipOrigen);
        Task<LeadWeb> RegistrarLeadAsync(string nombre, string email, string? telefono, int? vehiculoId, string tipoInteres);
        Task<List<ContactoWeb>> ObtenerContactosNoLeidosAsync();
        Task<List<ContactoWeb>> ObtenerTodosContactosAsync();
        Task MarcarContactoLeidoAsync(int id);
    }

    public class PortalWebService : IPortalWebService
    {
        private readonly ApplicationDbContext _context;

        public PortalWebService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ConfiguracionPortal> ObtenerConfiguracionAsync()
        {
            return await _context.ConfiguracionPortal.FirstOrDefaultAsync() ?? new ConfiguracionPortal();
        }

        public async Task GuardarConfiguracionAsync(ConfiguracionPortal configuracion)
        {
            configuracion.FechaActualizacion = DateTime.Now;

            var existente = await _context.ConfiguracionPortal.FirstOrDefaultAsync();
            if (existente == null)
            {
                await _context.ConfiguracionPortal.AddAsync(configuracion);
            }
            else
            {
                _context.ConfiguracionPortal.Update(configuracion);
            }

            await _context.SaveChangesAsync();
        }

        public async Task<List<Vehiculo>> ObtenerVehiculosDisponiblesAsync(
            int pagina = 1,
            int cantidad = 12,
            int? marcaId = null,
            int? modeloId = null,
            int? anioDesde = null,
            int? anioHasta = null,
            decimal? precioMin = null,
            decimal? precioMax = null,
            string? combustible = null,
            string? transmision = null,
            string? busqueda = null)
        {
            var query = _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Fotos)
                .Where(v => v.Estado == "Disponible" || v.Estado == "ListoParaVenta")
                .AsQueryable();

            // Filtros
            if (marcaId.HasValue)
                query = query.Where(v => v.MarcaId == marcaId.Value);

            if (modeloId.HasValue)
                query = query.Where(v => v.ModeloId == modeloId.Value);

            if (anioDesde.HasValue)
                query = query.Where(v => v.Anio >= anioDesde.Value);

            if (anioHasta.HasValue)
                query = query.Where(v => v.Anio <= anioHasta.Value);

            if (precioMin.HasValue)
                query = query.Where(v => (v.PrecioVentaPublico ?? 0) >= precioMin.Value);

            if (precioMax.HasValue)
                query = query.Where(v => (v.PrecioVentaPublico ?? 0) <= precioMax.Value);

            if (!string.IsNullOrWhiteSpace(combustible))
                query = query.Where(v => v.Combustible == combustible);

            if (!string.IsNullOrWhiteSpace(transmision))
                query = query.Where(v => v.Transmision == transmision);

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                query = query.Where(v =>
                    v.VIN.Contains(busqueda) ||
                    (v.Placa != null && v.Placa.Contains(busqueda)) ||
                    (v.Marca != null && v.Marca.Nombre.Contains(busqueda)) ||
                    (v.Modelo != null && v.Modelo.Nombre.Contains(busqueda)));
            }

            return await query
                .OrderByDescending(v => v.FechaIngreso)
                .Skip((pagina - 1) * cantidad)
                .Take(cantidad)
                .ToListAsync();
        }

        public async Task<int> ObtenerTotalVehiculosAsync(
            int? marcaId = null,
            int? modeloId = null,
            int? anioDesde = null,
            int? anioHasta = null,
            decimal? precioMin = null,
            decimal? precioMax = null,
            string? combustible = null,
            string? transmision = null,
            string? busqueda = null)
        {
            var query = _context.Vehiculos
                .Where(v => v.Estado == "Disponible" || v.Estado == "ListoParaVenta")
                .AsQueryable();

            if (marcaId.HasValue)
                query = query.Where(v => v.MarcaId == marcaId.Value);

            if (modeloId.HasValue)
                query = query.Where(v => v.ModeloId == modeloId.Value);

            if (anioDesde.HasValue)
                query = query.Where(v => v.Anio >= anioDesde.Value);

            if (anioHasta.HasValue)
                query = query.Where(v => v.Anio <= anioHasta.Value);

            if (precioMin.HasValue)
                query = query.Where(v => (v.PrecioVentaPublico ?? 0) >= precioMin.Value);

            if (precioMax.HasValue)
                query = query.Where(v => (v.PrecioVentaPublico ?? 0) <= precioMax.Value);

            if (!string.IsNullOrWhiteSpace(combustible))
                query = query.Where(v => v.Combustible == combustible);

            if (!string.IsNullOrWhiteSpace(transmision))
                query = query.Where(v => v.Transmision == transmision);

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                query = query.Where(v =>
                    v.VIN.Contains(busqueda) ||
                    (v.Placa != null && v.Placa.Contains(busqueda)) ||
                    (v.Marca != null && v.Marca.Nombre.Contains(busqueda)) ||
                    (v.Modelo != null && v.Modelo.Nombre.Contains(busqueda)));
            }

            return await query.CountAsync();
        }

        public async Task<Vehiculo?> ObtenerVehiculoPorIdAsync(int id)
        {
            return await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Fotos)
                .Include(v => v.Documentos)
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<List<Marca>> ObtenerMarcasAsync()
        {
            return await _context.Marcas
                .Where(m => m.Activo)
                .OrderBy(m => m.Nombre)
                .ToListAsync();
        }

        public async Task<List<Modelo>> ObtenerModelosAsync(int? marcaId = null)
        {
            var query = _context.Modelos
                .Where(m => m.Activo)
                .AsQueryable();

            if (marcaId.HasValue)
                query = query.Where(m => m.MarcaId == marcaId.Value);

            return await query
                .OrderBy(m => m.Nombre)
                .ToListAsync();
        }

        public async Task<List<int>> ObtenerAniosDisponiblesAsync()
        {
            return await _context.Vehiculos
                .Where(v => v.Estado == "Disponible" || v.Estado == "ListoParaVenta")
                .Select(v => v.Anio)
                .Distinct()
                .OrderByDescending(a => a)
                .ToListAsync();
        }

        public async Task<ContactoWeb> EnviarContactoAsync(
            string nombre,
            string email,
            string? telefono,
            string mensaje,
            int? vehiculoId,
            string ipOrigen)
        {
            var contacto = new ContactoWeb
            {
                Nombre = nombre,
                Email = email,
                Telefono = telefono,
                Mensaje = mensaje,
                VehiculoId = vehiculoId,
                IpOrigen = ipOrigen
            };

            _context.ContactosWeb.Add(contacto);
            await _context.SaveChangesAsync();

            return contacto;
        }

        public async Task<LeadWeb> RegistrarLeadAsync(
            string nombre,
            string email,
            string? telefono,
            int? vehiculoId,
            string tipoInteres)
        {
            var lead = new LeadWeb
            {
                Nombre = nombre,
                Email = email,
                Telefono = telefono,
                VehiculoId = vehiculoId,
                TipoInteres = tipoInteres,
                Estado = "Nuevo",
                Origen = "PortalWeb"
            };

            _context.LeadsWeb.Add(lead);
            await _context.SaveChangesAsync();

            return lead;
        }

        public async Task<List<ContactoWeb>> ObtenerContactosNoLeidosAsync()
        {
            return await _context.ContactosWeb
                .Where(c => !c.Leido && !c.EsSpam)
                .OrderByDescending(c => c.FechaEnvio)
                .ToListAsync();
        }

        public async Task<List<ContactoWeb>> ObtenerTodosContactosAsync()
        {
            return await _context.ContactosWeb
                .OrderByDescending(c => c.FechaEnvio)
                .ToListAsync();
        }

        public async Task MarcarContactoLeidoAsync(int id)
        {
            var contacto = await _context.ContactosWeb.FindAsync(id);
            if (contacto != null)
            {
                contacto.Leido = true;
                contacto.FechaLectura = DateTime.Now;
                await _context.SaveChangesAsync();
            }
        }
    }
}
