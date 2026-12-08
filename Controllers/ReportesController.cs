using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels.Reportes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class ReportesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ReportesController> _logger;

        public ReportesController(ApplicationDbContext context, ILogger<ReportesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Reportes/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var hoy = DateTime.Today;
            var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
            var inicioAnio = new DateTime(hoy.Year, 1, 1);
            var hace7Dias = hoy.AddDays(-6);
            var mesAnterior = inicioMes.AddMonths(-1);

            var viewModel = new DashboardViewModel();

            // Ventas de hoy
            var inicioHoy = hoy;
            var finHoy = hoy.AddDays(1);
            var facturasHoy = await _context.Facturas
                .Where(f => f.FechaEmision >= inicioHoy && f.FechaEmision < finHoy && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                .ToListAsync();
            viewModel.VentasHoy = facturasHoy.Sum(f => f.Total);
            viewModel.FacturasHoy = facturasHoy.Count;

            // Ventas del mes
            var facturasMes = await _context.Facturas
                .Where(f => f.FechaEmision >= inicioMes && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                .ToListAsync();
            viewModel.VentasMes = facturasMes.Sum(f => f.Total);
            viewModel.FacturasMes = facturasMes.Count;

            // Ventas del año
            var facturasAnio = await _context.Facturas
                .Where(f => f.FechaEmision >= inicioAnio && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                .ToListAsync();
            viewModel.VentasAnio = facturasAnio.Sum(f => f.Total);

            // Totales generales
            viewModel.TotalClientes = await _context.Clientes.CountAsync(c => c.Activo);
            viewModel.TotalProductos = await _context.Productos.CountAsync(p => p.Activo);

            // Variación vs mes anterior
            var facturasMesAnterior = await _context.Facturas
                .Where(f => f.FechaEmision >= mesAnterior && f.FechaEmision < inicioMes
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                .SumAsync(f => (decimal?)f.Total) ?? 0;

            if (facturasMesAnterior > 0)
            {
                viewModel.VariacionVentasMes = ((viewModel.VentasMes - facturasMesAnterior) / facturasMesAnterior) * 100;
            }
            else if (viewModel.VentasMes > 0)
            {
                viewModel.VariacionVentasMes = 100;
            }

            // Ventas últimos 7 días
            viewModel.VentasUltimos7Dias = await GetVentasUltimos7Dias(hace7Dias, hoy);

            // Ventas por mes (últimos 6 meses)
            viewModel.VentasPorMes = await GetVentasPorMes(inicioAnio, inicioMes.AddMonths(1).AddDays(-1));

            // Top 5 productos vendidos
            viewModel.TopProductos = await GetTopProductos(inicioMes, hoy.AddDays(1));

            // Top 5 clientes
            viewModel.TopClientes = await GetTopClientes(inicioMes, hoy.AddDays(1));

            // Facturas por estado
            viewModel.FacturasPorEstado = await GetFacturasPorEstado();

            // Alertas
            viewModel.Alertas = await GetAlertas();

            return View(viewModel);
        }

        // GET: Reportes/Ventas
        public async Task<IActionResult> Ventas(
            DateTime? desde = null,
            DateTime? hasta = null,
            string? tipoECF = null,
            int? clienteId = null,
            string? estadoDGII = null,
            string? usuarioId = null)
        {
            // Establecer fechas por defecto (mes actual)
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var query = _context.Facturas
                .Include(f => f.Cliente)
                .Where(f => f.FechaEmision >= fechaDesde && f.FechaEmision <= fechaHasta)
                .AsQueryable();

            if (!string.IsNullOrEmpty(tipoECF))
                query = query.Where(f => f.TipoECF == tipoECF);

            if (clienteId.HasValue)
                query = query.Where(f => f.ClienteId == clienteId.Value);

            if (!string.IsNullOrEmpty(estadoDGII))
                query = query.Where(f => f.EstadoDGII == estadoDGII);

            if (!string.IsNullOrEmpty(usuarioId))
                query = query.Where(f => f.UsuarioId == usuarioId);

            var facturas = await query.OrderByDescending(f => f.FechaEmision).ToListAsync();

            var viewModel = new ReporteVentasViewModel
            {
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                TipoECF = tipoECF,
                ClienteId = clienteId,
                EstadoDGII = estadoDGII,
                UsuarioId = usuarioId,
                TotalVentas = facturas.Sum(f => f.Total),
                TotalITBIS = facturas.Sum(f => f.MontoITBIS),
                TotalFacturas = facturas.Count,
                PromedioFactura = facturas.Count > 0 ? facturas.Average(f => f.Total) : 0,
                Facturas = facturas.Select(f => new VentaDetalleViewModel
                {
                    FacturaId = f.Id,
                    NumeroFactura = f.NumeroFactura,
                    ENCF = f.eNCF,
                    TipoECF = f.TipoECF ?? "31",
                    TipoECFTexto = GetTipoECFTexto(f.TipoECF),
                    FechaEmision = f.FechaEmision,
                    ClienteNombre = f.Cliente?.Nombre ?? "N/A",
                    ClienteRNC = f.Cliente?.RNC,
                    Subtotal = f.Subtotal,
                    ITBIS = f.MontoITBIS,
                    Total = f.Total,
                    EstadoDGII = f.EstadoDGII ?? "Pendiente"
                }).ToList(),
                VentasPorDia = GetVentasPorDia(facturas),
                VentasPorTipo = GetVentasPorTipo(facturas),
                Clientes = await _context.Clientes
                    .Where(c => c.Activo)
                    .Select(c => new ClienteFilterViewModel
                    {
                        Id = c.Id,
                        Nombre = c.Nombre,
                        RNC = c.RNC
                    })
                    .OrderBy(c => c.Nombre)
                    .ToListAsync()
            };

            // Preparar filtros para la vista
            ViewBag.TiposECF = GetTiposECFSelectList(tipoECF);
            ViewBag.EstadosDGII = GetEstadosDGIISelectList(estadoDGII);
            ViewBag.Clientes = new SelectList(viewModel.Clientes, "Id", "Nombre", clienteId);
            ViewBag.Usuarios = new SelectList(
                await _context.Users
                    .Select(u => new { u.Id, Nombre = u.UserName ?? u.Email ?? "Sin nombre" })
                    .ToListAsync(),
                "Id", "Nombre", usuarioId);

            return View(viewModel);
        }

        // GET: Reportes/Inventario
        public async Task<IActionResult> Inventario(int? categoriaId = null, string? estadoStock = null)
        {
            const int STOCK_MINIMO = 10;

            // Obtener el almacén principal
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);

            List<ProductoInventarioViewModel> productosVm;
            decimal valorInventarioTotal;
            int productosBajoStockCount, productosSinStockCount;

            if (almacen != null)
            {
                var stocksQuery = _context.StocksAlmacen
                    .Include(s => s.Producto).ThenInclude(p => p.Categoria)
                    .Where(s => s.AlmacenId == almacen.Id && s.Producto.Activo);

                if (categoriaId.HasValue)
                    stocksQuery = stocksQuery.Where(s => s.Producto.CategoriaId == categoriaId);

                var stocks = await stocksQuery.ToListAsync();

                if (!string.IsNullOrEmpty(estadoStock))
                {
                    stocks = estadoStock.ToLower() switch
                    {
                        "bajo"      => stocks.Where(s => s.Cantidad <= STOCK_MINIMO && s.Cantidad > 0).ToList(),
                        "sin_stock" => stocks.Where(s => s.Cantidad <= 0).ToList(),
                        _           => stocks
                    };
                }

                valorInventarioTotal = stocks.Sum(s => s.Cantidad * s.Producto.Precio * 0.6m);
                productosBajoStockCount = stocks.Count(s => s.Cantidad <= STOCK_MINIMO && s.Cantidad > 0);
                productosSinStockCount  = stocks.Count(s => s.Cantidad <= 0);

                productosVm = stocks.Select(s => new ProductoInventarioViewModel
                {
                    Id          = s.Producto.Id,
                    Nombre      = s.Producto.Nombre,
                    CodigoBarra = s.Producto.CodigoBarras,
                    Categoria   = s.Producto.Categoria?.Nombre ?? "Sin categoría",
                    StockActual = (int)s.Cantidad,
                    StockMinimo = STOCK_MINIMO,
                    Costo       = s.Producto.Precio * 0.6m,
                    Precio      = s.Producto.Precio
                }).ToList();

                ViewBag.AlmacenNombre = almacen.Nombre;
            }
            else
            {
                // Fallback a stock global si no hay almacén
                var query = _context.Productos.Include(p => p.Categoria).Where(p => p.Activo).AsQueryable();
                if (categoriaId.HasValue) query = query.Where(p => p.CategoriaId == categoriaId);
                var productos = await query.ToListAsync();

                if (!string.IsNullOrEmpty(estadoStock))
                {
                    productos = estadoStock.ToLower() switch
                    {
                        "bajo"      => productos.Where(p => p.Stock <= STOCK_MINIMO && p.Stock > 0).ToList(),
                        "sin_stock" => productos.Where(p => p.Stock <= 0).ToList(),
                        _           => productos
                    };
                }

                valorInventarioTotal    = productos.Sum(p => p.Stock * p.Precio * 0.6m);
                productosBajoStockCount = productos.Count(p => p.Stock <= STOCK_MINIMO && p.Stock > 0);
                productosSinStockCount  = productos.Count(p => p.Stock <= 0);

                productosVm = productos.Select(p => new ProductoInventarioViewModel
                {
                    Id          = p.Id,
                    Nombre      = p.Nombre,
                    CodigoBarra = p.CodigoBarras,
                    Categoria   = p.Categoria?.Nombre ?? "Sin categoría",
                    StockActual = p.Stock,
                    StockMinimo = STOCK_MINIMO,
                    Costo       = p.Precio * 0.6m,
                    Precio      = p.Precio
                }).ToList();

                ViewBag.AlmacenNombre = "Global";
            }

            var viewModel = new ReporteInventarioViewModel
            {
                CategoriaId          = categoriaId,
                EstadoStock          = estadoStock,
                TotalProductos       = productosVm.Count,
                ValorInventarioTotal = valorInventarioTotal,
                ProductosBajoStock   = productosBajoStockCount,
                ProductosSinStock    = productosSinStockCount,
                Productos            = productosVm
            };

            ViewBag.Categorias = new SelectList(
                await _context.Categorias.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", categoriaId);

            return View(viewModel);
        }

        // GET: Reportes/General
        public async Task<IActionResult> General(
            DateTime? desde,
            DateTime? hasta,
            int? clienteId,
            int? categoriaId,
            int? productoId,
            string? ciudad,
            int? anio,
            bool incluirAnuladas = false,
            bool incluirDevoluciones = false,
            string? tipoReporte = null)
        {
            // Establecer fechas por defecto (mes actual)
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today;

            // Si se seleccionó año, usar ese año completo
            if (anio.HasValue)
            {
                fechaDesde = new DateTime(anio.Value, 1, 1);
                fechaHasta = new DateTime(anio.Value, 12, 31);
            }

            var query = _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .AsQueryable();

            // Filtros
            query = query.Where(f => f.FechaEmision >= fechaDesde && f.FechaEmision <= fechaHasta.AddDays(1));

            if (!string.IsNullOrEmpty(tipoReporte) && tipoReporte == "anuladas")
            {
                query = query.Where(f => f.EstadoDGII == "Rechazado" || f.EstadoDGII == "Cancelada");
            }
            else if (!string.IsNullOrEmpty(tipoReporte) && tipoReporte == "devoluciones")
            {
                query = query.Where(f => f.TipoECF == "33" || f.TipoECF == "34");
            }
            else if (!incluirAnuladas)
            {
                query = query.Where(f => f.EstadoDGII != "Rechazado" && f.EstadoDGII != "Cancelada");
            }

            if (clienteId.HasValue)
                query = query.Where(f => f.ClienteId == clienteId.Value);

            // Filtro por categoría - requiere join con productos
            if (categoriaId.HasValue)
            {
                var productosCategoria = await _context.Productos
                    .Where(p => p.CategoriaId == categoriaId.Value)
                    .Select(p => p.Nombre)
                    .ToListAsync();

                query = query.Where(f => f.Lineas!.Any(l => productosCategoria.Contains(l.NombreItem ?? "")));
            }

            // Filtro por producto - busca por nombre en las líneas
            if (productoId.HasValue)
            {
                var producto = await _context.Productos.FindAsync(productoId.Value);
                if (producto != null)
                {
                    query = query.Where(f => f.Lineas!.Any(l => l.NombreItem == producto.Nombre));
                }
            }

            if (!string.IsNullOrEmpty(ciudad))
            {
                query = query.Where(f => f.Cliente != null && f.Cliente.Ciudad == ciudad);
            }

            var facturas = await query.ToListAsync();

            var viewModel = new ReporteGeneralViewModel
            {
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                ClienteId = clienteId,
                CategoriaId = categoriaId,
                ProductoId = productoId,
                Ciudad = ciudad,
                Anio = anio,
                TipoReporte = tipoReporte,
                IncluirAnuladas = incluirAnuladas,
                IncluirDevoluciones = incluirDevoluciones,
                Facturas = facturas.Select(f => new FacturaReporteViewModel
                {
                    FacturaId = f.Id,
                    NumeroFactura = f.NumeroFactura,
                    ENCF = f.eNCF,
                    TipoECF = f.TipoECF ?? "31",
                    TipoECFTexto = GetTipoECFTexto(f.TipoECF),
                    FechaEmision = f.FechaEmision,
                    ClienteNombre = f.Cliente?.Nombre ?? "Consumidor Final",
                    ClienteRNC = f.Cliente?.RNC,
                    ClienteCiudad = f.Cliente?.Ciudad,
                    Subtotal = f.Subtotal,
                    ITBIS = f.MontoITBIS,
                    Descuento = 0,
                    Total = f.Total,
                    EstadoDGII = f.EstadoDGII ?? "Pendiente"
                }).ToList(),
                TotalVentas = facturas.Sum(f => f.Total),
                TotalITBIS = facturas.Sum(f => f.MontoITBIS),
                TotalFacturas = facturas.Count
            };

            // Preparar filtros para la vista
            ViewBag.Clientes = new SelectList(
                await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", clienteId);

            ViewBag.Categorias = new SelectList(
                await _context.Categorias.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", categoriaId);

            ViewBag.Productos = new SelectList(
                await _context.Productos.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync(),
                "Id", "Nombre", productoId);

            ViewBag.Ciudades = new SelectList(
                await _context.Clientes.Where(c => c.Activo && !string.IsNullOrEmpty(c.Ciudad))
                    .Select(c => c.Ciudad!).Distinct().OrderBy(c => c).ToListAsync(),
                null, null, ciudad);

            ViewBag.Anios = await _context.Facturas
                .Select(f => f.FechaEmision.Year)
                .Distinct()
                .OrderByDescending(a => a)
                .ToListAsync();

            return View(viewModel);
        }

        // GET: Reportes/ProductosMasVendidos
        public async Task<IActionResult> ProductosMasVendidos(
            DateTime? desde,
            DateTime? hasta,
            int? categoriaId)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today;

            var lineas = await _context.FacturaLineas
                .Include(l => l.Factura)
                .ThenInclude(f => f!.Cliente)
                .Where(l => l.Factura != null
                    && l.Factura.FechaEmision >= fechaDesde
                    && l.Factura.FechaEmision <= fechaHasta
                    && (l.Factura.EstadoDGII == "Aprobado" || l.Factura.EstadoDGII == "Firmado"))
                .ToListAsync();

            if (categoriaId.HasValue)
            {
                var productosCategoria = await _context.Productos
                    .Where(p => p.CategoriaId == categoriaId.Value)
                    .Select(p => p.Nombre)
                    .ToListAsync();
                lineas = lineas.Where(l => productosCategoria.Contains(l.NombreItem ?? "")).ToList();
            }

            var productosMasVendidos = lineas
                .GroupBy(l => l.NombreItem)
                .Select(g => new ProductosMasVendidosViewModel
                {
                    ProductoId = 0,
                    Nombre = g.Key ?? "Sin nombre",
                    CantidadVendida = g.Sum(l => l.Cantidad),
                    TotalVentas = g.Sum(l => l.MontoItem),
                    NumeroFacturas = g.Select(l => l.FacturaId).Distinct().Count()
                })
                .OrderByDescending(p => p.CantidadVendida)
                .Take(50)
                .ToList();

            ViewBag.Categorias = new SelectList(
                await _context.Categorias.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", categoriaId);

            return View(productosMasVendidos);
        }

        // GET: Reportes/VentasPorCategoria
        public async Task<IActionResult> VentasPorCategoria(
            DateTime? desde,
            DateTime? hasta)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today;

            var facturas = await _context.Facturas
                .Include(f => f.Lineas)
                .Where(f => f.FechaEmision >= fechaDesde
                    && f.FechaEmision <= fechaHasta
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                .ToListAsync();

            var categorias = await _context.Categorias
                .Where(c => c.Activo)
                .ToListAsync();

            var ventasPorCategoria = new List<VentasPorCategoriaViewModel>();
            var totalGeneral = facturas.Sum(f => f.Total);

            foreach (var categoria in categorias)
            {
                var productosCategoria = await _context.Productos
                    .Where(p => p.CategoriaId == categoria.Id)
                    .Select(p => p.Nombre)
                    .ToListAsync();

                var lineasCategoria = facturas
                    .SelectMany(f => f.Lineas ?? Enumerable.Empty<FacturaLinea>())
                    .Where(l => productosCategoria.Contains(l.NombreItem ?? ""))
                    .ToList();

                var totalCategoria = lineasCategoria.Sum(l => l.MontoItem);

                ventasPorCategoria.Add(new VentasPorCategoriaViewModel
                {
                    CategoriaId = categoria.Id,
                    CategoriaNombre = categoria.Nombre,
                    TotalVentas = totalCategoria,
                    CantidadProductos = productosCategoria.Count,
                    Porcentaje = totalGeneral > 0 ? (totalCategoria / totalGeneral) * 100 : 0
                });
            }

            return View(ventasPorCategoria.OrderByDescending(c => c.TotalVentas).ToList());
        }

        // GET: Reportes/VentasPorCiudad
        public async Task<IActionResult> VentasPorCiudad(
            DateTime? desde,
            DateTime? hasta)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today;

            var facturas = await _context.Facturas
                .Include(f => f.Cliente)
                .Where(f => f.FechaEmision >= fechaDesde
                    && f.FechaEmision <= fechaHasta
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado")
                    && f.Cliente != null
                    && !string.IsNullOrEmpty(f.Cliente.Ciudad))
                .ToListAsync();

            var ciudades = facturas
                .Where(f => f.Cliente != null && !string.IsNullOrEmpty(f.Cliente.Ciudad))
                .Select(f => f.Cliente!.Ciudad!)
                .Distinct()
                .ToList();

            var totalGeneral = facturas.Sum(f => f.Total);
            var ventasPorCiudad = new List<VentasPorCiudadViewModel>();

            foreach (var ciudad in ciudades)
            {
                var facturasCiudad = facturas.Where(f => f.Cliente!.Ciudad == ciudad).ToList();

                ventasPorCiudad.Add(new VentasPorCiudadViewModel
                {
                    Ciudad = ciudad,
                    CantidadClientes = facturasCiudad.Select(f => f.ClienteId).Distinct().Count(),
                    CantidadFacturas = facturasCiudad.Count,
                    TotalVentas = facturasCiudad.Sum(f => f.Total),
                    Porcentaje = totalGeneral > 0 ? (facturasCiudad.Sum(f => f.Total) / totalGeneral) * 100 : 0
                });
            }

            return View(ventasPorCiudad.OrderByDescending(c => c.TotalVentas).ToList());
        }

        // GET: Reportes/VentasPorAnio
        public async Task<IActionResult> VentasPorAnio()
        {
            var facturas = await _context.Facturas
                .Where(f => (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                .ToListAsync();

            var ventasPorAnio = facturas
                .GroupBy(f => f.FechaEmision.Year)
                .Select(g => new VentasPorAnioViewModel
                {
                    Anio = g.Key,
                    TotalVentas = g.Sum(f => f.Total),
                    CantidadFacturas = g.Count(),
                    PromedioMensual = g.Sum(f => f.Total) / 12
                })
                .OrderByDescending(v => v.Anio)
                .ToList();

            return View(ventasPorAnio);
        }

        // GET: Reportes/Devoluciones
        public async Task<IActionResult> Devoluciones(
            DateTime? desde,
            DateTime? hasta,
            int? clienteId)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, 1, 1);
            var fechaHasta = hasta ?? DateTime.Today;

            var devoluciones = await _context.Facturas
                .Include(f => f.Cliente)
                .Where(f => f.FechaEmision >= fechaDesde
                    && f.FechaEmision <= fechaHasta
                    && (f.TipoECF == "33" || f.TipoECF == "34"))
                .OrderByDescending(f => f.FechaEmision)
                .ToListAsync();

            if (clienteId.HasValue)
            {
                devoluciones = devoluciones.Where(f => f.ClienteId == clienteId.Value).ToList();
            }

            var viewModel = devoluciones.Select(f => new DevolucionReporteViewModel
            {
                FacturaId = f.Id,
                NumeroFactura = f.NumeroFactura,
                ENCF = f.eNCF,
                FechaEmision = f.FechaEmision,
                ClienteNombre = f.Cliente?.Nombre ?? "Consumidor Final",
                ClienteRNC = f.Cliente?.RNC,
                TotalDevolucion = f.Total
            }).ToList();

            ViewBag.Clientes = new SelectList(
                await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", clienteId);

            return View(viewModel);
        }

        // GET: Reportes/ExportarPDF
        public async Task<IActionResult> ExportarPDF(
            DateTime? desde,
            DateTime? hasta,
            int? clienteId,
            string? tipoReporte)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today;

            var query = _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .Where(f => f.FechaEmision >= fechaDesde && f.FechaEmision <= fechaHasta.AddDays(1));

            if (!string.IsNullOrEmpty(tipoReporte) && tipoReporte == "anuladas")
            {
                query = query.Where(f => f.EstadoDGII == "Rechazado" || f.EstadoDGII == "Cancelada");
            }
            else if (!string.IsNullOrEmpty(tipoReporte) && tipoReporte == "devoluciones")
            {
                query = query.Where(f => f.TipoECF == "33" || f.TipoECF == "34");
            }
            else
            {
                query = query.Where(f => f.EstadoDGII != "Rechazado" && f.EstadoDGII != "Cancelada");
            }

            if (clienteId.HasValue)
                query = query.Where(f => f.ClienteId == clienteId.Value);

            var facturas = await query.OrderByDescending(f => f.FechaEmision).ToListAsync();

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

            var pdfService = new Facturapro.Services.PDF.PdfService();
            var pdfBytes = pdfService.GenerarReportePDF(facturas, empresa, fechaDesde, fechaHasta, tipoReporte);

            var fileName = $"Reporte_{tipoReporte ?? "Ventas"}_{fechaDesde:yyyyMMdd}_{fechaHasta:yyyyMMdd}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
        }

        // GET: Reportes/EstadoResultados
        public async Task<IActionResult> EstadoResultados(int? mes, int? anio)
        {
            var targetAnio = anio ?? DateTime.Today.Year;
            var targetMes = mes ?? DateTime.Today.Month;

            // Facturas aprobadas o firmadas en el mes
            var facturas = await _context.Facturas
                .Include(f => f.Lineas)
                .Where(f => f.FechaEmision.Year == targetAnio && f.FechaEmision.Month == targetMes 
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado") 
                    && (f.TipoECF == "31" || f.TipoECF == "32" || f.TipoECF == "44" || f.TipoECF == "45" || f.TipoECF == "46"))
                .ToListAsync();

            // Notas de crédito en el mes
            var notasCredito = await _context.Facturas
                .Where(f => f.FechaEmision.Year == targetAnio && f.FechaEmision.Month == targetMes 
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado") 
                    && f.TipoECF == "34")
                .ToListAsync();

            // Compras registradas
            var compras = await _context.Compras
                .Where(c => c.FechaCompra.Year == targetAnio && c.FechaCompra.Month == targetMes)
                .ToListAsync();

            var viewModel = new EstadoResultadosViewModel
            {
                Anio = targetAnio,
                Mes = targetMes,
                MesNombre = new System.Globalization.CultureInfo("es-DO").DateTimeFormat.GetMonthName(targetMes).ToUpper(),
                
                // Los ingresos son la suma de facturas menos las notas de crédito
                TotalIngresosVentas = facturas.Sum(f => f.Subtotal) - notasCredito.Sum(nc => nc.Subtotal),
                TotalIngresosOtros = 0, // A futuro
                
                // Mapear gastos basado en TipoGasto de compras (02=Gastos Personal, 03=Trabajo/Suministro, 09=Gastos Financieros, etc)
                CostoVentas = compras.Where(c => c.TipoGasto == "08" || c.TipoGasto == "11").Sum(c => c.MontoServicios + c.MontoBienes),
                GastosOperativos = compras.Where(c => c.TipoGasto == "01" || c.TipoGasto == "03" || c.TipoGasto == "04" || c.TipoGasto == "06").Sum(c => c.MontoServicios + c.MontoBienes),
                GastosNomina = compras.Where(c => c.TipoGasto == "02").Sum(c => c.MontoServicios + c.MontoBienes),
                GastosFinancieros = compras.Where(c => c.TipoGasto == "09" || c.TipoGasto == "10").Sum(c => c.MontoServicios + c.MontoBienes),
                OtrosGastos = compras.Where(c => c.TipoGasto != "08" && c.TipoGasto != "11" && c.TipoGasto != "01" && c.TipoGasto != "03" && c.TipoGasto != "04" && c.TipoGasto != "06" && c.TipoGasto != "02" && c.TipoGasto != "09" && c.TipoGasto != "10").Sum(c => c.MontoServicios + c.MontoBienes)
            };

            // Detalle Ingresos
            viewModel.DetalleIngresos.Add(new DetalleCuenta { Concepto = "Ventas de Bienes y Servicios", Monto = facturas.Sum(f => f.Subtotal), Categoria = "Ingreso Operativo" });
            if(notasCredito.Any())
                viewModel.DetalleIngresos.Add(new DetalleCuenta { Concepto = "Devoluciones sobre Ventas", Monto = -notasCredito.Sum(nc => nc.Subtotal), Categoria = "Deducción de Ingreso" });

            // Detalle Egresos
            foreach(var c in compras.GroupBy(x => x.TipoGasto))
            {
                var nombreGasto = c.Key switch {
                    "01" => "Honorarios por Servicios",
                    "02" => "Sueldos y Salarios",
                    "03" => "Gastos de Representación",
                    "04" => "Arrendamientos",
                    "05" => "Gastos de Depreciación",
                    "06" => "Gastos por Trabajos/Suministros",
                    "07" => "Primas de Seguros",
                    "08" => "Telecomunicaciones",
                    "09" => "Gastos Financieros",
                    "10" => "Gastos Extraordinarios",
                    "11" => "Compras y Gastos al Exterior",
                    _ => "Otros Gastos"
                };
                viewModel.DetalleEgresos.Add(new DetalleCuenta { Concepto = nombreGasto, Monto = c.Sum(x => x.MontoServicios + x.MontoBienes), Categoria = "Gasto" });
            }

            ViewBag.Meses = new SelectList(Enumerable.Range(1, 12).Select(i => new { Value = i, Text = new System.Globalization.CultureInfo("es-DO").DateTimeFormat.GetMonthName(i) }), "Value", "Text", targetMes);
            ViewBag.Anios = new SelectList(Enumerable.Range(DateTime.Today.Year - 5, 6).OrderByDescending(i => i), targetAnio);

            return View(viewModel);
        }

        // ==============================
        // REPORTES AVANZADOS - FASE 4
        // ==============================

        // GET: Reportes/CierresCaja
        public async Task<IActionResult> CierresCaja(string? usuarioId, DateTime? desde, DateTime? hasta)
        {
            var fechaDesde = desde ?? DateTime.Today.AddMonths(-1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var query = _context.SesionesCaja
                .Where(s => s.FechaApertura >= fechaDesde && s.FechaApertura <= fechaHasta)
                .AsQueryable();

            if (!string.IsNullOrEmpty(usuarioId))
                query = query.Where(s => s.UsuarioId == usuarioId);

            var sesiones = await query.OrderByDescending(s => s.FechaApertura).ToListAsync();

            var usuarios = await _context.Users
                .Select(u => new { u.Id, u.UserName })
                .ToListAsync();

            var viewModel = new List<CierreCajaHistorialViewModel>();

            foreach (var sesion in sesiones)
            {
                var facturasSesion = await _context.Facturas
                    .Where(f => f.SesionCajaId == sesion.Id && f.Estado == "Pagada")
                    .ToListAsync();

                var usuario = usuarios.FirstOrDefault(u => u.Id == sesion.UsuarioId);

                viewModel.Add(new CierreCajaHistorialViewModel
                {
                    SesionId = sesion.Id,
                    UsuarioNombre = usuario?.UserName ?? "Sistema",
                    FechaApertura = sesion.FechaApertura,
                    FechaCierre = sesion.FechaCierre,
                    MontoInicial = sesion.MontoInicial,
                    MontoFinalCalculado = sesion.MontoFinalCalculado,
                    MontoFinalDeclarado = sesion.MontoFinalDeclarado,
                    Diferencia = sesion.Diferencia,
                    Estado = sesion.Estado,
                    CantidadFacturas = facturasSesion.Count,
                    TotalVentas = facturasSesion.Sum(f => f.Total),
                    Notas = sesion.Notas
                });
            }

            ViewBag.Usuarios = new SelectList(
                usuarios.Select(u => new { Id = u.Id, Nombre = u.UserName }),
                "Id", "Nombre", usuarioId);

            return View(viewModel);
        }

        // GET: Reportes/DetalleCierre/5
        public async Task<IActionResult> DetalleCierre(int id)
        {
            var sesion = await _context.SesionesCaja.FindAsync(id);
            if (sesion == null) return NotFound();

            var usuario = await _context.Users.FirstOrDefaultAsync(u => u.Id == sesion.UsuarioId);

            var facturasSesion = await _context.Facturas
                .Include(f => f.Cliente)
                .Where(f => f.SesionCajaId == sesion.Id && f.Estado == "Pagada")
                .OrderByDescending(f => f.FechaEmision)
                .ToListAsync();

            var ventasEfectivo = facturasSesion.Sum(f => f.MontoEfectivo);
            var ventasTarjeta = facturasSesion.Sum(f => f.MontoTarjeta);
            var ventasTransferencia = facturasSesion.Sum(f => f.MontoTransferencia);

            var vm = new DetalleCierreViewModel
            {
                SesionId = sesion.Id,
                UsuarioNombre = usuario?.UserName ?? "Sistema",
                FechaApertura = sesion.FechaApertura,
                FechaCierre = sesion.FechaCierre,
                MontoInicial = sesion.MontoInicial,
                VentasEfectivo = ventasEfectivo,
                VentasTarjeta = ventasTarjeta,
                VentasTransferencia = ventasTransferencia,
                TotalVentas = facturasSesion.Sum(f => f.Total),
                CantidadTransacciones = facturasSesion.Count,
                MontoFinalCalculado = sesion.MontoFinalCalculado,
                MontoFinalDeclarado = sesion.MontoFinalDeclarado,
                Diferencia = sesion.Diferencia,
                Estado = sesion.Estado,
                Notas = sesion.Notas,
                FacturasSesion = facturasSesion.Select(f => new VentaDetalleViewModel
                {
                    FacturaId = f.Id,
                    NumeroFactura = f.NumeroFactura,
                    ENCF = f.eNCF,
                    TipoECF = f.TipoECF ?? "31",
                    TipoECFTexto = GetTipoECFTexto(f.TipoECF),
                    FechaEmision = f.FechaEmision,
                    ClienteNombre = f.Cliente?.Nombre ?? "Consumidor Final",
                    ClienteRNC = f.Cliente?.RNC,
                    Subtotal = f.Subtotal,
                    ITBIS = f.MontoITBIS,
                    Total = f.Total,
                    EstadoDGII = f.EstadoDGII ?? "Pendiente"
                }).ToList()
            };

            return View(vm);
        }

        // GET: Reportes/VentasPorUsuario
        public async Task<IActionResult> VentasPorUsuario(DateTime? desde, DateTime? hasta, string? usuarioId)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var query = _context.Facturas
                .Where(f => f.FechaEmision >= fechaDesde && f.FechaEmision <= fechaHasta
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado" || f.Estado == "Pagada"))
                .AsQueryable();

            if (!string.IsNullOrEmpty(usuarioId))
                query = query.Where(f => f.UsuarioId == usuarioId);

            var facturas = await query.ToListAsync();

            var usuarios = await _context.Users
                .Select(u => new { u.Id, u.UserName })
                .ToListAsync();

            var reporte = facturas
                .GroupBy(f => f.UsuarioId ?? "SIN_USUARIO")
                .Select(g =>
                {
                    var usuario = usuarios.FirstOrDefault(u => u.Id == g.Key);
                    return new ReportePorUsuarioViewModel
                    {
                        UsuarioId = g.Key,
                        NombreUsuario = usuario?.UserName ?? g.First().NombreVendedor ?? "Sistema",
                        CantidadFacturas = g.Count(),
                        TotalVentas = g.Sum(f => f.Total),
                        TotalEfectivo = g.Sum(f => f.MontoEfectivo),
                        TotalTarjeta = g.Sum(f => f.MontoTarjeta),
                        TotalTransferencia = g.Sum(f => f.MontoTransferencia),
                        TotalCheque = g.Sum(f => f.MontoCheque),
                        TotalCredito = g.Where(f => f.TipoPago == 2).Sum(f => f.Total)
                    };
                })
                .OrderByDescending(r => r.TotalVentas)
                .ToList();

            ViewBag.Usuarios = new SelectList(
                usuarios.Select(u => new { Id = u.Id, Nombre = u.UserName }),
                "Id", "Nombre", usuarioId);

            return View(reporte);
        }

        // GET: Reportes/VentasPorProducto
        public async Task<IActionResult> VentasPorProducto(DateTime? desde, DateTime? hasta, int? productoId, int? categoriaId)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var lineas = await _context.FacturaLineas
                .Include(l => l.Factura)
                .Where(l => l.Factura != null
                    && l.Factura.FechaEmision >= fechaDesde
                    && l.Factura.FechaEmision <= fechaHasta
                    && (l.Factura.EstadoDGII == "Aprobado" || l.Factura.EstadoDGII == "Firmado" || l.Factura.Estado == "Pagada"))
                .AsNoTracking()
                .ToListAsync();

            var productos = await _context.Productos
                .Where(p => p.Activo)
                .AsNoTracking()
                .ToListAsync();

            // Mapear líneas a productos por nombre
            var reporte = lineas
                .GroupBy(l => l.NombreItem ?? "Sin nombre")
                .Select(g =>
                {
                    var producto = productos.FirstOrDefault(p => p.Nombre == g.Key);
                    return new ReportePorProductoViewModel
                    {
                        ProductoId = producto?.Id ?? 0,
                        Nombre = g.Key,
                        Codigo = producto?.Codigo,
                        CantidadVendida = g.Sum(l => l.Cantidad),
                        TotalVentas = g.Sum(l => l.MontoItem),
                        TotalITBIS = g.Sum(l => l.MontoITBIS),
                        CantidadFacturas = g.Select(l => l.FacturaId).Distinct().Count(),
                        StockActual = producto?.Stock ?? 0
                    };
                })
                .OrderByDescending(r => r.TotalVentas)
                .ToList();

            if (categoriaId.HasValue)
            {
                var productosCategoria = productos.Where(p => p.CategoriaId == categoriaId.Value).Select(p => p.Nombre).ToList();
                reporte = reporte.Where(r => productosCategoria.Contains(r.Nombre)).ToList();
            }

            if (productoId.HasValue)
            {
                var producto = productos.FirstOrDefault(p => p.Id == productoId.Value);
                if (producto != null)
                    reporte = reporte.Where(r => r.Nombre == producto.Nombre).ToList();
            }

            ViewBag.Categorias = new SelectList(
                await _context.Categorias.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id", "Nombre", categoriaId);

            ViewBag.Productos = new SelectList(
                productos.OrderBy(p => p.Nombre),
                "Id", "Nombre", productoId);

            return View(reporte);
        }

        // GET: Reportes/VentasPorMetodoPago
        public async Task<IActionResult> VentasPorMetodoPago(DateTime? desde, DateTime? hasta)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var facturas = await _context.Facturas
                .Where(f => f.FechaEmision >= fechaDesde && f.FechaEmision <= fechaHasta
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado" || f.Estado == "Pagada"))
                .AsNoTracking()
                .ToListAsync();

            var totalGeneral = facturas.Sum(f => f.Total);
            if (totalGeneral == 0) totalGeneral = 1;

            var metodos = new List<ReportePorMetodoPagoViewModel>
            {
                new ReportePorMetodoPagoViewModel
                {
                    MetodoPago = "Efectivo",
                    MetodoPagoTexto = "Efectivo",
                    CantidadTransacciones = facturas.Count(f => f.MontoEfectivo > 0),
                    MontoTotal = facturas.Sum(f => f.MontoEfectivo),
                    Porcentaje = (facturas.Sum(f => f.MontoEfectivo) / totalGeneral) * 100
                },
                new ReportePorMetodoPagoViewModel
                {
                    MetodoPago = "Tarjeta",
                    MetodoPagoTexto = "Tarjeta de Crédito/Débito",
                    CantidadTransacciones = facturas.Count(f => f.MontoTarjeta > 0),
                    MontoTotal = facturas.Sum(f => f.MontoTarjeta),
                    Porcentaje = (facturas.Sum(f => f.MontoTarjeta) / totalGeneral) * 100
                },
                new ReportePorMetodoPagoViewModel
                {
                    MetodoPago = "Transferencia",
                    MetodoPagoTexto = "Transferencia Bancaria",
                    CantidadTransacciones = facturas.Count(f => f.MontoTransferencia > 0),
                    MontoTotal = facturas.Sum(f => f.MontoTransferencia),
                    Porcentaje = (facturas.Sum(f => f.MontoTransferencia) / totalGeneral) * 100
                },
                new ReportePorMetodoPagoViewModel
                {
                    MetodoPago = "Cheque",
                    MetodoPagoTexto = "Cheque",
                    CantidadTransacciones = facturas.Count(f => f.MontoCheque > 0),
                    MontoTotal = facturas.Sum(f => f.MontoCheque),
                    Porcentaje = (facturas.Sum(f => f.MontoCheque) / totalGeneral) * 100
                },
                new ReportePorMetodoPagoViewModel
                {
                    MetodoPago = "Credito",
                    MetodoPagoTexto = "Crédito / Por Cobrar",
                    CantidadTransacciones = facturas.Count(f => f.TipoPago == 2),
                    MontoTotal = facturas.Where(f => f.TipoPago == 2).Sum(f => f.Total),
                    Porcentaje = (facturas.Where(f => f.TipoPago == 2).Sum(f => f.Total) / totalGeneral) * 100
                }
            };

            return View(metodos);
        }

        // GET: Reportes/BalanceMensual
        public async Task<IActionResult> BalanceMensual(int? mes, int? anio)
        {
            var targetAnio = anio ?? DateTime.Today.Year;
            var targetMes = mes ?? DateTime.Today.Month;

            var facturas = await _context.Facturas
                .Where(f => f.FechaEmision.Year == targetAnio && f.FechaEmision.Month == targetMes
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado" || f.Estado == "Pagada")
                    && (f.TipoECF == "31" || f.TipoECF == "32" || f.TipoECF == "44" || f.TipoECF == "45" || f.TipoECF == "46"))
                .ToListAsync();

            var notasCredito = await _context.Facturas
                .Where(f => f.FechaEmision.Year == targetAnio && f.FechaEmision.Month == targetMes
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado")
                    && f.TipoECF == "34")
                .ToListAsync();

            var compras = await _context.Compras
                .Where(c => c.FechaCompra.Year == targetAnio && c.FechaCompra.Month == targetMes)
                .ToListAsync();

            var totalVentas = facturas.Sum(f => f.Total) - notasCredito.Sum(nc => nc.Total);
            var totalCompras = compras.Sum(c => c.MontoServicios + c.MontoBienes);
            var totalGastos = compras.Where(c => c.TipoGasto != "08" && c.TipoGasto != "11")
                .Sum(c => c.MontoServicios + c.MontoBienes);

            var vm = new ReporteBalanceViewModel
            {
                Anio = targetAnio,
                Mes = targetMes,
                MesNombre = new System.Globalization.CultureInfo("es-DO").DateTimeFormat.GetMonthName(targetMes).ToUpper(),
                TotalVentas = totalVentas,
                TotalCompras = totalCompras,
                TotalGastos = totalGastos
            };

            ViewBag.Meses = new SelectList(
                Enumerable.Range(1, 12).Select(i => new { Value = i, Text = new System.Globalization.CultureInfo("es-DO").DateTimeFormat.GetMonthName(i) }),
                "Value", "Text", targetMes);

            ViewBag.Anios = new SelectList(
                Enumerable.Range(DateTime.Today.Year - 5, 6).OrderByDescending(i => i),
                targetAnio);

            return View(vm);
        }

        // GET: Reportes/ReporteCombinado
        public async Task<IActionResult> ReporteCombinado(FiltroReporteViewModel? filtro)
        {
            filtro ??= new FiltroReporteViewModel
            {
                Desde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
                Hasta = DateTime.Today.AddDays(1).AddSeconds(-1)
            };

            var query = _context.Facturas
                .Include(f => f.Cliente)
                .Where(f => f.FechaEmision >= filtro.Desde && f.FechaEmision <= filtro.Hasta)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrEmpty(filtro.UsuarioId))
                query = query.Where(f => f.UsuarioId == filtro.UsuarioId);

            if (filtro.ClienteId.HasValue)
                query = query.Where(f => f.ClienteId == filtro.ClienteId.Value);

            if (!string.IsNullOrEmpty(filtro.TipoECF))
                query = query.Where(f => f.TipoECF == filtro.TipoECF);

            if (!string.IsNullOrEmpty(filtro.EstadoDGII))
                query = query.Where(f => f.EstadoDGII == filtro.EstadoDGII);

            if (!string.IsNullOrEmpty(filtro.MetodoPago))
            {
                query = filtro.MetodoPago.ToLower() switch
                {
                    "efectivo" => query.Where(f => f.MontoEfectivo > 0),
                    "tarjeta" => query.Where(f => f.MontoTarjeta > 0),
                    "transferencia" => query.Where(f => f.MontoTransferencia > 0),
                    "cheque" => query.Where(f => f.MontoCheque > 0),
                    "credito" => query.Where(f => f.TipoPago == 2),
                    _ => query
                };
            }

            var facturas = await query.OrderByDescending(f => f.FechaEmision).Take(500).ToListAsync();

            var vm = new ReporteCombinadoViewModel
            {
                Filtros = filtro,
                Facturas = facturas.Select(f => new VentaDetalleViewModel
                {
                    FacturaId = f.Id,
                    NumeroFactura = f.NumeroFactura,
                    ENCF = f.eNCF,
                    TipoECF = f.TipoECF ?? "31",
                    TipoECFTexto = GetTipoECFTexto(f.TipoECF),
                    FechaEmision = f.FechaEmision,
                    ClienteNombre = f.Cliente?.Nombre ?? "Consumidor Final",
                    ClienteRNC = f.Cliente?.RNC,
                    Subtotal = f.Subtotal,
                    ITBIS = f.MontoITBIS,
                    Total = f.Total,
                    EstadoDGII = f.EstadoDGII ?? "Pendiente"
                }).ToList(),
                TotalVentas = facturas.Sum(f => f.Total),
                TotalITBIS = facturas.Sum(f => f.MontoITBIS),
                TotalFacturas = facturas.Count,
                Clientes = await _context.Clientes
                    .Where(c => c.Activo)
                    .Select(c => new ClienteFilterViewModel { Id = c.Id, Nombre = c.Nombre, RNC = c.RNC })
                    .OrderBy(c => c.Nombre)
                    .ToListAsync(),
                Usuarios = await _context.Users
                    .Select(u => new UsuarioFilterViewModel { Id = u.Id, Nombre = u.UserName ?? u.Email ?? u.Id })
                    .ToListAsync(),
                Productos = await _context.Productos
                    .Where(p => p.Activo)
                    .Select(p => new ProductoFilterViewModel { Id = p.Id, Nombre = p.Nombre })
                    .OrderBy(p => p.Nombre)
                    .ToListAsync()
            };

            ViewBag.TiposECF = GetTiposECFSelectList(filtro.TipoECF);
            ViewBag.EstadosDGII = GetEstadosDGIISelectList(filtro.EstadoDGII);
            ViewBag.MetodosPago = new SelectList(new[]
            {
                new { Value = "", Text = "Todos" },
                new { Value = "Efectivo", Text = "Efectivo" },
                new { Value = "Tarjeta", Text = "Tarjeta" },
                new { Value = "Transferencia", Text = "Transferencia" },
                new { Value = "Cheque", Text = "Cheque" },
                new { Value = "Credito", Text = "Crédito" }
            }, "Value", "Text", filtro.MetodoPago);

            return View(vm);
        }

        // ==============================
        // DESCARGAS PDF
        // ==============================

        public async Task<IActionResult> DescargarVentasPorUsuarioPDF(DateTime? desde, DateTime? hasta, string? usuarioId)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var query = _context.Facturas
                .Where(f => f.FechaEmision >= fechaDesde && f.FechaEmision <= fechaHasta
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado" || f.Estado == "Pagada"))
                .AsQueryable();
            if (!string.IsNullOrEmpty(usuarioId)) query = query.Where(f => f.UsuarioId == usuarioId);

            var facturas = await query.ToListAsync();
            var usuarios = await _context.Users.Select(u => new { u.Id, u.UserName }).ToListAsync();

            var columnas = new List<string> { "Usuario", "Facturas", "Ventas", "Efectivo", "Tarjeta", "Transferencia", "Cheque", "Crédito", "Promedio" };
            var filas = facturas.GroupBy(f => f.UsuarioId ?? "SIN_USUARIO").Select(g =>
            {
                var u = usuarios.FirstOrDefault(x => x.Id == g.Key);
                return new List<string>
                {
                    u?.UserName ?? g.First().NombreVendedor ?? "Sistema",
                    g.Count().ToString("N0"),
                    g.Sum(f => f.Total).ToString("C2"),
                    g.Sum(f => f.MontoEfectivo).ToString("C2"),
                    g.Sum(f => f.MontoTarjeta).ToString("C2"),
                    g.Sum(f => f.MontoTransferencia).ToString("C2"),
                    g.Sum(f => f.MontoCheque).ToString("C2"),
                    g.Where(f => f.TipoPago == 2).Sum(f => f.Total).ToString("C2"),
                    (g.Count() > 0 ? g.Sum(f => f.Total) / g.Count() : 0).ToString("C2")
                };
            }).ToList();

            var totales = new Dictionary<string, string>
            {
                { "Total Facturas", facturas.Count.ToString("N0") },
                { "Total Ventas", facturas.Sum(f => f.Total).ToString("C2") }
            };

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var pdf = new Facturapro.Services.PDF.PdfService();
            var bytes = pdf.GenerarReporteTabularPDF("Reporte de Ventas por Usuario", $"Período: {fechaDesde:dd/MM/yyyy} - {fechaHasta:dd/MM/yyyy}", empresa, columnas, filas, totales);
            return File(bytes, "application/pdf", $"VentasPorUsuario_{fechaDesde:yyyyMMdd}_{fechaHasta:yyyyMMdd}.pdf");
        }

        public async Task<IActionResult> DescargarVentasPorProductoPDF(DateTime? desde, DateTime? hasta, int? productoId, int? categoriaId)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var lineas = await _context.FacturaLineas
                .Include(l => l.Factura)
                .Where(l => l.Factura != null && l.Factura.FechaEmision >= fechaDesde && l.Factura.FechaEmision <= fechaHasta)
                .AsNoTracking().ToListAsync();

            var productos = await _context.Productos.Where(p => p.Activo).AsNoTracking().ToListAsync();

            var filas = lineas.GroupBy(l => l.NombreItem ?? "Sin nombre").Select(g =>
            {
                var p = productos.FirstOrDefault(x => x.Nombre == g.Key);
                return new List<string>
                {
                    g.Key,
                    g.Sum(l => l.Cantidad).ToString("N2"),
                    g.Sum(l => l.MontoItem).ToString("C2"),
                    g.Sum(l => l.MontoITBIS).ToString("C2"),
                    (p?.Stock ?? 0).ToString("N0")
                };
            }).ToList();

            var columnas = new List<string> { "Producto", "Cantidad Vendida", "Total Ventas", "ITBIS", "Stock Actual" };
            var totales = new Dictionary<string, string>
            {
                { "Total Líneas", lineas.Count.ToString("N0") },
                { "Total Ventas", lineas.Sum(l => l.MontoItem).ToString("C2") }
            };

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var pdf = new Facturapro.Services.PDF.PdfService();
            var bytes = pdf.GenerarReporteTabularPDF("Reporte de Ventas por Producto", $"Período: {fechaDesde:dd/MM/yyyy} - {fechaHasta:dd/MM/yyyy}", empresa, columnas, filas, totales);
            return File(bytes, "application/pdf", $"VentasPorProducto_{fechaDesde:yyyyMMdd}_{fechaHasta:yyyyMMdd}.pdf");
        }

        public async Task<IActionResult> DescargarCierresCajaPDF(string? usuarioId, DateTime? desde, DateTime? hasta)
        {
            var fechaDesde = desde ?? DateTime.Today.AddMonths(-1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var query = _context.SesionesCaja.Where(s => s.FechaApertura >= fechaDesde && s.FechaApertura <= fechaHasta).AsQueryable();
            if (!string.IsNullOrEmpty(usuarioId)) query = query.Where(s => s.UsuarioId == usuarioId);

            var sesiones = await query.OrderByDescending(s => s.FechaApertura).ToListAsync();
            var usuarios = await _context.Users.Select(u => new { u.Id, u.UserName }).ToListAsync();

            var columnas = new List<string> { "ID", "Usuario", "Apertura", "Cierre", "Inicial", "Calculado", "Declarado", "Diferencia", "Facturas", "Ventas", "Estado" };
            var filas = sesiones.Select(s =>
            {
                var u = usuarios.FirstOrDefault(x => x.Id == s.UsuarioId);
                var facturasCount = _context.Facturas.Count(f => f.SesionCajaId == s.Id && f.Estado == "Pagada");
                var totalVentas = _context.Facturas.Where(f => f.SesionCajaId == s.Id && f.Estado == "Pagada").Sum(f => (decimal?)f.Total) ?? 0;
                return new List<string>
                {
                    s.Id.ToString(),
                    u?.UserName ?? "Sistema",
                    s.FechaApertura.ToString("dd/MM/yyyy HH:mm"),
                    s.FechaCierre?.ToString("dd/MM/yyyy HH:mm") ?? "—",
                    s.MontoInicial.ToString("C2"),
                    s.MontoFinalCalculado.ToString("C2"),
                    s.MontoFinalDeclarado?.ToString("C2") ?? "—",
                    s.Diferencia?.ToString("C2") ?? "—",
                    facturasCount.ToString("N0"),
                    totalVentas.ToString("C2"),
                    s.Estado
                };
            }).ToList();

            var totales = new Dictionary<string, string>
            {
                { "Total Sesiones", sesiones.Count.ToString("N0") },
                { "Ventas Totales", sesiones.Sum(s => _context.Facturas.Where(f => f.SesionCajaId == s.Id && f.Estado == "Pagada").Sum(f => (decimal?)f.Total) ?? 0).ToString("C2") }
            };

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var pdf = new Facturapro.Services.PDF.PdfService();
            var bytes = pdf.GenerarReporteTabularPDF("Reporte de Cierres de Caja", $"Período: {fechaDesde:dd/MM/yyyy} - {fechaHasta:dd/MM/yyyy}", empresa, columnas, filas, totales);
            return File(bytes, "application/pdf", $"CierresCaja_{fechaDesde:yyyyMMdd}_{fechaHasta:yyyyMMdd}.pdf");
        }

        public async Task<IActionResult> DescargarBalanceMensualPDF(int? mes, int? anio)
        {
            var targetAnio = anio ?? DateTime.Today.Year;
            var targetMes = mes ?? DateTime.Today.Month;
            var mesNombre = new System.Globalization.CultureInfo("es-DO").DateTimeFormat.GetMonthName(targetMes).ToUpper();

            var facturas = await _context.Facturas
                .Where(f => f.FechaEmision.Year == targetAnio && f.FechaEmision.Month == targetMes
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado" || f.Estado == "Pagada"))
                .ToListAsync();

            var notasCredito = await _context.Facturas
                .Where(f => f.FechaEmision.Year == targetAnio && f.FechaEmision.Month == targetMes && f.TipoECF == "34")
                .ToListAsync();

            var compras = await _context.Compras
                .Where(c => c.FechaCompra.Year == targetAnio && c.FechaCompra.Month == targetMes)
                .ToListAsync();

            var totalVentas = facturas.Sum(f => f.Total) - notasCredito.Sum(nc => nc.Total);
            var totalCompras = compras.Sum(c => c.MontoServicios + c.MontoBienes);
            var totalGastos = compras.Where(c => c.TipoGasto != "08" && c.TipoGasto != "11").Sum(c => c.MontoServicios + c.MontoBienes);

            var columnas = new List<string> { "Concepto", "Monto" };
            var filas = new List<List<string>>
            {
                new List<string> { "Ventas de Bienes y Servicios", totalVentas.ToString("C2") },
                new List<string> { "Notas de Crédito", (-notasCredito.Sum(nc => nc.Total)).ToString("C2") },
                new List<string> { "Compras / Inventario", (-totalCompras).ToString("C2") },
                new List<string> { "Gastos Operativos", (-totalGastos).ToString("C2") },
                new List<string> { "UTILIDAD BRUTA", (totalVentas - totalCompras).ToString("C2") },
                new List<string> { "BALANCE NETO", (totalVentas - totalCompras - totalGastos).ToString("C2") }
            };

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var pdf = new Facturapro.Services.PDF.PdfService();
            var bytes = pdf.GenerarReporteTabularPDF("Balance Mensual", $"{mesNombre} {targetAnio}", empresa, columnas, filas);
            return File(bytes, "application/pdf", $"Balance_{targetAnio}_{targetMes:D2}.pdf");
        }

        public async Task<IActionResult> DescargarReporteCombinadoPDF(FiltroReporteViewModel? filtro)
        {
            filtro ??= new FiltroReporteViewModel
            {
                Desde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
                Hasta = DateTime.Today.AddDays(1).AddSeconds(-1)
            };

            var query = _context.Facturas
                .Include(f => f.Cliente)
                .Where(f => f.FechaEmision >= filtro.Desde && f.FechaEmision <= filtro.Hasta)
                .AsNoTracking().AsQueryable();

            if (!string.IsNullOrEmpty(filtro.UsuarioId)) query = query.Where(f => f.UsuarioId == filtro.UsuarioId);
            if (filtro.ClienteId.HasValue) query = query.Where(f => f.ClienteId == filtro.ClienteId.Value);
            if (!string.IsNullOrEmpty(filtro.TipoECF)) query = query.Where(f => f.TipoECF == filtro.TipoECF);
            if (!string.IsNullOrEmpty(filtro.EstadoDGII)) query = query.Where(f => f.EstadoDGII == filtro.EstadoDGII);
            if (!string.IsNullOrEmpty(filtro.MetodoPago))
            {
                query = filtro.MetodoPago.ToLower() switch
                {
                    "efectivo" => query.Where(f => f.MontoEfectivo > 0),
                    "tarjeta" => query.Where(f => f.MontoTarjeta > 0),
                    "transferencia" => query.Where(f => f.MontoTransferencia > 0),
                    "cheque" => query.Where(f => f.MontoCheque > 0),
                    "credito" => query.Where(f => f.TipoPago == 2),
                    _ => query
                };
            }

            var facturas = await query.OrderByDescending(f => f.FechaEmision).Take(500).ToListAsync();

            var columnas = new List<string> { "Fecha", "Factura", "e-CF", "Cliente", "Subtotal", "ITBIS", "Total", "Estado DGII" };
            var filas = facturas.Select(f => new List<string>
            {
                f.FechaEmision.ToString("dd/MM/yyyy"),
                f.NumeroFactura,
                f.eNCF ?? "—",
                f.Cliente?.Nombre ?? "Consumidor Final",
                f.Subtotal.ToString("C2"),
                f.MontoITBIS.ToString("C2"),
                f.Total.ToString("C2"),
                f.EstadoDGII ?? "Pendiente"
            }).ToList();

            var totales = new Dictionary<string, string>
            {
                { "Total Facturas", facturas.Count.ToString("N0") },
                { "Total Ventas", facturas.Sum(f => f.Total).ToString("C2") },
                { "Total ITBIS", facturas.Sum(f => f.MontoITBIS).ToString("C2") }
            };

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var pdf = new Facturapro.Services.PDF.PdfService();
            var bytes = pdf.GenerarReporteTabularPDF("Reporte Combinado", $"Período: {filtro.Desde:dd/MM/yyyy} - {filtro.Hasta:dd/MM/yyyy}", empresa, columnas, filas, totales);
            return File(bytes, "application/pdf", $"ReporteCombinado_{filtro.Desde:yyyyMMdd}_{filtro.Hasta:yyyyMMdd}.pdf");
        }

        public async Task<IActionResult> DescargarVentasPDF(
            DateTime? desde = null,
            DateTime? hasta = null,
            string? tipoECF = null,
            int? clienteId = null,
            string? estadoDGII = null,
            string? usuarioId = null)
        {
            var fechaDesde = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fechaHasta = hasta ?? DateTime.Today.AddDays(1).AddSeconds(-1);

            var query = _context.Facturas
                .Include(f => f.Cliente)
                .Where(f => f.FechaEmision >= fechaDesde && f.FechaEmision <= fechaHasta)
                .AsQueryable();

            if (!string.IsNullOrEmpty(tipoECF)) query = query.Where(f => f.TipoECF == tipoECF);
            if (clienteId.HasValue) query = query.Where(f => f.ClienteId == clienteId.Value);
            if (!string.IsNullOrEmpty(estadoDGII)) query = query.Where(f => f.EstadoDGII == estadoDGII);
            if (!string.IsNullOrEmpty(usuarioId)) query = query.Where(f => f.UsuarioId == usuarioId);

            var facturas = await query.OrderByDescending(f => f.FechaEmision).ToListAsync();

            var columnas = new List<string> { "Fecha", "Factura", "e-CF", "Tipo", "Cliente", "Subtotal", "ITBIS", "Total", "Estado" };
            var filas = facturas.Select(f => new List<string>
            {
                f.FechaEmision.ToString("dd/MM/yyyy"),
                f.NumeroFactura,
                f.eNCF ?? "—",
                GetTipoECFTexto(f.TipoECF),
                f.Cliente?.Nombre ?? "Consumidor Final",
                f.Subtotal.ToString("C2"),
                f.MontoITBIS.ToString("C2"),
                f.Total.ToString("C2"),
                f.EstadoDGII ?? "Pendiente"
            }).ToList();

            var totales = new Dictionary<string, string>
            {
                { "Total Facturas", facturas.Count.ToString("N0") },
                { "Total Ventas", facturas.Sum(f => f.Total).ToString("C2") },
                { "Total ITBIS", facturas.Sum(f => f.MontoITBIS).ToString("C2") }
            };

            var empresa = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            var pdf = new Facturapro.Services.PDF.PdfService();
            var bytes = pdf.GenerarReporteTabularPDF("Reporte de Ventas", $"Período: {fechaDesde:dd/MM/yyyy} - {fechaHasta:dd/MM/yyyy}", empresa, columnas, filas, totales);
            return File(bytes, "application/pdf", $"Ventas_{fechaDesde:yyyyMMdd}_{fechaHasta:yyyyMMdd}.pdf");
        }

        #region Métodos Auxiliares

        private async Task<List<VentaPorDiaViewModel>> GetVentasUltimos7Dias(DateTime desde, DateTime hasta)
        {
            var resultado = new List<VentaPorDiaViewModel>();

            for (var fecha = desde.Date; fecha <= hasta.Date; fecha = fecha.AddDays(1))
            {
                var inicio = fecha;
                var fin = fecha.AddDays(1);
                var facturasDia = await _context.Facturas
                    .Where(f => f.FechaEmision >= inicio && f.FechaEmision < fin
                        && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                    .ToListAsync();

                resultado.Add(new VentaPorDiaViewModel
                {
                    Fecha = fecha,
                    Total = facturasDia.Sum(f => f.Total),
                    CantidadFacturas = facturasDia.Count
                });
            }

            return resultado;
        }

        private async Task<List<VentaPorMesViewModel>> GetVentasPorMes(DateTime desde, DateTime hasta)
        {
            var facturas = await _context.Facturas
                .Where(f => f.FechaEmision >= desde && f.FechaEmision <= hasta
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado"))
                .ToListAsync();

            return facturas
                .GroupBy(f => new { f.FechaEmision.Year, f.FechaEmision.Month })
                .Select(g => new VentaPorMesViewModel
                {
                    Anio = g.Key.Year,
                    Mes = g.Key.Month,
                    Total = g.Sum(f => f.Total),
                    CantidadFacturas = g.Count()
                })
                .OrderBy(v => v.Anio).ThenBy(v => v.Mes)
                .ToList();
        }

        private async Task<List<ProductoTopViewModel>> GetTopProductos(DateTime desde, DateTime hasta)
        {
            // Obtener primero los datos filtrados y luego agrupar en memoria
            var lineas = await _context.FacturaLineas
                .Include(fl => fl.Factura)
                .Where(fl => fl.Factura != null
                    && fl.Factura.FechaEmision >= desde
                    && fl.Factura.FechaEmision < hasta
                    && (fl.Factura.EstadoDGII == "Aprobado" || fl.Factura.EstadoDGII == "Firmado"))
                .ToListAsync();

            return lineas
                .GroupBy(fl => fl.NombreItem)
                .Select(g => new ProductoTopViewModel
                {
                    ProductoId = 0,
                    Nombre = g.Key ?? "Producto sin nombre",
                    CantidadVendida = g.Sum(fl => fl.Cantidad),
                    TotalVenta = g.Sum(fl => fl.MontoItem)
                })
                .OrderByDescending(p => p.TotalVenta)
                .Take(5)
                .ToList();
        }

        private async Task<List<ClienteTopViewModel>> GetTopClientes(DateTime desde, DateTime hasta)
        {
            return await _context.Facturas
                .Where(f => f.FechaEmision >= desde
                    && f.FechaEmision < hasta
                    && (f.EstadoDGII == "Aprobado" || f.EstadoDGII == "Firmado")
                    && f.Cliente != null)
                .GroupBy(f => new { f.ClienteId, f.Cliente!.Nombre, f.Cliente.RNC })
                .Select(g => new ClienteTopViewModel
                {
                    ClienteId = g.Key.ClienteId,
                    Nombre = g.Key.Nombre,
                    RNC = g.Key.RNC,
                    CantidadFacturas = g.Count(),
                    TotalCompras = g.Sum(f => f.Total)
                })
                .OrderByDescending(c => c.TotalCompras)
                .Take(5)
                .ToListAsync();
        }

        private async Task<List<FacturaPorEstadoViewModel>> GetFacturasPorEstado()
        {
            return await _context.Facturas
                .GroupBy(f => f.EstadoDGII ?? "Pendiente")
                .Select(g => new FacturaPorEstadoViewModel
                {
                    Estado = g.Key,
                    Cantidad = g.Count(),
                    Total = g.Sum(f => f.Total)
                })
                .OrderByDescending(x => x.Total)
                .ToListAsync();
        }

        private async Task<List<AlertaViewModel>> GetAlertas()
        {
            var alertas = new List<AlertaViewModel>();

            // Productos bajo stock (usando 10 como mínimo por defecto)
            const int STOCK_MINIMO_ALERTA = 10;
            var productosBajoStock = await _context.Productos
                .Where(p => p.Stock <= STOCK_MINIMO_ALERTA && p.Stock > 0 && p.Activo)
                .CountAsync();

            if (productosBajoStock > 0)
            {
                alertas.Add(new AlertaViewModel
                {
                    Tipo = "warning",
                    Titulo = "Stock Bajo",
                    Mensaje = $"{productosBajoStock} productos están por debajo del stock mínimo.",
                    AccionUrl = Url.Action("Inventario", new { estadoStock = "bajo" }),
                    AccionTexto = "Ver Productos"
                });
            }

            // Productos sin stock
            var productosSinStock = await _context.Productos
                .Where(p => p.Stock <= 0 && p.Activo)
                .CountAsync();

            if (productosSinStock > 0)
            {
                alertas.Add(new AlertaViewModel
                {
                    Tipo = "danger",
                    Titulo = "Sin Stock",
                    Mensaje = $"{productosSinStock} productos están agotados.",
                    AccionUrl = Url.Action("Inventario", new { estadoStock = "sin_stock" }),
                    AccionTexto = "Ver Productos"
                });
            }

            // Facturas rechazadas por DGII
            var facturasRechazadas = await _context.Facturas
                .Where(f => f.EstadoDGII == "Rechazado")
                .CountAsync();

            if (facturasRechazadas > 0)
            {
                alertas.Add(new AlertaViewModel
                {
                    Tipo = "danger",
                    Titulo = "Facturas Rechazadas",
                    Mensaje = $"{facturasRechazadas} facturas fueron rechazadas por la DGII.",
                    AccionUrl = Url.Action("Index", "Facturas", new { estadoDGII = "Rechazado" }),
                    AccionTexto = "Ver Facturas"
                });
            }

            return alertas;
        }

        private List<VentaPorDiaViewModel> GetVentasPorDia(List<Factura> facturas)
        {
            return facturas
                .GroupBy(f => f.FechaEmision.Date)
                .Select(g => new VentaPorDiaViewModel
                {
                    Fecha = g.Key,
                    Total = g.Sum(f => f.Total),
                    CantidadFacturas = g.Count()
                })
                .OrderBy(v => v.Fecha)
                .ToList();
        }

        private List<VentaPorTipoViewModel> GetVentasPorTipo(List<Factura> facturas)
        {
            var total = facturas.Sum(f => f.Total);
            if (total == 0) total = 1; // Evitar división por cero

            return facturas
                .GroupBy(f => f.TipoECF ?? "31")
                .Select(g => new VentaPorTipoViewModel
                {
                    TipoECF = g.Key,
                    TipoECFTexto = GetTipoECFTexto(g.Key),
                    Cantidad = g.Count(),
                    Total = g.Sum(f => f.Total),
                    Porcentaje = (g.Sum(f => f.Total) / total) * 100
                })
                .OrderByDescending(v => v.Total)
                .ToList();
        }

        private string GetTipoECFTexto(string? tipoECF)
        {
            return tipoECF switch
            {
                "31" => "Crédito Fiscal",
                "32" => "Consumo",
                "33" => "Nota Débito",
                "34" => "Nota Crédito",
                "41" => "Compras",
                "43" => "Gastos Menores",
                "44" => "Régimen Especial",
                "45" => "Gubernamental",
                "46" => "Exportaciones",
                "47" => "Pagos al Exterior",
                _ => "Factura"
            };
        }

        private SelectList GetTiposECFSelectList(string? selected)
        {
            var items = new[]
            {
                new { Value = "", Text = "Todos los tipos" },
                new { Value = "31", Text = "E31 - Crédito Fiscal" },
                new { Value = "32", Text = "E32 - Consumo" },
                new { Value = "33", Text = "E33 - Nota Débito" },
                new { Value = "34", Text = "E34 - Nota Crédito" }
            };
            return new SelectList(items, "Value", "Text", selected);
        }

        private SelectList GetEstadosDGIISelectList(string? selected)
        {
            var items = new[]
            {
                new { Value = "", Text = "Todos los estados" },
                new { Value = "Pendiente", Text = "Pendiente" },
                new { Value = "Firmado", Text = "Firmado" },
                new { Value = "Enviado", Text = "Enviado" },
                new { Value = "Aprobado", Text = "Aprobado" },
                new { Value = "Rechazado", Text = "Rechazado" }
            };
            return new SelectList(items, "Value", "Text", selected);
        }

        #endregion
    }
}
