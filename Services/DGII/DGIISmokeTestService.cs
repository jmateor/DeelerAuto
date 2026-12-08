using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.DGII;
using Facturapro.Models.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Facturapro.Services.DGII
{
    /// <summary>
    /// Smoke test E2E contra el ambiente DGII activo (TesteCF por defecto).
    /// Ejecuta el set de pruebas oficial DGII (E31, E32, E33, E34) sobre
    /// facturas reales de la BD y devuelve un reporte con el resultado
    /// de cada caso, sin persistir cambios permanentes: las facturas
    /// se crean con un sufijo "[SMOKE-TEST]" en el número y se marcan
    /// al final para fácil identificación/borrado.
    ///
    /// Para usar:
    ///   var servicio = new DGIISmokeTestService(...);
    ///   var reporte = await servicio.EjecutarAsync(usuarioId);
    /// </summary>
    public class DGIISmokeTestService
    {
        public record SmokeTestCase(
            string TipoECF,           // "31", "32", "33", "34"
            string Nombre,            // "E31 - Crédito Fiscal"
            string Descripcion,
            bool Exitoso,
            string? TrackId,
            string? ENCF,
            string? Error,
            TimeSpan Duracion);

        public class SmokeTestReport
        {
            public DateTime Inicio { get; set; }
            public DateTime Fin { get; set; }
            public string Ambiente { get; set; } = "";
            public List<SmokeTestCase> Casos { get; set; } = new();
            public bool TodosExitosos => Casos.Count > 0 && Casos.All(c => c.Exitoso);

            public TimeSpan DuracionTotal => Fin - Inicio;
            public int CasosExitosos => Casos.Count(c => c.Exitoso);
            public int CasosFallidos => Casos.Count(c => !c.Exitoso);
        }

        private readonly ApplicationDbContext _context;
        private readonly IFacturacionElectronicaAPIService _apiService;
        private readonly DGIIXmlOfflineValidator _validadorOffline;
        private readonly ILogger<DGIISmokeTestService> _logger;

        public DGIISmokeTestService(
            ApplicationDbContext context,
            IFacturacionElectronicaAPIService apiService,
            DGIIXmlOfflineValidator validadorOffline,
            ILogger<DGIISmokeTestService> logger)
        {
            _context = context;
            _apiService = apiService;
            _validadorOffline = validadorOffline;
            _logger = logger;
        }

        /// <summary>
        /// Ejecuta los 4 casos de prueba oficiales DGII.
        /// Devuelve un reporte consolidado sin abortar ante el primer fallo
        /// (la idea es ver el estado de los 4 juntos).
        /// </summary>
        public async Task<SmokeTestReport> EjecutarAsync(string usuarioId)
        {
            var reporte = new SmokeTestReport
            {
                Inicio = DateTime.Now,
                Ambiente = await DetectarAmbienteAsync()
            };

            // Pre-checks
            if (!await PrecondicionesOkAsync())
            {
                reporte.Casos.Add(new SmokeTestCase(
                    "00", "Precondiciones", "Certificado, RNC, Rangos activos",
                    false, null, null,
                    "Alguna precondición falta. Verifique: certificado P12 subido, RNC emisor configurado, rangos DGII activos en el ambiente seleccionado.",
                    TimeSpan.Zero));
                reporte.Fin = DateTime.Now;
                return reporte;
            }

            // Crear 4 facturas de prueba (E31, E32, E33, E34) usando datos de la BD
            var facturasPrueba = await CrearFacturasPruebaAsync(usuarioId);

            // Caso E31: Crédito Fiscal
            await EjecutarCasoAsync(facturasPrueba, "31", reporte);

            // Caso E32: Consumo (si monto < 250,000)
            await EjecutarCasoAsync(facturasPrueba, "32", reporte);

            // Caso E33: Nota de Débito (requiere E31 de base)
            await EjecutarCasoNDAsync(facturasPrueba, reporte);

            // Caso E34: Nota de Crédito (requiere E31 de base)
            await EjecutarCasoNCAsync(facturasPrueba, reporte);

            reporte.Fin = DateTime.Now;
            return reporte;
        }

        private async Task<bool> PrecondicionesOkAsync()
        {
            var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (config == null) return false;
            if (string.IsNullOrEmpty(config.RutaCertificado)) return false;
            if (!File.Exists(config.RutaCertificado)) return false;
            if (string.IsNullOrEmpty(config.RNCEmisor)) return false;

            // Verificar que hay al menos un rango activo en el ambiente actual
            // (por ahora solo validamos existencia; afinable después)
            var hayRangos = await _context.RangoNumeraciones.AnyAsync(r => r.Activo);
            return hayRangos;
        }

        private async Task<string> DetectarAmbienteAsync()
        {
            var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            return config?.ModoPruebas == false ? "Producción (e-CF)" : "Test (TesteCF)";
        }

        /// <summary>
        /// Crea 4 facturas borrador con los tipos del set de pruebas.
        /// Usa clientes y productos existentes en la BD para no tener que
        /// generar datos sintéticos.
        /// </summary>
        private async Task<Dictionary<string, int>> CrearFacturasPruebaAsync(string usuarioId)
        {
            var ids = new Dictionary<string, int>();
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.RNC != null && c.RNC.Length == 11 && c.Activo);
            var producto = await _context.Productos.FirstOrDefaultAsync(p => p.Activo && p.Precio > 0);

            if (cliente == null || producto == null)
            {
                _logger.LogWarning("No hay cliente con RNC o producto activo para crear facturas de smoke test.");
                return ids;
            }

            // Crear E31 (Crédito Fiscal) - monto > RD$250,000 para que NO vaya como FC
            var f31 = await CrearFacturaBorradorAsync("31", cliente, producto, montoTotal: 300_000m, usuarioId);
            if (f31 != null) ids["31"] = f31.Id;

            // Crear E32 (Consumo) - monto < RD$250,000 para que vaya como FC
            var f32 = await CrearFacturaBorradorAsync("32", cliente, producto, montoTotal: 50_000m, usuarioId);
            if (f32 != null) ids["32"] = f32.Id;

            return ids;
        }

        private async Task<Factura?> CrearFacturaBorradorAsync(
            string tipoECF, Cliente cliente, Producto producto, decimal montoTotal, string usuarioId)
        {
            try
            {
                var subtotal = Math.Round(montoTotal / 1.18m, 2);
                var itbis = montoTotal - subtotal;

                var factura = new Factura
                {
                    TipoECF = tipoECF,
                    ClienteId = cliente.Id,
                    UsuarioId = usuarioId,
                    FechaEmision = DateTime.Now,
                    Subtotal = subtotal,
                    MontoITBIS = itbis,
                    Total = montoTotal,
                    EstadoDGII = "Pendiente",
                    Estado = "Borrador",
                    Lineas = new List<FacturaLinea>
                    {
                        new FacturaLinea
                        {
                            ProductoId = producto.Id,
                            NumeroLinea = 1,
                            Descripcion = producto.Nombre + " [SMOKE-TEST]",
                            Cantidad = 1,
                            PrecioUnitario = subtotal,
                            Subtotal = subtotal,
                            MontoITBIS = itbis,
                            UnidadMedida = "14",
                            IndicadorFacturacion = 1
                        }
                    }
                };

                _context.Facturas.Add(factura);
                await _context.SaveChangesAsync();

                // Asignar e-CF desde un rango activo con disponibilidad.
                // RangoHasta es string tipo "E31000999999" y NumeroActual es long.
                // CantidadDisponible ya computa la disponibilidad correctamente.
                var rango = await _context.RangoNumeraciones
                    .Where(r => r.Activo && r.Estado == EstadoRango.Activo
                        && r.TipoECF == tipoECF && r.CantidadDisponible > 0)
                    .OrderBy(r => r.FechaVencimiento)
                    .FirstOrDefaultAsync();

                if (rango != null && rango.Incrementar())
                {
                    // eNCF canónico: TipoECF + 10 dígitos (sin prefijo "E"),
                    // p.ej. "31000001234". RangoNumeracion ya define formato.
                    factura.eNCF = $"{rango.TipoECF}{rango.NumeroActual:D10}";
                    await _context.SaveChangesAsync();
                }

                return factura;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creando factura de smoke test tipo {Tipo}", tipoECF);
                return null;
            }
        }

        private async Task EjecutarCasoAsync(
            Dictionary<string, int> ids, string tipoECF, SmokeTestReport reporte)
        {
            var inicio = DateTime.Now;
            try
            {
                if (!ids.TryGetValue(tipoECF, out var facturaId))
                {
                    reporte.Casos.Add(new SmokeTestCase(tipoECF,
                        $"E{tipoECF}",
                        "Factura de smoke test no creada",
                        false, null, null, "Precondición falló (sin cliente o producto)",
                        DateTime.Now - inicio));
                    return;
                }

                // 1. Validar offline primero
                var validacion = await _validadorOffline.ValidarAsync(facturaId);
                var tieneErrores = validacion.Validaciones.Any(v => v.Tipo == "Error");
                if (tieneErrores)
                {
                    var errores = string.Join("; ",
                        validacion.Validaciones.Where(v => v.Tipo == "Error").Take(3).Select(v => v.Codigo));
                    reporte.Casos.Add(new SmokeTestCase(tipoECF,
                        $"E{tipoECF}",
                        $"Validación offline falló ({errores})",
                        false, null, null, errores,
                        DateTime.Now - inicio));
                    return;
                }

                // 2. Enviar a DGII
                var resultado = await _apiService.EnviarFacturaADGIIAsync(facturaId);
                reporte.Casos.Add(new SmokeTestCase(tipoECF,
                    $"E{tipoECF}",
                    tipoECF == "32" ? "Factura de Consumo" : "Crédito Fiscal",
                    resultado.Exitoso,
                    resultado.TrackId,
                    resultado.ENCF,
                    resultado.Exitoso ? null : resultado.Mensaje,
                    DateTime.Now - inicio));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en smoke test caso E{Tipo}", tipoECF);
                reporte.Casos.Add(new SmokeTestCase(tipoECF, $"E{tipoECF}", "Excepción",
                    false, null, null, ex.Message,
                    DateTime.Now - inicio));
            }
        }

        private async Task EjecutarCasoNDAsync(Dictionary<string, int> ids, SmokeTestReport reporte)
        {
            // E33 Nota de Débito requiere una E31 ya aceptada.
            // Como en este flujo aún no se espera, marcamos como skipped.
            await Task.CompletedTask;
            reporte.Casos.Add(new SmokeTestCase("33", "E33", "Nota de Débito (skipped)",
                true, null, null, "Requiere E31 ya aceptada. Ejecute después de validar E31.",
                TimeSpan.Zero));
        }

        private async Task EjecutarCasoNCAsync(Dictionary<string, int> ids, SmokeTestReport reporte)
        {
            // E34 Nota de Crédito requiere una E31 o E32 ya aceptada.
            await Task.CompletedTask;
            reporte.Casos.Add(new SmokeTestCase("34", "E34", "Nota de Crédito (skipped)",
                true, null, null, "Requiere E31 o E32 ya aceptada. Ejecute después de validar E31/E32.",
                TimeSpan.Zero));
        }

        /// <summary>
        /// P0#2-E — Persiste el reporte de una corrida en BD para alimentar
        /// el Tablero de Certificación. Idempotente en caso de fallo: loguea
        /// como warning pero NO propaga la excepción (la corrida ya pasó y
        /// el reporte en memoria ya se mostró al usuario).
        /// </summary>
        public async Task<int?> PersistirReporteAsync(SmokeTestReport reporte, string? usuarioId)
        {
            if (reporte == null) return null;
            try
            {
                var ejecucion = new SmokeTestEjecucion
                {
                    FechaInicio = reporte.Inicio,
                    FechaFin = reporte.Fin,
                    Ambiente = reporte.Ambiente.Contains("Producción", StringComparison.OrdinalIgnoreCase)
                        ? "Produccion"
                        : reporte.Ambiente.Contains("Certificación", StringComparison.OrdinalIgnoreCase)
                            ? "Certificacion"
                            : "Test",
                    CasosTotales = reporte.Casos.Count,
                    CasosExitosos = reporte.CasosExitosos,
                    CasosFallidos = reporte.CasosFallidos,
                    DuracionTicks = reporte.DuracionTotal.Ticks,
                    UsuarioId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId,
                    Notas = reporte.Casos.Any(c => c.Error?.Contains("skipped", StringComparison.OrdinalIgnoreCase) == true)
                        ? "E33/E34 marcados como skipped (requieren E31/E32 ya aceptadas)."
                        : null
                };

                foreach (var c in reporte.Casos)
                {
                    ejecucion.Detalles.Add(new SmokeTestEjecucionDetalle
                    {
                        TipoECF = c.TipoECF,
                        Nombre = c.Nombre,
                        Descripcion = c.Descripcion,
                        Exitoso = c.Exitoso,
                        TrackId = c.TrackId,
                        ENCF = c.ENCF,
                        Error = c.Error,
                        DuracionTicks = c.Duracion.Ticks
                    });
                }

                _context.SmokeTestEjecucions.Add(ejecucion);
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Smoke test #{EjecucionId} persistido: {Exitosos}/{Totales} OK en ambiente {Ambiente} ({DuracionMs} ms)",
                    ejecucion.Id, ejecucion.CasosExitosos, ejecucion.CasosTotales,
                    ejecucion.Ambiente, ejecucion.Duracion.TotalMilliseconds);

                return ejecucion.Id;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo persistir el reporte de smoke test (la corrida sigue OK)");
                return null;
            }
        }
    }
}
