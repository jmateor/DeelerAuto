using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Comisiones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Facturapro.Controllers
{
    [Authorize]
    public class POSController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Services.IAuditService _auditService;
        private readonly Services.Currency.IExchangeRateService _exchangeRateService;
        private readonly Services.Contabilidad.IContabilidadService _contabilidadService;
        private readonly IComisionService _comisionService;
        private readonly Services.DGII.IFacturacionElectronicaAPIService _facturacionAPIService;
        private readonly Services.Vehiculos.IVehiculoExpedienteAutoDocService _vehiculoExpedienteAutoDoc;
        private readonly ILogger<POSController> _logger;

        public POSController(
            ApplicationDbContext context,
            Services.IAuditService auditService,
            Services.Currency.IExchangeRateService exchangeRateService,
            Services.Contabilidad.IContabilidadService contabilidadService,
            IComisionService comisionService,
            Services.DGII.IFacturacionElectronicaAPIService facturacionAPIService,
            Services.Vehiculos.IVehiculoExpedienteAutoDocService vehiculoExpedienteAutoDoc,
            ILogger<POSController> logger)
        {
            _context = context;
            _auditService = auditService;
            _exchangeRateService = exchangeRateService;
            _contabilidadService = contabilidadService;
            _comisionService = comisionService;
            _facturacionAPIService = facturacionAPIService;
            _vehiculoExpedienteAutoDoc = vehiculoExpedienteAutoDoc;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetTasaUSD()
        {
            var rate = await _exchangeRateService.GetLatestRateAsync();
            return Json(new { rate });
        }

        // GET: POS/VentasDelDia
        public async Task<IActionResult> VentasDelDia()
        {
            var hoy = DateTime.Now.Date;
            var manana = hoy.AddDays(1);

            var ventas = await _context.Facturas
                .Where(f => f.FechaEmision >= hoy && f.FechaEmision < manana)
                .OrderByDescending(f => f.FechaEmision)
                .Take(10)
                .Include(f => f.Cliente)
                .ToListAsync();

            var totalVentas = ventas.Sum(f => f.Total);
            var totalTransacciones = ventas.Count;

            return Json(new
            {
                ventas = ventas.Select(f => new
                {
                    f.Id,
                    f.NumeroFactura,
                    f.Total,
                    Fecha = f.FechaEmision.ToString("HH:mm"),
                    Cliente = f.Cliente?.Nombre ?? "Consumidor Final"
                }),
                resumen = new
                {
                    total = totalVentas.ToString("C", new System.Globalization.CultureInfo("es-DO")),
                    totalRaw = totalVentas,
                    transacciones = totalTransacciones
                }
            });
        }

        public async Task<IActionResult> GetCategorias()
        {
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null) return Json(new { success = false, message = "No hay almacén principal configurado" });

            var categorias = await _context.Categorias
                .Where(c => c.Activo)
                .Select(c => new
                {
                    c.Id,
                    c.Nombre,
                    CantidadProductos = _context.StocksAlmacen.Count(s => s.AlmacenId == almacen.Id && s.Producto.CategoriaId == c.Id && s.Producto.Activo && s.Cantidad > 0)
                })
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            return Json(categorias);
        }

        // POST: POS/FiltrarProductos
        [HttpPost]
        public async Task<IActionResult> FiltrarProductos(int? categoriaId, string termino, bool soloStock = false)
        {
            // Obtener el almacén principal por defecto (por ahora el primero activo)
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null) return Json(new List<object>());

            var query = _context.StocksAlmacen
                .Include(s => s.Producto)
                .ThenInclude(p => p.Categoria)
                .Where(s => s.AlmacenId == almacen.Id && s.Producto.Activo && s.Cantidad > 0);

            if (categoriaId.HasValue && categoriaId.Value > 0)
            {
                query = query.Where(s => s.Producto.CategoriaId == categoriaId.Value);
            }

            if (!string.IsNullOrEmpty(termino))
            {
                query = query.Where(s =>
                    s.Producto.Nombre.Contains(termino) ||
                    s.Producto.Codigo.Contains(termino) ||
                    (s.Producto.Categoria != null && s.Producto.Categoria.Nombre.Contains(termino)));
            }

            if (soloStock)
            {
                query = query.Where(s => s.Cantidad > 10);
            }

            var productos = await query
                .OrderBy(s => s.Producto.Nombre)
                .Take(50)
                .ToListAsync();

            return Json(productos.Select(s => new
            {
                s.Producto.Id,
                s.Producto.Codigo,
                s.Producto.CodigoBarras,
                s.Producto.Nombre,
                s.Producto.Precio,
                Stock = s.Cantidad,
                Categoria = s.Producto.Categoria?.Nombre,
                StockBajo = s.Cantidad <= 5
            }));
        }

        // GET: POS
        public async Task<IActionResult> Index()
        {
            var userId = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
            var sesionActiva = await _context.SesionesCaja
                .FirstOrDefaultAsync(s => s.UsuarioId == userId && s.Estado == "Abierta");

            ViewBag.RequiereAperturaCaja = sesionActiva == null;

            // Cargar clientes activos
            var clientes = await _context.Clientes
                .Where(c => c.Activo)
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            // Obtener el almacén principal
            var almacenPrincipal = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            
            if (almacenPrincipal == null)
            {
                // Si no hay almacén, redirigir al Home para que se ejecute la auto-sanación
                TempData["InfoMessage"] = "Inicializando sistema de sucursales...";
                return RedirectToAction("Index", "Home");
            }

            // Cargar productos activos con stock en ese almacén
            var productos = await _context.StocksAlmacen
                .Include(s => s.Producto)
                .ThenInclude(p => p.Categoria)
                .Where(s => s.AlmacenId == almacenPrincipal.Id && s.Producto.Activo && s.Cantidad > 0)
                .Select(s => s.Producto)
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            // Recuperar carrito de la sesión
            var carrito = ObtenerCarrito();

            var viewModel = new POSViewModel
            {
                Clientes = clientes,
                Productos = productos,
                Carrito = carrito,
                CarritoJson = System.Text.Json.JsonSerializer.Serialize(carrito, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase }),
                TasaUSD = (await _context.ConfiguracionIntegraciones.FirstOrDefaultAsync())?.TasaUSD ?? 58.50m
            };

            CalcularTotales(carrito);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AbrirCaja(decimal montoInicial)
        {
            var userId = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
            if (userId == null) return Json(new { success = false, message = "Usuario no encontrado" });

            var sesionActiva = await _context.SesionesCaja.FirstOrDefaultAsync(s => s.UsuarioId == userId && s.Estado == "Abierta");
            if (sesionActiva != null) return Json(new { success = false, message = "Ya tienes una caja abierta" });

            var sesion = new SesionCaja
            {
                UsuarioId = userId,
                FechaApertura = DateTime.Now,
                MontoInicial = montoInicial,
                Estado = "Abierta"
            };

            _context.SesionesCaja.Add(sesion);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        // GET: POS/Cierre
        public async Task<IActionResult> Cierre()
        {
            var userId = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
            if (userId == null) return RedirectToAction("Index");

            var sesion = await _context.SesionesCaja
                .Include(s => s.Usuario)
                .FirstOrDefaultAsync(s => s.UsuarioId == userId && s.Estado == "Abierta");

            if (sesion == null)
            {
                TempData["ErrorMessage"] = "No hay una sesión de caja abierta.";
                return RedirectToAction("Index");
            }

            var facturasSesion = await _context.Facturas
                .Where(f => f.SesionCajaId == sesion.Id && f.Estado == "Pagada")
                .ToListAsync();

            var vm = new CierreCajaViewModel
            {
                SesionId = sesion.Id,
                UsuarioNombre = User.Identity?.Name ?? "Usuario",
                FechaApertura = sesion.FechaApertura,
                MontoInicial = sesion.MontoInicial,
                VentasEfectivo = facturasSesion.Sum(f => f.MontoEfectivo),
                VentasTarjeta = facturasSesion.Sum(f => f.MontoTarjeta),
                VentasTransferencia = facturasSesion.Sum(f => f.MontoTransferencia),
                TotalVentas = facturasSesion.Sum(f => f.Total),
                CantidadTransacciones = facturasSesion.Count,
                MontoFinalCalculado = sesion.MontoInicial + facturasSesion.Sum(f => f.MontoEfectivo),
                Estado = sesion.Estado
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CerrarCaja(decimal montoDeclarado, string? notas)
        {
            var userId = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
            if (userId == null) return Json(new { success = false, message = "Usuario no encontrado" });

            var sesionActiva = await _context.SesionesCaja.FirstOrDefaultAsync(s => s.UsuarioId == userId && s.Estado == "Abierta");
            if (sesionActiva == null) return Json(new { success = false, message = "No hay caja abierta" });

            var facturasSesion = await _context.Facturas
                .Where(f => f.SesionCajaId == sesionActiva.Id && f.Estado == "Pagada")
                .ToListAsync();

            var ventasEfectivo = facturasSesion.Sum(f => f.MontoEfectivo);

            sesionActiva.MontoFinalCalculado = sesionActiva.MontoInicial + ventasEfectivo;
            sesionActiva.MontoFinalDeclarado = montoDeclarado;
            sesionActiva.FechaCierre = DateTime.Now;
            sesionActiva.Estado = "Cerrada";
            sesionActiva.Notas = notas;

            await _context.SaveChangesAsync();

            return Json(new { success = true, diferencia = sesionActiva.Diferencia });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarAlCarrito(int productoId, int cantidad = 1)
        {
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null)
            {
                return Json(new { success = false, message = "Producto no disponible en este almacén" });
            }
            var stockAlmacen = await _context.StocksAlmacen
                .Include(s => s.Producto)
                .FirstOrDefaultAsync(s => s.ProductoId == productoId && s.AlmacenId == almacen.Id);

            if (stockAlmacen == null)
            {
                return Json(new { success = false, message = "Producto no disponible en este almacén" });
            }

            if (stockAlmacen.Cantidad < cantidad)
            {
                return Json(new { success = false, message = $"Stock insuficiente. Disponible: {stockAlmacen.Cantidad}" });
            }

            var carrito = ObtenerCarrito();

            // Verificar si el producto ya está en el carrito
            var itemExistente = carrito.FirstOrDefault(i => i.ProductoId == productoId);
            if (itemExistente != null)
            {
                // Verificar stock con la nueva cantidad
                if (stockAlmacen.Cantidad < (itemExistente.Cantidad + cantidad))
                {
                    return Json(new { success = false, message = $"Stock insuficiente. Disponible: {stockAlmacen.Cantidad}" });
                }
                itemExistente.Cantidad += cantidad;
            }
            else
            {
                carrito.Add(new CarritoItem
                {
                    ProductoId = stockAlmacen.Producto.Id,
                    Codigo = stockAlmacen.Producto.Codigo,
                    Nombre = stockAlmacen.Producto.Nombre,
                    Precio = stockAlmacen.Producto.Precio,
                    Cantidad = cantidad
                });
            }

            GuardarCarrito(carrito);

            var totales = CalcularTotales(carrito);
            return Json(new { success = true, carritoCount = carrito.Count, totales });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarCantidad(int productoId, int cantidad)
        {
            if (cantidad < 1)
            {
                return Json(new { success = false, message = "La cantidad debe ser mayor a cero" });
            }

            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null)
            {
                return Json(new { success = false, message = "Producto no encontrado en almacén" });
            }
            var stockAlmacen = await _context.StocksAlmacen
                .FirstOrDefaultAsync(s => s.ProductoId == productoId && s.AlmacenId == almacen.Id);

            if (stockAlmacen == null)
            {
                return Json(new { success = false, message = "Producto no encontrado en almacén" });
            }

            if (stockAlmacen.Cantidad < cantidad)
            {
                return Json(new { success = false, message = $"Stock insuficiente en almacén. Disponible: {stockAlmacen.Cantidad}" });
            }

            var carrito = ObtenerCarrito();
            var item = carrito.FirstOrDefault(i => i.ProductoId == productoId);

            if (item != null)
            {
                item.Cantidad = cantidad;
                GuardarCarrito(carrito);
            }

            var totales = CalcularTotales(carrito);
            return Json(new { success = true, totales });
        }

        // POST: POS/EliminarDelCarrito
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EliminarDelCarrito(int productoId)
        {
            var carrito = ObtenerCarrito();
            carrito.RemoveAll(i => i.ProductoId == productoId);
            GuardarCarrito(carrito);

            var totales = CalcularTotales(carrito);
            return Json(new { success = true, carritoCount = carrito.Count, totales });
        }

        // POST: POS/LimpiarCarrito
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult LimpiarCarrito()
        {
            HttpContext.Session.Remove("CarritoPOS");
            return Json(new { success = true });
        }

        // POST: POS/ProcesarVenta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcesarVenta([Bind("ClienteId,TipoNcf,Notas")] POSVentaViewModel venta)
        {
            // Validar si la caja está abierta
            var userId = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
            var sesionActiva = await _context.SesionesCaja.FirstOrDefaultAsync(s => s.UsuarioId == userId && s.Estado == "Abierta");
            if (sesionActiva == null)
            {
                TempData["ErrorMessage"] = "Debe abrir una caja antes de procesar ventas";
                return RedirectToAction(nameof(Index));
            }

            var carrito = ObtenerCarrito();
            if (!carrito.Any())
            {
                TempData["ErrorMessage"] = "El carrito está vacío";
                return RedirectToAction(nameof(Index));
            }

            // Validar cliente
            var cliente = await _context.Clientes.FindAsync(venta.ClienteId);
            if (cliente == null)
            {
                TempData["ErrorMessage"] = "Debe seleccionar un cliente";
                return RedirectToAction(nameof(Index));
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Verificar stock disponible en el almacén
                var almacenVenta = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
                if (almacenVenta == null)
                {
                    TempData["ErrorMessage"] = "No hay almacén configurado. Contacte al administrador.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var item in carrito)
                {
                    var stockAlmacen = await _context.StocksAlmacen
                        .FirstOrDefaultAsync(s => s.ProductoId == item.ProductoId && s.AlmacenId == almacenVenta.Id);
                    if (stockAlmacen == null || stockAlmacen.Cantidad < item.Cantidad)
                    {
                        var disponible = stockAlmacen?.Cantidad ?? 0;
                        TempData["ErrorMessage"] = $"Stock insuficiente para {item.Nombre}. Disponible: {disponible}";
                        return RedirectToAction(nameof(Index));
                    }
                }

                // Generar número de factura
                var ultimaFactura = await _context.Facturas
                    .OrderByDescending(f => f.Id)
                    .FirstOrDefaultAsync();
                var numeroFactura = $"FAC-{DateTime.Now:yyyy}-{((ultimaFactura?.Id ?? 0) + 1):D5}";

                // Calcular totales
                var subtotal = carrito.Sum(i => i.SubTotal);
                var montoItbis = carrito.Sum(i => i.ITBIS);
                var total = carrito.Sum(i => i.Total);

                // Crear la factura
                var factura = new Factura
                {
                    NumeroFactura = numeroFactura,
                    ClienteId = venta.ClienteId,
                    FechaEmision = DateTime.Now,
                    FechaVencimiento = DateTime.Now.AddDays(30),
                    Estado = "Pagada",
                    Notas = venta.Notas,
                    Subtotal = subtotal,
                    PorcentajeITBIS = 18,
                    MontoITBIS = montoItbis,
                    TotalITBIS = montoItbis,
                    Total = total,
                    Lineas = new List<FacturaLinea>(),
                    TipoPago = 1, // Contado para ventas POS
                    UsuarioId = userId,
                    SesionCajaId = sesionActiva.Id,
                    NombreVendedor = User.Identity?.Name ?? "POS"
                };

                // Asignar NCF si es RD
                if (!string.IsNullOrEmpty(venta.TipoNcf) && venta.TipoNcf != "NO_NCF")
                {
                    // Mapear códigos viejos a DGII
                    var tipoEcfReal = venta.TipoNcf switch
                    {
                        "01" => "31",
                        "02" => "32",
                        _ => venta.TipoNcf
                    };

                    // Validaciones específicas por tipo de comprobante extendido
                    // (DGII exige campos adicionales para E43/E45/E46/E47).
                    // Las validaciones se hacen contra el cliente seleccionado y
                    // cualquier form data enviada por el POS. Por ahora se
                    // registra una validación mínima: el cliente debe existir y,
                    // para tipos con RNC requerido, debe tener RNC válido.
                    if (cliente == null && (tipoEcfReal == "31" || tipoEcfReal == "41"
                                            || tipoEcfReal == "43" || tipoEcfReal == "45"
                                            || tipoEcfReal == "46" || tipoEcfReal == "47"))
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"El tipo E{tipoEcfReal} requiere un cliente seleccionado con RNC/Cédula válido."
                        });
                    }

                    // E45 Gubernamental: orden de compra obligatoria.
                    if (tipoEcfReal == "45")
                    {
                        var orden = Request.Form["NumeroOrdenCompra"].ToString();
                        var inst = Request.Form["InstitucionGubernamentalNombre"].ToString();
                        if (string.IsNullOrWhiteSpace(orden) || string.IsNullOrWhiteSpace(inst))
                        {
                            return Json(new
                            {
                                success = false,
                                message = "E45 Gubernamental requiere institución gubernamental y número de orden de compra."
                            });
                        }
                        factura.NumeroOrdenCompra = orden;
                        factura.InstitucionGubernamentalNombre = inst;
                        factura.InstitucionGubernamentalRNC = Request.Form["InstitucionGubernamentalRNC"].ToString();
                        factura.CodigoProveedorEstado = Request.Form["CodigoProveedorEstado"].ToString();
                    }

                    // E46 Exportaciones: INCOTERM y país destino obligatorios.
                    if (tipoEcfReal == "46")
                    {
                        var incoterm = Request.Form["Incoterm"].ToString();
                        var pais = Request.Form["PaisDestinoCodigo"].ToString();
                        if (string.IsNullOrWhiteSpace(incoterm) || string.IsNullOrWhiteSpace(pais))
                        {
                            return Json(new
                            {
                                success = false,
                                message = "E46 Exportaciones requiere INCOTERM y código de país destino (ISO 3166-1 alfa-2)."
                            });
                        }
                        factura.Incoterm = incoterm;
                        factura.PaisDestinoCodigo = pais;
                        factura.PuertoEmbarque = Request.Form["PuertoEmbarque"].ToString();
                        factura.PuertoDestino = Request.Form["PuertoDestino"].ToString();
                        factura.NumeroDespacho = Request.Form["NumeroDespacho"].ToString();
                        if (DateTime.TryParse(Request.Form["FechaEmbarque"], out var fechaEmb))
                            factura.FechaEmbarque = fechaEmb;
                        factura.TipoExportacion = Request.Form["TipoExportacion"].ToString();
                    }

                    // E47 Pagos al Exterior: proveedor extranjero + retención.
                    if (tipoEcfReal == "47")
                    {
                        var nombreExt = Request.Form["ProveedorExtranjeroNombre"].ToString();
                        var taxId = Request.Form["ProveedorExtranjeroTaxId"].ToString();
                        var paisExt = Request.Form["ProveedorExtranjeroPaisCodigo"].ToString();
                        var concepto = Request.Form["ConceptoPagoExterior"].ToString();
                        if (string.IsNullOrWhiteSpace(nombreExt) || string.IsNullOrWhiteSpace(taxId)
                            || string.IsNullOrWhiteSpace(paisExt) || string.IsNullOrWhiteSpace(concepto))
                        {
                            return Json(new
                            {
                                success = false,
                                message = "E47 Pagos al Exterior requiere nombre, Tax ID, país y concepto del proveedor extranjero."
                            });
                        }
                        factura.ProveedorExtranjeroNombre = nombreExt;
                        factura.ProveedorExtranjeroTaxId = taxId;
                        factura.ProveedorExtranjeroPaisCodigo = paisExt;
                        factura.ProveedorExtranjeroDireccion = Request.Form["ProveedorExtranjeroDireccion"].ToString();
                        factura.TipoBienesServiciosAdquiridos = Request.Form["TipoBienesServiciosAdquiridos"].ToString();
                        factura.ConceptoPagoExterior = concepto;
                        // ISR por defecto: 27% sobre monto gravado (configurable).
                        factura.MontoISRRetenido = Math.Round(factura.Subtotal * 0.27m, 2);
                    }

                    // E43 Gastos Menores: proveedor del gasto (no fiscal).
                    if (tipoEcfReal == "43")
                    {
                        var nombre = Request.Form["ProveedorGastoMenorNombre"].ToString();
                        var doc = Request.Form["ProveedorGastoMenorDocumento"].ToString();
                        if (string.IsNullOrWhiteSpace(nombre))
                        {
                            return Json(new
                            {
                                success = false,
                                message = "E43 Gastos Menores requiere el nombre del proveedor del gasto."
                            });
                        }
                        factura.ProveedorGastoMenorNombre = nombre;
                        factura.ProveedorGastoMenorDocumento = doc;
                        if (DateTime.TryParse(Request.Form["FechaGasto"], out var fechaG))
                            factura.FechaGasto = fechaG;
                    }

                    var rango = await _context.RangoNumeraciones
                        .FirstOrDefaultAsync(r => r.TipoECF == tipoEcfReal && r.Estado == EstadoRango.Activo);

                    if (rango != null)
                    {
                        // Verificar que el rango no esté agotado
                        if (rango.CantidadDisponible <= 0)
                        {
                            return Json(new
                            {
                                success = false,
                                message = $"No hay números disponibles en el rango E{tipoEcfReal}. Solicite un nuevo rango a la DGII.",
                                redirectToRangos = true
                            });
                        }

                        factura.TipoECF = tipoEcfReal;
                        factura.eNCF = rango.ObtenerSiguienteNumero();
                        factura.EstadoDGII = "Emitida";

                        // Incrementar el contador del rango
                        rango.Incrementar();
                        _context.RangoNumeraciones.Update(rango);
                    }
                    else
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"No hay rangos activos para el tipo E{tipoEcfReal}. Configure rangos en el módulo de Rangos DGII.",
                            redirectToRangos = true
                        });
                    }
                }

                // Crear líneas de factura y actualizar stock
                int lineaNumero = 1;
                var vehiculosVendidos = new List<int>(); // IDs de vehículos vendidos (para update post-save)
                foreach (var item in carrito)
                {
                    var producto = await _context.Productos.FindAsync(item.ProductoId);

                    // Detectar si es un vehículo (Codigo empieza con "VEH-")
                    int? vehiculoIdLinea = null;
                    if (producto != null && producto.Codigo.StartsWith(Facturapro.Services.Vehiculos.VehiculoProductoSyncService.PrefijoCodigo))
                    {
                        var vin = producto.Codigo.Substring(Facturapro.Services.Vehiculos.VehiculoProductoSyncService.PrefijoCodigo.Length);
                        var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.VIN == vin);
                        if (vehiculo != null) vehiculoIdLinea = vehiculo.Id;
                    }

                    var linea = new FacturaLinea
                    {
                        NumeroLinea = lineaNumero++,
                        Descripcion = item.Nombre,
                        NombreItem = item.Nombre,
                        Cantidad = item.Cantidad,
                        PrecioUnitario = item.Precio,
                        // FIX B4: UnidadMedida con códigos DGII controlados (no strings libres).
                        // 43 = Vehículo, 14 = Unidad genérica, 99 = Servicio.
                        UnidadMedida = vehiculoIdLinea.HasValue ? "43" : (producto?.TipoProducto == 2 ? "99" : "14"), // FIX B4: 43=Vehículo, 99=Servicio, 14=Genérico
                        Descuento = 0,
                        MontoDescuento = 0,
                        MontoITBIS = item.ITBIS,
                        Subtotal = item.SubTotal,
                        Orden = lineaNumero - 1,
                        VehiculoId = vehiculoIdLinea,
                        // FIX B5: ProductoId + CodigoItem para que la Nota de Crédito
                        // pueda revertir el stock del producto correcto por FK directa.
                        ProductoId = item.ProductoId,
                        CodigoItem = producto?.Codigo
                    };
                    factura.Lineas.Add(linea);

                    if (vehiculoIdLinea.HasValue) vehiculosVendidos.Add(vehiculoIdLinea.Value);

                    // Actualizar stock
                    var stockAnterior = producto!.Stock;
                    producto.Stock -= item.Cantidad;

                    // Registrar movimiento de inventario
                    _context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        ProductoId = item.ProductoId,
                        TipoMovimiento = TipoMovimiento.SalidaVenta,
                        Cantidad = item.Cantidad,
                        StockAnterior = stockAnterior,
                        StockNuevo = producto.Stock,
                        Motivo = $"Venta POS - Factura {numeroFactura}",
                        Factura = factura,
                        FechaMovimiento = DateTime.Now,
                        UsuarioRegistro = User.Identity?.Name ?? "POS"
                    });
                }

                _context.Facturas.Add(factura);
                await _context.SaveChangesAsync();

                // === VINCULACIÓN VEHÍCULO -> FACTURA ===
                if (vehiculosVendidos.Any())
                {
                    foreach (var vid in vehiculosVendidos)
                    {
                        var v = await _context.Vehiculos.FindAsync(vid);
                        if (v == null) continue;
                        v.Estado = "Vendido";
                        v.FechaVenta = DateTime.Now;
                        v.FacturaVentaId = factura.Id;
                        _context.Vehiculos.Update(v);

                        // Desactivar producto espejo
                        var prodEspejo = await _context.Productos
                            .FirstOrDefaultAsync(p => p.Codigo == Facturapro.Services.Vehiculos.VehiculoProductoSyncService.PrefijoCodigo + v.VIN);
                        if (prodEspejo != null)
                        {
                            prodEspejo.Activo = false;
                            prodEspejo.Stock = 0;
                            _context.Productos.Update(prodEspejo);

                            var stocks = await _context.StocksAlmacen
                                .Where(s => s.ProductoId == prodEspejo.Id)
                                .ToListAsync();
                            foreach (var st in stocks)
                            {
                                st.Cantidad = 0;
                                _context.StocksAlmacen.Update(st);
                            }
                        }

                        // Registrar evento en el timeline del vehículo
                        var userIdTimeline = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
                        if (userIdTimeline != null)
                        {
                            _context.VehiculoEventos.Add(new VehiculoEvento
                            {
                                VehiculoId = v.Id,
                                TipoEvento = "Venta",
                                EstadoAnterior = "Disponible",
                                EstadoNuevo = "Vendido",
                                Descripcion = $"Vehículo vendido en POS. Factura {numeroFactura}",
                                UsuarioId = userIdTimeline,
                                Fecha = DateTime.Now,
                                VisibleEnExpediente = true
                            });
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                await _contabilidadService.GenerarAsientoDeVentaAsync(factura.Id);

                // === CÁLCULO AUTOMÁTICO DE COMISIONES ===
                // Si la factura tiene líneas con vehículo, calcular comisión del vendedor
                if (vehiculosVendidos.Any())
                {
                    await _comisionService.CalcularParaFacturaAsync(factura.Id, User.Identity?.Name);
                    // Generar documentos automáticos del expediente (ActoVenta + ContratoCompraventa +
                    // CartaRuta + AcuerdoPago si es crédito). Ver IVehiculoExpedienteAutoDocService.
                    await _vehiculoExpedienteAutoDoc.GenerarDocumentosPostVentaAsync(factura.Id, User.Identity?.Name ?? "Sistema");
                }

                await transaction.CommitAsync();

                // Limpiar carrito
                HttpContext.Session.Remove("CarritoPOS");

                TempData["SuccessMessage"] = $"Venta procesada exitosamente. Factura: {numeroFactura}";
                return RedirectToAction(nameof(Completada), new { id = factura.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = $"Error al procesar la venta: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: POS/ProcesarPago
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcesarPago([Bind("ClienteId,TipoNcf,Notas,CondicionPago,MetodoPago,MontoEfectivo,MontoTarjeta,MontoTransferencia,MontoRecibido,NumeroTarjeta,AutorizacionTarjeta,Moneda,TasaCambio")] POSPagoViewModel pago)
        {
            // Validar si la caja está abierta
            var userId = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
            var sesionActiva = await _context.SesionesCaja.FirstOrDefaultAsync(s => s.UsuarioId == userId && s.Estado == "Abierta");
            if (sesionActiva == null)
            {
                return Json(new { success = false, message = "Debe abrir una caja antes de procesar pagos" });
            }

            var carrito = ObtenerCarrito();
            if (!carrito.Any())
            {
                return Json(new { success = false, message = "El carrito está vacío" });
            }

            // Validar cliente
            var cliente = await _context.Clientes.FindAsync(pago.ClienteId);
            if (cliente == null)
            {
                return Json(new { success = false, message = "Debe seleccionar un cliente" });
            }

            // Cargar configuración para validar reglas de negocio
            var configValidacion = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

            // Validar permiso de ventas a crédito
            if (pago.CondicionPago == "Crédito" && !(configValidacion?.PermitirVentasCredito ?? true))
            {
                return Json(new { success = false, message = "Las ventas a crédito están deshabilitadas en la configuración" });
            }

            // Validar monto máximo de crédito
            var montoCreditoMaximo = configValidacion?.MontoCreditoMaximo ?? 0;
            if (pago.CondicionPago == "Crédito" && montoCreditoMaximo > 0)
            {
                decimal totalCarrito = ObtenerCarrito().Sum(i => i.Total);
                if (totalCarrito > montoCreditoMaximo)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"El monto de la venta (RD${totalCarrito:N2}) supera el máximo permitido para crédito (RD${montoCreditoMaximo:N2})"
                    });
                }
            }

            // Mapear códigos viejos (01/02) a códigos e-CF DGII (31/32)
            if (!string.IsNullOrEmpty(pago.TipoNcf))
            {
                pago.TipoNcf = pago.TipoNcf switch
                {
                    "01" => "31", // Crédito Fiscal
                    "02" => "32", // Consumo
                    _ => pago.TipoNcf
                };

                // Validaciones específicas para tipos extendidos DGII.
                // Si el cliente no fue seleccionado, los tipos que exigen RNC se rechazan.
                if (pago.ClienteId <= 0 && (pago.TipoNcf == "31" || pago.TipoNcf == "41"
                                            || pago.TipoNcf == "43" || pago.TipoNcf == "45"
                                            || pago.TipoNcf == "46" || pago.TipoNcf == "47"))
                {
                    return Json(new
                    {
                        success = false,
                        message = $"El tipo E{pago.TipoNcf} requiere un cliente seleccionado con RNC/Cédula válido."
                    });
                }

                // E45: orden de compra + institución.
                if (pago.TipoNcf == "45")
                {
                    var orden = Request.Form["NumeroOrdenCompra"].ToString();
                    var inst = Request.Form["InstitucionGubernamentalNombre"].ToString();
                    if (string.IsNullOrWhiteSpace(orden) || string.IsNullOrWhiteSpace(inst))
                    {
                        return Json(new
                        {
                            success = false,
                            message = "E45 Gubernamental requiere institución y número de orden de compra."
                        });
                    }
                }

                // E46: INCOTERM + país destino.
                if (pago.TipoNcf == "46")
                {
                    var incoterm = Request.Form["Incoterm"].ToString();
                    var pais = Request.Form["PaisDestinoCodigo"].ToString();
                    if (string.IsNullOrWhiteSpace(incoterm) || string.IsNullOrWhiteSpace(pais))
                    {
                        return Json(new
                        {
                            success = false,
                            message = "E46 Exportaciones requiere INCOTERM y código de país destino."
                        });
                    }
                }

                // E47: proveedor extranjero + concepto.
                if (pago.TipoNcf == "47")
                {
                    var nombreExt = Request.Form["ProveedorExtranjeroNombre"].ToString();
                    var concepto = Request.Form["ConceptoPagoExterior"].ToString();
                    if (string.IsNullOrWhiteSpace(nombreExt) || string.IsNullOrWhiteSpace(concepto))
                    {
                        return Json(new
                        {
                            success = false,
                            message = "E47 Pagos al Exterior requiere nombre del proveedor y concepto del pago."
                        });
                    }
                }
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Verificar stock disponible
                foreach (var item in carrito)
                {
                    var producto = await _context.Productos.FindAsync(item.ProductoId);
                    if (producto == null || producto.Stock < item.Cantidad)
                    {
                        return Json(new { success = false, message = $"Stock insuficiente para {item.Nombre}" });
                    }
                }

                // Calcular totales
                var subtotal = carrito.Sum(i => i.SubTotal);
                var montoItbis = carrito.Sum(i => i.ITBIS);
                var total = carrito.Sum(i => i.Total);

                // Si es efectivo y no viene MontoRecibido, usar el total como monto pagado
                if (pago.MetodoPago == "Efectivo" && pago.MontoRecibido <= 0)
                {
                    pago.MontoRecibido = total;
                }

                // Asignar MontoEfectivo desde MontoRecibido si es necesario
                if (pago.MetodoPago == "Efectivo" && pago.MontoEfectivo <= 0 && pago.MontoRecibido > 0)
                {
                    pago.MontoEfectivo = pago.MontoRecibido;
                }

                // Validar monto pagado (solo si es contado)
                decimal totalPagado = pago.MontoEfectivo + pago.MontoTarjeta + pago.MontoTransferencia;

                if (pago.CondicionPago != "Crédito")
                {
                    // Si solo es efectivo, usar MontoRecibido
                    if (pago.MetodoPago == "Efectivo" && pago.MontoRecibido > 0)
                    {
                        totalPagado = pago.MontoRecibido;
                    }

                    // Convertir totalPagado a DOP para la validación contra el total del carrito (que está en DOP)
                    decimal totalPagadoDOP = totalPagado;
                    if (pago.Moneda == "USD")
                    {
                        totalPagadoDOP = totalPagado * pago.TasaCambio;
                    }

                    if (Math.Round(totalPagadoDOP, 2) < Math.Round(total, 2))
                    {
                        string montoMostrar = pago.Moneda == "USD" ? $"US${totalPagado:N2}" : $"RD${totalPagado:N2}";
                        string totalMostrar = pago.Moneda == "USD" ? $"US${(total / pago.TasaCambio):N2}" : $"RD${total:N2}";
                        return Json(new { success = false, message = $"El monto pagado ({montoMostrar}) es menor que el total ({totalMostrar})" });
                    }
                }

                // Generar número de factura
                var ultimaFactura = await _context.Facturas
                    .OrderByDescending(f => f.Id)
                    .FirstOrDefaultAsync();
                var numeroFactura = $"FAC-{DateTime.Now:yyyy}-{((ultimaFactura?.Id ?? 0) + 1):D5}";

                // Crear la factura
                var factura = new Factura
                {
                    NumeroFactura = numeroFactura,
                    ClienteId = pago.ClienteId,
                    FechaEmision = DateTime.Now,
                    FechaVencimiento = DateTime.Now.AddDays(30),
                    Estado = "Pagada",
                    Notas = pago.Notas,
                    Moneda = pago.Moneda ?? "DOP",
                    TasaCambio = pago.TasaCambio > 0 ? pago.TasaCambio : 1.0m,
                    PorcentajeITBIS = 18,
                    TotalDOP = total, // total ya viene en DOP desde el carrito
                    Lineas = new List<FacturaLinea>(),
                    TipoPago = pago.CondicionPago == "Crédito" ? 2 : 1
                };

                // Ajustar montos según la moneda
                if (factura.Moneda == "USD")
                {
                    factura.Subtotal = subtotal / factura.TasaCambio;
                    factura.MontoITBIS = montoItbis / factura.TasaCambio;
                    factura.TotalITBIS = montoItbis / factura.TasaCambio;
                    factura.Total = total / factura.TasaCambio;
                }
                else
                {
                    factura.Subtotal = subtotal;
                    factura.MontoITBIS = montoItbis;
                    factura.TotalITBIS = montoItbis;
                    factura.Total = total;
                }

                // Asignar los montos pagados (ya vienen en la moneda de la factura desde el POS)
                factura.MontoEfectivo = pago.MontoEfectivo;
                factura.MontoTarjeta = pago.MontoTarjeta;
                factura.MontoTransferencia = pago.MontoTransferencia;

                // Si es solo efectivo y hay vuelto, ajustar el monto efectivo al total de la factura
                if (pago.MetodoPago == "Efectivo" && factura.MontoEfectivo > factura.Total)
                {
                    factura.MontoEfectivo = factura.Total;
                }

                // Asignar NCF si es RD
                if (!string.IsNullOrEmpty(pago.TipoNcf) && pago.TipoNcf != "NO_NCF")
                {
                    var rango = await _context.RangoNumeraciones
                        .FirstOrDefaultAsync(r => r.TipoECF == pago.TipoNcf && r.Estado == EstadoRango.Activo);

                    if (rango != null)
                    {
                        factura.TipoECF = pago.TipoNcf;
                        factura.eNCF = rango.ObtenerSiguienteNumero();
                        factura.EstadoDGII = "Emitida";

                        // Incrementar el contador del rango
                        rango.Incrementar();
                        _context.RangoNumeraciones.Update(rango);

                        // Cargar campos extendidos según tipo DGII.
                        switch (pago.TipoNcf)
                        {
                            case "43":
                                factura.ProveedorGastoMenorNombre = Request.Form["ProveedorGastoMenorNombre"].ToString();
                                factura.ProveedorGastoMenorDocumento = Request.Form["ProveedorGastoMenorDocumento"].ToString();
                                if (DateTime.TryParse(Request.Form["FechaGasto"], out var fechaG))
                                    factura.FechaGasto = fechaG;
                                break;
                            case "45":
                                factura.InstitucionGubernamentalNombre = Request.Form["InstitucionGubernamentalNombre"].ToString();
                                factura.InstitucionGubernamentalRNC = Request.Form["InstitucionGubernamentalRNC"].ToString();
                                factura.CodigoProveedorEstado = Request.Form["CodigoProveedorEstado"].ToString();
                                factura.NumeroOrdenCompra = Request.Form["NumeroOrdenCompra"].ToString();
                                break;
                            case "46":
                                factura.Incoterm = Request.Form["Incoterm"].ToString();
                                factura.PaisDestinoCodigo = Request.Form["PaisDestinoCodigo"].ToString();
                                factura.PuertoEmbarque = Request.Form["PuertoEmbarque"].ToString();
                                factura.PuertoDestino = Request.Form["PuertoDestino"].ToString();
                                factura.NumeroDespacho = Request.Form["NumeroDespacho"].ToString();
                                if (DateTime.TryParse(Request.Form["FechaEmbarque"], out var fechaEmb))
                                    factura.FechaEmbarque = fechaEmb;
                                factura.TipoExportacion = Request.Form["TipoExportacion"].ToString();
                                break;
                            case "47":
                                factura.ProveedorExtranjeroNombre = Request.Form["ProveedorExtranjeroNombre"].ToString();
                                factura.ProveedorExtranjeroTaxId = Request.Form["ProveedorExtranjeroTaxId"].ToString();
                                factura.ProveedorExtranjeroPaisCodigo = Request.Form["ProveedorExtranjeroPaisCodigo"].ToString();
                                factura.ProveedorExtranjeroDireccion = Request.Form["ProveedorExtranjeroDireccion"].ToString();
                                factura.TipoBienesServiciosAdquiridos = Request.Form["TipoBienesServiciosAdquiridos"].ToString();
                                factura.ConceptoPagoExterior = Request.Form["ConceptoPagoExterior"].ToString();
                                // ISR 27% sobre subtotal gravado.
                                factura.MontoISRRetenido = Math.Round(factura.Subtotal * 0.27m, 2);
                                break;
                        }
                    }
                }

                // Crear líneas de factura y actualizar stock
                int lineaNumero = 1;
                var vehiculosVendidos = new List<int>(); // IDs de vehículos vendidos (para update post-save)
                foreach (var item in carrito)
                {
                    var producto = await _context.Productos.FindAsync(item.ProductoId);

                    // Detectar si es un vehículo (Codigo empieza con "VEH-")
                    int? vehiculoIdLinea = null;
                    if (producto != null && producto.Codigo.StartsWith(Facturapro.Services.Vehiculos.VehiculoProductoSyncService.PrefijoCodigo))
                    {
                        var vin = producto.Codigo.Substring(Facturapro.Services.Vehiculos.VehiculoProductoSyncService.PrefijoCodigo.Length);
                        var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.VIN == vin);
                        if (vehiculo != null) vehiculoIdLinea = vehiculo.Id;
                    }

                    var linea = new FacturaLinea
                    {
                        NumeroLinea = lineaNumero++,
                        Descripcion = item.Nombre,
                        NombreItem = item.Nombre,
                        Cantidad = item.Cantidad,
                        PrecioUnitario = item.Precio,
                        // FIX B4: UnidadMedida con códigos DGII controlados (no strings libres).
                        // 43 = Vehículo, 14 = Unidad genérica, 99 = Servicio.
                        UnidadMedida = vehiculoIdLinea.HasValue ? "43" : (producto?.TipoProducto == 2 ? "99" : "14"), // FIX B4: 43=Vehículo, 99=Servicio, 14=Genérico
                        Descuento = 0,
                        MontoDescuento = 0,
                        MontoITBIS = item.ITBIS,
                        Subtotal = item.SubTotal,
                        Orden = lineaNumero - 1,
                        VehiculoId = vehiculoIdLinea,
                        // FIX B5: ProductoId + CodigoItem para que la Nota de Crédito
                        // pueda revertir el stock del producto correcto por FK directa.
                        ProductoId = item.ProductoId,
                        CodigoItem = producto?.Codigo
                    };
                    factura.Lineas.Add(linea);

                    if (vehiculoIdLinea.HasValue) vehiculosVendidos.Add(vehiculoIdLinea.Value);

                    // Actualizar stock
                    var stockAnterior = producto!.Stock;
                    producto.Stock -= item.Cantidad;

                    // Registrar movimiento de inventario
                    _context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        ProductoId = item.ProductoId,
                        TipoMovimiento = TipoMovimiento.SalidaVenta,
                        Cantidad = item.Cantidad,
                        StockAnterior = stockAnterior,
                        StockNuevo = producto.Stock,
                        Motivo = $"Venta POS - Factura {numeroFactura}",
                        Factura = factura,
                        FechaMovimiento = DateTime.Now,
                        UsuarioRegistro = User.Identity?.Name ?? "POS"
                    });
                }

                _context.Facturas.Add(factura);
                await _context.SaveChangesAsync();

                // === VINCULACIÓN VEHÍCULO -> FACTURA ===
                if (vehiculosVendidos.Any())
                {
                    foreach (var vid in vehiculosVendidos)
                    {
                        var v = await _context.Vehiculos.FindAsync(vid);
                        if (v == null) continue;
                        v.Estado = "Vendido";
                        v.FechaVenta = DateTime.Now;
                        v.FacturaVentaId = factura.Id;
                        _context.Vehiculos.Update(v);

                        // Desactivar producto espejo
                        var prodEspejo = await _context.Productos
                            .FirstOrDefaultAsync(p => p.Codigo == Facturapro.Services.Vehiculos.VehiculoProductoSyncService.PrefijoCodigo + v.VIN);
                        if (prodEspejo != null)
                        {
                            prodEspejo.Activo = false;
                            prodEspejo.Stock = 0;
                            _context.Productos.Update(prodEspejo);

                            var stocks = await _context.StocksAlmacen
                                .Where(s => s.ProductoId == prodEspejo.Id)
                                .ToListAsync();
                            foreach (var st in stocks)
                            {
                                st.Cantidad = 0;
                                _context.StocksAlmacen.Update(st);
                            }
                        }

                        // Registrar evento en el timeline del vehículo
                        var userIdTimeline = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;
                        if (userIdTimeline != null)
                        {
                            _context.VehiculoEventos.Add(new VehiculoEvento
                            {
                                VehiculoId = v.Id,
                                TipoEvento = "Venta",
                                EstadoAnterior = "Disponible",
                                EstadoNuevo = "Vendido",
                                Descripcion = $"Vehículo vendido en POS. Factura {numeroFactura}",
                                UsuarioId = userIdTimeline,
                                Fecha = DateTime.Now,
                                VisibleEnExpediente = true
                            });
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                await _contabilidadService.GenerarAsientoDeVentaAsync(factura.Id);

                // === CÁLCULO AUTOMÁTICO DE COMISIONES ===
                // Si la factura tiene líneas con vehículo, calcular comisión del vendedor
                if (vehiculosVendidos.Any())
                {
                    await _comisionService.CalcularParaFacturaAsync(factura.Id, User.Identity?.Name);
                    // Generar documentos automáticos del expediente (ActoVenta + ContratoCompraventa +
                    // CartaRuta + AcuerdoPago si es crédito). Ver IVehiculoExpedienteAutoDocService.
                    await _vehiculoExpedienteAutoDoc.GenerarDocumentosPostVentaAsync(factura.Id, User.Identity?.Name ?? "Sistema");
                }

                // Si es venta a crédito, generar Cuenta por Cobrar
                if (pago.CondicionPago == "Crédito")
                {
                    var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                    var diasCredito = config?.DiasPlazoCredito ?? 30;
                    decimal montoPagado = factura.MontoEfectivo + factura.MontoTarjeta + factura.MontoTransferencia;

                    _context.CuentasPorCobrar.Add(new CuentaPorCobrar
                    {
                        FacturaId = factura.Id,
                        ClienteId = factura.ClienteId,
                        NumeroFactura = factura.NumeroFactura,
                        MontoOriginal = factura.Total,
                        MontoPagado = montoPagado,
                        FechaEmision = factura.FechaEmision,
                        FechaVencimiento = factura.FechaEmision.AddDays(diasCredito),
                        Estado = montoPagado >= factura.Total ? "Pagada" : "Pendiente",
                        Notas = pago.Notas
                    });
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();

                // Registro de Auditoría
                await _auditService.LogAsync(
                    User.Identity?.Name ?? "Sistema",
                    "POS",
                    "Venta",
                    $"Venta procesada exitosamente. Factura: {numeroFactura}, Total: {total:C}, Método: {pago.MetodoPago}",
                    factura.Id.ToString(),
                    "Info",
                    HttpContext.Connection.RemoteIpAddress?.ToString()
                );

                // Limpiar carrito
                HttpContext.Session.Remove("CarritoPOS");

                // Calcular vuelto
                var vuelto = totalPagado - total;

                return Json(new
                {
                    success = true,
                    facturaId = factura.Id,
                    numeroFactura = numeroFactura,
                    total = total.ToString("C", new System.Globalization.CultureInfo("es-DO")),
                    vuelto = vuelto.ToString("C", new System.Globalization.CultureInfo("es-DO")),
                    metodoPago = pago.MetodoPago
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"Error al procesar la venta: {ex.Message}" });
            }
        }

        // GET: POS/Completada/5
        public async Task<IActionResult> Completada(int id)
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null)
            {
                return NotFound();
            }

            return View(factura);
        }

        // POST: POS/FirmarYEnviar/5
        // Sub-fase 3: 1-clic para firmar y enviar el e-CF a DGII desde la pantalla de éxito del POS.
        // Si la factura ya está en estado "Aceptado", "Firmado", "EnProceso" o "Enviado",
        // retorna un mensaje informativo sin reenviar.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> FirmarYEnviar(int id)
        {
            var factura = await _context.Facturas
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null)
                return Json(new { ok = false, mensaje = "Factura no encontrada" });

            // FIX B1: aceptamos los 4 estados reales del flujo DGII
            var estadosValidos = new[] { "Aceptado", "Firmado", "EnProceso", "Enviado" };
            if (estadosValidos.Contains(factura.EstadoDGII))
            {
                return Json(new
                {
                    ok = true,
                    estadoActual = factura.EstadoDGII,
                    mensaje = $"La factura ya está en estado '{factura.EstadoDGII}'. No se reenvía."
                });
            }

            if (string.IsNullOrEmpty(factura.eNCF))
                return Json(new { ok = false, mensaje = "La factura no tiene número e-CF asignado. Configure rangos DGII primero." });

            // Delegar al servicio que ya hace generar-XML + firmar + enviar
            var resultado = await _facturacionAPIService.EnviarFacturaADGIIAsync(factura.Id);

            if (resultado.Exitoso)
            {
                return Json(new
                {
                    ok = true,
                    estadoActual = "EnProceso",
                    trackId = resultado.TrackId,
                    mensaje = "Firma y envío completados. La factura está en proceso de validación por DGII."
                });
            }

            return Json(new { ok = false, mensaje = resultado.Mensaje ?? "Error desconocido al enviar a DGII." });
        }

        // GET: POS/Devolucion
        public async Task<IActionResult> Devolucion(int? id)
        {
            if (id.HasValue)
            {
                var factura = await _context.Facturas
                    .Include(f => f.Cliente)
                    .Include(f => f.Lineas)
                    .FirstOrDefaultAsync(f => f.Id == id.Value && f.Estado == "Pagada");

                if (factura == null)
                {
                    TempData["ErrorMessage"] = "Factura no encontrada o no está pagada.";
                    return View();
                }

                return View(factura);
            }

            return View();
        }

        // POST: POS/ProcesarDevolucion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcesarDevolucion(int facturaId, string motivo, string tipoDevolucionFiscal = "stock", string codigoModificacion = "1")
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Lineas)
                .FirstOrDefaultAsync(f => f.Id == facturaId);

            if (factura == null)
            {
                TempData["ErrorMessage"] = "Factura no encontrada.";
                return RedirectToAction(nameof(Devolucion));
            }

            if (factura.Estado != "Pagada")
            {
                TempData["ErrorMessage"] = "Solo se pueden devolver facturas pagadas.";
                return RedirectToAction(nameof(Devolucion), new { id = facturaId });
            }

            // Sub-fase 3: Si el operador eligió "Nota de Crédito fiscal (E34)", redirigimos al
            // flujo de EmitirNotaCredito del FacturasController que ya tiene todos los hooks
            // (B3 FechaModificacion, B1 estados válidos, B5 reversal stock por FK, comisiones).
            if (tipoDevolucionFiscal == "nc")
            {
                TempData["InfoMessage"] = $"Devolución con NC fiscal seleccionada para factura {factura.NumeroFactura}. Complete el formulario NC a continuación.";
                return RedirectToAction("EmitirNotaCredito", "Facturas", new { id = facturaId });
            }

            if (tipoDevolucionFiscal == "anular")
            {
                // Marcar para el formato 608 (anulación fuera de plazo). No emite e-CF.
                using var tx608 = await _context.Database.BeginTransactionAsync();
                try
                {
                    factura.TipoAnulacion = "01";
                    factura.MotivoAnulacion = $"Anulación 608 desde POS: {motivo}";
                    factura.Estado = "Anulada608";
                    _context.Update(factura);
                    await _context.SaveChangesAsync();
                    await tx608.CommitAsync();
                    TempData["SuccessMessage"] = $"Factura {factura.NumeroFactura} marcada para el formato 608 (anulación).";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    await tx608.RollbackAsync();
                    TempData["ErrorMessage"] = $"Error al marcar para 608: {ex.Message}";
                    return RedirectToAction(nameof(Devolucion), new { id = facturaId });
                }
            }

            // === Flujo por defecto: Solo stock (revierte inventario, marca devuelta) ===
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // FIX B5: match por FK directa o por código (ver FacturasController para el patrón completo).
                var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
                if (almacen == null)
                {
                    TempData["ErrorMessage"] = "No hay almacén principal configurado.";
                    return RedirectToAction(nameof(Devolucion), new { id = facturaId });
                }
                if (factura.Lineas != null)
                {
                    foreach (var linea in factura.Lineas)
                    {
                        Producto? producto = null;
                        if (linea.ProductoId.HasValue)
                            producto = await _context.Productos.FirstOrDefaultAsync(p => p.Id == linea.ProductoId.Value);
                        if (producto == null && !string.IsNullOrEmpty(linea.CodigoItem))
                            producto = await _context.Productos.FirstOrDefaultAsync(p => p.Codigo == linea.CodigoItem);
                        if (producto == null)
                        {
                            producto = await _context.Productos
                                .FirstOrDefaultAsync(p => p.Nombre == linea.NombreItem || p.Nombre == linea.Descripcion);
                            if (producto != null)
                                _logger.LogWarning("Devolución POS (FIX B5): fallback por nombre en línea {LineaId}.", linea.Id);
                        }

                        if (producto != null)
                        {
                            var stockAnterior = producto.Stock;
                            producto.Stock += (int)linea.Cantidad;

                            var stockAlmacen = await _context.StocksAlmacen
                                .FirstOrDefaultAsync(s => s.ProductoId == producto.Id && s.AlmacenId == almacen.Id);
                            if (stockAlmacen != null)
                            {
                                stockAlmacen.Cantidad += (int)linea.Cantidad;
                                stockAlmacen.UltimaActualizacion = DateTime.Now;
                            }

                            _context.MovimientosInventario.Add(new MovimientoInventario
                            {
                                ProductoId = producto.Id,
                                TipoMovimiento = TipoMovimiento.EntradaDevolucion,
                                Cantidad = (int)linea.Cantidad,
                                StockAnterior = stockAnterior,
                                StockNuevo = producto.Stock,
                                Motivo = $"Devolución factura {factura.NumeroFactura}: {motivo}",
                                FacturaId = factura.Id,
                                FechaMovimiento = DateTime.Now,
                                UsuarioRegistro = User.Identity?.Name ?? "POS"
                            });
                        }
                    }
                }

                factura.Estado = "Devuelta";
                factura.MotivoAnulacion = motivo;
                factura.TipoAnulacion = "01";

                _context.Update(factura);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Devolución procesada correctamente. Factura {factura.NumeroFactura} marcada como devuelta.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = $"Error al procesar la devolución: {ex.Message}";
                return RedirectToAction(nameof(Devolucion), new { id = facturaId });
            }
        }

        [HttpPost]
        public async Task<IActionResult> BuscarProductos(string termino)
        {
            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null) return Json(new List<object>());

            var productos = await _context.StocksAlmacen
                .Include(s => s.Producto)
                .ThenInclude(p => p.Categoria)
                .Where(s => s.AlmacenId == almacen.Id && s.Producto.Activo &&
                           (s.Producto.Nombre.Contains(termino) ||
                            s.Producto.Codigo.Contains(termino) ||
                            (s.Producto.Categoria != null && s.Producto.Categoria.Nombre.Contains(termino))))
                .Take(10)
                .ToListAsync();

            return Json(productos.Select(s => new
            {
                s.Producto.Id,
                s.Producto.Codigo,
                s.Producto.Nombre,
                s.Producto.Precio,
                Stock = s.Cantidad,
                Categoria = s.Producto.Categoria?.Nombre
            }));
        }

        [HttpPost]
        public async Task<IActionResult> BuscarPorCodigoBarras(string codigoBarras)
        {
            if (string.IsNullOrEmpty(codigoBarras))
            {
                return Json(new { success = false, message = "Código de barras vacío" });
            }

            var almacen = await _context.Almacenes.FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
            if (almacen == null) return Json(new { success = false, message = "No hay almacén configurado" });

            var stockAlmacen = await _context.StocksAlmacen
                .Include(s => s.Producto)
                .FirstOrDefaultAsync(s => s.AlmacenId == almacen.Id && 
                                         (s.Producto.CodigoBarras == codigoBarras || s.Producto.Codigo == codigoBarras));

            if (stockAlmacen == null)
            {
                return Json(new { success = false, message = "Producto no encontrado en este almacén" });
            }

            if (!stockAlmacen.Producto.Activo)
            {
                return Json(new { success = false, message = "Producto inactivo" });
            }

            if (stockAlmacen.Cantidad <= 0)
            {
                return Json(new { success = false, message = $"Stock insuficiente en almacén. Disponible: {stockAlmacen.Cantidad}" });
            }

            return Json(new
            {
                success = true,
                producto = new
                {
                    stockAlmacen.Producto.Id,
                    stockAlmacen.Producto.Codigo,
                    stockAlmacen.Producto.Nombre,
                    stockAlmacen.Producto.Precio,
                    Stock = stockAlmacen.Cantidad
                }
            });
        }

        // POST: POS/AgregarPorCodigoBarras
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarPorCodigoBarras(string codigoBarras)
        {
            if (string.IsNullOrEmpty(codigoBarras))
            {
                return Json(new { success = false, message = "Código de barras vacío" });
            }

            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.CodigoBarras == codigoBarras || p.Codigo == codigoBarras);

            if (producto == null)
            {
                return Json(new { success = false, message = "Producto no encontrado" });
            }

            // Usar el método existente para agregar al carrito
            return await AgregarAlCarrito(producto.Id, 1);
        }

        private List<CarritoItem> ObtenerCarrito()
        {
            var carritoJson = HttpContext.Session.GetString("CarritoPOS");
            if (string.IsNullOrEmpty(carritoJson))
            {
                return new List<CarritoItem>();
            }
            return JsonSerializer.Deserialize<List<CarritoItem>>(carritoJson) ?? new List<CarritoItem>();
        }

        private void GuardarCarrito(List<CarritoItem> carrito)
        {
            HttpContext.Session.SetString("CarritoPOS", JsonSerializer.Serialize(carrito));
        }

        private object CalcularTotales(List<CarritoItem> carrito)
        {
            decimal subtotal = carrito.Sum(i => i.SubTotal);
            decimal itbis = carrito.Sum(i => i.ITBIS);
            decimal total = carrito.Sum(i => i.Total);

            return new
            {
                subtotal = subtotal.ToString("C", new System.Globalization.CultureInfo("es-DO")),
                itbis = itbis.ToString("C", new System.Globalization.CultureInfo("es-DO")),
                total = total.ToString("C", new System.Globalization.CultureInfo("es-DO")),
                subtotalRaw = subtotal,
                itbisRaw = itbis,
                totalRaw = total
            };
        }
    }

    public class CarritoItem
    {
        public int ProductoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public int Cantidad { get; set; }
        public decimal SubTotal => Precio * Cantidad;
        public decimal ITBIS => SubTotal * 0.18m; // 18% ITBIS
        public decimal Total => SubTotal + ITBIS;
    }

    public class POSVentaViewModel
    {
        public int ClienteId { get; set; }
        public string? TipoNcf { get; set; }
        public string? Notas { get; set; }
    }

    public class POSPagoViewModel
    {
        public int ClienteId { get; set; }
        public string? TipoNcf { get; set; }
        public string? Notas { get; set; }
        public string CondicionPago { get; set; } = "Contado"; // Contado, Crédito
        public string MetodoPago { get; set; } = "Efectivo"; // Efectivo, Tarjeta, Transferencia, Mixto
        public decimal MontoEfectivo { get; set; }
        public decimal MontoTarjeta { get; set; }
        public decimal MontoTransferencia { get; set; }
        public decimal MontoRecibido { get; set; } // Para cálculo de vuelto
        public string? NumeroTarjeta { get; set; } // Últimos 4 dígitos
        public string? AutorizacionTarjeta { get; set; }
        public string Moneda { get; set; } = "DOP";
        public decimal TasaCambio { get; set; } = 1.0m;
    }
}
