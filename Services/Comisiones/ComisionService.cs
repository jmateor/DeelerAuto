using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Comisiones;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.EntityFrameworkCore;
using TipoEventoVehiculo = Facturapro.Models.Entities.Enums.TipoEventoVehiculo;

namespace Facturapro.Services.Comisiones
{
    /// <summary>
    /// Fachada principal del módulo de Comisiones.
    /// Concentra: cálculo automático al facturar, pago en lote, reversión por NC,
    /// listado y dashboard.
    /// </summary>
    public interface IComisionService
    {
        // === Cálculo automático ===
        Task<List<ComisionCalculo>> CalcularParaFacturaAsync(int facturaId, string? calculadoPorId);

        // === Pago en lote ===
        Task<ComisionPago> PagarLoteAsync(IEnumerable<int> comisionCalculoIds, ComisionPago pago, string pagadoPorId);

        // === Reversión por NC ===
        Task<int> RevertirPorNotaCreditoAsync(int facturaOriginalId, string motivo, string? usuarioId);

        // === Listado y dashboard ===
        Task<List<ComisionCalculo>> ListarCalculosAsync(ComisionFiltroViewModel filtro, string? vendedorRestringidoId = null);
        Task<ComisionCalculo?> ObtenerCalculoAsync(int id);
        Task<ComisionDashboardViewModel> ObtenerDashboardAsync(DateTime desde, DateTime hasta);
        Task<ComisionReporteViewModel> GenerarReportePorVendedorAsync(DateTime desde, DateTime hasta);
    }

    public class ComisionService : IComisionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IComisionReglaService _reglaService;
        private readonly IVehiculoTimelineService _timeline;

        public ComisionService(
            ApplicationDbContext context,
            IComisionReglaService reglaService,
            IVehiculoTimelineService timeline)
        {
            _context = context;
            _reglaService = reglaService;
            _timeline = timeline;
        }

        // ====================================================================
        // CÁLCULO
        // ====================================================================

        public async Task<List<ComisionCalculo>> CalcularParaFacturaAsync(int facturaId, string? calculadoPorId)
        {
            var factura = await _context.Facturas
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == facturaId);
            if (factura == null) return new List<ComisionCalculo>();
            if (string.IsNullOrEmpty(factura.UsuarioId)) return new List<ComisionCalculo>();
            if (factura.TipoECF == "34") return new List<ComisionCalculo>();   // no calcular sobre NC

            // Si ya existen cálculos para esta factura, no duplicar
            var existeCalculo = await _context.ComisionCalculos.AnyAsync(c => c.FacturaId == facturaId);
            if (existeCalculo) return new List<ComisionCalculo>();

            // Solo líneas con VehiculoId != null
            var lineasConVehiculo = factura.Lineas?.Where(l => l.VehiculoId.HasValue).ToList();
            if (lineasConVehiculo == null || !lineasConVehiculo.Any()) return new List<ComisionCalculo>();

            var config = await _reglaService.ObtenerConfiguracionAsync();
            var vendedorId = factura.UsuarioId;
            var reglaVigente = await _reglaService.ObtenerReglaVigenteAsync(vendedorId, factura.FechaEmision);

            var calculosCreados = new List<ComisionCalculo>();

