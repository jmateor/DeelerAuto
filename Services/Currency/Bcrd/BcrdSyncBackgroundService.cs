using Facturapro.Services.Currency;

namespace Facturapro.Services.Currency.Bcrd
{
    /// <summary>
    /// Sincroniza la tasa de cambio del BCRD cada 6 horas en background.
    /// Patrón idéntico al DGIIBackgroundService existente.
    /// </summary>
    public class BcrdSyncBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BcrdSyncBackgroundService> _logger;
        private static readonly TimeSpan Intervalo = TimeSpan.FromHours(6);

        public BcrdSyncBackgroundService(IServiceProvider serviceProvider, ILogger<BcrdSyncBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("BcrdSyncBackgroundService iniciado. Sincroniza cada {Interval}.", Intervalo);

            // Espera inicial para no saturar al arranque
            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IExchangeRateService>();
                    var n = await service.SyncHistoryAsync(7);
                    _logger.LogInformation("BCRD sync: {N} tasas sincronizadas.", n);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error en BcrdSyncBackgroundService");
                }

                try
                {
                    await Task.Delay(Intervalo, stoppingToken);
                }
                catch (TaskCanceledException) { }
            }
        }
    }
}
