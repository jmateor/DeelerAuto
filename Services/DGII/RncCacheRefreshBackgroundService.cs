using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.DGII
{
    /// <summary>
    /// Job en background que refresca el cache de RNC/Cédula de la DGII.
    ///
    /// Corre todos los días a las 02:00 hora RD (06:00 UTC durante horario
    /// estándar; durante horario de verano RD no usa DST así que 06:00 UTC
    /// todo el año). Refresca los 200 registros con <c>FechaExpiracionCache</c>
    /// más próxima (mayor probabilidad de que un operador los consulte en las
    /// próximas horas).
    ///
    /// Si la DGII está caída, los reintentos los maneja el cliente HTTP del
    /// <see cref="RncCacheService"/>; este job continúa con el siguiente
    /// registro sin abortar el lote.
    /// </summary>
    public class RncCacheRefreshBackgroundService : BackgroundService
    {
        /// <summary>
        /// Cuántos registros refrescar por noche. Limita la carga sobre la
        /// DGII y el ancho de banda del dealer.
        /// </summary>
        private const int LimitePorNoche = 200;

        /// <summary>
        /// Umbral de "próximo a expirar" en horas (default: 168 = 7 días).
        /// </summary>
        private const int UmbralProximasExpiracionesHoras = 168;

        /// <summary>
        /// Delay mínimo entre cada RNC refrescado para no saturar la DGII.
        /// </summary>
        private static readonly TimeSpan DelayEntreConsultas = TimeSpan.FromMilliseconds(500);

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<RncCacheRefreshBackgroundService> _logger;

        public RncCacheRefreshBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<RncCacheRefreshBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Primer arranque: esperar 60s para que la app termine de inicializar.
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
            catch (TaskCanceledException) { return; }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var ahora = DateTime.UtcNow;
                    var proximaCorrida = ProximaCorrida2AM(ahora);

                    _logger.LogInformation(
                        "RncCacheRefresh: próxima corrida programada a las {Hora:dd-MM-yyyy HH:mm} UTC",
                        proximaCorrida);

                    var delay = proximaCorrida - ahora;
                    if (delay > TimeSpan.Zero)
                    {
                        await Task.Delay(delay, stoppingToken);
                    }

                    if (stoppingToken.IsCancellationRequested) break;

                    await RefrescarLoteAsync(stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "RncCacheRefresh: error en el ciclo principal");
                    // Esperar 5 minutos antes de reintentar para no spamear logs.
                    try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); }
                    catch (TaskCanceledException) { break; }
                }
            }
        }

        /// <summary>
        /// Calcula la próxima corrida a las 02:00 hora de República Dominicana
        /// (UTC-4 todo el año, ya que RD no usa DST).
        /// </summary>
        private static DateTime ProximaCorrida2AM(DateTime utcAhora)
        {
            // 02:00 hora RD = 06:00 UTC.
            var horaObjetivoUtc = new TimeSpan(6, 0, 0);

            var hoy = utcAhora.Date.Add(horaObjetivoUtc);
            if (hoy <= utcAhora)
            {
                hoy = hoy.AddDays(1);
            }
            return hoy;
        }

        private async Task RefrescarLoteAsync(CancellationToken ct)
        {
            _logger.LogInformation("RncCacheRefresh: iniciando refresco nocturno...");

            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var cacheService = scope.ServiceProvider.GetRequiredService<IRncCacheService>();

            var umbral = DateTime.UtcNow.AddHours(UmbralProximasExpiracionesHoras);

            // Selecciona los registros próximos a expirar, ordenando por los más
            // consultados primero (más probabilidad de uso inminente).
            var candidatos = await context.RegistrosContribuyentes
                .Where(r => r.FechaExpiracionCache != null && r.FechaExpiracionCache <= umbral)
                .OrderByDescending(r => r.ContadorConsultas)
                .ThenBy(r => r.FechaExpiracionCache)
                .Take(LimitePorNoche)
                .Select(r => r.RNC)
                .ToListAsync(ct);

            _logger.LogInformation(
                "RncCacheRefresh: {Cantidad} RNC próximos a expirar (umbral {Horas}h)",
                candidatos.Count, UmbralProximasExpiracionesHoras);

            int refrescados = 0, fallidos = 0;

            foreach (var rnc in candidatos)
            {
                if (ct.IsCancellationRequested) break;

                try
                {
                    // forzarRefresco=true ignora el cache y va a la DGII.
                    var resultado = await cacheService.ConsultarAsync(rnc, forzarRefresco: true);
                    if (resultado.EsValido && !string.IsNullOrEmpty(resultado.Nombre))
                    {
                        refrescados++;
                    }
                    else
                    {
                        fallidos++;
                        _logger.LogWarning(
                            "RncCacheRefresh: RNC {RNC} no se pudo refrescar ({Mensaje})",
                            rnc, resultado.Mensaje);
                    }

                    await Task.Delay(DelayEntreConsultas, ct);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    fallidos++;
                    _logger.LogWarning(ex, "RncCacheRefresh: error refrescando RNC {RNC}", rnc);
                }
            }

            _logger.LogInformation(
                "RncCacheRefresh: lote completado — {Refrescados} refrescados, {Fallidos} fallidos de {Total} candidatos",
                refrescados, fallidos, candidatos.Count);
        }
    }
}