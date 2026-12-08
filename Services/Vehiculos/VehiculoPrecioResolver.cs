using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio / helper para resolver el monto real que el cliente pagó por un vehículo
    /// (consultando Facturas, FacturaLineas, Separaciones o precios del catálogo).
    /// </summary>
    public static class VehiculoPrecioResolver
    {
        private static string ResolverMetodoPagoFactura(Factura? factura)
        {
            if (factura == null) return "Contado";
            if (factura.TipoPago == 2) return "Financiado";
            if (factura.MontoTransferencia > 0 && factura.MontoTransferencia >= factura.MontoEfectivo) return "Transferencia";
            if (factura.MontoTarjeta > 0 && factura.MontoTarjeta >= factura.MontoEfectivo) return "Tarjeta";
            if (factura.MontoCheque > 0 && factura.MontoCheque >= factura.MontoEfectivo) return "Cheque";
            return "Contado";
        }

        public static async Task<(decimal Precio, string MetodoPago)> ObtenerPrecioYMetodoPagoAsync(
            ApplicationDbContext context,
            int vehiculoId,
            int? clienteId = null)
        {
            if (vehiculoId <= 0)
                return (0m, "Contado");

            // 1. Si hay cliente, buscar primero si hay factura de venta con línea para este vehículo
            if (clienteId.HasValue && clienteId.Value > 0)
            {
                var lineaCliente = await context.FacturaLineas
                    .Include(fl => fl.Factura)
                    .Where(fl => fl.VehiculoId == vehiculoId && fl.Factura != null && fl.Factura.ClienteId == clienteId.Value)
                    .OrderByDescending(fl => fl.Id)
                    .FirstOrDefaultAsync();

                if (lineaCliente != null)
                {
                    decimal montoLinea = (lineaCliente.Subtotal + lineaCliente.MontoITBIS);
                    if (montoLinea <= 0) montoLinea = lineaCliente.PrecioUnitario;
                    if (montoLinea <= 0 && lineaCliente.Factura != null) montoLinea = lineaCliente.Factura.Total;

                    string metodo = ResolverMetodoPagoFactura(lineaCliente.Factura);

                    if (montoLinea > 0)
                        return (montoLinea, metodo);
                }

                // 2. Buscar si hay separación para este cliente y vehículo
                var separacionCliente = await context.VehiculoSeparaciones
                    .Where(s => s.VehiculoId == vehiculoId && s.ClienteId == clienteId.Value && s.Estado != "Cancelada")
                    .OrderByDescending(s => s.Id)
                    .FirstOrDefaultAsync();

                if (separacionCliente != null && separacionCliente.PrecioTotalPactado > 0)
                {
                    return (separacionCliente.PrecioTotalPactado, separacionCliente.MetodoPago ?? "Contado");
                }
            }

            // 3. Buscar cualquier FacturaLinea para este vehículo
            var lineaGeneral = await context.FacturaLineas
                .Include(fl => fl.Factura)
                .Where(fl => fl.VehiculoId == vehiculoId)
                .OrderByDescending(fl => fl.Id)
                .FirstOrDefaultAsync();

            if (lineaGeneral != null)
            {
                decimal montoLinea = (lineaGeneral.Subtotal + lineaGeneral.MontoITBIS);
                if (montoLinea <= 0) montoLinea = lineaGeneral.PrecioUnitario;
                if (montoLinea <= 0 && lineaGeneral.Factura != null) montoLinea = lineaGeneral.Factura.Total;

                string metodo = ResolverMetodoPagoFactura(lineaGeneral.Factura);

                if (montoLinea > 0)
                    return (montoLinea, metodo);
            }

            // 4. Buscar si el vehículo tiene FacturaVentaId vinculada
            var vehiculo = await context.Vehiculos
                .Include(v => v.FacturaVenta)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);

            if (vehiculo?.FacturaVenta != null && vehiculo.FacturaVenta.Total > 0)
            {
                string metodo = ResolverMetodoPagoFactura(vehiculo.FacturaVenta);
                return (vehiculo.FacturaVenta.Total, metodo);
            }

            // 5. Buscar cualquier separación activa para el vehículo
            var separacion = await context.VehiculoSeparaciones
                .Where(s => s.VehiculoId == vehiculoId && s.Estado != "Cancelada")
                .OrderByDescending(s => s.Id)
                .FirstOrDefaultAsync();

            if (separacion != null && separacion.PrecioTotalPactado > 0)
            {
                return (separacion.PrecioTotalPactado, separacion.MetodoPago ?? "Contado");
            }

            // 6. Precios del catálogo del vehículo
            if (vehiculo != null)
            {
                if (vehiculo.PrecioVentaPublico.HasValue && vehiculo.PrecioVentaPublico.Value > 0)
                    return (vehiculo.PrecioVentaPublico.Value, "Contado");

                if (vehiculo.PrecioLista.HasValue && vehiculo.PrecioLista.Value > 0)
                    return (vehiculo.PrecioLista.Value, "Contado");

                if (vehiculo.PrecioPromocion.HasValue && vehiculo.PrecioPromocion.Value > 0)
                    return (vehiculo.PrecioPromocion.Value, "Contado");

                if (vehiculo.PrecioCompra.HasValue && vehiculo.PrecioCompra.Value > 0)
                    return (vehiculo.PrecioCompra.Value, "Contado");
            }

            return (0m, "Contado");
        }

        /// <summary>
        /// Obtiene un diccionario con los precios y métodos de pago de venta resueltos para una lista de vehículos.
        /// </summary>
        public static async Task<Dictionary<int, (decimal Precio, string MetodoPago)>> ObtenerPreciosYMetodosMapAsync(
            ApplicationDbContext context,
            IEnumerable<int> vehiculoIds,
            int? clienteId = null)
        {
            var result = new Dictionary<int, (decimal Precio, string MetodoPago)>();
            var ids = vehiculoIds.Distinct().ToList();
            if (!ids.Any()) return result;

            // FacturaLineas
            var lineas = await context.FacturaLineas
                .Include(fl => fl.Factura)
                .Where(fl => fl.VehiculoId.HasValue && ids.Contains(fl.VehiculoId.Value))
                .OrderByDescending(fl => fl.Id)
                .ToListAsync();

            // Separaciones
            var separaciones = await context.VehiculoSeparaciones
                .Where(s => s.VehiculoId > 0 && ids.Contains(s.VehiculoId) && s.Estado != "Cancelada")
                .OrderByDescending(s => s.Id)
                .ToListAsync();

            // Vehiculos
            var vehiculos = await context.Vehiculos
                .Include(v => v.FacturaVenta)
                .Where(v => ids.Contains(v.Id))
                .ToListAsync();

            foreach (var id in ids)
            {
                // Prioridad 1: Línea del cliente
                if (clienteId.HasValue && clienteId.Value > 0)
                {
                    var lc = lineas.FirstOrDefault(fl => fl.VehiculoId == id && fl.Factura != null && fl.Factura.ClienteId == clienteId.Value);
                    if (lc != null)
                    {
                        decimal m = lc.Subtotal + lc.MontoITBIS;
                        if (m <= 0) m = lc.PrecioUnitario;
                        if (m <= 0 && lc.Factura != null) m = lc.Factura.Total;
                        string met = ResolverMetodoPagoFactura(lc.Factura);
                        if (m > 0)
                        {
                            result[id] = (m, met);
                            continue;
                        }
                    }

                    var sc = separaciones.FirstOrDefault(s => s.VehiculoId == id && s.ClienteId == clienteId.Value);
                    if (sc != null && sc.PrecioTotalPactado > 0)
                    {
                        result[id] = (sc.PrecioTotalPactado, sc.MetodoPago ?? "Contado");
                        continue;
                    }
                }

                // Prioridad 2: Línea general
                var lg = lineas.FirstOrDefault(fl => fl.VehiculoId == id);
                if (lg != null)
                {
                    decimal m = lg.Subtotal + lg.MontoITBIS;
                    if (m <= 0) m = lg.PrecioUnitario;
                    if (m <= 0 && lg.Factura != null) m = lg.Factura.Total;
                    string met = ResolverMetodoPagoFactura(lg.Factura);
                    if (m > 0)
                    {
                        result[id] = (m, met);
                        continue;
                    }
                }

                // Prioridad 3: FacturaVenta
                var v = vehiculos.FirstOrDefault(x => x.Id == id);
                if (v?.FacturaVenta != null && v.FacturaVenta.Total > 0)
                {
                    string met = ResolverMetodoPagoFactura(v.FacturaVenta);
                    result[id] = (v.FacturaVenta.Total, met);
                    continue;
                }

                // Prioridad 4: Separacion
                var sep = separaciones.FirstOrDefault(s => s.VehiculoId == id);
                if (sep != null && sep.PrecioTotalPactado > 0)
                {
                    result[id] = (sep.PrecioTotalPactado, sep.MetodoPago ?? "Contado");
                    continue;
                }

                // Prioridad 5: Vehiculo catalogo
                if (v != null)
                {
                    decimal p = v.PrecioVentaPublico ?? v.PrecioLista ?? v.PrecioPromocion ?? v.PrecioCompra ?? 0m;
                    result[id] = (p, "Contado");
                }
                else
                {
                    result[id] = (0m, "Contado");
                }
            }

            return result;
        }

        /// <summary>
        /// Obtiene un diccionario con los precios de venta resueltos para una lista de vehículos.
        /// </summary>
        public static async Task<Dictionary<int, decimal>> ObtenerPreciosMapAsync(
            ApplicationDbContext context,
            IEnumerable<int> vehiculoIds,
            int? clienteId = null)
        {
            var map = await ObtenerPreciosYMetodosMapAsync(context, vehiculoIds, clienteId);
            return map.ToDictionary(k => k.Key, v => v.Value.Precio);
        }
    }
}
