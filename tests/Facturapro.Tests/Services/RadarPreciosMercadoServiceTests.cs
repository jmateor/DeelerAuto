using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class RadarPreciosMercadoServiceTests
    {
        private class FakeVehiculoService : IVehiculoService
        {
            public int UltimoCambioId { get; set; }
            public decimal UltimoPrecioNuevo { get; set; }

            public Task<int> CrearAsync(Vehiculo vehiculo, string usuarioId) => Task.FromResult(1);
            public Task<Vehiculo?> ObtenerPorIdAsync(int id, bool includeAll = false) => Task.FromResult<Vehiculo?>(null);
            public Task<Vehiculo?> ObtenerPorVinAsync(string vin) => Task.FromResult<Vehiculo?>(null);
            public Task<bool> VinDisponibleAsync(string vin, int? excludeId = null) => Task.FromResult(true);
            public Task<List<Vehiculo>> ListarAsync(string? buscar = null, int? marcaId = null, int? modeloId = null, string? estado = null, int? sucursalId = null, int? almacenId = null, int? anio = null, DateTime? fechaDesde = null, DateTime? fechaHasta = null, int top = 200) => Task.FromResult(new List<Vehiculo>());
            public Task ActualizarAsync(Vehiculo vehiculo, string usuarioId) => Task.CompletedTask;
            public Task EliminarAsync(int id, string usuarioId) => Task.CompletedTask;
            public Task CambiarEstadoAsync(int id, string nuevoEstado, string? notas, string usuarioId) => Task.CompletedTask;
            public Task MoverPatioAsync(int id, int nuevoAlmacenId, string? fila, string? posicion, string usuarioId) => Task.CompletedTask;
            public Task AsignarConsignacionAsync(int id, VehiculoConsignacion consignacion, string usuarioId) => Task.CompletedTask;
            public Task AsignarTradeInAsync(int id, VehiculoTradeIn tradeIn, string usuarioId) => Task.CompletedTask;
            public Task RegistrarCambioPrecioAsync(int id, string tipoPrecio, decimal precioNuevo, decimal? precioAnterior, string? motivo, string usuarioId, DateTime? vigenteHasta = null)
            {
                UltimoCambioId = id;
                UltimoPrecioNuevo = precioNuevo;
                return Task.CompletedTask;
            }
        }

        private class FakeSyncService : IVehiculoProductoSyncService
        {
            public int UltimoIdSincronizado { get; set; }
            public Task<int> SincronizarProductoEspejoAsync(int vehiculoId)
            {
                UltimoIdSincronizado = vehiculoId;
                return Task.FromResult(1);
            }
            public Task<int> SincronizarTodosAsync() => Task.FromResult(0);
            public Task<Producto?> ObtenerProductoEspejoAsync(int vehiculoId) => Task.FromResult<Producto?>(null);
            public Task<Producto?> ObtenerProductoEspejoPorVinAsync(string vin) => Task.FromResult<Producto?>(null);
            public Task<int?> ObtenerVehiculoIdPorProductoIdAsync(int productoId) => Task.FromResult<int?>(null);
        }

        private ApplicationDbContext GetInMemoryDbContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task ObtenerRadarCompletoAsync_CargaVehiculosDePatio_YCalculaBenchmark()
        {
            // Arrange
            var db = GetInMemoryDbContext(Guid.NewGuid().ToString());

            var marca = new Marca { Id = 1, Nombre = "Toyota", Activo = true };
            var modelo = new Modelo { Id = 1, MarcaId = 1, Nombre = "RAV4", Activo = true };
            db.Marcas.Add(marca);
            db.Modelos.Add(modelo);

            var vehiculo = new Vehiculo
            {
                Id = 1,
                VIN = "TESTVIN1234567890",
                MarcaId = 1,
                ModeloId = 1,
                Marca = marca,
                Modelo = modelo,
                Anio = 2021,
                Kilometraje = 45000,
                PrecioCompra = 1200000m,
                PrecioVentaPublico = 1500000m,
                Estado = "Disponible",
                Activo = true,
                FechaIngreso = DateTime.Now.AddDays(-15)
            };
            db.Vehiculos.Add(vehiculo);
            await db.SaveChangesAsync();

            var fakeVehiculoService = new FakeVehiculoService();
            var fakeSyncService = new FakeSyncService();

            var service = new RadarPreciosMercadoService(
                db,
                fakeVehiculoService,
                fakeSyncService,
                NullLogger<RadarPreciosMercadoService>.Instance);

            // Act
            var radar = await service.ObtenerRadarCompletoAsync();

            // Assert
            Assert.NotNull(radar);
            Assert.Equal(1, radar.TotalVehiculos);
            Assert.Single(radar.Vehiculos);

            var item = radar.Vehiculos.First();
            Assert.Equal("Toyota", item.Marca);
            Assert.Equal("RAV4", item.Modelo);
            Assert.Equal(1500000m, item.PrecioVentaPublico);
            Assert.True(item.PrecioMercadoPromedio > 0);
            Assert.False(string.IsNullOrEmpty(item.UrlSuperCarros));
            Assert.False(string.IsNullOrEmpty(item.UrlCorotos));
            Assert.False(string.IsNullOrEmpty(item.UrlFacebookMarketplace));
        }

        [Fact]
        public void SimularTasacion_CalculaPreciosSugeridosYMargen()
        {
            // Arrange
            var db = GetInMemoryDbContext(Guid.NewGuid().ToString());
            var fakeVehiculoService = new FakeVehiculoService();
            var fakeSyncService = new FakeSyncService();

            var service = new RadarPreciosMercadoService(
                db,
                fakeVehiculoService,
                fakeSyncService,
                NullLogger<RadarPreciosMercadoService>.Instance);

            var request = new TasadorMercadoSimuladorRequest
            {
                Marca = "Honda",
                Modelo = "CR-V",
                Anio = 2020,
                Kilometraje = 55000,
                Condicion = "Excelente",
                CostoEstimadoReparaciones = 20000m
            };

            // Act
            var resultado = service.SimularTasacion(request);

            // Assert
            Assert.NotNull(resultado);
            Assert.True(resultado.PrecioMercadoPromedio > 0);
            Assert.True(resultado.PrecioCompraSugerido > 0);
            Assert.True(resultado.PrecioVentaRecomendado > resultado.PrecioCompraSugerido);
            Assert.True(resultado.MargenEstimadoPorcentaje > 0);
        }

        [Fact]
        public async Task AjustarPrecioAsync_ActualizaPrecioVenta_YGuardaEnDb()
        {
            // Arrange
            var db = GetInMemoryDbContext(Guid.NewGuid().ToString());

            var vehiculo = new Vehiculo
            {
                Id = 10,
                VIN = "TESTREPRICINGVIN12",
                PrecioCompra = 800000m,
                PrecioVentaPublico = 950000m,
                Estado = "Disponible",
                Activo = true
            };
            db.Vehiculos.Add(vehiculo);
            await db.SaveChangesAsync();

            var fakeVehiculoService = new FakeVehiculoService();
            var fakeSyncService = new FakeSyncService();

            var service = new RadarPreciosMercadoService(
                db,
                fakeVehiculoService,
                fakeSyncService,
                NullLogger<RadarPreciosMercadoService>.Instance);

            var request = new AjustarPrecioMercadoRequest
            {
                VehiculoId = 10,
                NuevoPrecioVenta = 1020000m,
                Motivo = "Alineación de mercado"
            };

            // Act
            var ok = await service.AjustarPrecioAsync(request, "user123");

            // Assert
            Assert.True(ok);
            var vehiculoActualizado = await db.Vehiculos.FindAsync(10);
            Assert.NotNull(vehiculoActualizado);
            Assert.Equal(1020000m, vehiculoActualizado.PrecioVentaPublico);

            Assert.Equal(10, fakeVehiculoService.UltimoCambioId);
            Assert.Equal(1020000m, fakeVehiculoService.UltimoPrecioNuevo);
            Assert.Equal(10, fakeSyncService.UltimoIdSincronizado);
        }
    }
}
