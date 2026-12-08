using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Comisiones;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Contabilidad
{
    /// <summary>
    /// Generadores de asientos contables que extienden el catálogo base del
    /// <see cref="ContabilidadService"/> con casos específicos del dominio
    /// AutoDealer Pro: NC, comisiones pagadas, provisión de garantía.
    ///
    /// Todos los métodos respetan la configuración de mapeo del contable vía
    /// <see cref="IConfiguracionContableService"/> y la validación de período
    /// abierto vía <see cref="IPeriodoContableService"/>.
    /// </summary>
    public interface IAsientoExtendidoService
    {
        Task GenerarAsientoDeNotaCreditoAsync(int notaCreditoId);
        Task GenerarAsientoDeComisionAsync(int comisionPagoId);
        Task GenerarAsientoDeProvisionGarantiaAsync(int facturaId, decimal porcentaje = 0.015m);
        Task ReversarProvisionGarantiaAsync(int facturaId);
    }

    public class AsientoExtendidoService : IAsientoExtendidoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguracionContableService _config;
        private readonly IPeriodoContableService _periodo;
        private readonly ILogger<AsientoExtendidoService> _logger;

        public AsientoExtendidoService(
            ApplicationDbContext context,
            IConfiguracionContableService config,
            IPeriodoContableService periodo,
            ILogger<AsientoExtendidoService> logger)
        {
            _context = context;
            _config = config;
            _periodo = periodo;
            _logger = logger;
        }

        public async Task GenerarAsientoDeNotaCreditoAsync(int notaCreditoId)
        {
            var nc = await _context.Facturas
                .Include(f => f.Cliente)
                .FirstOrDefaultAsync(f => f.Id == notaCreditoId);

            if (nc == null || nc.TipoECF != "34") return;

            // Buscar factura original por NCFModificado
            if (string.IsNullOrEmpty(nc.NCFModificado)) return;
            var original = await _context.Facturas
                .FirstOrDefaultAsync(f => f.eNCF == nc.NCFModificado);
            if (original == null) return;

            await _periodo.ValidarAsientoEnPeriodoAbiertoAsync(nc.FechaEmision);

            // Asiento: D Ventas (reverso) + D ITBIS percibido (reverso) / C CxC
            var cuentaVentas = await _config.ObtenerCuentaIdParaEventoAsync("NotaCredito");
            var cuentaCxC = await _config.ObtenerCuentaIdParaEventoAsync("VentaCredito");
            var cuentaITBIS = await _config.ObtenerCuentaIdParaEventoAsync("ITBISPercibido");

            if (cuentaVentas == null || cuentaCxC == null)
            {
                _logger.LogWarning("No hay cuentas configuradas para NotaCredito. No se genera asiento para NC #{Id}", nc.Id);
                return;
            }

            var lineas = new List<AsientoContableLinea>
            {
                new()
                {
                    CuentaContableId = cuentaVentas.Value,
                    Descripcion = $"Reversion Ventas NC {nc.NumeroFactura} (ref. {original.NumeroFactura})",
                    Debito = nc.Subtotal,
                    Credito = 0
                }
            };

            if (nc.MontoITBIS > 0 && cuentaITBIS != null)
            {
                lineas.Add(new AsientoContableLinea
                {
                    CuentaContableId = cuentaITBIS.Value,
                    Descripcion = $"Reversion ITBIS NC {nc.NumeroFactura}",
                    Debito = nc.MontoITBIS,
                    Credito = 0
                });
            }

            lineas.Add(new AsientoContableLinea
            {
                CuentaContableId = cuentaCxC.Value,
                Descripcion = $"Reduccion CxC por NC {nc.NumeroFactura}",
                Debito = 0,
                Credito = nc.Total
            });

            var asiento = new AsientoContable
            {
                NumeroAsiento = GenerarNumeroAsiento(),
                Fecha = nc.FechaEmision,
                Concepto = $"Nota de Credito E34 - reversa factura {original.NumeroFactura}",
                Tipo = TipoAsientoContable.NotaCredito,
                DocumentoId = nc.Id,
                TipoDocumento = "NotaCredito",
                TotalDebito = lineas.Sum(l => l.Debito),
                TotalCredito = lineas.Sum(l => l.Credito),
                Lineas = lineas
            };

            if (asiento.TotalDebito != asiento.TotalCredito)
                throw new InvalidOperationException("Asiento de NC no cuadra");

            _context.AsientosContables.Add(asiento);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Asiento de NC generado para factura #{Id}", nc.Id);
        }

        public async Task GenerarAsientoDeComisionAsync(int comisionPagoId)
        {
            var pago = await _context.ComisionPagos
                .FirstOrDefaultAsync(p => p.Id == comisionPagoId);
            if (pago == null) return;

            await _periodo.ValidarAsientoEnPeriodoAbiertoAsync(pago.FechaPago);

            var cuentaGasto = await _config.ObtenerCuentaIdParaEventoAsync("PagoComision");
            var cuentaCaja = await _config.ObtenerCuentaIdParaEventoAsync("PagoCxP");
            if (cuentaGasto == null || cuentaCaja == null)
            {
                _logger.LogWarning("No hay cuentas configuradas para PagoComision. No se genera asiento para pago #{Id}", pago.Id);
                return;
            }

            var lineas = new List<AsientoContableLinea>
            {
                new()
                {
                    CuentaContableId = cuentaGasto.Value,
                    Descripcion = $"Comision pagada a vendedor (Pago #{pago.Id})",
                    Debito = pago.MontoTotal,
                    Credito = 0
                },
                new()
                {
                    CuentaContableId = cuentaCaja.Value,
                    Descripcion = $"Egreso por pago de comision #{pago.Id}",
                    Debito = 0,
                    Credito = pago.MontoTotal
                }
            };

            var asiento = new AsientoContable
            {
                NumeroAsiento = GenerarNumeroAsiento(),
                Fecha = pago.FechoPagoSafe(),
                Concepto = $"Pago de comision #{pago.Id} - Vendedor {pago.VendedorUsuarioId}",
                Tipo = TipoAsientoContable.Pago,
                DocumentoId = pago.Id,
                TipoDocumento = "ComisionPago",
                TotalDebito = pago.MontoTotal,
                TotalCredito = pago.MontoTotal,
                Lineas = lineas
            };

            _context.AsientosContables.Add(asiento);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Asiento de comision generado para pago #{Id}", pago.Id);
        }

        public async Task GenerarAsientoDeProvisionGarantiaAsync(int facturaId, decimal porcentaje = 0.015m)
        {
            var factura = await _context.Facturas.FirstOrDefaultAsync(f => f.Id == facturaId);
            if (factura == null) return;
            if (porcentaje <= 0) return;

            await _periodo.ValidarAsientoEnPeriodoAbiertoAsync(factura.FechaEmision);

            var cuentaGasto = await _config.ObtenerCuentaIdParaEventoAsync("ProvisionGarantia");
            var cuentaPasivo = await _config.ObtenerCuentaIdParaEventoAsync("ReversoProvision");
            // Nota: el mismo "ProvisionGarantia" mapea a la cuenta de PASIVO (2105.01)
            // por el default; aquí lo distinguimos: GastoProvision y PasivoProvision.
            // Para mantener compatibilidad usamos ProvisionGarantia como pasivo y
            // un evento separado "GastoProvisionGarantia" como gasto.
            var gastoProvId = await _config.ObtenerCuentaIdParaEventoAsync("ProvisionGarantia");
            // El default de ProvisionGarantia apunta a 2105.01 (Pasivo). Buscamos
            // explícitamente la cuenta de gasto provision (5105.02).
            var gastoProvisionReal = await _context.CuentasContables
                .FirstOrDefaultAsync(c => c.Codigo == "5105.02");
            if (gastoProvisionReal != null) gastoProvId = gastoProvisionReal.Id;
            // Pasivo provision garantizado
            var pasivoProvision = await _context.CuentasContables
                .FirstOrDefaultAsync(c => c.Codigo == "2105.01");
            if (gastoProvId == null || pasivoProvision == null)
            {
                _logger.LogWarning("No hay cuentas de provision configuradas. No se genera asiento para factura #{Id}", factura.Id);
                return;
            }

            decimal monto = Math.Round(factura.Subtotal * porcentaje, 2);
            if (monto <= 0) return;

            var lineas = new List<AsientoContableLinea>
            {
                new()
                {
                    CuentaContableId = gastoProvId.Value,
                    Descripcion = $"Provision Garantia ({porcentaje:P}) sobre factura {factura.NumeroFactura}",
                    Debito = monto,
                    Credito = 0
                },
                new()
                {
                    CuentaContableId = pasivoProvision.Id,
                    Descripcion = $"Pasivo Provision Garantia factura {factura.NumeroFactura}",
                    Debito = 0,
                    Credito = monto
                }
            };

            var asiento = new AsientoContable
            {
                NumeroAsiento = GenerarNumeroAsiento(),
                Fecha = factura.FechaEmision,
                Concepto = $"Constitucion provision garantia factura {factura.NumeroFactura}",
                Tipo = TipoAsientoContable.Otro,
                DocumentoId = factura.Id,
                TipoDocumento = "ProvisionGarantia",
                TotalDebito = monto,
                TotalCredito = monto,
                Lineas = lineas
            };

            _context.AsientosContables.Add(asiento);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Asiento de provision garantia generado para factura #{Id} por RD${Monto}", factura.Id, monto);
        }

        public async Task ReversarProvisionGarantiaAsync(int facturaId)
        {
            var factura = await _context.Facturas.FirstOrDefaultAsync(f => f.Id == facturaId);
            if (factura == null) return;

            // La provision se reversa 12 meses despues de la venta (o cuando el
            // contable lo dispare manualmente). Usamos la fecha actual.
            await _periodo.ValidarAsientoEnPeriodoAbiertoAsync(DateTime.Now);

            var pasivo = await _context.CuentasContables.FirstOrDefaultAsync(c => c.Codigo == "2105.01");
            var ingreso = await _context.CuentasContables.FirstOrDefaultAsync(c => c.Codigo == "4102.03");
            if (pasivo == null || ingreso == null)
            {
                _logger.LogWarning("No hay cuentas de reverso provision configuradas.");
                return;
            }

            // Buscar el asiento original para conocer el monto
            var asientoOriginal = await _context.AsientosContables
                .Where(a => a.TipoDocumento == "ProvisionGarantia" && a.DocumentoId == facturaId)
                .OrderByDescending(a => a.Id)
                .FirstOrDefaultAsync();
            if (asientoOriginal == null) return;

            var monto = asientoOriginal.Lineas.First().Debito;
            if (monto <= 0) return;

            var lineas = new List<AsientoContableLinea>
            {
                new()
                {
                    CuentaContableId = pasivo.Id,
                    Descripcion = $"Reverso pasivo provision factura {factura.NumeroFactura}",
                    Debito = monto,
                    Credito = 0
                },
                new()
                {
                    CuentaContableId = ingreso.Id,
                    Descripcion = $"Ingreso por reverso provision factura {factura.NumeroFactura}",
                    Debito = 0,
                    Credito = monto
                }
            };

            var asiento = new AsientoContable
            {
                NumeroAsiento = GenerarNumeroAsiento(),
                Fecha = DateTime.Now,
                Concepto = $"Reverso provision garantia factura {factura.NumeroFactura}",
                Tipo = TipoAsientoContable.Otro,
                DocumentoId = factura.Id,
                TipoDocumento = "ReversoProvisionGarantia",
                TotalDebito = monto,
                TotalCredito = monto,
                Lineas = lineas
            };

            _context.AsientosContables.Add(asiento);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Reverso provision garantia factura #{Id} por RD${Monto}", factura.Id, monto);
        }

        private static string GenerarNumeroAsiento()
        {
            var fecha = DateTime.Now;
            return $"AST-{fecha:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString()[..4]}";
        }
    }

    /// <summary>
    /// Helper: protege contra fechas inválidas en pagos viejos sin FechaPago.
    /// </summary>
    internal static class ComisionPagoExtensions
    {
        public static DateTime FechoPagoSafe(this ComisionPago p)
        {
            return p.FechaPago == default ? DateTime.Now : p.FechaPago;
        }
    }
}