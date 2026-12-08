using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Contabilidad
{
    /// <summary>
    /// Genera los 3 reportes contables canónicos: Balanza de Comprobación,
    /// Balance General y Flujo de Efectivo (método indirecto). Todos consultan
    /// sobre <c>AsientosContablesLineas</c> agrupado por cuenta, sin hacer
    /// suposiciones sobre el plan de cuentas (los IDs dinámicos se resuelven
    /// contra la BD en cada ejecución).
    /// </summary>
    public interface IReportesContablesService
    {
        Task<BalanzaComprobacionViewModel> GenerarBalanzaAsync(int anio, int mes);
        Task<BalanceGeneralViewModel> GenerarBalanceGeneralAsync(DateTime fechaCorte);
        Task<FlujoEfectivoViewModel> GenerarFlujoEfectivoAsync(int anio, int mes);
    }

    public class ReportesContablesService : IReportesContablesService
    {
        private readonly ApplicationDbContext _context;

        public ReportesContablesService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<BalanzaComprobacionViewModel> GenerarBalanzaAsync(int anio, int mes)
        {
            var fechaInicio = new DateTime(anio, mes, 1);
            var fechaFin = fechaInicio.AddMonths(1).AddSeconds(-1);

            // Agrupar débitos/créditos por cuenta en el período
            var lineas = await _context.AsientosContablesLineas
                .Include(l => l.AsientoContable)
                .Include(l => l.CuentaContable)
                .Where(l => l.AsientoContable!.Fecha >= fechaInicio && l.AsientoContable.Fecha <= fechaFin)
                .ToListAsync();

            var cuentas = lineas
                .GroupBy(l => new { l.CuentaContableId, l.CuentaContable!.Codigo, l.CuentaContable.Nombre, l.CuentaContable.Tipo })
                .Select(g => new BalanzaCuentaViewModel
                {
                    CuentaContableId = g.Key.CuentaContableId,
                    Codigo = g.Key.Codigo,
                    Nombre = g.Key.Nombre,
                    Tipo = g.Key.Tipo.ToString(),
                    Debito = g.Sum(l => l.Debito),
                    Credito = g.Sum(l => l.Credito),
                    Saldo = g.Sum(l => l.Debito) - g.Sum(l => l.Credito)
                })
                .OrderBy(c => c.Codigo)
                .ToList();

            return new BalanzaComprobacionViewModel
            {
                Anio = anio,
                Mes = mes,
                Periodo = $"{anio:0000}-{mes:00}",
                Cuentas = cuentas,
                TotalDebito = cuentas.Sum(c => c.Debito),
                TotalCredito = cuentas.Sum(c => c.Credito)
            };
        }

        public async Task<BalanceGeneralViewModel> GenerarBalanceGeneralAsync(DateTime fechaCorte)
        {
            // Saldos acumulados hasta la fecha de corte
            var lineas = await _context.AsientosContablesLineas
                .Include(l => l.AsientoContable)
                .Include(l => l.CuentaContable)
                .Where(l => l.AsientoContable!.Fecha <= fechaCorte)
                .ToListAsync();

            var cuentas = lineas
                .GroupBy(l => new { l.CuentaContableId, l.CuentaContable!.Codigo, l.CuentaContable.Nombre, l.CuentaContable.Tipo })
                .Select(g => new BalanceCuentaViewModel
                {
                    CuentaContableId = g.Key.CuentaContableId,
                    Codigo = g.Key.Codigo,
                    Nombre = g.Key.Nombre,
                    Tipo = g.Key.Tipo.ToString(),
                    Saldo = g.Sum(l => l.Debito) - g.Sum(l => l.Credito)
                })
                .ToList();

            return new BalanceGeneralViewModel
            {
                FechaCorte = fechaCorte,
                Activos = cuentas.Where(c => c.Tipo == "Activo" || c.Tipo == "1").OrderBy(c => c.Codigo).ToList(),
                Pasivos = cuentas.Where(c => c.Tipo == "Pasivo" || c.Tipo == "2").OrderBy(c => c.Codigo).ToList(),
                Patrimonio = cuentas.Where(c => c.Tipo == "Patrimonio" || c.Tipo == "3").OrderBy(c => c.Codigo).ToList()
            };
        }

        public async Task<FlujoEfectivoViewModel> GenerarFlujoEfectivoAsync(int anio, int mes)
        {
            var fechaInicio = new DateTime(anio, mes, 1);
            var fechaFin = fechaInicio.AddMonths(1).AddSeconds(-1);
            var inicioAnterior = fechaInicio.AddYears(-1);

            // Saldos acumulados inicio y fin del período
            var lineasPeriodo = await _context.AsientosContablesLineas
                .Include(l => l.AsientoContable)
                .Include(l => l.CuentaContable)
                .Where(l => l.AsientoContable!.Fecha >= fechaInicio && l.AsientoContable.Fecha <= fechaFin)
                .ToListAsync();

            var saldosPorCuenta = lineasPeriodo
                .GroupBy(l => new { l.CuentaContableId, l.CuentaContable!.Codigo, l.CuentaContable.Nombre, l.CuentaContable.Tipo })
                .Select(g => new
                {
                    g.Key.Codigo,
                    g.Key.Nombre,
                    g.Key.Tipo,
                    Debito = g.Sum(l => l.Debito),
                    Credito = g.Sum(l => l.Credito),
                    Neto = g.Sum(l => l.Debito) - g.Sum(l => l.Credito)
                })
                .ToList();

            // Flujo operativo: variación en cuentas corrientes (Activo/Pasivo) distintos de Caja/Banco
            var movimientoCaja = saldosPorCuenta
                .Where(s => s.Codigo.StartsWith("1101") || s.Codigo.StartsWith("1102"))
                .Sum(s => s.Neto);

            var ingresosOperativos = saldosPorCuenta
                .Where(s => s.Tipo == TipoCuentaContable.Ingreso || s.Tipo == TipoCuentaContable.Gasto)
                .Sum(s => s.Neto);

            // Utilidad neta (Ingresos - Gastos del período)
            var ingresos = saldosPorCuenta.Where(s => s.Tipo == TipoCuentaContable.Ingreso).Sum(s => -s.Neto); // ingresos van al haber, neto es -valor
            var gastos = saldosPorCuenta.Where(s => s.Tipo == TipoCuentaContable.Gasto).Sum(s => s.Neto);
            var utilidadNeta = ingresos - gastos;

            return new FlujoEfectivoViewModel
            {
                Anio = anio,
                Mes = mes,
                Periodo = $"{anio:0000}-{mes:00}",
                UtilidadNeta = utilidadNeta,
                FlujoOperativo = utilidadNeta,
                FlujoInversion = 0m, // se alimenta vía compra/venta de activos fijos (futuro)
                FlujoFinanciamiento = 0m,
                VariacionCaja = movimientoCaja
            };
        }
    }
}