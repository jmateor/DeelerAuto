namespace Facturapro.Services.Currency.Bcrd
{
    /// <summary>
    /// Opciones de configuración para la API del Banco Central de la República Dominicana.
    /// Se carga desde la sección "BcrdApi" de appsettings.json (con override en
    /// appsettings.{Environment}.local.json para el Token).
    /// </summary>
    public class BcrdApiOptions
    {
        public const string SectionName = "BcrdApi";

        public string BaseUrl { get; set; } = "https://api.bancentral.gov.do";
        public string Token { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 30;
        public int CacheMinutes { get; set; } = 60;
        public int SyncHistoryDays { get; set; } = 30;
    }
}
