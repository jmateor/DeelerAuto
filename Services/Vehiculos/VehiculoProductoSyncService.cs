using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Sincroniza vehículos (tabla Vehiculos) con productos espejo (tabla Productos)
    /// para que el inventario vehicular aparezca en el POS y pueda venderse allí.
    ///
    /// Reglas:
    /// - Codigo del producto = "VEH-" + VIN
    /// - CodigoBarras = VIN (permite escaneo por lector de código de barras)
    /// - Stock siempre 1 (un vehículo = una unidad)
    /// - ControlaStock = true para que el POS valide disponibilidad
    /// - TipoProducto = 4 (Artículo único / Unitario) — usa el código 4 que añadiremos
    /// - Activo = true si el Vehiculo está "Disponible", "Listo Para Venta" o "En Exhibición"
    /// - Activo = false si está "Vendido", "En Custodia", "En Taller", "Reservado" (los reservados
    ///   vuelven a activarse al liberar la reserva)
    /// - Precio = Vehiculo.PrecioVentaPublico (con fallback a PrecioLista)
    ///
    /// El sync es idempotente: si el producto ya existe (por Codigo) se actualiza;
    /// si no, se crea. La relación inversa es por Codigo = "VEH-" + VIN.
    /// </summary>
    public interface IVehiculoProductoSyncService
    {
        Task<int> SincronizarProductoEspejoAsync(int vehiculoId);
        Task<int> SincronizarTodosAsync();
        Task<Producto?> ObtenerProductoEspejoAsync(int vehiculoId);
        Task<Producto?> ObtenerProductoEspejoPorVinAsync(string vin);
        Task<int?> ObtenerVehiculoIdPorProductoIdAsync(int productoId);
    }

    public class VehiculoProductoSyncService : IVehiculoProductoSyncService
    {
        private readonly ApplicationDbContext _context;

        // Estados del vehículo en los que el producto espejo debe estar Activo=true
        // (visible y vendible en el POS).
        private static readonly HashSet<string> EstadosVisiblesEnPos = new(StringComparer.OrdinalIgnoreCase)
        {
            "Disponible",
            "ListoParaVenta",
            "Listo Para Venta",
            "En Exhibición",
            "En Exhibicion",
            "EnPatio",
            "Recibido"  // Al recibir un vehículo entra automáticamente al inventario del POS.
        };

        // Prefijo del Codigo de producto para distinguir vehículos de productos normales.
        public const string PrefijoCodigo = "VEH-";

        public VehiculoProductoSyncService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> SincronizarProductoEspejoAsync(int vehiculoId)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.CategoriaVehiculo)
                .FirstOrDefaultAsync(v => v.Id == vehiculoId);

            if (vehiculo == null) return 0;

            var codigo = PrefijoCodigo + vehiculo.VIN;
            var productoExistente = await _context.Productos
                .FirstOrDefaultAsync(p => p.Codigo == codigo);

            var debeEstarActivo = EstadosVisiblesEnPos.Contains(vehiculo.Estado ?? "");
            // Precio: si tiene PrecioVentaPublico lo usa, si no usa PrecioLista, si no
            // calcula un 20% sobre el PrecioCompra como margen mínimo.
            var precioVenta = vehiculo.PrecioVentaPublico
                            ?? vehiculo.PrecioLista
                            ?? (vehiculo.PrecioCompra.HasValue ? vehiculo.PrecioCompra.Value * 1.20m : 0m);
            var descripcion = ConstruirDescripcion(vehiculo);

            if (productoExistente == null)
            {
                // Crear nuevo producto espejo
                var nuevo = new Producto
                {
                    Codigo = codigo,
                    CodigoBarras = vehiculo.VIN,
                    Nombre = $"{vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio}".Trim(),
                    Descripcion = descripcion,
                    Precio = precioVenta,
                    PrecioCompra = vehiculo.PrecioCompra ?? 0m,
                    CostoPromedio = vehiculo.PrecioCompra ?? 0m,
                    Stock = debeEstarActivo ? 1 : 0,
                    ControlaStock = true,
                    Activo = debeEstarActivo,
                    CategoriaId = vehiculo.CategoriaVehiculoId,
                    TipoProducto = 4, // 4 = Artículo único (vehículo)
                    UnidadMedida = "Unidad",
                    Ubicacion = vehiculo.AlmacenId > 0 ? $"Almacén {vehiculo.AlmacenId}" : null,
                    Icono = "ri-car-line",
                    StockMinimo = 0,
                    FechaCreacion = DateTime.Now
                };

                _context.Productos.Add(nuevo);
                await _context.SaveChangesAsync();

                // Sincronizar StocksAlmacen (el POS consulta aquí, no en Productos.Stock)
                await SincronizarStockAlmacenAsync(nuevo, vehiculo);

                return 1; // creado
            }
            else
            {
                // Actualizar producto existente
                productoExistente.Nombre = $"{vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio}".Trim();
                productoExistente.Descripcion = descripcion;
                productoExistente.Precio = precioVenta;
                productoExistente.PrecioCompra = vehiculo.PrecioCompra ?? productoExistente.PrecioCompra;
                productoExistente.CostoPromedio = vehiculo.PrecioCompra ?? productoExistente.CostoPromedio;
                productoExistente.CodigoBarras = vehiculo.VIN;
                productoExistente.CategoriaId = vehiculo.CategoriaVehiculoId;
                productoExistente.Activo = debeEstarActivo;

                // Stock: si se está vendiendo, será 0 después de la venta
                if (debeEstarActivo && productoExistente.Stock < 1)
                {
                    productoExistente.Stock = 1; // re-pone en stock si vuelve a estar disponible
                }
                else if (!debeEstarActivo)
                {
                    productoExistente.Stock = 0; // no disponible en POS
                }

                _context.Productos.Update(productoExistente);
                await _context.SaveChangesAsync();

                await SincronizarStockAlmacenAsync(productoExistente, vehiculo);

                return 2; // actualizado
            }
        }

        public async Task<int> SincronizarTodosAsync()
        {
            var vehiculos = await _context.Vehiculos
                .Where(v => v.Activo)
                .Select(v => v.Id)
                .ToListAsync();

            int contador = 0;
            foreach (var id in vehiculos)
            {
                var result = await SincronizarProductoEspejoAsync(id);
                if (result > 0) contador++;
            }
            return contador;
        }

        public async Task<Producto?> ObtenerProductoEspejoAsync(int vehiculoId)
        {
            var vehiculo = await _context.Vehiculos.FindAsync(vehiculoId);
            if (vehiculo == null) return null;
            return await _context.Productos
                .FirstOrDefaultAsync(p => p.Codigo == PrefijoCodigo + vehiculo.VIN);
        }

        public async Task<Producto?> ObtenerProductoEspejoPorVinAsync(string vin)
        {
            return await _context.Productos
                .FirstOrDefaultAsync(p => p.Codigo == PrefijoCodigo + vin);
        }

        public async Task<int?> ObtenerVehiculoIdPorProductoIdAsync(int productoId)
        {
            var producto = await _context.Productos.FindAsync(productoId);
            if (producto == null || !producto.Codigo.StartsWith(PrefijoCodigo)) return null;
            var vin = producto.Codigo.Substring(PrefijoCodigo.Length);
            var vehiculo = await _context.Vehiculos.FirstOrDefaultAsync(v => v.VIN == vin);
            return vehiculo?.Id;
        }

        // === Helpers ===

        private static string ConstruirDescripcion(Vehiculo v)
        {
            var partes = new List<string>();
            partes.Add($"VIN: {v.VIN}");
            if (!string.IsNullOrEmpty(v.Placa)) partes.Add($"Placa: {v.Placa}");
            if (!string.IsNullOrEmpty(v.NumeroMotor)) partes.Add($"Motor: {v.NumeroMotor}");
            if (!string.IsNullOrEmpty(v.NumeroChasis)) partes.Add($"Chasis: {v.NumeroChasis}");
            if (!string.IsNullOrEmpty(v.Transmision)) partes.Add($"Transmisión: {v.Transmision}");
            if (!string.IsNullOrEmpty(v.Combustible)) partes.Add($"Combustible: {v.Combustible}");
            if (v.Kilometraje > 0) partes.Add($"Kilometraje: {v.Kilometraje:N0} km");
            if (v.Color != null) partes.Add($"Color: {v.Color.Nombre}");
            if (v.CategoriaVehiculo != null) partes.Add($"Tipo: {v.CategoriaVehiculo.Nombre}");
            return string.Join(" | ", partes);
        }

        private async Task SincronizarStockAlmacenAsync(Producto producto, Vehiculo vehiculo)
        {
            // El POS consulta StocksAlmacen, no Productos.Stock directamente.
            // Si el vehículo tiene AlmacenId, sincronizamos ahí; si no, en el principal.
            int almacenId = vehiculo.AlmacenId;
            if (almacenId <= 0)
            {
                var principal = await _context.Almacenes
                    .FirstOrDefaultAsync(a => a.EsPrincipalAlmacen && a.Activo);
                if (principal != null) almacenId = principal.Id;
            }
            if (almacenId <= 0) return;

            var stock = await _context.StocksAlmacen
                .FirstOrDefaultAsync(s => s.ProductoId == producto.Id && s.AlmacenId == almacenId);

            if (stock == null)
            {
                _context.StocksAlmacen.Add(new StockAlmacen
                {
                    ProductoId = producto.Id,
                    AlmacenId = almacenId,
                    Cantidad = producto.Stock,
                    UltimaActualizacion = DateTime.Now
                });
            }
            else
            {
                stock.Cantidad = producto.Stock;
                stock.UltimaActualizacion = DateTime.Now;
                _context.StocksAlmacen.Update(stock);
            }
            await _context.SaveChangesAsync();
        }
    }
}