            foreach (var linea in lineasConVehiculo)
            {
                if (!linea.VehiculoId.HasValue) continue;
                var vehiculo = await _context.Vehiculos
                    .Include(v => v.Marca).Include(v => v.Modelo)
                    .FirstOrDefaultAsync(v => v.Id == linea.VehiculoId.Value);
                if (vehiculo == null) continue;

                // Determinar precio base: promoción vigente o precio público
                decimal precioBase = 0m;
                if (vehiculo.PromocionVigenteHasta.HasValue
                    && vehiculo.PromocionVigenteHasta.Value.Date >= factura.FechaEmision.Date
                    && vehiculo.PrecioPromocion.HasValue
                    && vehiculo.PrecioPromocion.Value > 0)
                {
                    precioBase = vehiculo.PrecioPromocion.Value;
                }
                else if (vehiculo.PrecioVentaPublico.HasValue && vehiculo.PrecioVentaPublico.Value > 0)
                {
                    precioBase = vehiculo.PrecioVentaPublico.Value;
                }
                else
                {
                    // Fallback: usar el subtotal de la línea de la factura
                    precioBase = linea.Subtotal;
                }

                // Determinar % a aplicar
                decimal porcentaje;
                string? fuentePorcentaje;
                if (config.AplicarPorcentajeVehiculo && vehiculo.PorcentajeComisionVendedor.HasValue)
                {
                    porcentaje = vehiculo.PorcentajeComisionVendedor.Value;
                    fuentePorcentaje = "Vehículo";
                }
                else if (reglaVigente != null)
                {
                    porcentaje = reglaVigente.Porcentaje;
                    fuentePorcentaje = "Regla del Vendedor";
                }
                else
                {
                    porcentaje = config.PorcentajeDefault;
                    fuentePorcentaje = "Default (sin regla)";
                }

                var montoComision = Math.Round(precioBase * porcentaje / 100m, 2);

                var calculo = new ComisionCalculo
                {
                    FacturaId = facturaId,
                    VehiculoId = vehiculo.Id,
                    FacturaLineaId = linea.Id,
                    VendedorUsuarioId = vendedorId,
                    PrecioBase = precioBase,
                    PorcentajeAplicado = porcentaje,
                    MontoComision = montoComision,
                    Estado = EstadoComision.Pendiente,
                    DetalleCalculo = $"{vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio} (VIN={vehiculo.VIN}) — RD${precioBase:N2} × {porcentaje:F2}% ({fuentePorcentaje})",
                    FechaCalculo = DateTime.Now,
                    CalculadoPorId = calculadoPorId ?? "Sistema"
                };

                _context.ComisionCalculos.Add(calculo);
                calculosCreados.Add(calculo);

                // Registrar en el timeline del vehículo
                await _timeline.RegistrarAsync(
                    vehiculoId: vehiculo.Id,
                    tipoEvento: TipoEventoVehiculo.ComisionCalculada,
                    usuarioId: calculadoPorId ?? "Sistema",
                    descripcion: $"Comisión calculada: RD${montoComision:N2} ({porcentaje:F2}%) para factura {factura.NumeroFactura} ({factura.eNCF})",
                    estadoAnterior: null,
                    estadoNuevo: null,
                    metadataJson: $"{{\"monto\":{montoComision},\"porcentaje\":{porcentaje},\"facturaId\":{facturaId}}}");
            }

            if (calculosCreados.Any())
                await _context.SaveChangesAsync();

