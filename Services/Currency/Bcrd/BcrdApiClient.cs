using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Facturapro.Services.Currency.Bcrd
{
    /// <summary>
    /// Cliente tipado para la API REST oficial del Banco Central de la República Dominicana.
    /// Documentación: https://api.bancentral.gov.do/swagger/index.html
    /// </summary>
    public interface IBcrdApiClient
    {
        /// <summary>
        /// Obtiene el histórico de tasas de cambio del dólar en el rango [fromDate, toDate].
        /// </summary>
        Task<BcrdVarResponse?> GetHistoricExchangeRatesAsync(DateTime fromDate, DateTime toDate, CancellationToken ct = default);
    }

    public class BcrdApiClient : IBcrdApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly BcrdApiOptions _options;
        private readonly ILogger<BcrdApiClient> _logger;

        public BcrdApiClient(HttpClient httpClient, IOptions<BcrdApiOptions> options, ILogger<BcrdApiClient> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;

            _httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
            _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "AutoDealerPro/1.0 (BCRD-Integration)");
        }

        public async Task<BcrdVarResponse?> GetHistoricExchangeRatesAsync(DateTime fromDate, DateTime toDate, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(_options.Token) || _options.Token.StartsWith("REEMPLAZAR"))
            {
                _logger.LogError("BCRD API token no configurado. Configure BcrdApi:Token en appsettings.");
                throw new InvalidOperationException("Token de la API del BCRD no configurado.");
            }

            var input = new HistoricExchangeRateInputDto
            {
                FromDate = fromDate.Date,
                ToDate = toDate.Date,
                Token = _options.Token,
                SkipCount = 0,
                MaxResultCount = 1000
            };

            const string path = "api/services/app/MacroVariables/HistoricoTasas";

            try
            {
                _logger.LogInformation("BCRD: consultando histórico de tasas {From} a {To}", fromDate.ToString("yyyy-MM-dd"), toDate.ToString("yyyy-MM-dd"));

                var response = await _httpClient.PostAsJsonAsync(path, input, ct);
                var raw = await response.Content.ReadAsStringAsync(ct);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("BCRD API error {Status}: {Body}", response.StatusCode, raw);
                    throw new HttpRequestException($"BCRD API devolvió {response.StatusCode}: {raw}");
                }

                _logger.LogDebug("BCRD respuesta cruda: {Body}", raw);

                var parsed = System.Text.Json.JsonSerializer.Deserialize<BcrdVarResponse>(raw, new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return parsed;
            }
            catch (TaskCanceledException ex) when (ct.IsCancellationRequested == false)
            {
                _logger.LogError(ex, "BCRD API timeout");
                throw new TimeoutException("La API del BCRD no respondió a tiempo.", ex);
            }
        }
    }
}
