using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace Facturapro.Services.DGII
{
    /// <summary>
    /// Política de reintentos con backoff exponencial para llamadas a la API DGII.
    ///
    /// Reintenta **solo** en errores transitorios (red, timeout, HTTP 5xx).
    /// NO reintenta en errores de negocio (4xx, rechazos DGII con mensaje
    /// aplicativo) — esos se propagan al orquestador inmediatamente.
    ///
    /// Backoff: 1s, 3s, 9s (por defecto). Hasta 3 intentos en total.
    /// Cada intento espera <paramref name="opName"/> para logging estructurado.
    /// </summary>
    public static class DgiiRetryPolicy
    {
        /// <summary>
        /// Ejecuta una operación DGII con reintentos automáticos.
        /// </summary>
        /// <typeparam name="T">Tipo de respuesta de la API.</typeparam>
        /// <param name="op">Operación a ejecutar.</param>
        /// <param name="logger">Logger estructurado.</param>
        /// <param name="opName">Nombre lógico para logging (e.g. "EnviarComprobante", "ConsultarEstado").</param>
        /// <param name="maxAttempts">Número máximo de intentos (default 3).</param>
        /// <param name="cancellationToken">Token de cancelación.</param>
        /// <returns>Resultado de la API o el último error encontrado.</returns>
        public static async Task<ApiResult<T>> ExecuteAsync<T>(
            Func<Task<ApiResult<T>>> op,
            ILogger logger,
            string opName,
            int maxAttempts = 3,
            CancellationToken cancellationToken = default)
        {
            // Backoff base: 1s, 3s, 9s. La progresión es 3^(intento-1) segundos.
            int[] backoffSeconds = { 1, 3, 9 };

            ApiResult<T>? lastResult = null;
            Exception? lastException = null;

            for (int intento = 1; intento <= maxAttempts; intento++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var resultado = await op();

                    // Si fue éxito, terminamos.
                    if (resultado.Success)
                        return resultado;

                    // Si fue un error NO transitorio (4xx, rechazo de negocio DGII),
                    // no reintentamos — propagamos al orquestador.
                    if (!EsErrorTransitorio(resultado))
                    {
                        if (intento > 1)
                            logger.LogInformation(
                                "{Op}: error de negocio (no transitorio) tras {Intentos} intento(s). Mensaje: {Mensaje}",
                                opName, intento, resultado.Message);
                        return resultado;
                    }

                    // Error transitorio (5xx, etc.) → guardamos y reintentamos.
                    lastResult = resultado;
                    logger.LogWarning(
                        "{Op}: error transitorio en intento {Intento}/{Max}: {Mensaje}",
                        opName, intento, maxAttempts, resultado.Message);
                }
                catch (HttpRequestException ex)
                {
                    // Red caída, DNS, timeout TCP, etc. → transitorio.
                    lastException = ex;
                    logger.LogWarning(ex,
                        "{Op}: HttpRequestException en intento {Intento}/{Max}",
                        opName, intento, maxAttempts);
                }
                catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
                {
                    // Timeout del HttpClient (no cancelación del usuario) → transitorio.
                    lastException = ex;
                    logger.LogWarning(ex,
                        "{Op}: timeout en intento {Intento}/{Max}",
                        opName, intento, maxAttempts);
                }
                catch (SocketException ex)
                {
                    lastException = ex;
                    logger.LogWarning(ex,
                        "{Op}: SocketException en intento {Intento}/{Max}",
                        opName, intento, maxAttempts);
                }

                // Si no es el último intento, esperamos con backoff.
                if (intento < maxAttempts)
                {
                    var delay = backoffSeconds[intento - 1];
                    logger.LogInformation(
                        "{Op}: esperando {Delay}s antes del siguiente intento...",
                        opName, delay);
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(delay), cancellationToken);
                    }
                    catch (TaskCanceledException)
                    {
                        // El usuario canceló; propagamos.
                        throw;
                    }
                }
            }

            // Agotamos los intentos. Devolvemos el último error conocido.
            if (lastException != null)
            {
                return ApiResult<T>.Failure(
                    $"Agotados {maxAttempts} intentos. Último error: {lastException.Message}");
            }

            // Por construcción siempre tendremos uno de los dos, pero por seguridad:
            return lastResult ?? ApiResult<T>.Failure(
                $"Agotados {maxAttempts} intentos sin respuesta de la DGII.");
        }

        /// <summary>
        /// Determina si un <see cref="ApiResult{T}"/> fallido representa un error
        /// transitorio (red, 5xx) que justifica reintentar, o un error de negocio
        /// (4xx, rechazo DGII con código aplicativo) que debe propagarse de inmediato.
        /// </summary>
        /// <remarks>
        /// Heurística: reintentamos si el mensaje comienza con "Error 5". Esto cubre
        /// los mensajes que <see cref="DGIIService"/> genera con el patrón
        /// <c>$"Error {response.StatusCode}: {content}"</c>. Los rechazos DGII
        /// tienen un formato distinto (e.g. "44: Mensaje aplicativo") y NO matchean.
        /// </remarks>
        internal static bool EsErrorTransitorio<T>(ApiResult<T> resultado)
        {
            if (resultado.Success) return false;
            if (string.IsNullOrEmpty(resultado.Message)) return false;

            // 5xx del servidor DGII → transitorio.
            if (resultado.Message.StartsWith("Error 5", StringComparison.OrdinalIgnoreCase))
                return true;

            // Mensajes sin código HTTP pero con keywords de red/timeout.
            var msg = resultado.Message.ToLowerInvariant();
            if (msg.Contains("timeout") ||
                msg.Contains("connection") ||
                msg.Contains("network") ||
                msg.Contains("servidor") ||
                msg.Contains("no se pudo conectar"))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Variante simplificada para operaciones que no devuelven ApiResult (e.g.
        /// cuando se quiere reintentar una operación RAW de HttpClient).
        /// Útil si el llamante quiere manejar la respuesta por su cuenta.
        /// </summary>
        public static async Task<HttpResponseMessage> SendWithRetryAsync(
            HttpClient client,
            HttpRequestMessage request,
            ILogger logger,
            string opName,
            int maxAttempts = 3,
            CancellationToken cancellationToken = default)
        {
            int[] backoffSeconds = { 1, 3, 9 };
            HttpResponseMessage? lastResponse = null;
            Exception? lastException = null;

            for (int intento = 1; intento <= maxAttempts; intento++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    // Re-clonar el request es caro; usamos el patrón de clonado de
                    // HttpRequestMessage para mantener el body en reintentos.
                    var cloned = await CloneRequestAsync(request);
                    var response = await client.SendAsync(cloned, cancellationToken);

                    if (response.IsSuccessStatusCode)
                        return response;

                    // 5xx → transitorio, leemos el body para logging.
                    if ((int)response.StatusCode >= 500)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        logger.LogWarning(
                            "{Op}: HTTP {Status} en intento {Intento}/{Max}. Body: {Body}",
                            opName, (int)response.StatusCode, intento, maxAttempts, content);
                        lastResponse?.Dispose();
                        lastResponse = response;
                    }
                    else
                    {
                        // 4xx (o 3xx) → no transitorio, devolver inmediatamente.
                        return response;
                    }
                }
                catch (HttpRequestException ex)
                {
                    lastException = ex;
                    logger.LogWarning(ex,
                        "{Op}: HttpRequestException en intento {Intento}/{Max}",
                        opName, intento, maxAttempts);
                }
                catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
                {
                    lastException = ex;
                    logger.LogWarning(ex,
                        "{Op}: timeout en intento {Intento}/{Max}",
                        opName, intento, maxAttempts);
                }

                if (intento < maxAttempts)
                {
                    var delay = backoffSeconds[intento - 1];
                    logger.LogInformation(
                        "{Op}: esperando {Delay}s antes del siguiente intento...",
                        opName, delay);
                    await Task.Delay(TimeSpan.FromSeconds(delay), cancellationToken);
                }
            }

            if (lastResponse != null)
                return lastResponse;

            throw new HttpRequestException(
                $"Agotados {maxAttempts} intentos para {opName}. Último error: {lastException?.Message}",
                lastException);
        }

        private static async Task<HttpRequestMessage> CloneRequestAsync(HttpRequestMessage request)
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri);
            if (request.Content != null)
            {
                var ms = new MemoryStream();
                await request.Content.CopyToAsync(ms);
                ms.Position = 0;
                clone.Content = new StreamContent(ms);
                foreach (var header in request.Content.Headers)
                    clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
            foreach (var header in request.Headers)
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            return clone;
        }
    }
}
