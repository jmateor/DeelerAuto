using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Services.Vehiculos
{
    /// <summary>
    /// Servicio principal del módulo de vehículos.
    /// Coordina creación, edición, cambios de estado, movimientos de patio
    /// y registro automático de eventos en el timeline.
    /// </summary>
    public interface IVehiculoService
    {
        Task<int> CrearAsync(Vehiculo vehiculo, string usuarioId);
        Task<Vehiculo?> ObtenerPorIdAsync(int id, bool includeAll = false);
        Task<Vehiculo?> ObtenerPorVinAsync(string vin);
        Task<bool> VinDisponibleAsync(string vin, int? excludeId = null);
        Task<List<Vehiculo>> ListarAsync(
            string? buscar = null,
            int? marcaId = null,
            int? modeloId = null,
            string? estado = null,
            int? sucursalId = null,
            int? almacenId = null,
            int? anio = null,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null,
            int top = 200);

        Task ActualizarAsync(Vehiculo vehiculo, string usuarioId);
        Task EliminarAsync(int id, string usuarioId);
        Task CambiarEstadoAsync(int id, string nuevoEstado, string? notas, string usuarioId);
        Task MoverPatioAsync(int id, int nuevoAlmacenId, string? fila, string? posicion, string usuarioId);
        Task AsignarConsignacionAsync(int id, VehiculoConsignacion consignacion, string usuarioId);
        Task AsignarTradeInAsync(int id, VehiculoTradeIn tradeIn, string usuarioId);
        Task RegistrarCambioPrecioAsync(int id, string tipoPrecio, decimal precioNuevo, decimal? precioAnterior, string? motivo, string usuarioId, DateTime? vigenteHasta = null);
    }

    public class VehiculoService : IVehiculoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVehiculoTimelineService _timeline;

        public VehiculoService(ApplicationDbContext context, IVehiculoTimelineService timeline)
        {
            _context = context;
            _timeline = timeline;
        }

        public async Task<int> CrearAsync(Vehiculo vehiculo, string usuarioId)
        {
            // Validar VIN único
            if (!await VinDisponibleAsync(vehiculo.VIN))
                throw new InvalidOperationException($"Ya existe un vehículo con el VIN {vehiculo.VIN}");

            vehiculo.FechaCreacion = DateTime.Now;
            vehiculo.UsuarioRecibioId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId;
            if (vehiculo.FechaIngreso == default)
                vehiculo.FechaIngreso = DateTime.Now;
            if (string.IsNullOrEmpty(vehiculo.Estado))
                vehiculo.Estado = "Recibido";

            _context.Vehiculos.Add(vehiculo);
            await _context.SaveChangesAsync();

            // Registrar evento de Recepción
            await _timeline.RegistrarAsync(
                vehiculoId: vehiculo.Id,
                tipoEvento: TipoEventoVehiculo.Recepcion,
                usuarioId: usuarioId,
                descripcion: $"Vehículo recibido: {vehiculo.Marca?.Nombre} {vehiculo.Modelo?.Nombre} {vehiculo.Anio}",
                estadoNuevo: vehiculo.Estado,
                patioNuevoId: vehiculo.AlmacenId,
                metadataJson: System.Text.Json.JsonSerializer.Serialize(new
                {
                    VIN = vehiculo.VIN,
                    Placa = vehiculo.Placa,
                    PrecioCompra = vehiculo.PrecioCompra
                }));

            return vehiculo.Id;
        }

        public async Task<Vehiculo?> ObtenerPorIdAsync(int id, bool includeAll = false)
        {
            var query = _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.CategoriaVehiculo)
                .Include(v => v.Proveedor)
                .Include(v => v.ClientePropietario)
                .Include(v => v.Sucursal)
                .Include(v => v.Almacen)
                .Include(v => v.UsuarioRecibio)
                .AsQueryable();

            if (includeAll)
            {
                query = query
                    .Include(v => v.Fotos)
                    .Include(v => v.Documentos)
                    .Include(v => v.Eventos)
                    .Include(v => v.Consignacion).ThenInclude(c => c!.ProveedorConsignatario)
                    .Include(v => v.TradeIn).ThenInclude(t => t!.ClienteOrigen)
                    .Include(v => v.HistorialPrecios)
                    .Include(v => v.Gastos).ThenInclude(g => g.Proveedor);
            }

            return await query.FirstOrDefaultAsync(v => v.Id == id);
        }

        public Task<Vehiculo?> ObtenerPorVinAsync(string vin)
        {
            return _context.Vehiculos.FirstOrDefaultAsync(v => v.VIN == vin);
        }

        public async Task<bool> VinDisponibleAsync(string vin, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(vin)) return false;
            var q = _context.Vehiculos.Where(v => v.VIN == vin);
            if (excludeId.HasValue) q = q.Where(v => v.Id != excludeId.Value);
            return !await q.AnyAsync();
        }

        public async Task<List<Vehiculo>> ListarAsync(
            string? buscar = null,
            int? marcaId = null,
            int? modeloId = null,
            string? estado = null,
            int? sucursalId = null,
            int? almacenId = null,
            int? anio = null,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null,
            int top = 200)
        {
            var query = _context.Vehiculos
                .Include(v => v.Marca)
                .Include(v => v.Modelo)
                .Include(v => v.Color)
                .Include(v => v.Fotos)
                .Include(v => v.Sucursal)
                .Include(v => v.Almacen)
                .Where(v => v.Activo)
                .AsQueryable();

            if (!string.IsNullOrEmpty(buscar))
            {
                buscar = buscar.Trim();
                query = query.Where(v =>
                    v.VIN.Contains(buscar) ||
                    (v.Placa != null && v.Placa.Contains(buscar)) ||
                    (v.Marca != null && v.Marca.Nombre.Contains(buscar)) ||
                    (v.Modelo != null && v.Modelo.Nombre.Contains(buscar)) ||
                    (v.NumeroMotor != null && v.NumeroMotor.Contains(buscar)) ||
                    (v.NumeroChasis != null && v.NumeroChasis.Contains(buscar)));
            }

            if (marcaId.HasValue) query = query.Where(v => v.MarcaId == marcaId.Value);
            if (modeloId.HasValue) query = query.Where(v => v.ModeloId == modeloId.Value);
            if (!string.IsNullOrEmpty(estado)) query = query.Where(v => v.Estado == estado);
            if (sucursalId.HasValue) query = query.Where(v => v.SucursalId == sucursalId.Value);
            if (almacenId.HasValue) query = query.Where(v => v.AlmacenId == almacenId.Value);
            if (anio.HasValue) query = query.Where(v => v.Anio == anio.Value);
            if (fechaDesde.HasValue) query = query.Where(v => v.FechaIngreso >= fechaDesde.Value);
            if (fechaHasta.HasValue) { var fin = fechaHasta.Value.Date.AddDays(1); query = query.Where(v => v.FechaIngreso < fin); }

            return await query
                .OrderByDescending(v => v.FechaIngreso)
                .Take(top)
                .ToListAsync();
        }

        public async Task ActualizarAsync(Vehiculo vehiculo, string usuarioId)
        {
            var existente = await _context.Vehiculos.FindAsync(vehiculo.Id);
            if (existente == null) throw new InvalidOperationException("Vehículo no encontrado");

            // Validar VIN único si cambió
            if (existente.VIN != vehiculo.VIN && !await VinDisponibleAsync(vehiculo.VIN, vehiculo.Id))
                throw new InvalidOperationException($"El VIN {vehiculo.VIN} ya está en uso");

            // Detectar cambio de estado
            bool cambioEstado = existente.Estado != vehiculo.Estado;
            string? estadoAnterior = cambioEstado ? existente.Estado : null;

            // Detectar movimiento de patio
            bool cambioPatio = existente.AlmacenId != vehiculo.AlmacenId;
            int? patioAnterior = cambioPatio ? existente.AlmacenId : null;

            // Copiar propiedades (no las de navegación, ni IDs generados)
            existente.VIN = vehiculo.VIN;
            existente.Placa = vehiculo.Placa;
            existente.MarcaId = vehiculo.MarcaId;
            existente.ModeloId = vehiculo.ModeloId;
            existente.Anio = vehiculo.Anio;
            existente.ColorId = vehiculo.ColorId;
            existente.CategoriaVehiculoId = vehiculo.CategoriaVehiculoId;
            existente.NumeroMotor = vehiculo.NumeroMotor;
            existente.NumeroChasis = vehiculo.NumeroChasis;
            existente.Cilindrada = vehiculo.Cilindrada;
            existente.Transmision = vehiculo.Transmision;
            existente.Combustible = vehiculo.Combustible;
            existente.Traccion = vehiculo.Traccion;
            existente.Kilometraje = vehiculo.Kilometraje;
            existente.NumeroPuertas = vehiculo.NumeroPuertas;
            existente.NumeroPasajeros = vehiculo.NumeroPasajeros;
            existente.Condicion = vehiculo.Condicion;
            existente.Origen = vehiculo.Origen;
            existente.ProveedorId = vehiculo.ProveedorId;
            existente.ClientePropietarioId = vehiculo.ClientePropietarioId;
            existente.SucursalId = vehiculo.SucursalId;
            existente.AlmacenId = vehiculo.AlmacenId;
            existente.Fila = vehiculo.Fila;
            existente.Posicion = vehiculo.Posicion;
            existente.FechaLiberacionEstimada = vehiculo.FechaLiberacionEstimada;
            existente.Estado = vehiculo.Estado;
            existente.PrecioCompra = vehiculo.PrecioCompra;
            existente.PrecioLista = vehiculo.PrecioLista;
            existente.PrecioVentaPublico = vehiculo.PrecioVentaPublico;
            existente.PrecioPromocion = vehiculo.PrecioPromocion;
            existente.PromocionVigenteHasta = vehiculo.PromocionVigenteHasta;
            existente.PorcentajeComisionVendedor = vehiculo.PorcentajeComisionVendedor;
            existente.NotasGenerales = vehiculo.NotasGenerales;

            await _context.SaveChangesAsync();

            if (cambioEstado)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: existente.Id,
                    tipoEvento: TipoEventoVehiculo.CambioEstado,
                    usuarioId: usuarioId,
                    estadoAnterior: estadoAnterior,
                    estadoNuevo: existente.Estado,
                    descripcion: $"Estado: {estadoAnterior} → {existente.Estado}");
            }

            if (cambioPatio)
            {
                await _timeline.RegistrarAsync(
                    vehiculoId: existente.Id,
                    tipoEvento: TipoEventoVehiculo.CambioPatio,
                    usuarioId: usuarioId,
                    patioAnteriorId: patioAnterior,
                    patioNuevoId: existente.AlmacenId,
                    descripcion: $"Vehículo movido a nueva ubicación (fila {vehiculo.Fila}, pos {vehiculo.Posicion})");
            }
        }

        public async Task EliminarAsync(int id, string usuarioId)
        {
            var v = await _context.Vehiculos.FindAsync(id);
            if (v == null) return;

            // Soft delete
            v.Activo = false;
            v.Estado = "Retenido";
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: id,
                tipoEvento: TipoEventoVehiculo.Nota,
                usuarioId: usuarioId,
                descripcion: "Vehículo marcado como inactivo (soft delete)");
        }

        public async Task CambiarEstadoAsync(int id, string nuevoEstado, string? notas, string usuarioId)
        {
            var v = await _context.Vehiculos.FindAsync(id);
            if (v == null) throw new InvalidOperationException("Vehículo no encontrado");

            var estadoAnterior = v.Estado;
            v.Estado = nuevoEstado;
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: id,
                tipoEvento: TipoEventoVehiculo.CambioEstado,
                usuarioId: usuarioId,
                estadoAnterior: estadoAnterior,
                estadoNuevo: nuevoEstado,
                descripcion: notas ?? $"Estado cambiado de {estadoAnterior} a {nuevoEstado}");
        }

        public async Task MoverPatioAsync(int id, int nuevoAlmacenId, string? fila, string? posicion, string usuarioId)
        {
            var v = await _context.Vehiculos.FindAsync(id);
            if (v == null) throw new InvalidOperationException("Vehículo no encontrado");

            var patioAnterior = v.AlmacenId;
            v.AlmacenId = nuevoAlmacenId;
            if (fila != null) v.Fila = fila;
            if (posicion != null) v.Posicion = posicion;
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: id,
                tipoEvento: TipoEventoVehiculo.CambioPatio,
                usuarioId: usuarioId,
                patioAnteriorId: patioAnterior,
                patioNuevoId: nuevoAlmacenId,
                descripcion: $"Movido a fila {fila}, posición {posicion}");
        }

        public async Task AsignarConsignacionAsync(int id, VehiculoConsignacion consignacion, string usuarioId)
        {
            consignacion.VehiculoId = id;
            consignacion.EstadoConsignacion = string.IsNullOrEmpty(consignacion.EstadoConsignacion) ? "Activa" : consignacion.EstadoConsignacion;
            if (consignacion.FechaInicioConsignacion == default)
                consignacion.FechaInicioConsignacion = DateTime.Now;

            // Eliminar consignación anterior si existe
            var anterior = await _context.VehiculoConsignaciones.FirstOrDefaultAsync(c => c.VehiculoId == id);
            if (anterior != null) _context.VehiculoConsignaciones.Remove(anterior);

            _context.VehiculoConsignaciones.Add(consignacion);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: id,
                tipoEvento: TipoEventoVehiculo.ConsignacionAsignada,
                usuarioId: usuarioId,
                descripcion: $"Consignación asignada. Comisión: {consignacion.ComisionConsignatarioPorcentaje}%. Precio mínimo: {consignacion.PrecioMinimoVenta:C}");
        }

        public async Task AsignarTradeInAsync(int id, VehiculoTradeIn tradeIn, string usuarioId)
        {
            tradeIn.VehiculoId = id;
            if (tradeIn.FechaTradeIn == default)
                tradeIn.FechaTradeIn = DateTime.Now;

            var anterior = await _context.VehiculoTradeIns.FirstOrDefaultAsync(t => t.VehiculoId == id);
            if (anterior != null) _context.VehiculoTradeIns.Remove(anterior);

            _context.VehiculoTradeIns.Add(tradeIn);
            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: id,
                tipoEvento: TipoEventoVehiculo.TradeInAsignado,
                usuarioId: usuarioId,
                descripcion: $"Trade-In registrado. Valoración: {tradeIn.ValoracionTradeIn:C}");
        }

        public async Task RegistrarCambioPrecioAsync(
            int id,
            string tipoPrecio,
            decimal precioNuevo,
            decimal? precioAnterior,
            string? motivo,
            string usuarioId,
            DateTime? vigenteHasta = null)
        {
            var registro = new VehiculoPrecio
            {
                VehiculoId = id,
                TipoPrecio = tipoPrecio,
                PrecioAnterior = precioAnterior,
                PrecioNuevo = precioNuevo,
                Motivo = motivo,
                UsuarioId = string.IsNullOrEmpty(usuarioId) ? null : usuarioId,
                FechaCambio = DateTime.Now,
                VigenteHasta = vigenteHasta
            };

            _context.VehiculoPrecios.Add(registro);

            // Actualizar el precio en el vehículo
            var v = await _context.Vehiculos.FindAsync(id);
            if (v != null)
            {
                switch (tipoPrecio)
                {
                    case "Compra": v.PrecioCompra = precioNuevo; break;
                    case "Lista": v.PrecioLista = precioNuevo; break;
                    case "VentaPublico": v.PrecioVentaPublico = precioNuevo; break;
                    case "Promocion":
                        v.PrecioPromocion = precioNuevo;
                        v.PromocionVigenteHasta = vigenteHasta;
                        break;
                }
            }

            await _context.SaveChangesAsync();

            await _timeline.RegistrarAsync(
                vehiculoId: id,
                tipoEvento: TipoEventoVehiculo.PrecioModificado,
                usuarioId: usuarioId,
                descripcion: $"Precio {tipoPrecio}: {precioAnterior:C} → {precioNuevo:C}. {motivo}",
                metadataJson: System.Text.Json.JsonSerializer.Serialize(new
                {
                    TipoPrecio = tipoPrecio,
                    Anterior = precioAnterior,
                    Nuevo = precioNuevo,
                    Motivo = motivo
                }));
        }
    }
}
