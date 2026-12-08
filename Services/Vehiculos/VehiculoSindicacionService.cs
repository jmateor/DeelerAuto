using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace Facturapro.Services.Vehiculos
{
    public interface IVehiculoSindicacionService
    {
        Task<List<VehiculoSindicacion>> ListarSindicacionesAsync(string? portal = null, string? estado = null);
        Task<List<VehiculoSindicacion>> ListarPorVehiculoAsync(int vehiculoId);
        Task<VehiculoSindicacion> PublicarEnPortalAsync(int vehiculoId, string portal, decimal precio, string moneda, string usuarioId);
        Task<VehiculoSindicacion> ActualizarEstadoAsync(int id, string nuevoEstado, string? urlExterna, string usuarioId);
        Task<int> SincronizarTodoElInventarioAsync(string portal, string usuarioId);

        Task<string> GenerarSuperCarrosFeedXmlAsync(string baseUrl);
        Task<string> GenerarMetaAutomotiveFeedXmlAsync(string baseUrl);
        Task<string> GenerarCorotosFeedJsonAsync(string baseUrl);
    }

    public class VehiculoSindicacionService : IVehiculoSindicacionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;
        private readonly ILogger<VehiculoSindicacionService> _logger;

        public VehiculoSindicacionService(
            ApplicationDbContext context,
            IVehiculoTimelineService timeline,
            ILogger<VehiculoSindicacionService> logger)
        {
            _context = context;
            _timeline = timeline;
            _logger = logger;
        }

        public async Task<List<VehiculoSindicacion>> ListarSindicacionesAsync(string? portal = null, string? estado = null)
        {
            var query = _context.VehiculoSindicaciones
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Modelo)
                .AsQueryable();

            if (!string.IsNullOrEmpty(portal))
                query = query.Where(s => s.Portal == portal);

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(s => s.EstadoPublicacion == estado);

            return await query.OrderByDescending(s => s.FechaUltimaSincronizacion ?? s.FechaCreacion).ToListAsync();
        }

        public async Task<List<VehiculoSindicacion>> ListarPorVehiculoAsync(int vehiculoId)
        {
            return await _context.VehiculoSindicaciones
                .Where(s => s.VehiculoId == vehiculoId)
                .ToListAsync();
        }

        public async Task<VehiculoSindicacion> PublicarEnPortalAsync(int vehiculoId, string portal, decimal precio, string moneda, string usuarioId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId)
                ?? throw new InvalidOperationException($"Vehículo con ID {vehiculoId} no encontrado.");

            var sindicacion = await _context.VehiculoSindicaciones
                .FirstOrDefaultAsync(s => s.VehiculoId == vehiculoId && s.Portal == portal);

            if (sindicacion == null)
            {
                sindicacion = new VehiculoSindicacion
                {
                    VehiculoId = vehiculoId,
                    Portal = portal,
                    PrecioPublicado = precio > 0 ? precio : (vehiculo.PrecioVentaPublico ?? 0m),
                    Moneda = string.IsNullOrEmpty(moneda) ? "USD" : moneda,
                    EstadoPublicacion = EstadosSindicacion.Sincronizado,
                    FechaUltimaSincronizacion = DateTime.Now,
                    HabilitarAutoSync = true,
                    MensajeRespuestaApi = $"Publicado exitosamente en feed de {portal}."
                };
                _context.VehiculoSindicaciones.Add(sindicacion);
            }
            else
            {
                sindicacion.PrecioPublicado = precio > 0 ? precio : sindicacion.PrecioPublicado;
                sindicacion.Moneda = moneda;
                sindicacion.EstadoPublicacion = EstadosSindicacion.Sincronizado;
                sindicacion.FechaUltimaSincronizacion = DateTime.Now;
                sindicacion.MensajeRespuestaApi = $"Actualizado en feed de {portal}.";
            }

            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: vehiculo.Id,
                tipoEvento: TipoEventoVehiculo.Nota,
                usuarioId: usuarioId,
                descripcion: $"Vehículo sincronizado para sindicación en {portal} por {sindicacion.Moneda} {sindicacion.PrecioPublicado:N2}.");

            return sindicacion;
        }

        public async Task<VehiculoSindicacion> ActualizarEstadoAsync(int id, string nuevoEstado, string? urlExterna, string usuarioId)
        {
            var s = await _context.VehiculoSindicaciones
                .Include(x => x.Vehiculo)
                .FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new InvalidOperationException($"Sindicación {id} no encontrada.");

            s.EstadoPublicacion = nuevoEstado;
            if (!string.IsNullOrEmpty(urlExterna)) s.UrlPublicacionExterna = urlExterna;
            s.FechaUltimaSincronizacion = DateTime.Now;

            await _context.SaveChangesAsync();

            if (s.VehiculoId > 0)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: s.VehiculoId,
                    tipoEvento: TipoEventoVehiculo.Nota,
                    usuarioId: usuarioId,
                    descripcion: $"Estado de publicación en {s.Portal} cambiado a '{nuevoEstado}'.");
            }

            return s;
        }

        public async Task<int> SincronizarTodoElInventarioAsync(string portal, string usuarioId)
        {
            var vehiculos = await _context.Vehiculos
                .Where(v => v.Activo && v.Estado == "Disponible")
                .ToListAsync();

            int count = 0;
            foreach (var v in vehiculos)
            {
                var precio = v.PrecioVentaPublico ?? 0m;
                var moneda = "USD";
                await PublicarEnPortalAsync(v.Id, portal, precio, moneda, usuarioId);
                count++;
            }

            return count;
        }

        public async Task<string> GenerarSuperCarrosFeedXmlAsync(string baseUrl)
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Fotos)
                .Where(v => v.Activo && v.Estado == "Disponible")
                .ToListAsync();

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("supercarros_feed",
                    new XAttribute("generated_at", DateTime.UtcNow.ToString("o")),
                    new XAttribute("dealer", "AutoDealer Pro Dominican Republic"),
                    new XElement("vehicles",
                        vehiculos.Select(v => new XElement("vehicle",
                            new XElement("id", v.Id),
                            new XElement("vin", v.VIN),
                            new XElement("brand", v.Marca?.Nombre ?? "N/A"),
                            new XElement("model", v.Modelo?.Nombre ?? "N/A"),
                            new XElement("year", v.Anio),
                            new XElement("price_usd", v.PrecioVentaPublico ?? 0),
                            new XElement("mileage_km", v.Kilometraje),
                            new XElement("transmission", v.Transmision ?? "Automática"),
                            new XElement("fuel_type", v.Combustible ?? "Gasolina"),
                            new XElement("color", v.Color?.Nombre ?? "N/A"),
                            new XElement("url", $"{baseUrl}/portal/vehiculo/{v.Id}"),
                            new XElement("images",
                                v.Fotos.Select(f => new XElement("image_url", f.RutaArchivo.StartsWith("http") ? f.RutaArchivo : $"{baseUrl}{f.RutaArchivo}"))
                            )
                        ))
                    )
                )
            );

            return doc.ToString();
        }

        public async Task<string> GenerarMetaAutomotiveFeedXmlAsync(string baseUrl)
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Fotos)
                .Where(v => v.Activo && v.Estado == "Disponible")
                .ToListAsync();

            XNamespace ns = "http://www.w3.org/2005/Atom";
            XNamespace g = "http://base.google.com/ns/1.0";

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement(ns + "feed",
                    new XAttribute(XNamespace.Xmlns + "g", g.NamespaceName),
                    new XElement(ns + "title", "AutoDealer Pro Automotive Catalog - Meta Ads"),
                    new XElement(ns + "link", new XAttribute("href", baseUrl)),
                    vehiculos.Select(v =>
                    {
                        var fotoPrincipal = v.Fotos.FirstOrDefault(f => f.EsPortada)?.RutaArchivo ?? v.Fotos.FirstOrDefault()?.RutaArchivo ?? "/images/auto-placeholder.jpg";
                        var fullFotoUrl = fotoPrincipal.StartsWith("http") ? fotoPrincipal : $"{baseUrl}{fotoPrincipal}";

                        return new XElement(ns + "entry",
                            new XElement(g + "id", v.VIN),
                            new XElement(g + "title", $"{v.Marca?.Nombre} {v.Modelo?.Nombre} {v.Anio}"),
                            new XElement(g + "description", $"Excelente {v.Marca?.Nombre} {v.Modelo?.Nombre} {v.Anio} con {v.Kilometraje:N0} km en AutoDealer Pro."),
                            new XElement(g + "link", $"{baseUrl}/portal/vehiculo/{v.Id}"),
                            new XElement(g + "image_link", fullFotoUrl),
                            new XElement(g + "condition", v.Kilometraje > 1000 ? "used" : "new"),
                            new XElement(g + "availability", "in stock"),
                            new XElement(g + "price", $"{(v.PrecioVentaPublico ?? 0m):F2} USD"),
                            new XElement(g + "brand", v.Marca?.Nombre ?? ""),
                            new XElement(g + "make", v.Marca?.Nombre ?? ""),
                            new XElement(g + "model", v.Modelo?.Nombre ?? ""),
                            new XElement(g + "year", v.Anio),
                            new XElement(g + "mileage", new XAttribute("unit", "KM"), v.Kilometraje),
                            new XElement(g + "vin", v.VIN)
                        );
                    })
                )
            );

            return doc.ToString();
        }

        public async Task<string> GenerarCorotosFeedJsonAsync(string baseUrl)
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Fotos)
                .Where(v => v.Activo && v.Estado == "Disponible")
                .ToListAsync();

            var items = vehiculos.Select(v => new
            {
                id = v.Id,
                vin = v.VIN,
                title = $"{v.Marca?.Nombre} {v.Modelo?.Nombre} {v.Anio}",
                price = v.PrecioVentaPublico ?? 0m,
                currency = "USD",
                year = v.Anio,
                brand = v.Marca?.Nombre,
                model = v.Modelo?.Nombre,
                fuel = v.Combustible,
                transmission = v.Transmision,
                mileage = v.Kilometraje,
                color = v.Color?.Nombre,
                url = $"{baseUrl}/portal/vehiculo/{v.Id}",
                images = v.Fotos.Select(f => f.RutaArchivo.StartsWith("http") ? f.RutaArchivo : $"{baseUrl}{f.RutaArchivo}").ToList()
            });

            return JsonSerializer.Serialize(new
            {
                dealership = "AutoDealer Pro RD",
                timestamp = DateTime.UtcNow,
                total_vehicles = vehiculos.Count,
                vehicles = items
            }, new JsonSerializerOptions { WriteIndented = true });
        }
    }
}
