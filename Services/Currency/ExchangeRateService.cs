using System.Text.Json;
using Facturapro.Data;
using Facturapro.Models.Entities.Currency;
using Facturapro.Services.Currency.Bcrd;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Facturapro.Services.Currency
{
    /// <summary>
    /// Servicio de tasa de cambio USD/DOP. Usa la API oficial del Banco Central
    /// de la República Dominicana. Si la API falla, hace fallback a la última
    /// tasa persistida en BD o a una tasa conservadora.
    /// </summary>
    public interface IExchangeRateService
    {
        /// <summary>Tasa vigente del día (cacheada en memoria por N minutos).</summary>
        Task<decimal> GetLatestRateAsync();

        /// <summary>Tasa de una fecha específica, o null si no hay registro.</summary>
        Task<TasaCambioHistorico?> GetRateByDateAsync(DateTime fecha);

        /// <summary>Histórico de tasas en el rango [desde, hasta].</summary>
        Task<List<TasaCambioHistorico>> GetHistoryAsync(DateTime desde, DateTime hasta);

        /// <summary>Sincroniza la tasa del último día hábil y la marca como vigente.</summary>
        Task<bool> UpdateSystemRateAsync();

        /// <summary>Sincroniza el histórico de los últimos N días. Persiste en BD.</summary>
        Task<int> SyncHistoryAsync(int? dias = null);

        /// <summary>Estado actual: última sincronización, próximas sincronizaciones, etc.</summary>
        Task<ExchangeRateStatus> GetStatusAsync();
    }

    public class ExchangeRateService : IExchangeRateService
    {
        private readonly IBcrdApiClient _apiClient;
        private readonly BcrdApiOptions _options;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ExchangeRateService> _logger;

        // Cache en memoria para GetLatestRateAsync
        private static readonly SemaphoreSlim _cacheLock = new(1, 1);
        private static (decimal Rate, DateTime CachedAt) _cache = (0, DateTime.MinValue);

        public ExchangeRateService(
            IBcrdApiClient apiClient,
            IOptions<BcrdApiOptions> options,
            ApplicationDbContext context,
            ILogger<ExchangeRateService> logger)
        {
            _apiClient = apiClient;
            _options = options.Value;
            _context = context;
            _logger = logger;
        }

        // ============================================================
        // PÚBLICOS
        // ============================================================

        public async Task<decimal> GetLatestRateAsync()
        {
            // 1) Cache en memoria
            if (_cache.Rate > 0 &&
                (DateTime.Now - _cache.CachedAt).TotalMinutes < _options.CacheMinutes)
            {
                return _cache.Rate;
            }

            await _cacheLock.WaitAsync();
            try
            {
                if (_cache.Rate > 0 &&
                    (DateTime.Now - _cache.CachedAt).TotalMinutes < _options.CacheMinutes)
                {
                    return _cache.Rate;
                }

                // 2) BD: tasa vigente
                var vigente = await _context.TasasCambioHistorico
                    .Where(t => t.EsVigente)
                    .OrderByDescending(t => t.Fecha)
                    .FirstOrDefaultAsync();

                if (vigente != null)
                {
                    _cache = (vigente.TasaVenta, DateTime.Now);
                    return vigente.TasaVenta;
                }

                // 3) Fallback: última tasa persistida
                var ultima = await _context.TasasCambioHistorico
                    .OrderByDescending(t => t.Fecha)
                    .FirstOrDefaultAsync();

                if (ultima != null)
                {
                    _cache = (ultima.TasaVenta, DateTime.Now);
                    return ultima.TasaVenta;
                }

                // 4) Último recurso: valor conservador
                _logger.LogWarning("No hay tasas en BD. Usando fallback conservador 59.00.");
                _cache = (59.00m, DateTime.Now);
                return 59.00m;
            }
            finally
            {
                _cacheLock.Release();
            }
        }

        public async Task<TasaCambioHistorico?> GetRateByDateAsync(DateTime fecha)
        {
            return await _context.TasasCambioHistorico
                .Where(t => t.Fecha == fecha.Date)
                .OrderByDescending(t => t.FechaSincronizacion)
                .FirstOrDefaultAsync();
        }

        public async Task<List<TasaCambioHistorico>> GetHistoryAsync(DateTime desde, DateTime hasta)
        {
            return await _context.TasasCambioHistorico
                .Where(t => t.Fecha >= desde.Date && t.Fecha <= hasta.Date)
                .OrderBy(t => t.Fecha)
                .ToListAsync();
        }

        public async Task<bool> UpdateSystemRateAsync()
        {
            try
            {
                // Traemos los últimos 7 días para asegurar capturar el último día hábil
                var desde = DateTime.Today.AddDays(-7);
                var hasta = DateTime.Today;
                var response = await _apiClient.GetHistoricExchangeRatesAsync(desde, hasta);

                if (response?.Values == null || !response.Values.Any())
                {
                    _logger.LogWarning("BCRD no devolvió tasas en los últimos 7 días.");
                    return false;
                }

                var rates = ParsearTasas(response.Values);

                // Persistir todas
                await PersistirTasasAsync(rates, "BCRD-API");

                // Marcar la más reciente como vigente
                var ultima = rates.OrderByDescending(r => r.Fecha).First();
                await MarcarVigenteAsync(ultima);

                _cache = (ultima.TasaVenta, DateTime.Now);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error actualizando tasa del BCRD");
                return false;
            }
        }

        public async Task<int> SyncHistoryAsync(int? dias = null)
        {
            dias ??= _options.SyncHistoryDays;

            try
            {
                var desde = DateTime.Today.AddDays(-dias.Value);
                var hasta = DateTime.Today;
                var response = await _apiClient.GetHistoricExchangeRatesAsync(desde, hasta);

                if (response?.Values == null || !response.Values.Any())
                {
                    _logger.LogWarning("BCRD no devolvió tasas en el rango de {Dias} días.", dias);
                    return 0;
                }

                var rates = ParsearTasas(response.Values);
                await PersistirTasasAsync(rates, "BCRD-API");

                if (rates.Any())
                {
                    var ultima = rates.OrderByDescending(r => r.Fecha).First();
                    await MarcarVigenteAsync(ultima);
                    _cache = (ultima.TasaVenta, DateTime.Now);
                }

                return rates.Count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sincronizando histórico del BCRD");
                return 0;
            }
        }

        public async Task<ExchangeRateStatus> GetStatusAsync()
        {
            var vigente = await _context.TasasCambioHistorico
                .Where(t => t.EsVigente)
                .OrderByDescending(t => t.Fecha)
                .FirstOrDefaultAsync();

            var total = await _context.TasasCambioHistorico.CountAsync();
            var ultimaSync = await _context.TasasCambioHistorico
                .OrderByDescending(t => t.FechaSincronizacion)
                .FirstOrDefaultAsync();

            return new ExchangeRateStatus
            {
                TasaVigente = vigente?.TasaVenta ?? 0,
                FechaTasaVigente = vigente?.Fecha,
                FechaUltimaSincronizacion = ultimaSync?.FechaSincronizacion,
                TotalRegistros = total,
                Fuente = vigente?.Fuente ?? "N/A",
                TokenConfigurado = !string.IsNullOrWhiteSpace(_options.Token) && !_options.Token.StartsWith("REEMPLAZAR")
            };
        }

        // ============================================================
        // INTERNOS
        // ============================================================

        /// <summary>
        /// Parsea la lista de valores del BCRD a objetos TasaCambioHistorico.
        /// La API puede traer los campos con nombres distintos según la versión; cubrimos
        /// los casos más comunes: {fecha, tasa}, {date, rate}, {Fecha, TasaVenta}, etc.
        /// </summary>
        private List<TasaCambioHistorico> ParsearTasas(List<Dictionary<string, object>> values)
        {
            var result = new List<TasaCambioHistorico>();

            foreach (var v in values)
            {
                try
                {
                    var fecha = ExtractDate(v);
                    var tasa = ExtractDecimal(v);
                    if (fecha == null || tasa == null || tasa <= 0) continue;

                    if (tasa < 30 || tasa > 100)
                    {
                        _logger.LogWarning("Tasa fuera de rango razonable: {Tasa} en {Fecha}", tasa, fecha);
                        continue;
                    }

                    result.Add(new TasaCambioHistorico
                    {
                        Fecha = fecha.Value,
                        TasaVenta = tasa.Value,
                        TasaCompra = ExtractDecimal(v, "compra", "buy", "TasaCompra") ?? 0,
                        MonedaBase = "USD",
                        MonedaDestino = "DOP",
                        Fuente = "BCRD-API",
                        FechaSincronizacion = DateTime.Now
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error parseando item de BCRD: {Item}", JsonSerializer.Serialize(v));
                }
            }

            return result;
        }

        private static DateTime? ExtractDate(Dictionary<string, object> v)
        {
            string[] keys = { "fecha", "date", "Fecha", "Date", "fechaTasa", "FechaTasa" };
            foreach (var k in keys)
            {
                if (v.TryGetValue(k, out var raw) && raw != null)
                {
                    if (DateTime.TryParse(raw.ToString(), out var dt)) return dt.Date;
                }
            }
            return null;
        }

        private static decimal? ExtractDecimal(Dictionary<string, object> v, params string[] keys)
        {
            string[] allKeys = keys.Length == 0
                ? new[] { "tasa", "rate", "Tasa", "Rate", "valor", "value", "TasaVenta", "tasaVenta" }
                : keys;

            foreach (var k in allKeys)
            {
                if (v.TryGetValue(k, out var raw) && raw != null)
                {
                    if (decimal.TryParse(
                        raw.ToString()?.Replace(",", "."),
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var d))
                    {
                        return d;
                    }
                }
            }
            return null;
        }

        private async Task PersistirTasasAsync(List<TasaCambioHistorico> rates, string fuente)
        {
            foreach (var r in rates)
            {
                var existing = await _context.TasasCambioHistorico
                    .FirstOrDefaultAsync(t => t.Fecha == r.Fecha);

                if (existing == null)
                {
                    r.Fuente = fuente;
                    _context.TasasCambioHistorico.Add(r);
                }
                else
                {
                    // Actualizar la tasa si cambió
                    existing.TasaVenta = r.TasaVenta;
                    existing.TasaCompra = r.TasaCompra;
                    existing.Fuente = fuente;
                    existing.FechaSincronizacion = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();
        }

        private async Task MarcarVigenteAsync(TasaCambioHistorico tasa)
        {
            // Quitar marca vigente a todas
            var todas = await _context.TasasCambioHistorico.Where(t => t.EsVigente).ToListAsync();
            foreach (var t in todas) t.EsVigente = false;

            // Marcar la nueva
            var nueva = await _context.TasasCambioHistorico.FirstOrDefaultAsync(t => t.Fecha == tasa.Fecha);
            if (nueva != null) nueva.EsVigente = true;

            await _context.SaveChangesAsync();
        }
    }

    public class ExchangeRateStatus
    {
        public decimal TasaVigente { get; set; }
        public DateTime? FechaTasaVigente { get; set; }
        public DateTime? FechaUltimaSincronizacion { get; set; }
        public int TotalRegistros { get; set; }
        public string Fuente { get; set; } = "N/A";
        public bool TokenConfigurado { get; set; }
    }
}
