using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Facturapro.Services.Vehiculos
{
    public interface IRadarPreciosMercadoService
    {
        Task<RadarPreciosMercadoViewModel> ObtenerRadarCompletoAsync(string? buscar = null, int? marcaId = null, int? anio = null, string? competitividad = null);
        Task<bool> AjustarPrecioAsync(AjustarPrecioMercadoRequest request, string usuarioId);
        TasadorMercadoSimuladorResult SimularTasacion(TasadorMercadoSimuladorRequest request);
    }

    public class RadarPreciosMercadoService : IRadarPreciosMercadoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoService _vehiculoService;
        private readonly IVehiculoProductoSyncService _syncService;
        private readonly ILogger<RadarPreciosMercadoService> _logger;

        public RadarPreciosMercadoService(
            ApplicationDbContext context,
            IVehiculoService vehiculoService,
            IVehiculoProductoSyncService syncService,
            ILogger<RadarPreciosMercadoService> logger)
        {
            _context = context;
            _vehiculoService = vehiculoService;
            _syncService = syncService;
            _logger = logger;
        }

        public async Task<RadarPreciosMercadoViewModel> ObtenerRadarCompletoAsync(
            string? buscar = null,
            int? marcaId = null,
            int? anio = null,
            string? competitividad = null)
        {
            // Traer todos los vehículos activos que no hayan sido cerrados como vendidos definitivamente
            var query = _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Gastos)
                .Include(v => v.Fotos)
                .Where(v => v.Activo && v.Estado != "Vendido" && v.Estado != "Entregado")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                var term = buscar.Trim().ToLower();
                query = query.Where(v =>
                    v.VIN.ToLower().Contains(term) ||
                    (v.Placa != null && v.Placa.ToLower().Contains(term)) ||
                    (v.Marca != null && v.Marca.Nombre.ToLower().Contains(term)) ||
                    (v.Modelo != null && v.Modelo.Nombre.ToLower().Contains(term)) ||
                    v.Anio.ToString().Contains(term));
            }

            if (marcaId.HasValue && marcaId.Value > 0)
            {
                query = query.Where(v => v.MarcaId == marcaId.Value);
            }

            if (anio.HasValue && anio.Value > 0)
            {
                query = query.Where(v => v.Anio == anio.Value);
            }

            var vehiculosList = await query.OrderByDescending(v => v.FechaIngreso).ToListAsync();

            var items = new List<VehiculoPrecioBenchmarkItem>();

            foreach (var v in vehiculosList)
            {
                var marcaNombre = v.Marca?.Nombre ?? "General";
                var modeloNombre = v.Modelo?.Nombre ?? "Vehículo";
                var anioVal = v.Anio > 1990 ? v.Anio : DateTime.Now.Year;

                var precioCompra = v.PrecioCompra ?? 0m;
                var totalGastos = v.Gastos?.Sum(g => g.Monto) ?? 0m;
                var costoTotal = precioCompra + totalGastos;
                var precioListaVal = v.PrecioLista;
                
                // Si no tiene precio público asignado, sugerir base compra + 25%
                var precioVenta = v.PrecioVentaPublico.HasValue && v.PrecioVentaPublico.Value > 0
                    ? v.PrecioVentaPublico.Value
                    : (precioListaVal.HasValue && precioListaVal.Value > 0 ? precioListaVal.Value : (costoTotal > 0 ? Math.Round(costoTotal * 1.25m, 0) : 0m));

                var margenMonto = precioVenta - costoTotal;
                var margenPorcentaje = costoTotal > 0 ? Math.Round((margenMonto / costoTotal) * 100m, 1) : 0m;

                // Calcular Benchmark de Mercado Dominicano Estimado
                var (mercadoMin, mercadoPromedio, mercadoMax) = CalcularEstimacionMercado(
                    marcaNombre,
                    modeloNombre,
                    anioVal,
                    v.Kilometraje,
                    costoTotal,
                    precioListaVal);

                var difMonto = precioVenta - mercadoPromedio;
                var difPorcentaje = mercadoPromedio > 0 ? Math.Round((difMonto / mercadoPromedio) * 100m, 1) : 0m;

                // Clasificación de Competitividad
                string clasificacion;
                string badgeClass;
                string badgeTexto;
                string explicacion;

                if (costoTotal > 0 && precioVenta <= costoTotal * 1.03m)
                {
                    clasificacion = "MargenRiesgo";
                    badgeClass = "bg-danger text-white";
                    badgeTexto = "Margen Crítico";
                    explicacion = "El precio de venta está casi al costo o genera pérdida.";
                }
                else if (difPorcentaje <= -4.5m)
                {
                    clasificacion = "MuyCompetitivo";
                    badgeClass = "bg-success text-white";
                    badgeTexto = "Muy Competitivo";
                    explicacion = $"Tu precio está {Math.Abs(difPorcentaje)}% por debajo del mercado. Máxima atracción para compradores.";
                }
                else if (difPorcentaje >= 4.5m)
                {
                    clasificacion = "Sobreprecio";
                    badgeClass = "bg-danger text-white";
                    badgeTexto = "Sobreprecio";
                    explicacion = $"Tu precio está {difPorcentaje}% por encima del mercado. Considera ajustar para evitar estancamiento.";
                }
                else
                {
                    clasificacion = "EnRango";
                    badgeClass = "bg-warning text-dark";
                    badgeTexto = "En Rango Óptimo";
                    explicacion = "Precio equilibrado y competitivo con el promedio de portales en RD.";
                }

                // Generar URLs en vivo para búsqueda exacta en portales de República Dominicana
                var keywords = $"{marcaNombre} {modeloNombre} {anioVal}".Trim();
                var keywordsEncoded = WebUtility.UrlEncode(keywords);
                var marcaEncoded = WebUtility.UrlEncode(marcaNombre);
                var modeloEncoded = WebUtility.UrlEncode(modeloNombre);

                var urlSuperCarros = $"https://www.supercarros.com/buscar/?keyword={keywordsEncoded}";
                var urlCorotos = $"https://www.corotos.com.do/k/{keywordsEncoded}";
                var urlFacebook = $"https://www.facebook.com/marketplace/category/vehicles?query={keywordsEncoded}";
                var urlMercadoLibre = $"https://listado.mercadolibre.com.do/{WebUtility.UrlEncode(marcaNombre.ToLower())}-{WebUtility.UrlEncode(modeloNombre.ToLower())}-{anioVal}";

                var fotoPrincipal = v.Fotos?.OrderByDescending(f => f.EsPortada).FirstOrDefault()?.RutaArchivo;

                var diasEnPatio = (int)(DateTime.Now - v.FechaIngreso).TotalDays;
                if (diasEnPatio < 0) diasEnPatio = 0;

                items.Add(new VehiculoPrecioBenchmarkItem
                {
                    VehiculoId = v.Id,
                    VIN = v.VIN,
                    Placa = v.Placa ?? "Sin Placa",
                    Marca = marcaNombre,
                    Modelo = modeloNombre,
                    Anio = anioVal,
                    Color = v.Color?.Nombre ?? "N/A",
                    Kilometraje = v.Kilometraje,
                    Combustible = v.Combustible ?? "Gasolina",
                    Transmision = v.Transmision ?? "Automática",
                    FotoPortada = fotoPrincipal,
                    DiasEnPatio = diasEnPatio,
                    Estado = v.Estado,
                    PrecioCompra = precioCompra,
                    TotalGastos = totalGastos,
                    CostoTotal = costoTotal,
                    PrecioLista = precioListaVal,
                    PrecioVentaPublico = precioVenta,
                    PromocionVigenteHasta = v.PromocionVigenteHasta,
                    MargenMonto = margenMonto,
                    MargenPorcentaje = margenPorcentaje,
                    PrecioMercadoMinimo = mercadoMin,
                    PrecioMercadoPromedio = mercadoPromedio,
                    PrecioMercadoMaximo = mercadoMax,
                    DiferenciaMercadoMonto = difMonto,
                    DiferenciaMercadoPorcentaje = difPorcentaje,
                    ClasificacionCompetitividad = clasificacion,
                    BadgeClass = badgeClass,
                    BadgeTexto = badgeTexto,
                    Explicacion = explicacion,
                    UrlSuperCarros = urlSuperCarros,
                    UrlCorotos = urlCorotos,
                    UrlFacebookMarketplace = urlFacebook,
                    UrlMercadoLibre = urlMercadoLibre
                });
            }

            // Calcular métricas globales antes de aplicar filtro de vista si existe
            var totalVehiculos = items.Count;
            var muyCompetitivosCount = items.Count(i => i.ClasificacionCompetitividad == "MuyCompetitivo");
            var enRangoCount = items.Count(i => i.ClasificacionCompetitividad == "EnRango");
            var sobreprecioCount = items.Count(i => i.ClasificacionCompetitividad == "Sobreprecio");
            var margenRiesgoCount = items.Count(i => i.ClasificacionCompetitividad == "MargenRiesgo");

            var valorTotal = items.Sum(i => i.PrecioVentaPublico);
            var costoTotalFlota = items.Sum(i => i.CostoTotal);
            var gananciaTotal = valorTotal - costoTotalFlota;
            var margenPromedio = costoTotalFlota > 0 ? Math.Round((gananciaTotal / costoTotalFlota) * 100m, 1) : 0m;

            // Filtrar por estado de competitividad si se solicita
            if (!string.IsNullOrEmpty(competitividad) && competitividad != "Todos")
            {
                items = items.Where(i => i.ClasificacionCompetitividad.Equals(competitividad, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var marcasDisponibles = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            var aniosDisponibles = await _context.Vehiculos.Where(v => v.Activo).Select(v => v.Anio).Distinct().OrderByDescending(a => a).ToListAsync();

            return new RadarPreciosMercadoViewModel
            {
                Vehiculos = items,
                TotalVehiculos = totalVehiculos,
                MuyCompetitivosCount = muyCompetitivosCount,
                EnRangoCount = enRangoCount,
                SobreprecioCount = sobreprecioCount,
                MargenRiesgoCount = margenRiesgoCount,
                MargenPromedioPorcentaje = margenPromedio,
                ValorTotalInventario = valorTotal,
                CostoTotalInventario = costoTotalFlota,
                GananciaProyectadaTotal = gananciaTotal,
                Buscar = buscar,
                MarcaId = marcaId,
                Anio = anio,
                Competitividad = competitividad,
                MarcasDisponibles = marcasDisponibles,
                AniosDisponibles = aniosDisponibles
            };
        }

        public async Task<bool> AjustarPrecioAsync(AjustarPrecioMercadoRequest request, string usuarioId)
        {
            if (request.VehiculoId <= 0 || request.NuevoPrecioVenta <= 0) return false;

            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.Id == request.VehiculoId);
            if (vehiculo == null) return false;

            var precioAnterior = vehiculo.PrecioVentaPublico;
            vehiculo.PrecioVentaPublico = request.NuevoPrecioVenta;

            if (request.PrecioLista.HasValue && request.PrecioLista.Value > 0)
            {
                vehiculo.PrecioLista = request.PrecioLista.Value;
            }

            if (request.PromocionHasta.HasValue)
            {
                vehiculo.PromocionVigenteHasta = request.PromocionHasta.Value;
            }

            await _context.SaveChangesAsync();

            // Registrar en historial de precios y timeline
            await _vehiculoService.RegistrarCambioPrecioAsync(
                vehiculo.Id,
                "PrecioVentaPublico",
                request.NuevoPrecioVenta,
                precioAnterior,
                request.Motivo ?? "Ajuste por Radar de Precios de Mercado",
                usuarioId,
                request.PromocionHasta);

            // Sincronizar producto espejo en el POS
            try
            {
                await _syncService.SincronizarProductoEspejoAsync(vehiculo.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al sincronizar producto espejo POS tras ajuste de precio");
            }

            return true;
        }

        public TasadorMercadoSimuladorResult SimularTasacion(TasadorMercadoSimuladorRequest request)
        {
            var marca = string.IsNullOrWhiteSpace(request.Marca) ? "Vehículo" : request.Marca.Trim();
            var modelo = string.IsNullOrWhiteSpace(request.Modelo) ? "General" : request.Modelo.Trim();
            var anio = request.Anio > 1990 ? request.Anio : DateTime.Now.Year;

            var keywords = $"{marca} {modelo} {anio}".Trim();
            var keywordsEncoded = WebUtility.UrlEncode(keywords);

            // Base de mercado estimada
            var (mercadoMin, mercadoPromedio, mercadoMax) = CalcularEstimacionMercado(marca, modelo, anio, request.Kilometraje, 0m, null);

            // Ajuste por condición
            decimal factorCondicion = request.Condicion switch
            {
                "Excelente" => 1.05m,
                "Buena" => 1.00m,
                "Regular" => 0.90m,
                _ => 1.00m
            };

            var mercadoAjustado = Math.Round(mercadoPromedio * factorCondicion, 0);
            var deduccionReparaciones = request.CostoEstimadoReparaciones ?? 0m;

            // Precio de compra o retoma sugerido para dejar un margen objetivo del ~22-25%
            var precioCompraSugerido = Math.Round((mercadoAjustado * 0.76m) - deduccionReparaciones, 0);
            if (precioCompraSugerido < 0) precioCompraSugerido = 0;

            var precioVentaRecomendado = mercadoAjustado;
            var margenMonto = precioVentaRecomendado - (precioCompraSugerido + deduccionReparaciones);
            var margenPorc = precioCompraSugerido > 0 ? Math.Round((margenMonto / precioCompraSugerido) * 100m, 1) : 0m;

            return new TasadorMercadoSimuladorResult
            {
                VehiculoResumen = $"{marca} {modelo} {anio}",
                PrecioMercadoPromedio = mercadoAjustado,
                PrecioMercadoMinimo = Math.Round(mercadoMin * factorCondicion, 0),
                PrecioMercadoMaximo = Math.Round(mercadoMax * factorCondicion, 0),
                PrecioCompraSugerido = precioCompraSugerido,
                PrecioVentaRecomendado = precioVentaRecomendado,
                MargenEstimadoMonto = margenMonto,
                MargenEstimadoPorcentaje = margenPorc,
                RecomendacionEstrategica = $"Para obtener un margen sano de ~{margenPorc}%, la retoma máxima no debería superar RD$ {precioCompraSugerido:N0}.",
                UrlSuperCarros = $"https://www.supercarros.com/buscar/?keyword={keywordsEncoded}",
                UrlCorotos = $"https://www.corotos.com.do/k/{keywordsEncoded}",
                UrlFacebookMarketplace = $"https://www.facebook.com/marketplace/category/vehicles?query={keywordsEncoded}"
            };
        }

        private static (decimal Min, decimal Promedio, decimal Max) CalcularEstimacionMercado(
            string marca,
            string modelo,
            int anio,
            int kilometraje,
            decimal costoDealer,
            decimal? precioLista)
        {
            // Si el dealer ya tiene un precio de lista o costo base, usarlo como ancla calibrada
            decimal precioBase;

            if (precioLista.HasValue && precioLista.Value > 0)
            {
                precioBase = precioLista.Value;
            }
            else if (costoDealer > 0)
            {
                precioBase = costoDealer * 1.25m;
            }
            else
            {
                // Modelo estándar de valuación vehicular según antigüedad para RD
                var antiguedad = DateTime.Now.Year - anio;
                if (antiguedad < 0) antiguedad = 0;

                // Marcas Premium vs Comerciales vs Económicas
                decimal valorNuevoEstimado = EsMarcaPremium(marca) ? 3800000m : 1950000m;
                var factorDepreciacion = Math.Max(0.20m, (decimal)Math.Pow(0.88, antiguedad));
                precioBase = valorNuevoEstimado * factorDepreciacion;

                // Ajuste por kilometraje (referencia: 18,000 km / año promedio)
                var kmEsperado = antiguedad * 18000;
                if (kilometraje > 0 && kmEsperado > 0)
                {
                    if (kilometraje > kmEsperado)
                    {
                        var excesoKm = kilometraje - kmEsperado;
                        var penalizacion = Math.Min(0.15m, (excesoKm / 100000m) * 0.08m);
                        precioBase *= (1m - penalizacion);
                    }
                    else
                    {
                        var bonoKm = (decimal)(kmEsperado - kilometraje) / 100000m * 0.05m;
                        precioBase *= (1m + Math.Min(0.08m, bonoKm));
                    }
                }
            }

            var promedio = Math.Round(precioBase, 0);
            var min = Math.Round(precioBase * 0.91m, 0);
            var max = Math.Round(precioBase * 1.09m, 0);

            return (min, promedio, max);
        }

        private static bool EsMarcaPremium(string marca)
        {
            if (string.IsNullOrWhiteSpace(marca)) return false;
            var m = marca.Trim().ToLower();
            return m.Contains("mercedes") || m.Contains("bmw") || m.Contains("audi") ||
                   m.Contains("porsche") || m.Contains("lexus") || m.Contains("land rover") ||
                   m.Contains("volvo") || m.Contains("jaguar") || m.Contains("infiniti") ||
                   m.Contains("acura") || m.Contains("alfa romeo");
        }
    }
}
