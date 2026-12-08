using System.Text.RegularExpressions;
using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.DGII
{
    /// <summary>
    /// Servicio de cache para validaciones de RNC/Cédula contra la DGII.
    ///
    /// Antes de llamar a la DGII, consulta la tabla <c>RegistroContribuyente</c>.
    /// Si el registro existe y no ha expirado (TTL por defecto: 30 días),
    /// retorna inmediatamente. Si no existe o expiró, consulta a la DGII,
    /// persiste el resultado y lo retorna.
    ///
    /// El job <see cref="RncCacheRefreshBackgroundService"/> refresca los
    /// registros próximos a expirar en horario nocturno (02:00 hora RD).
    /// </summary>
    public interface IRncCacheService
    {
        /// <summary>
        /// Busca el RNC en cache; si no existe o expiró, consulta a la DGII y
        /// persiste. Retorna siempre el resultado más fresco disponible.
        /// </summary>
        /// <param name="documento">RNC (9 dígitos) o Cédula (11 dígitos).</param>
        /// <param name="forzarRefresco">Si true, ignora el cache y consulta la DGII.</param>
        Task<RncValidationResult> ConsultarAsync(string documento, bool forzarRefresco = false);

        /// <summary>
        /// Cantidad de registros próximos a expirar (cache con menos de 7 días
        /// de vigencia). Útil para mostrar alerta en el dashboard.
        /// </summary>
        Task<int> ContarProximosAExpirarAsync(int diasUmbral = 7);

        /// <summary>
        /// TTL por defecto del cache, en días.
        /// </summary>
        int TtlDias { get; }
    }

    public class RncCacheService : IRncCacheService
    {
        /// <summary>
        /// TTL del cache: 30 días. Constante pública para que el job nocturno
        /// y la lógica de "próximo a expirar" usen el mismo valor.
        /// </summary>
        public const int TtlDiasDefault = 30;

        private readonly ApplicationDbContext _context;
        private readonly IRncValidationService _rncValidationService;
        private readonly ILogger<RncCacheService> _logger;

        public int TtlDias => TtlDiasDefault;

        public RncCacheService(
            ApplicationDbContext context,
            IRncValidationService rncValidationService,
            ILogger<RncCacheService> logger)
        {
            _context = context;
            _rncValidationService = rncValidationService;
            _logger = logger;
        }

        public async Task<RncValidationResult> ConsultarAsync(string documento, bool forzarRefresco = false)
        {
            // 1. Sanitizar el documento (solo dígitos).
            documento = Regex.Replace(documento ?? string.Empty, @"[^\d]", "");
            if (string.IsNullOrEmpty(documento))
            {
                return new RncValidationResult { Mensaje = "Documento vacío" };
            }

            // 2. Si NO se fuerza el refresco, intentar servir desde cache.
            if (!forzarRefresco)
            {
                var cached = await ObtenerDeCacheAsync(documento);
                if (cached != null)
                {
                    _logger.LogInformation("RNC {Doc} servido desde cache (expira {Expira:dd-MM-yyyy})",
                        documento, cached.FechaExpiracionCache);
                    return MapearAResultado(cached, desdeCache: true);
                }
            }

            // 3. Cache miss o refresco forzado → consultar DGII.
            var dgii = await _rncValidationService.ConsultarDGIIAsync(documento);

            // 4. Persistir / actualizar el cache con el resultado de DGII.
            await GuardarEnCacheAsync(documento, dgii);

            return dgii;
        }

        public async Task<int> ContarProximosAExpirarAsync(int diasUmbral = 7)
        {
            var umbral = DateTime.UtcNow.AddDays(diasUmbral);
            return await _context.RegistrosContribuyentes
                .Where(r => r.FechaExpiracionCache != null && r.FechaExpiracionCache <= umbral)
                .CountAsync();
        }

        #region Métodos Privados

        private async Task<RegistroContribuyente?> ObtenerDeCacheAsync(string documento)
        {
            var ahora = DateTime.UtcNow;
            return await _context.RegistrosContribuyentes
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RNC == documento &&
                    r.FechaExpiracionCache != null &&
                    r.FechaExpiracionCache > ahora);
        }

        private async Task GuardarEnCacheAsync(string documento, RncValidationResult dgii)
        {
            if (string.IsNullOrEmpty(documento)) return;

            // Solo persistimos si la validación fue exitosa (la DGII devolvió
            // datos). Si fue un fallo de red, no queremos cachear "no encontrado"
            // por 30 días.
            if (!dgii.EsValido || string.IsNullOrEmpty(dgii.Nombre))
            {
                _logger.LogDebug("RNC {Doc} no se persiste en cache: resultado no válido", documento);
                return;
            }

            var ahora = DateTime.UtcNow;
            var expiracion = ahora.AddDays(TtlDiasDefault);

            var registro = await _context.RegistrosContribuyentes
                .FirstOrDefaultAsync(r => r.RNC == documento);

            if (registro == null)
            {
                registro = new RegistroContribuyente
                {
                    RNC = documento,
                    ContadorConsultas = 0
                };
                _context.RegistrosContribuyentes.Add(registro);
            }

            registro.RazonSocial = dgii.Nombre;
            registro.ActividadEconomica = dgii.Actividad;
            registro.Estado = dgii.Estado;
            registro.RegimenPago = dgii.Regimen;
            registro.FechaConsulta = ahora;
            registro.FechaExpiracionCache = expiracion;
            registro.ContadorConsultas += 1;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation(
                    "RNC {Doc} cacheado (expira {Expira:dd-MM-yyyy}, consultas={Contador})",
                    documento, expiracion, registro.ContadorConsultas);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "No se pudo persistir el cache de RNC {Doc} (no es crítico)", documento);
            }
        }

        /// <summary>
        /// Convierte un <see cref="RegistroContribuyente"/> de cache a un
        /// <see cref="RncValidationResult"/> que la UI puede consumir directamente.
        /// </summary>
        private static RncValidationResult MapearAResultado(RegistroContribuyente r, bool desdeCache)
        {
            return new RncValidationResult
            {
                EsValido = !string.IsNullOrEmpty(r.RazonSocial),
                Documento = r.RNC,
                Tipo = r.RNC.Length == 9 ? "RNC" : (r.RNC.Length == 11 ? "CEDULA" : ""),
                Nombre = r.RazonSocial ?? string.Empty,
                Actividad = r.ActividadEconomica ?? string.Empty,
                Estado = r.Estado ?? string.Empty,
                Regimen = r.RegimenPago ?? string.Empty,
                Mensaje = desdeCache
                    ? $"Cache local (expira {r.FechaExpiracionCache:dd-MM-yyyy HH:mm})"
                    : "Encontrado"
            };
        }

        #endregion
    }
}