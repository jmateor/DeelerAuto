using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Contabilidad
{
    /// <summary>
    /// Cálculo de depreciación por activo fijo. Soporta línea recta, suma de
    /// dígitos de los años y unidades de producción. Al registrar una
    /// depreciación, genera el asiento contable correspondiente
    /// (D Gasto / C Depreciación Acumulada) usando
    /// <see cref="IAsientoExtendidoService"/>.
    /// </summary>
    public interface IDepreciacionService
    {
        Task<decimal> CalcularDepreciacionMensualAsync(int activoFijoId, int anio, int mes);
        Task<List<DepreciacionMensual>> GenerarDepreciacionesDelMesAsync(int anio, int mes);
        Task<DepreciacionMensual?> RegistrarDepreciacionAsync(int activoFijoId, int anio, int mes);
    }

    public class DepreciacionService : IDepreciacionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAsientoExtendidoService _asientos;
        private readonly IPeriodoContableService _periodo;
        private readonly ILogger<DepreciacionService> _logger;

        public DepreciacionService(
            ApplicationDbContext context,
            IAsientoExtendidoService asientos,
            IPeriodoContableService periodo,
            ILogger<DepreciacionService> logger)
        {
            _context = context;
            _asientos = asientos;
            _periodo = periodo;
            _logger = logger;
        }

        public async Task<decimal> CalcularDepreciacionMensualAsync(int activoFijoId, int anio, int mes)
        {
            var activo = await _context.ActivosFijos.FirstOrDefaultAsync(a => a.Id == activoFijoId);
            if (activo == null || !activo.Activo) return 0m;

            var baseDepreciable = activo.CostoAdquisicion - activo.ValorResidual;
            if (baseDepreciable <= 0) return 0m;

            return activo.Metodo switch
            {
                MetodoDepreciacion.LineaRecta => baseDepreciable / (activo.VidaUtilAnios * 12m),
                MetodoDepreciacion.SumaDigitosAnios => CalcularSumaDigitosMes(baseDepreciable, activo.VidaUtilAnios, anio, mes, activo.FechaAdquisicion),
                MetodoDepreciacion.UnidadesProduccion => baseDepreciable / (activo.VidaUtilAnios * 12m), // simplificado, requiere unidades reales
                _ => 0m
            };
        }

        public async Task<List<DepreciacionMensual>> GenerarDepreciacionesDelMesAsync(int anio, int mes)
        {
            var fechaInicio = new DateTime(anio, mes, 1);
            var fechaFin = fechaInicio.AddMonths(1).AddSeconds(-1);

            var activos = await _context.ActivosFijos
                .Where(a => a.Activo && a.FechaAdquisicion <= fechaFin)
                .ToListAsync();

            var generadas = new List<DepreciacionMensual>();

            foreach (var activo in activos)
            {
                // Solo depreciar si el activo ya estaba adquirido al inicio del mes
                if (activo.FechaAdquisicion.Year > anio ||
                    (activo.FechaAdquisicion.Year == anio && activo.FechaAdquisicion.Month > mes))
                    continue;

                // Verificar que no exista ya una depreciación para ese período
                var existe = await _context.DepreciacionesMensuales
                    .AnyAsync(d => d.ActivoFijoId == activo.Id && d.Anio == anio && d.Mes == mes);
                if (existe) continue;

                var monto = await CalcularDepreciacionMensualAsync(activo.Id, anio, mes);
                if (monto <= 0) continue;

                var dep = await RegistrarDepreciacionAsync(activo.Id, anio, mes);
                if (dep != null) generadas.Add(dep);
            }

            return generadas;
        }

        public async Task<DepreciacionMensual?> RegistrarDepreciacionAsync(int activoFijoId, int anio, int mes)
        {
            await _periodo.ValidarAsientoEnPeriodoAbiertoAsync(new DateTime(anio, mes, 1));

            var activo = await _context.ActivosFijos
                .Include(a => a.Depreciaciones)
                .FirstOrDefaultAsync(a => a.Id == activoFijoId);
            if (activo == null) return null;

            var monto = await CalcularDepreciacionMensualAsync(activo.Id, anio, mes);
            if (monto <= 0) return null;

            var acumuladaAnterior = activo.Depreciaciones
                .Where(d => d.Anio < anio || (d.Anio == anio && d.Mes < mes))
                .Sum(d => d.MontoDepreciado);

            var dep = new DepreciacionMensual
            {
                ActivoFijoId = activo.Id,
                Anio = anio,
                Mes = mes,
                MontoDepreciado = Math.Round(monto, 2),
                DepreciacionAcumulada = Math.Round(acumuladaAnterior + monto, 2),
                ValorEnLibros = Math.Round(activo.CostoAdquisicion - acumuladaAnterior - monto, 2),
                FechaCalculo = DateTime.Now
            };

            _context.DepreciacionesMensuales.Add(dep);

            // Generar asiento contable D Gasto / C Depreciación Acumulada
            try
            {
                var gasto = activo.CuentaGastoDepreciacionId
                    ?? await ObtenerCuentaDefaultAsync("5103.04");
                var acumulada = activo.CuentaDepreciacionAcumuladaId
                    ?? await ObtenerCuentaDefaultAsync("1305.01");

                if (gasto != null && acumulada != null)
                {
                    var asiento = new AsientoContable
                    {
                        NumeroAsiento = $"AST-{anio:0000}{mes:00}-{Guid.NewGuid().ToString()[..4]}",
                        Fecha = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes)),
                        Concepto = $"Depreciación {activo.Nombre} ({activo.Codigo ?? $"#{activo.Id}"}) — {activo.Metodo}",
                        Tipo = TipoAsientoContable.Depreciacion,
                        DocumentoId = activo.Id,
                        TipoDocumento = "ActivoFijo",
                        TotalDebito = dep.MontoDepreciado,
                        TotalCredito = dep.MontoDepreciado,
                        Lineas = new List<AsientoContableLinea>
                        {
                            new()
                            {
                                CuentaContableId = gasto.Value,
                                Descripcion = $"Gasto depreciación {activo.Nombre}",
                                Debito = dep.MontoDepreciado,
                                Credito = 0
                            },
                            new()
                            {
                                CuentaContableId = acumulada.Value,
                                Descripcion = $"Depreciación acumulada {activo.Nombre}",
                                Debito = 0,
                                Credito = dep.MontoDepreciado
                            }
                        }
                    };

                    _context.AsientosContables.Add(asiento);
                    await _context.SaveChangesAsync();
                    dep.AsientoContableId = asiento.Id;
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Depreciación registrada: activo #{Id} {Anio}-{Mes} → RD${Monto}", activo.Id, anio, mes, dep.MontoDepreciado);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo generar el asiento de depreciación para activo #{Id}", activo.Id);
            }

            return dep;
        }

        private async Task<int?> ObtenerCuentaDefaultAsync(string codigo)
        {
            var c = await _context.CuentasContables.FirstOrDefaultAsync(x => x.Codigo == codigo);
            return c?.Id;
        }

        private static decimal CalcularSumaDigitosMes(decimal baseDepreciable, int vidaUtil, int anio, int mes, DateTime fechaAdq)
        {
            // Años transcurridos desde la adquisición (mes exacto)
            var mesesDesdeAdq = ((anio - fechaAdq.Year) * 12) + (mes - fechaAdq.Month);
            if (mesesDesdeAdq < 0) return 0m;
            var anioActual = mesesDesdeAdq / 12;

            // Suma de dígitos = n(n+1)/2 donde n=vidaUtil
            var sumaDigitos = (vidaUtil * (vidaUtil + 1)) / 2m;

            // Fracción del año actual = (vida - anioActual) / sumaDigitos
            if (anioActual >= vidaUtil) return 0m;
            var fraccionAnio = (vidaUtil - anioActual) / (decimal)sumaDigitos;

            // Depreciación anual del año actual
            var depreciacionAnual = baseDepreciable * fraccionAnio;
            return depreciacionAnual / 12m;
        }
    }
}