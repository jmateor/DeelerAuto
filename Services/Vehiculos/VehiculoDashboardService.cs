using Facturapro.Data;
using Facturapro.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio que agrega métricas y KPIs ejecutivos para el dashboard de vehículos.
    /// </summary>
    public interface IVehiculoDashboardService
    {
        Task<DashboardVehiculosViewModel> ObtenerMetricasAsync();
    }

    public class VehiculoDashboardService : IVehiculoDashboardService
    {
        private readonly ApplicationDbContext _context;

        public VehiculoDashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardVehiculosViewModel> ObtenerMetricasAsync()
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Fotos)
                .Include(v => v.Gastos)
                .Where(v => v.Activo)
                .ToListAsync();

            var hoy = DateTime.Today;
            var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
            var finMes = inicioMes.AddMonths(1).AddTicks(-1);
            var cultura = new CultureInfo("es-DO");

            // Vehículos actualmente en patio / stock activo
            var vehiculosEnPatio = vehiculos
                .Where(v => v.Estado == "Disponible" || v.Estado == "ListoParaVenta" || v.Estado == "Reservado" || v.Estado == "EnNegociacion" || v.Estado == "Recibido" || v.Estado == "EnCustodia")
                .ToList();

            var totalInventario = vehiculosEnPatio.Count;
            var valorInventario = vehiculosEnPatio.Sum(v => v.PrecioVentaPublico ?? v.PrecioLista ?? v.CostoTotalReal);
            var costoTotalInventario = vehiculosEnPatio.Sum(v => v.CostoTotalReal);

            // Facturas con líneas de vehículos del mes actual
            var facturasMes = await _context.Facturas
                .Include(f => f.Lineas).ThenInclude(l => l.Vehiculo)
                .Include(f => f.Cliente)
                .Where(f => f.FechaEmision >= inicioMes && f.FechaEmision <= finMes && f.Estado != "Anulada")
                .ToListAsync();

            var ingresosDelMes = facturasMes.Sum(f => f.Total);
            var gananciaBrutaDelMes = facturasMes
                .Where(f => f.Lineas != null)
                .SelectMany(f => f.Lineas!)
                .Where(l => l.Vehiculo != null)
                .Sum(l => l.PrecioUnitario - (l.Vehiculo?.CostoTotalReal ?? 0));

            var vendidosDelMes = vehiculos.Count(v => v.FechaVenta.HasValue && v.FechaVenta.Value >= inicioMes);
            var vendidosTotal = vehiculos.Count(v => v.Estado == "Vendido" || v.Estado == "Entregado");

            // Tiempos de rotación en patio
            var tiempoPromedio = vehiculosEnPatio.Any()
                ? (int)vehiculosEnPatio.Average(v => Math.Max(0, (hoy - v.FechaIngreso.Date).TotalDays))
                : 0;

            // Semáforo de Rotación de Stock (Aging)
            int frescoCount = 0, atencionCount = 0, estancadoCount = 0;
            decimal frescoValor = 0, atencionValor = 0, estancadoValor = 0;

            foreach (var v in vehiculosEnPatio)
            {
                var dias = (int)(hoy - v.FechaIngreso.Date).TotalDays;
                var val = v.PrecioVentaPublico ?? v.PrecioLista ?? v.CostoTotalReal;

                if (dias < 30)
                {
                    frescoCount++;
                    frescoValor += val;
                }
                else if (dias <= 60)
                {
                    atencionCount++;
                    atencionValor += val;
                }
                else
                {
                    estancadoCount++;
                    estancadoValor += val;
                }
            }

            // Módulos especializados
            var separacionesActivas = await _context.VehiculoSeparaciones
                .Where(s => s.Estado == "Activa")
                .ToListAsync();

            var garantiasVigentes = await _context.VehiculoGarantias
                .CountAsync(g => g.Estado == "Vigente");

            var reclamosAbiertos = await _context.VehiculoGarantiaReclamos
                .CountAsync(r => r.Estado != "Resuelto" && r.Estado != "Rechazado");

            var testDrivesDelMes = await _context.VehiculoTestDrives
                .CountAsync(t => t.FechaHoraInicio >= inicioMes && t.FechaHoraInicio <= finMes);

            // Distribución por estado
            var distribucion = vehiculosEnPatio
                .GroupBy(v => v.Estado)
                .ToDictionary(g => g.Key, g => g.Count());

            if (vendidosDelMes > 0 && !distribucion.ContainsKey("Vendido"))
            {
                distribucion.Add("Vendido (Mes)", vendidosDelMes);
            }

            // Top modelos cotizados / en patio
            var topModelos = vehiculosEnPatio
                .Where(v => v.Modelo != null)
                .GroupBy(v => $"{v.Marca?.Nombre} {v.Modelo?.Nombre}".Trim())
                .Select(g => new TopModeloItem
                {
                    Nombre = g.Key,
                    Cantidad = g.Count(),
                    Valor = g.Sum(v => v.PrecioVentaPublico ?? v.PrecioLista ?? 0)
                })
                .OrderByDescending(x => x.Cantidad)
                .ThenByDescending(x => x.Valor)
                .Take(6)
                .ToList();

            // Alertas de vehículos estancados (> 60 días en inventario)
            var alertasAntiguedad = vehiculosEnPatio
                .Where(v => (hoy - v.FechaIngreso.Date).TotalDays > 60)
                .OrderByDescending(v => (hoy - v.FechaIngreso.Date).TotalDays)
                .Select(v => new VehiculoAlertaItem
                {
                    Id = v.Id,
                    VehiculoId = v.Id,
                    VIN = v.VIN,
                    Marca = v.Marca?.Nombre ?? "Sin Marca",
                    Modelo = v.Modelo?.Nombre ?? "Sin Modelo",
                    Anio = v.Anio,
                    Estado = v.Estado,
                    DiasEnInventario = (int)(hoy - v.FechaIngreso.Date).TotalDays,
                    CostoReal = v.CostoTotalReal,
                    PrecioVentaPublico = v.PrecioVentaPublico ?? v.PrecioLista,
                    FotoPortada = v.Fotos.OrderByDescending(f => f.EsPortada).FirstOrDefault()?.RutaArchivo
                })
                .Take(10)
                .ToList();

            // Últimas ventas formalizadas
            var ultimasVentas = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas).ThenInclude(l => l.Vehiculo)
                .Where(f => f.Estado != "Anulada" && f.Lineas != null && f.Lineas.Any(l => l.VehiculoId.HasValue))
                .OrderByDescending(f => f.FechaEmision)
                .Take(6)
                .Select(f => new DashboardVentaRecienteItem
                {
                    FacturaId = f.Id,
                    NumeroFactura = f.NumeroFactura,
                    eNCF = f.eNCF,
                    ClienteNombre = f.Cliente != null ? f.Cliente.NombreCompleto : "Cliente General",
                    VehiculoDescripcion = f.Lineas!.FirstOrDefault(l => l.VehiculoId.HasValue)!.NombreItem,
                    VendedorNombre = f.NombreVendedor ?? "Asesor Comercial",
                    TotalVenta = f.Total,
                    FechaVenta = f.FechaEmision
                })
                .ToListAsync();

            // Vehículos destacados en patio
            var vehiculosDestacados = vehiculosEnPatio
                .Where(v => v.Estado == "Disponible" || v.Estado == "ListoParaVenta")
                .OrderByDescending(v => v.PrecioVentaPublico ?? v.PrecioLista ?? 0)
                .Take(4)
                .Select(v => new DashboardVehiculoDestacadoItem
                {
                    Id = v.Id,
                    VIN = v.VIN,
                    Resumen = $"{v.Marca?.Nombre} {v.Modelo?.Nombre}",
                    Marca = v.Marca?.Nombre ?? "Marca",
                    Modelo = v.Modelo?.Nombre ?? "Modelo",
                    Anio = v.Anio,
                    Color = v.Color?.Nombre ?? "N/A",
                    Estado = v.Estado,
                    Kilometraje = v.Kilometraje,
                    Precio = v.PrecioVentaPublico ?? v.PrecioLista ?? 0,
                    PrecioLista = v.PrecioLista,
                    DiasEnPatio = (int)(hoy - v.FechaIngreso.Date).TotalDays,
                    FotoPortada = v.Fotos.OrderByDescending(f => f.EsPortada).FirstOrDefault()?.RutaArchivo
                })
                .ToList();

            // Tendencia de ventas de los últimos 6 meses
            var tendenciaMeses = new List<DashboardTendenciaMensualItem>();
            for (int i = 5; i >= 0; i--)
            {
                var mDate = hoy.AddMonths(-i);
                var mInicio = new DateTime(mDate.Year, mDate.Month, 1);
                var mFin = mInicio.AddMonths(1).AddTicks(-1);

                var facturasMesT = await _context.Facturas
                    .Where(f => f.FechaEmision >= mInicio && f.FechaEmision <= mFin && f.Estado != "Anulada" && _context.FacturaLineas.Any(l => l.FacturaId == f.Id && l.VehiculoId != null))
                    .ToListAsync();

                var mNombre = cultura.DateTimeFormat.GetAbbreviatedMonthName(mDate.Month).ToUpper();

                tendenciaMeses.Add(new DashboardTendenciaMensualItem
                {
                    MesNombre = $"{mNombre} {mDate.Year}",
                    UnidadesVendidas = facturasMesT.Count,
                    MontoFacturado = facturasMesT.Sum(f => f.Total)
                });
            }

            return new DashboardVehiculosViewModel
            {
                TotalInventario = totalInventario,
                Disponibles = vehiculosEnPatio.Count(v => v.Estado == "Disponible"),
                ListosParaVenta = vehiculosEnPatio.Count(v => v.Estado == "ListoParaVenta"),
                Reservados = vehiculosEnPatio.Count(v => v.Estado == "Reservado"),
                EnNegociacion = vehiculosEnPatio.Count(v => v.Estado == "EnNegociacion"),
                Recibidos = vehiculosEnPatio.Count(v => v.Estado == "Recibido"),
                EnCustodia = vehiculosEnPatio.Count(v => v.Estado == "EnCustodia"),
                VendidosDelMes = vendidosDelMes,
                VendidosTotal = vendidosTotal,
                ValorInventario = valorInventario,
                CostoTotalInventario = costoTotalInventario,
                IngresosDelMes = ingresosDelMes,
                GananciaBrutaDelMes = Math.Max(0, gananciaBrutaDelMes),
                TiempoPromedioEnPatioDias = tiempoPromedio,
                AntiguedadPromedioDias = tiempoPromedio,
                StockFrescoCount = frescoCount,
                StockFrescoValor = frescoValor,
                StockAtencionCount = atencionCount,
                StockAtencionValor = atencionValor,
                StockEstancadoCount = estancadoCount,
                StockEstancadoValor = estancadoValor,
                SeparacionesActivasCount = separacionesActivas.Count,
                SeparacionesMontoAbonadoTotal = separacionesActivas.Sum(s => s.MontoAbono),
                GarantiasVigentesCount = garantiasVigentes,
                ReclamosGarantiaAbiertosCount = reclamosAbiertos,
                TestDrivesDelMesCount = testDrivesDelMes,
                DistribucionPorEstado = distribucion,
                TopModelos = topModelos,
                AlertasAntiguedad = alertasAntiguedad,
                UltimasVentas = ultimasVentas,
                VehiculosDestacados = vehiculosDestacados,
                TendenciaVentasMeses = tendenciaMeses
            };
        }
    }
}
