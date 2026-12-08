using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Services.DGII;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Contabilidad
{
    /// <summary>
    /// Administración del estado mensual (Abierto/Cerrado) de los períodos
    /// contables. <c>ValidarAsientoEnPeriodoAbiertoAsync</c> se invoca desde
    /// <c>ContabilidadService.CrearAsientoAsync</c> para rechazar cualquier
    /// intento de crear un asiento en un mes cerrado.
    /// </summary>
    public interface IPeriodoContableService
    {
        Task<List<PeriodoContable>> ListarAsync(int? anio = null);
        Task<PeriodoContable?> ObtenerAsync(int anio, int mes);
        Task<ResultadoOperacion> CerrarAsync(int anio, int mes, string usuarioId, string? motivo = null);
        Task<ResultadoOperacion> ReabrirAsync(int anio, int mes, string usuarioId, string motivo);
        Task ValidarAsientoEnPeriodoAbiertoAsync(DateTime fecha);
        Task<int> AsegurarPeriodosExistentesAsync(DateTime? desde = null);
    }

    public class PeriodoContableService : IPeriodoContableService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PeriodoContableService> _logger;

        public PeriodoContableService(ApplicationDbContext context, ILogger<PeriodoContableService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<PeriodoContable>> ListarAsync(int? anio = null)
        {
            var q = _context.PeriodosContables.AsQueryable();
            if (anio.HasValue) q = q.Where(p => p.Anio == anio.Value);
            return await q.OrderByDescending(p => p.Anio).ThenByDescending(p => p.Mes).ToListAsync();
        }

        public async Task<PeriodoContable?> ObtenerAsync(int anio, int mes)
        {
            return await _context.PeriodosContables
                .FirstOrDefaultAsync(p => p.Anio == anio && p.Mes == mes);
        }

        public async Task<ResultadoOperacion> CerrarAsync(int anio, int mes, string usuarioId, string? motivo = null)
        {
            var periodo = await ObtenerAsync(anio, mes);
            if (periodo == null)
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = $"No existe el período {anio:0000}-{mes:00}. Use 'AsegurarPeriodos' primero."
                };
            }

            if (periodo.Estado == EstadoPeriodoContable.Cerrado)
            {
                return new ResultadoOperacion { Exito = false, Mensaje = "El período ya está cerrado." };
            }

            // Pre-chequeo: el mes siguiente debe estar creado (sirve como candado).
            var mesSiguiente = mes == 12 ? 1 : mes + 1;
            var anioSiguiente = mes == 12 ? anio + 1 : anio;
            var sig = await ObtenerAsync(anioSiguiente, mesSiguiente);
            if (sig == null)
            {
                sig = new PeriodoContable { Anio = anioSiguiente, Mes = mesSiguiente };
                _context.PeriodosContables.Add(sig);
            }

            periodo.Estado = EstadoPeriodoContable.Cerrado;
            periodo.FechaCierre = DateTime.Now;
            periodo.UsuarioCierreId = usuarioId;
            periodo.MotivoCierre = motivo;
            _context.PeriodosContables.Update(periodo);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Período contable {Anio}-{Mes} cerrado por {Usuario}", anio, mes, usuarioId);
            return new ResultadoOperacion { Exito = true, Mensaje = $"Período {periodo.Periodo} cerrado." };
        }

        public async Task<ResultadoOperacion> ReabrirAsync(int anio, int mes, string usuarioId, string motivo)
        {
            var periodo = await ObtenerAsync(anio, mes);
            if (periodo == null)
                return new ResultadoOperacion { Exito = false, Mensaje = "No existe el período." };
            if (periodo.Estado != EstadoPeriodoContable.Cerrado)
                return new ResultadoOperacion { Exito = false, Mensaje = "Solo se puede reabrir un período cerrado." };
            if (string.IsNullOrWhiteSpace(motivo))
                return new ResultadoOperacion { Exito = false, Mensaje = "Debe justificar el motivo de reapertura." };

            periodo.Estado = EstadoPeriodoContable.Reabierto;
            periodo.MotivoCierre = $"REABIERTO por {usuarioId}: {motivo}";
            _context.PeriodosContables.Update(periodo);
            await _context.SaveChangesAsync();

            _logger.LogWarning("Período contable {Anio}-{Mes} REABIERTO por {Usuario}: {Motivo}",
                anio, mes, usuarioId, motivo);
            return new ResultadoOperacion { Exito = true, Mensaje = "Período reabierto." };
        }

        public async Task ValidarAsientoEnPeriodoAbiertoAsync(DateTime fecha)
        {
            var periodo = await ObtenerAsync(fecha.Year, fecha.Month);
            if (periodo == null)
            {
                // Auto-crear el período si no existe (backwards compat).
                periodo = new PeriodoContable { Anio = fecha.Year, Mes = fecha.Month };
                _context.PeriodosContables.Add(periodo);
                await _context.SaveChangesAsync();
                return;
            }

            if (periodo.Estado == EstadoPeriodoContable.Cerrado)
            {
                throw new InvalidOperationException(
                    $"El período contable {periodo.Periodo} está cerrado. No se pueden crear/modificar asientos en esta fecha.");
            }
        }

        /// <summary>
        /// Asegura que exista un registro por cada mes entre la fecha de inicio
        /// y el mes actual. Llamado desde el seed inicial para que el
        /// contable pueda ver todos los períodos desde el arranque.
        /// </summary>
        public async Task<int> AsegurarPeriodosExistentesAsync(DateTime? desde = null)
        {
            var start = desde ?? new DateTime(2024, 1, 1);
            var end = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

            var cursor = start;
            int creados = 0;
            while (cursor <= end)
            {
                var existe = await ObtenerAsync(cursor.Year, cursor.Month);
                if (existe == null)
                {
                    _context.PeriodosContables.Add(new PeriodoContable
                    {
                        Anio = cursor.Year,
                        Mes = cursor.Month,
                        Estado = EstadoPeriodoContable.Abierto,
                        FechaApertura = DateTime.Now
                    });
                    creados++;
                }
                cursor = cursor.AddMonths(1);
            }

            if (creados > 0) await _context.SaveChangesAsync();
            return creados;
        }
    }
}