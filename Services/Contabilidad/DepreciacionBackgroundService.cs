using Microsoft.Extensions.Hosting;

namespace Facturapro.Services.Contabilidad
{
    /// <summary>
    /// Job en background que el día 1 de cada mes genera las depreciaciones
    /// del mes anterior para todos los activos fijos. Se ejecuta a las 02:00
    /// hora local y no falla si el período está cerrado (silencioso).
    /// </summary>
    public class DepreciacionBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DepreciacionBackgroundService> _logger;

        public DepreciacionBackgroundService(IServiceProvider serviceProvider, ILogger<DepreciacionBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var ahora = DateTime.Now;
                var proximaEjecucion = new DateTime(ahora.Year, ahora.Month, 1, 2, 0, 0).AddMonths(1);
                var delay = proximaEjecucion - ahora;

                _logger.LogInformation("[Depreciación Background] Próxima ejecución: {Fecha} ({Delay}h)",
                    proximaEjecucion, delay.TotalHours);

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (TaskCanceledException) { return; }

                if (stoppingToken.IsCancellationRequested) return;

                // Ejecutar depreciaciones del mes ANTERIOR (porque cuando arranca el día 1,
                // aún no se ha cerrado el mes anterior en muchos casos)
                var mesAnterior = ahora.AddMonths(-1);
                var anio = mesAnterior.Year;
                var mes = mesAnterior.Month;

                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var depreciacion = scope.ServiceProvider.GetRequiredService<IDepreciacionService>();
                    var generadas = await depreciacion.GenerarDepreciacionesDelMesAsync(anio, mes);
                    _logger.LogInformation("[Depreciación Background] {Anio}-{Mes}: {N} depreciaciones generadas.",
                        anio, mes, generadas.Count);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[Depreciación Background] Error generando depreciaciones de {Anio}-{Mes}.", anio, mes);
                }
            }
        }
    }
}