            return calculosCreados;
        }

        // ====================================================================
        // PAGO EN LOTE
        // ====================================================================

        public async Task<ComisionPago> PagarLoteAsync(IEnumerable<int> comisionCalculoIds, ComisionPago pago, string pagadoPorId)
        {
            var ids = comisionCalculoIds.ToList();
            if (!ids.Any()) throw new InvalidOperationException("Debe seleccionar al menos una comisión.");

            var calculos = await _context.ComisionCalculos
                .Include(c => c.Vehiculo)
                .Where(c => ids.Contains(c.Id))
                .ToListAsync();

            if (calculos.Count != ids.Count)
                throw new InvalidOperationException("Alguna comisión no existe.");

            if (calculos.Any(c => c.Estado != EstadoComision.Pendiente))
                throw new InvalidOperationException("Todas las comisiones deben estar en estado Pendiente para ser pagadas.");

            // Todas deben ser del mismo vendedor
            var vendedores = calculos.Select(c => c.VendedorUsuarioId).Distinct().ToList();
            if (vendedores.Count > 1)
                throw new InvalidOperationException("Las comisiones seleccionadas deben ser del mismo vendedor.");

            var vendedorId = vendedores.First();

            // Verificar que el vendedor y el pagador existen
            var pagadorExiste = await _context.Users.AnyAsync(u => u.Id == pagadoPorId);
            if (!pagadorExiste) throw new InvalidOperationException("El usuario pagador no existe.");

            using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                pago.VendedorUsuarioId = vendedorId;
                pago.PagadoPorId = pagadoPorId;
                pago.MontoTotal = calculos.Sum(c => c.MontoComision);
                pago.Comisiones = calculos;

                _context.ComisionPagos.Add(pago);
                await _context.SaveChangesAsync();

                foreach (var c in calculos)
                {
                    c.Estado = EstadoComision.Pagada;
                    c.ComisionPagoId = pago.Id;
                    _context.ComisionCalculos.Update(c);

                    if (c.VehiculoId.HasValue)
                    {
                        await _timeline.RegistrarAsync(
                            vehiculoId: c.VehiculoId.Value,
                            tipoEvento: TipoEventoVehiculo.ComisionPagada,
                            usuarioId: pagadoPorId,
                            descripcion: $"Comisión pagada: RD${c.MontoComision:N2} — Pago #{pago.Id} ({pago.MetodoPago})",
                            estadoAnterior: null,
                            estadoNuevo: null,
                            metadataJson: $"{{\"pagoId\":{pago.Id},\"monto\":{c.MontoComision}}}");
                    }
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();
                return pago;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        // ====================================================================
        // REVERSIÓN POR NC
        // ====================================================================

        public async Task<int> RevertirPorNotaCreditoAsync(int facturaOriginalId, string motivo, string? usuarioId)
        {
            var comisiones = await _context.ComisionCalculos
                .Where(c => c.FacturaId == facturaOriginalId && c.Estado == EstadoComision.Pendiente)
                .ToListAsync();

            if (!comisiones.Any()) return 0;

            foreach (var c in comisiones)
            {
                c.Estado = EstadoComision.Cancelada;
                c.MotivoCancelacion = motivo;
                c.FechaCancelacion = DateTime.Now;
                _context.ComisionCalculos.Update(c);

                if (c.VehiculoId.HasValue)
                {
                    await _timeline.RegistrarAsync(
                        vehiculoId: c.VehiculoId.Value,
                        tipoEvento: TipoEventoVehiculo.ComisionCancelada,
                        usuarioId: usuarioId ?? "Sistema",
                        descripcion: $"Comisión cancelada: RD${c.MontoComision:N2} — {motivo}",
                        estadoAnterior: null,
                        estadoNuevo: null,
                        metadataJson: $"{{\"motivo\":\"{motivo}\",\"facturaOriginalId\":{facturaOriginalId}}}");
                }
            }

            await _context.SaveChangesAsync();
            return comisiones.Count;
        }

        // ====================================================================
        // LISTADO Y DASHBOARD
        // ====================================================================

        public async Task<List<ComisionCalculo>> ListarCalculosAsync(ComisionFiltroViewModel filtro, string? vendedorRestringidoId = null)
        {
            var q = _context.ComisionCalculos
                .Include(c => c.Factura)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(c => c.Vendedor)
                .Include(c => c.ComisionPago)
                .AsQueryable();

            // Si el usuario es Vendedor, solo ve sus comisiones
            if (!string.IsNullOrEmpty(vendedorRestringidoId))
                q = q.Where(c => c.VendedorUsuarioId == vendedorRestringidoId);
            else if (!string.IsNullOrEmpty(filtro.VendedorUsuarioId))
                q = q.Where(c => c.VendedorUsuarioId == filtro.VendedorUsuarioId);

            if (filtro.Estado.HasValue)
                q = q.Where(c => c.Estado == filtro.Estado.Value);

            if (filtro.Desde.HasValue)
                q = q.Where(c => c.FechaCalculo >= filtro.Desde.Value);

            if (filtro.Hasta.HasValue)
            {
                var hastaExcl = filtro.Hasta.Value.Date.AddDays(1);
                q = q.Where(c => c.FechaCalculo < hastaExcl);
            }

            return await q
                .OrderByDescending(c => c.FechaCalculo)
                .Skip((filtro.Page - 1) * filtro.PageSize)
                .Take(filtro.PageSize)
                .ToListAsync();
        }

        public async Task<ComisionCalculo?> ObtenerCalculoAsync(int id)
        {
            return await _context.ComisionCalculos
                .Include(c => c.Factura).ThenInclude(f => f!.Cliente)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Marca)
                .Include(c => c.Vehiculo!).ThenInclude(v => v.Modelo)
                .Include(c => c.Vendedor)
                .Include(c => c.ComisionPago)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<ComisionDashboardViewModel> ObtenerDashboardAsync(DateTime desde, DateTime hasta)
        {
            var vm = new ComisionDashboardViewModel
            {
                Desde = desde,
                Hasta = hasta
            };

            // Total pendiente (sin filtro de fecha, es el total absoluto)
            vm.TotalPendiente = await _context.ComisionCalculos
                .Where(c => c.Estado == EstadoComision.Pendiente)
                .SumAsync(c => (decimal?)c.MontoComision) ?? 0m;
            vm.CantidadCalculosPendientes = await _context.ComisionCalculos
                .CountAsync(c => c.Estado == EstadoComision.Pendiente);

            // Rango de período
            var hastaExcl = hasta.Date.AddDays(1);
            var queryPeriodo = _context.ComisionCalculos
                .Where(c => c.FechaCalculo >= desde && c.FechaCalculo < hastaExcl);

            vm.TotalPagadoPeriodo = await queryPeriodo
                .Where(c => c.Estado == EstadoComision.Pagada)
                .SumAsync(c => (decimal?)c.MontoComision) ?? 0m;
            vm.CantidadCalculosPagadosPeriodo = await queryPeriodo.CountAsync(c => c.Estado == EstadoComision.Pagada);
            vm.CantidadCalculosCanceladosPeriodo = await queryPeriodo.CountAsync(c => c.Estado == EstadoComision.Cancelada);

            // Distribución por estado (de TODO, no solo del período)
            var porEstado = await _context.ComisionCalculos
                .GroupBy(c => c.Estado)
                .Select(g => new { Estado = g.Key, Cantidad = g.Count(), Monto = g.Sum(c => c.MontoComision) })
                .ToListAsync();
            vm.DistribucionPorEstado = porEstado.Select(x => new ComisionEstadoKpi
            {
                Estado = x.Estado switch
                {
                    EstadoComision.Pendiente => "Pendiente",
                    EstadoComision.Pagada => "Pagada",
                    EstadoComision.Cancelada => "Cancelada",
                    _ => "Otro"
                },
                Cantidad = x.Cantidad,
                Monto = x.Monto
            }).ToList();

            // Top vendedores del período
            var topVendedores = await queryPeriodo
                .GroupBy(c => c.VendedorUsuarioId)
                .Select(g => new { VendedorId = g.Key, Cantidad = g.Count(), Total = g.Sum(c => c.MontoComision) })
                .OrderByDescending(x => x.Total)
                .Take(5)
                .ToListAsync();

            var userIds = topVendedores.Select(x => x.VendedorId).ToList();
            var users = await _context.Users.Where(u => userIds.Contains(u.Id)).ToListAsync();
            vm.TopVendedores = topVendedores.Select(x => new ComisionVendedorKpi
            {
                UsuarioId = x.VendedorId,
                NombreVendedor = users.FirstOrDefault(u => u.Id == x.VendedorId)?.NombreCompleto ?? x.VendedorId,
                Total = x.Total,
                CantidadCalculos = x.Cantidad
            }).ToList();

            if (vm.TopVendedores.Any())
            {
                vm.TopVendedorNombre = vm.TopVendedores.First().NombreVendedor;
                vm.TopVendedorMonto = vm.TopVendedores.First().Total;
            }

            // Últimos 5 pagos
            var ultimosPagos = await _context.ComisionPagos
                .Include(p => p.Vendedor)
                .Include(p => p.PagadoPor)
                .OrderByDescending(p => p.FechaPago)
                .Take(5)
                .ToListAsync();
            foreach (var p in ultimosPagos)
            {
                var cant = await _context.ComisionCalculos.CountAsync(c => c.ComisionPagoId == p.Id);
                vm.UltimosPagos.Add(new ComisionPagoResumen
                {
                    Id = p.Id,
                    FechaPago = p.FechaPago,
                    MontoTotal = p.MontoTotal,
                    VendedorNombre = p.Vendedor?.NombreCompleto ?? "—",
                    PagadoPorNombre = p.PagadoPor?.NombreCompleto ?? "—",
                    MetodoPago = p.MetodoPago,
                    CantidadComisiones = cant
                });
            }

            return vm;
        }

        public async Task<ComisionReporteViewModel> GenerarReportePorVendedorAsync(DateTime desde, DateTime hasta)
        {
            var vm = new ComisionReporteViewModel { Desde = desde, Hasta = hasta };
            var hastaExcl = hasta.Date.AddDays(1);

            var datos = await _context.ComisionCalculos
                .Where(c => c.FechaCalculo >= desde && c.FechaCalculo < hastaExcl)
                .GroupBy(c => c.VendedorUsuarioId)
                .Select(g => new
                {
                    VendedorId = g.Key,
                    Cantidad = g.Count(),
                    Pendiente = g.Where(c => c.Estado == EstadoComision.Pendiente).Sum(c => c.MontoComision),
                    Pagado = g.Where(c => c.Estado == EstadoComision.Pagada).Sum(c => c.MontoComision),
                    Cancelado = g.Where(c => c.Estado == EstadoComision.Cancelada).Sum(c => c.MontoComision),
                    Total = g.Sum(c => c.MontoComision),
                    PorcentajePromedio = g.Average(c => c.PorcentajeAplicado)
                })
                .ToListAsync();

            var userIds = datos.Select(d => d.VendedorId).ToList();
            var users = await _context.Users.Where(u => userIds.Contains(u.Id)).ToListAsync();

            vm.PorVendedor = datos.Select(d => new ComisionReportePorVendedor
            {
                VendedorUsuarioId = d.VendedorId,
                VendedorNombre = users.FirstOrDefault(u => u.Id == d.VendedorId)?.NombreCompleto ?? d.VendedorId,
                CantidadCalculos = d.Cantidad,
                TotalPendiente = d.Pendiente,
                TotalPagado = d.Pagado,
                TotalCancelado = d.Cancelado,
                TotalGeneral = d.Total,
                PorcentajePromedio = d.PorcentajePromedio
            }).OrderByDescending(x => x.TotalGeneral).ToList();

            vm.TotalGeneral = vm.PorVendedor.Sum(x => x.TotalGeneral);
            vm.TotalCalculos = vm.PorVendedor.Sum(x => x.CantidadCalculos);

            return vm;
        }
    }
}
