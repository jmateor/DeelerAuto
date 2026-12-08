using System.Text.Json.Serialization;

namespace Facturapro.Services.Currency.Bcrd
{
    /// <summary>
    /// DTO de entrada para el endpoint HistoricoTasas de la API BCRD.
    /// </summary>
    public class HistoricExchangeRateInputDto
    {
        [JsonPropertyName("fromDate")]
        public DateTime FromDate { get; set; }

        [JsonPropertyName("toDate")]
        public DateTime ToDate { get; set; }

        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        [JsonPropertyName("skipCount")]
        public int SkipCount { get; set; } = 0;

        [JsonPropertyName("maxResultCount")]
        public int MaxResultCount { get; set; } = 1000;
    }

    /// <summary>
    /// Respuesta genérica del BCRD: nombre de la serie + arreglo de valores.
    /// El formato exacto de cada item lo determinaremos con la primera prueba real
    /// (probablemente trae { fecha, tasa } o { date, rate }).
    /// </summary>
    public class BcrdVarResponse
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("values")]
        public List<Dictionary<string, object>> Values { get; set; } = new();
    }
}
