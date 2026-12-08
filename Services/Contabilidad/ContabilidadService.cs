using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Contabilidad
{
    public interface IContabilidadService
    {
        Task GenerarAsientoDeVentaAsync(int facturaId);
        Task GenerarAsientoDeCompraAsync(int compraId);
        Task GenerarAsientoDeCobroAsync(int cuentaPorCobrarId, decimal monto);
        Task GenerarAsientoDePagoAsync(int cuentaPorPagarId, decimal monto);
    }

    /// <summary>
    /// Servicio central de contabilidad. Refactor Fase 3: las cuentas ya no
    /// están hardcodeadas; se consultan vía <see cref="IConfiguracionContableService"/>
    /// (override del contable) con fallback al catálogo DGII. Además, cada
    /// asiento valida que el período contable esté abierto (ADR-002).
    /// </summary>
    public class ContabilidadService : IContabilidadService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguracionContableService _config;
        private readonly IPeriodoContableService _periodo;
        private readonly ILogger<ContabilidadService> _logger;

        public ContabilidadService(
            ApplicationDbContext context,
            IConfiguracionContableService config,
            IPeriodoContableService periodo,
            ILogger<ContabilidadService> logger)
        {
            _context = context;
            _config = config;
            _periodo = periodo;
            _logger = logger;
        }

        public async Task GenerarAsientoDeVentaAsync(int facturaId)
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == facturaId);

            if (factura == null) return;

            var esCredito = factura.TipoPago == 2;

            // Resolución de cuentas vía configuración + fallback a defaults DGII.
            // Antes: hardcode "1.01.01", "4.01.01" etc. Ahora el contable puede
            // re-mapear cada evento desde Configuración → Contable.
            var cuentaDebitoId = await _config.ObtenerCuentaIdParaEventoAsync(
                esCredito ? "VentaCredito" : "VentaContado");
            var cuentaVentasId = await _config.ObtenerCuentaIdParaEventoAsync("VentaContado");
            // Para VentaContado sobrescribimos: cuentaDebito = Caja, cuentaVentas = Ventas.
            // Necesitamos una clave separada para las ventas (Ingreso).
            cuentaVentasId = await ObtenerIdCuentaIngresoVentasAsync();
            var cuentaITBISId = await _config.ObtenerCuentaIdParaEventoAsync("ITBISPercibido");

            if (cuentaDebitoId == null || cuentaVentasId == null)
            {
                _logger.LogWarning("No hay cuentas configuradas para Venta. No se genera asiento para factura #{Id}", factura.Id);
                return;
            }

            var lineas = new List<AsientoContableLinea>
            {
                new()
                {
                    CuentaContableId = cuentaDebitoId.Value,
                    Descripcion = $"Venta {factura.NumeroFactura} - {(esCredito ? "Crédito" : "Contado")}",
                    Debito = factura.Total,
                    Credito = 0
                },
                new()
                {
                    CuentaContableId = cuentaVentasId.Value,
                    Descripcion = $"Venta {factura.NumeroFactura}",
                    Debito = 0,
                    Credito = factura.Subtotal
                }
            };

            if (factura.MontoITBIS > 0 && cuentaITBISId != null)
            {
                lineas.Add(new AsientoContableLinea
                {
                    CuentaContableId = cuentaITBISId.Value,
                    Descripcion = $"ITBIS Venta {factura.NumeroFactura}",
                    Debito = 0,
                    Credito = factura.MontoITBIS
                });
            }

            await CrearAsientoValidadoAsync(
                factura.FechaEmision,
                TipoAsientoContable.Venta,
                facturaId,
                "Factura",
                $"Venta {(esCredito ? "a crédito" : "de contado")} - Factura {factura.NumeroFactura} - Cliente: {factura.Cliente?.Nombre ?? "N/A"}",
                lineas
            );
        }

        public async Task GenerarAsientoDeCompraAsync(int compraId)
        {
            var compra = await _context.Compras
                .Include(c => c.Proveedor)
                .Include(c => c.Lineas)
                .FirstOrDefaultAsync(c => c.Id == compraId);

            if (compra == null) return;

            // Defaults: Compra → 5101.01 (Costo de Vehículos Vendidos).
            var comprasInvId = await ObtenerIdCuentaCompraInventarioAsync();
            var itbisCFId = await _config.ObtenerCuentaIdParaEventoAsync("ITBISCréditoFiscal");
            var cxPId = await _config.ObtenerCuentaIdParaEventoAsync("PagoCxP");
            if (cxPId == null)
            {
                _logger.LogWarning("No hay cuenta configurada para CxP. No se genera asiento de compra #{Id}", compra.Id);
                return;
            }

            var lineas = new List<AsientoContableLinea>();
            if (comprasInvId != null)
            {
                lineas.Add(new AsientoContableLinea
                {
                    CuentaContableId = comprasInvId.Value,
                    Descripcion = $"Compra {compra.NumeroFactura} - {compra.Proveedor?.Nombre ?? "N/A"}",
                    Debito = compra.SubTotal,
                    Credito = 0
                });
            }

            if (compra.ITBIS > 0 && itbisCFId != null)
            {
                lineas.Add(new AsientoContableLinea
                {
                    CuentaContableId = itbisCFId.Value,
                    Descripcion = $"ITBIS CF Compra {compra.NumeroFactura}",
                    Debito = compra.ITBIS,
                    Credito = 0
                });
            }

            lineas.Add(new AsientoContableLinea
            {
                CuentaContableId = cxPId.Value,
                Descripcion = $"Cuenta por pagar {compra.NumeroFactura}",
                Debito = 0,
                Credito = compra.Total
            });

            await CrearAsientoValidadoAsync(
                compra.FechaCompra,
                TipoAsientoContable.Compra,
                compraId,
                "Compra",
                $"Compra a crédito - {compra.NumeroFactura} - Proveedor: {compra.Proveedor?.Nombre ?? "N/A"}",
                lineas
            );
        }

        public async Task GenerarAsientoDeCobroAsync(int cuentaPorCobrarId, decimal monto)
        {
            var cuenta = await _context.CuentasPorCobrar
                .Include(c => c.Cliente)
                .FirstOrDefaultAsync(c => c.Id == cuentaPorCobrarId);

            if (cuenta == null || monto <= 0) return;

            var cajaId = await _config.ObtenerCuentaIdParaEventoAsync("CobranzaCxC");
            var cxCId = await _config.ObtenerCuentaIdParaEventoAsync("VentaCredito");
            if (cajaId == null || cxCId == null)
            {
                _logger.LogWarning("No hay cuentas configuradas para CobranzaCxC. No se genera asiento para CxC #{Id}", cuenta.Id);
                return;
            }

            var lineas = new List<AsientoContableLinea>
            {
                new()
                {
                    CuentaContableId = cajaId.Value,
                    Descripcion = $"Cobro de {cuenta.NumeroFactura} - {cuenta.Cliente?.Nombre ?? "N/A"}",
                    Debito = monto,
                    Credito = 0
                },
                new()
                {
                    CuentaContableId = cxCId.Value,
                    Descripcion = $"Reducción CxC {cuenta.NumeroFactura}",
                    Debito = 0,
                    Credito = monto
                }
            };

            await CrearAsientoValidadoAsync(
                DateTime.Now,
                TipoAsientoContable.Cobro,
                cuentaPorCobrarId,
                "Cobro",
                $"Cobro a cliente - Factura {cuenta.NumeroFactura} - {cuenta.Cliente?.Nombre ?? "N/A"}",
                lineas
            );
        }

        public async Task GenerarAsientoDePagoAsync(int cuentaPorPagarId, decimal monto)
        {
            var cuenta = await _context.CuentasPorPagar
                .Include(c => c.Proveedor)
                .FirstOrDefaultAsync(c => c.Id == cuentaPorPagarId);

            if (cuenta == null || monto <= 0) return;

            // En Pagos: la CxP a pagar tiene cuenta propia (Pasivo) y el egreso va
            // a Caja (Activo). Buscamos directamente.
            var cxP = await _context.CuentasContables.FirstOrDefaultAsync(c => c.Codigo == "2101.01");
            var cajaId = await _config.ObtenerCuentaIdParaEventoAsync("PagoCxP");
            if (cajaId == null || cxP == null)
            {
                _logger.LogWarning("No hay cuentas configuradas para PagoCxP. No se genera asiento para CxP #{Id}", cuenta.Id);
                return;
            }

            var lineas = new List<AsientoContableLinea>
            {
                new()
                {
                    CuentaContableId = cxP.Id,
                    Descripcion = $"Pago de {cuenta.NumeroFactura} - {cuenta.Proveedor?.Nombre ?? "N/A"}",
                    Debito = monto,
                    Credito = 0
                },
                new()
                {
                    CuentaContableId = cajaId.Value,
                    Descripcion = $"Egreso por pago {cuenta.NumeroFactura}",
                    Debito = 0,
                    Credito = monto
                }
            };

            await CrearAsientoValidadoAsync(
                DateTime.Now,
                TipoAsientoContable.Pago,
                cuentaPorPagarId,
                "Pago",
                $"Pago a proveedor - Factura {cuenta.NumeroFactura} - {cuenta.Proveedor?.Nombre ?? "N/A"}",
                lineas
            );
        }

        /// <summary>
        /// Cuenta de ingreso para ventas. Si el contable mapeó "VentaContado"
        /// a una subcuenta de Ventas (4101.0X), esa cuenta es de Activo (caja).
        /// Para el crédito de la venta necesitamos una cuenta de Ingreso.
        /// Usamos la primera subcuenta del grupo 41 (Ventas) como fallback.
        /// </summary>
        private async Task<int?> ObtenerIdCuentaIngresoVentasAsync()
        {
            // Buscar directamente la cuenta 4101 (madre Ventas) o la primera
            // subcuenta. El contable puede re-mapear creando un nuevo evento
            // "VentaIngreso" en ConfiguracionContable si lo requiere.
            var personalizada = await _context.ConfiguracionesContables
                .Where(c => c.TipoAsiento == "VentaIngreso" && c.Activo && c.CuentaContableId != null)
                .OrderByDescending(c => c.FechaModificacion)
                .FirstOrDefaultAsync();
            if (personalizada?.CuentaContableId != null) return personalizada.CuentaContableId;

            // Default: primera subcuenta del catálogo de Ventas (4xxx.0x)
            var primera = await _context.CuentasContables
                .Where(c => c.Tipo == TipoCuentaContable.Ingreso && c.Codigo.StartsWith("41"))
                .OrderBy(c => c.Codigo)
                .FirstOrDefaultAsync();
            return primera?.Id;
        }

        private async Task<int?> ObtenerIdCuentaCompraInventarioAsync()
        {
            var personalizada = await _context.ConfiguracionesContables
                .Where(c => c.TipoAsiento == "CompraInventario" && c.Activo && c.CuentaContableId != null)
                .OrderByDescending(c => c.FechaModificacion)
                .FirstOrDefaultAsync();
            if (personalizada?.CuentaContableId != null) return personalizada.CuentaContableId;

            // Default: primera subcuenta del catálogo de Costo de Ventas (5101.0X).
            var primera = await _context.CuentasContables
                .Where(c => c.Codigo.StartsWith("5101"))
                .OrderBy(c => c.Codigo)
                .FirstOrDefaultAsync();
            return primera?.Id;
        }

        /// <summary>
        /// Crea un asiento validando:
        /// (1) cuadre D=C,
        /// (2) período contable abierto (lanza excepción si no),
        /// (3) numeración automática del día.
        /// </summary>
        private async Task CrearAsientoValidadoAsync(
            DateTime fecha,
            TipoAsientoContable tipo,
            int documentoId,
            string tipoDocumento,
            string concepto,
            List<AsientoContableLinea> lineas)
        {
            var totalDebito = lineas.Sum(l => l.Debito);
            var totalCredito = lineas.Sum(l => l.Credito);

            if (totalDebito != totalCredito)
                throw new InvalidOperationException($"El asiento no cuadra: Débito {totalDebito} != Crédito {totalCredito}");

            // Validación de período abierto (Fase 3).
            await _periodo.ValidarAsientoEnPeriodoAbiertoAsync(fecha);

            var fechaHoy = fecha == default ? DateTime.Now : fecha;
            var ultimo = await _context.AsientosContables
                .Where(a => a.NumeroAsiento.StartsWith($"AST-{fechaHoy:yyyyMMdd}"))
                .OrderByDescending(a => a.NumeroAsiento)
                .Select(a => a.NumeroAsiento)
                .FirstOrDefaultAsync();

            int secuencia = 1;
            if (ultimo != null)
            {
                var partes = ultimo.Split('-');
                if (partes.Length == 3 && int.TryParse(partes[2], out int ult))
                    secuencia = ult + 1;
            }

            var asiento = new AsientoContable
            {
                NumeroAsiento = $"AST-{fechaHoy:yyyyMMdd}-{secuencia:D4}",
                Fecha = fechaHoy,
                Concepto = concepto,
                Tipo = tipo,
                DocumentoId = documentoId,
                TipoDocumento = tipoDocumento,
                TotalDebito = totalDebito,
                TotalCredito = totalCredito,
                Lineas = lineas
            };

            _context.AsientosContables.Add(asiento);
            await _context.SaveChangesAsync();

            // Actualizar saldos de cuentas
            foreach (var linea in lineas)
            {
                var cuenta = await _context.CuentasContables.FindAsync(linea.CuentaContableId);
                if (cuenta == null) continue;

                cuenta.Saldo = cuenta.Tipo switch
                {
                    TipoCuentaContable.Activo or TipoCuentaContable.Gasto => cuenta.Saldo + linea.Debito - linea.Credito,
                    TipoCuentaContable.Pasivo or TipoCuentaContable.Patrimonio or TipoCuentaContable.Ingreso => cuenta.Saldo + linea.Credito - linea.Debito,
                    _ => cuenta.Saldo
                };

                _context.CuentasContables.Update(cuenta);
            }

            await _context.SaveChangesAsync();
        }
    }
}
