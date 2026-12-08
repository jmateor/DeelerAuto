using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VehiculosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoService _vehiculoService;
        private readonly IVehiculoProductoSyncService _syncService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly Services.Currency.IExchangeRateService _exchangeRate;
        private readonly IVehiculoFotoService _fotos;

        public VehiculosController(
            ApplicationDbContext context,
            IVehiculoService vehiculoService,
            IVehiculoProductoSyncService syncService,
            UserManager<ApplicationUser> userManager,
            Services.Currency.IExchangeRateService exchangeRate,
            IVehiculoFotoService fotos)
        {
            _context = context;
            _vehiculoService = vehiculoService;
            _syncService = syncService;
            _userManager = userManager;
            _exchangeRate = exchangeRate;
            _fotos = fotos;
        }

        // GET: Vehiculos
        public async Task<IActionResult> Index(VehiculoListViewModel filtro)
        {
            var vehiculos = await _vehiculoService.ListarAsync(
                buscar: filtro.Buscar,
                marcaId: filtro.MarcaId,
                modeloId: filtro.ModeloId,
                estado: filtro.Estado,
                sucursalId: filtro.SucursalId,
                almacenId: filtro.AlmacenId,
                anio: filtro.Anio,
                fechaDesde: filtro.FechaDesde,
                fechaHasta: filtro.FechaHasta);

            filtro.Vehiculos = vehiculos;
            filtro.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            filtro.Modelos = await _context.Modelos.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            filtro.Sucursales = await _context.Sucursales.ToListAsync();
            filtro.Almacenes = await _context.Almacenes.ToListAsync();

            return View(filtro);
        }

        // GET: Vehiculos/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(id.Value, includeAll: true);
            if (vehiculo == null) return NotFound();

            // Conversión DOP/USD en vivo: la entidad Vehiculo sigue en DOP,
            // la conversión se calcula en runtime vía VM. Si la API BCRD está
            // caída, el IExchangeRateService cae al fallback de
            // ConfiguracionIntegracion.TasaUSD.
            var tasa = await _exchangeRate.GetLatestRateAsync();
            var fechaTasa = DateTime.Now;

            var vm = new Models.ViewModels.VehiculoPrecioViewModel
            {
                Vehiculo = vehiculo,
                TasaUSD = tasa,
                FechaTasa = fechaTasa
            };

            return View(vm);
        }

        /// <summary>Muestra las fotos, características y precio de venta para presentar la unidad al comprador.</summary>
        public async Task<IActionResult> Presentar(int id)
        {
            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(id, includeAll: true);
            return vehiculo == null ? NotFound() : View(vehiculo);
        }

        // GET: Vehiculos/Create (Alias para compatibilidad)
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public IActionResult Create()
        {
            return RedirectToAction(nameof(Recibir));
        }

        // GET: Vehiculos/Ingreso (Alias para compatibilidad)
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public IActionResult Ingreso()
        {
            return RedirectToAction(nameof(Recibir));
        }

        // GET: Vehiculos/Recibir
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public IActionResult Ingresos() => View();

        // Compra y consignación; la parte de pago se recibe al formalizar la venta.
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Recibir(string? origen)
        {
            var vm = new VehiculoRecepcionViewModel { Origen = origen == "Consignacion" ? origen : "CompraDirecta" };
            await CargarListasParaRecepcionAsync(vm);
            return View(vm);
        }

        // POST: Vehiculos/Recibir
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        [RequestSizeLimit(45 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 45 * 1024 * 1024)]
        public async Task<IActionResult> Recibir(VehiculoRecepcionViewModel vm)
        {
            vm.VIN = (vm.VIN ?? string.Empty).Trim().ToUpperInvariant();
            foreach (var error in vm.FotosRecepcion.Validar())
                ModelState.AddModelError($"FotosRecepcion.{error.Campo}", error.Error);
            if (vm.Origen is not ("CompraDirecta" or "Consignacion"))
                ModelState.AddModelError(nameof(vm.Origen), "Usa el ingreso de financiera o el cierre de venta para recibir una parte de pago.");
            if (await _vehiculoService.ObtenerPorVinAsync(vm.VIN) != null)
                ModelState.AddModelError("VIN", "Ya existe un vehículo con ese VIN");

            if (ModelState.IsValid)
            {
                var vehiculo = new Vehiculo
                {
                    VIN = vm.VIN,
                    Placa = vm.Placa,
                    MarcaId = vm.MarcaId,
                    ModeloId = vm.ModeloId,
                    Anio = vm.Anio,
                    ColorId = vm.ColorId,
                    CategoriaVehiculoId = vm.CategoriaVehiculoId,
                    NumeroMotor = vm.NumeroMotor,
                    NumeroChasis = vm.NumeroChasis,
                    Cilindrada = vm.Cilindrada,
                    Transmision = vm.Transmision,
                    Combustible = vm.Combustible,
                    Traccion = vm.Traccion,
                    Kilometraje = vm.Kilometraje,
                    NumeroPuertas = vm.NumeroPuertas,
                    NumeroPasajeros = vm.NumeroPasajeros,
                    Condicion = vm.Condicion,
                    Origen = vm.Origen,
                    ProveedorId = vm.ProveedorId,
                    ClientePropietarioId = vm.ClientePropietarioId,
                    SucursalId = vm.SucursalId,
                    AlmacenId = vm.AlmacenId,
                    Fila = vm.Fila,
                    Posicion = vm.Posicion,
                    FechaIngreso = vm.FechaIngreso == default ? DateTime.Now : vm.FechaIngreso,
                    FechaLiberacionEstimada = vm.FechaLiberacionEstimada,
                    Estado = "Recibido",
                    PrecioCompra = vm.PrecioCompra,
                    NotasGenerales = vm.NotasGenerales
                };

                var userId = _userManager.GetUserId(User) ?? string.Empty;
                var id = await _vehiculoService.CrearAsync(vehiculo, userId);

                try
                {
                    foreach (var foto in vm.FotosRecepcion.Archivos())
                        await _fotos.SubirAsync(id, foto.Archivo!, foto.Descripcion, userId, HttpContext.RequestAborted);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbUpdateException)
                {
                    TempData["Error"] = "El vehículo ya fue registrado, pero faltan fotos por guardar. Completa las fotos desde su expediente; no registres la unidad otra vez.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                // Sincronizar con Producto para que aparezca en el POS
                await _syncService.SincronizarProductoEspejoAsync(id);

                TempData["Success"] = "Vehículo recibido correctamente y sincronizado con POS";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (vm.FotosRecepcion.Archivos().Any(f => f.Archivo != null))
                ModelState.AddModelError(string.Empty, "Corrige los datos y vuelve a seleccionar las fotos: todavía no se ha guardado la recepción.");
            await CargarListasParaRecepcionAsync(vm);
            return View(vm);
        }

        // GET: Vehiculos/Edit/5
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var vehiculo = await _context.Vehiculos.FindAsync(id);
            if (vehiculo == null) return NotFound();

            var vm = new VehiculoEditViewModel
            {
                Id = vehiculo.Id,
                VIN = vehiculo.VIN,
                Placa = vehiculo.Placa,
                MarcaId = vehiculo.MarcaId,
                ModeloId = vehiculo.ModeloId,
                Anio = vehiculo.Anio,
                ColorId = vehiculo.ColorId,
                CategoriaVehiculoId = vehiculo.CategoriaVehiculoId,
                NumeroMotor = vehiculo.NumeroMotor,
                NumeroChasis = vehiculo.NumeroChasis,
                Cilindrada = vehiculo.Cilindrada,
                Transmision = vehiculo.Transmision,
                Combustible = vehiculo.Combustible,
                Traccion = vehiculo.Traccion,
                Kilometraje = vehiculo.Kilometraje,
                NumeroPuertas = vehiculo.NumeroPuertas,
                NumeroPasajeros = vehiculo.NumeroPasajeros,
                Condicion = vehiculo.Condicion,
                Origen = vehiculo.Origen,
                ProveedorId = vehiculo.ProveedorId,
                ClientePropietarioId = vehiculo.ClientePropietarioId,
                SucursalId = vehiculo.SucursalId,
                AlmacenId = vehiculo.AlmacenId,
                Fila = vehiculo.Fila,
                Posicion = vehiculo.Posicion,
                FechaIngreso = vehiculo.FechaIngreso,
                FechaLiberacionEstimada = vehiculo.FechaLiberacionEstimada,
                Estado = vehiculo.Estado,
                PrecioCompra = vehiculo.PrecioCompra,
                PrecioLista = vehiculo.PrecioLista,
                PrecioVentaPublico = vehiculo.PrecioVentaPublico,
                PorcentajeComisionVendedor = vehiculo.PorcentajeComisionVendedor,
                NotasGenerales = vehiculo.NotasGenerales
            };
            await CargarListasParaEdicionAsync(vm);
            return View(vm);
        }

        // POST: Vehiculos/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> Edit(int id, VehiculoEditViewModel vm)
        {
            if (id != vm.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var vehiculo = await _context.Vehiculos.FindAsync(id);
                if (vehiculo == null) return NotFound();

                vehiculo.VIN = vm.VIN;
                vehiculo.Placa = vm.Placa;
                vehiculo.MarcaId = vm.MarcaId;
                vehiculo.ModeloId = vm.ModeloId;
                vehiculo.Anio = vm.Anio;
                vehiculo.ColorId = vm.ColorId;
                vehiculo.CategoriaVehiculoId = vm.CategoriaVehiculoId;
                vehiculo.NumeroMotor = vm.NumeroMotor;
                vehiculo.NumeroChasis = vm.NumeroChasis;
                vehiculo.Cilindrada = vm.Cilindrada;
                vehiculo.Transmision = vm.Transmision;
                vehiculo.Combustible = vm.Combustible;
                vehiculo.Traccion = vm.Traccion;
                vehiculo.Kilometraje = vm.Kilometraje;
                vehiculo.NumeroPuertas = vm.NumeroPuertas;
                vehiculo.NumeroPasajeros = vm.NumeroPasajeros;
                vehiculo.Condicion = vm.Condicion;
                vehiculo.Origen = vm.Origen;
                vehiculo.ProveedorId = vm.ProveedorId;
                vehiculo.ClientePropietarioId = vm.ClientePropietarioId;
                vehiculo.SucursalId = vm.SucursalId;
                vehiculo.AlmacenId = vm.AlmacenId;
                vehiculo.Fila = vm.Fila;
                vehiculo.Posicion = vm.Posicion;
                vehiculo.FechaLiberacionEstimada = vm.FechaLiberacionEstimada;
                vehiculo.Estado = vm.Estado;
                vehiculo.PrecioCompra = vm.PrecioCompra;
                vehiculo.PrecioLista = vm.PrecioLista;
                vehiculo.PrecioVentaPublico = vm.PrecioVentaPublico;
                vehiculo.PorcentajeComisionVendedor = vm.PorcentajeComisionVendedor;
                vehiculo.NotasGenerales = vm.NotasGenerales;

                var userId = _userManager.GetUserId(User) ?? string.Empty;
                await _vehiculoService.ActualizarAsync(vehiculo, userId);

                // Re-sincronizar con Producto (precio, estado, descripción)
                await _syncService.SincronizarProductoEspejoAsync(id);

                TempData["Success"] = "Vehículo actualizado y sincronizado con POS";
                return RedirectToAction(nameof(Details), new { id });
            }
            await CargarListasParaEdicionAsync(vm);
            return View(vm);
        }

        // GET: Vehiculos/Delete/5
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var vehiculo = await _vehiculoService.ObtenerPorIdAsync(id.Value);
            if (vehiculo == null) return NotFound();
            return View(vehiculo);
        }

        // POST: Vehiculos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            await _vehiculoService.EliminarAsync(id, userId);

            // Al desactivar el vehículo, también desactivar su producto espejo para que
            // no siga apareciendo en el POS.
            var productoEspejo = await _syncService.ObtenerProductoEspejoAsync(id);
            if (productoEspejo != null)
            {
                productoEspejo.Activo = false;
                productoEspejo.Stock = 0;
                _context.Productos.Update(productoEspejo);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Vehículo desactivado";
            return RedirectToAction(nameof(Index));
        }

        // === ENDPOINTS DE SINCRONIZACIÓN POS ===

        // POST: Vehiculos/SincronizarTodosProductosEspejo
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente")]
        public async Task<IActionResult> SincronizarTodosProductosEspejo()
        {
            var n = await _syncService.SincronizarTodosAsync();
            TempData["Success"] = $"Sincronización completa: {n} vehículos procesados";
            return RedirectToAction(nameof(Index));
        }

        // POST: Vehiculos/SincronizarProductoEspejo/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Gerente,Vendedor")]
        public async Task<IActionResult> SincronizarProductoEspejo(int id)
        {
            var result = await _syncService.SincronizarProductoEspejoAsync(id);
            var msg = result == 1 ? "Producto espejo creado y visible en POS"
                    : result == 2 ? "Producto espejo actualizado"
                    : "Vehículo no encontrado";
            TempData["Success"] = msg;
            return RedirectToAction(nameof(Details), new { id });
        }

        // AJAX: Verificar disponibilidad de VIN
        [HttpGet]
        public async Task<IActionResult> VerificarVinDisponible(string vin, int? excludeId = null)
        {
            var disponible = await _vehiculoService.VinDisponibleAsync(vin, excludeId);
            return Json(new { disponible });
        }

        // AJAX: Buscar por VIN
        [HttpGet]
        public async Task<IActionResult> BuscarVin(string vin)
        {
            var vehiculo = await _vehiculoService.ObtenerPorVinAsync(vin);
            if (vehiculo == null) return Json(new { encontrado = false });
            return Json(new
            {
                encontrado = true,
                id = vehiculo.Id,
                marca = vehiculo.Marca?.Nombre,
                modelo = vehiculo.Modelo?.Nombre,
                anio = vehiculo.Anio,
                estado = vehiculo.Estado
            });
        }

        // === helpers ===
        private async Task CargarListasParaRecepcionAsync(VehiculoRecepcionViewModel vm)
        {
            vm.Modelos = await _context.Modelos.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            vm.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            vm.Colores = await _context.Colores.OrderBy(c => c.Nombre).ToListAsync();
            vm.CategoriasVehiculo = await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync();
            vm.Proveedores = await _context.Proveedores.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync();
            vm.Clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
            vm.Sucursales = await _context.Sucursales.ToListAsync();
            vm.Almacenes = await _context.Almacenes.ToListAsync();
        }

        private async Task CargarListasParaEdicionAsync(VehiculoEditViewModel vm)
        {
            vm.Marcas = await _context.Marcas.Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            vm.Colores = await _context.Colores.OrderBy(c => c.Nombre).ToListAsync();
            vm.CategoriasVehiculo = await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync();
            vm.Proveedores = await _context.Proveedores.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync();
            vm.Clientes = await _context.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
            vm.Sucursales = await _context.Sucursales.ToListAsync();
            vm.Almacenes = await _context.Almacenes.ToListAsync();
        }
    }
}
