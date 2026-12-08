using Facturapro.Data;
using Facturapro.Models.Entities;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Financieras;
using Facturapro.Services.Vehiculos;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class FakeVehiculoTimelineService : IVehiculoTimelineService
    {
        public Task<VehiculoEvento> RegistrarAsync(
            int vehiculoId,
            string tipoEvento,
            string usuarioId,
            string? descripcion = null,
            string? estadoAnterior = null,
            string? estadoNuevo = null,
            int? patioAnteriorId = null,
            int? patioNuevoId = null,
            string? metadataJson = null,
            bool visibleEnExpediente = true)
        {
            return Task.FromResult(new VehiculoEvento
            {
                VehiculoId = vehiculoId,
                TipoEvento = tipoEvento,
                UsuarioId = usuarioId,
                Descripcion = descripcion
            });
        }

        public Task<List<VehiculoEvento>> ObtenerTimelineAsync(int vehiculoId, bool soloVisibles = true)
        {
            return Task.FromResult(new List<VehiculoEvento>());
        }

        public Task<byte[]> ExportarPdfAsync(int vehiculoId)
        {
            return Task.FromResult(Array.Empty<byte>());
        }
    }

    public class PreEvaluacionFinancieraServiceTests
    {
        private ApplicationDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new ApplicationDbContext(options);
        }

        [Fact]
        public void CalcularCuota_FormulaFrancesa_CalculaCorrectamenteEjemploUsuario()
        {
            // Arrange: Vehículo cuesta 900,000 | Inicial 150,000 | Financiado 750,000 | Tasa 1.30% mensual | Plazo 48 meses
            var db = GetInMemoryDbContext();
            var timeline = new FakeVehiculoTimelineService();
            var service = new SolicitudFinanciamientoService(db, timeline);

            decimal financiado = 750000m;
            decimal tasaMensual = 1.30m; // 1.30%
            int plazoMeses = 48;

            // Act
            var cuota = service.CalcularCuota(financiado, tasaMensual, plazoMeses, "Frances");

            // Assert: Con r=0.013 y n=48, Cuota = 750000 * (0.013 * 1.8595) / (0.8595) ≈ 21,090.75
            Assert.True(cuota > 21000m && cuota < 21200m);
        }

        [Fact]
        public void CalcularCuota_FormulaFlat_CalculaInteresLineal()
        {
            // Arrange: 750,000 al 1.30% mensual a 48 meses Flat
            // Interés mensual = 750000 * 0.013 = 9,750 | Capital mensual = 750000 / 48 = 15,625 | Cuota = 25,375
            var db = GetInMemoryDbContext();
            var timeline = new FakeVehiculoTimelineService();
            var service = new SolicitudFinanciamientoService(db, timeline);

            // Act
            var cuota = service.CalcularCuota(750000m, 1.30m, 48, "Flat");

            // Assert
            Assert.Equal(25375m, cuota);
        }

        [Fact]
        public async Task ProcesarPreEvaluacionAsync_RegistraSolicitudYGeneraWhatsApp()
        {
            // Arrange
            var db = GetInMemoryDbContext();
            var timeline = new FakeVehiculoTimelineService();
            var service = new SolicitudFinanciamientoService(db, timeline);

            var financiera = new Financiera
            {
                Nombre = "Banco Popular Dominicano",
                Telefono = "8095445000",
                TelefonoContacto = "8095551234",
                EmailContacto = "oficial@bpd.com.do",
                TasaInteresMensualPorDefecto = 1.30m,
                PlazoMaximoMesesPorDefecto = 60,
                Activo = true
            };
            db.Financieras.Add(financiera);

            var vehiculo = new Vehiculo
            {
                MarcaId = 1,
                ModeloId = 1,
                Anio = 2022,
                VIN = "2T3F1RFV4NW123456",
                PrecioVentaPublico = 900000m,
                Activo = true,
                Estado = "Disponible"
            };
            db.Vehiculos.Add(vehiculo);
            await db.SaveChangesAsync();

            var vm = new PreEvaluacionFinancieraViewModel
            {
                NombreCliente = "Carlos Rodríguez",
                CedulaRnc = "001-1234567-8",
                TelefonoWhatsapp = "8095559876",
                IngresosMensuales = 90000m,
                LugarTrabajo = "Empresa Nacional",
                VehiculoId = vehiculo.Id,
                VehiculoDescripcion = "Toyota RAV4 2022",
                VIN = vehiculo.VIN,
                PrecioVehiculo = 900000m,
                MontoInicial = 150000m,
                FinancieraId = financiera.Id,
                TasaInteresMensual = 1.30m,
                PlazoMeses = 48,
                MetodoCalculo = "Frances"
            };

            // Act
            var resultado = await service.ProcesarPreEvaluacionAsync(vm, "usuario_prueba");

            // Assert
            Assert.NotNull(resultado.SolicitudIdCreada);
            Assert.True(resultado.SolicitudIdCreada > 0);
            Assert.True(resultado.CuotaMensualEstimada > 0);
            Assert.Equal(750000m, resultado.MontoAFinanciar);
            Assert.Equal(16.67m, resultado.PorcentajeInicial);
            Assert.Contains("wa.me/18095551234", resultado.EnlaceWhatsAppGenerado);

            // Verificar persistencia en base de datos
            var solicitudGuardada = await db.SolicitudesFinanciamiento.FirstOrDefaultAsync(s => s.Id == resultado.SolicitudIdCreada);
            Assert.NotNull(solicitudGuardada);
            Assert.True(solicitudGuardada.EsPreEvaluacion);
            Assert.Equal(EstadoSolicitudFinanciamiento.Enviada, solicitudGuardada.Estado);
            Assert.Equal(750000m, solicitudGuardada.MontoSolicitado);
        }

        [Fact]
        public async Task ObtenerComparativaFinancierasAsync_ComparaMultiplesSocios()
        {
            // Arrange
            var db = GetInMemoryDbContext();
            var timeline = new FakeVehiculoTimelineService();
            var service = new SolicitudFinanciamientoService(db, timeline);

            db.Financieras.AddRange(
                new Financiera { Nombre = "Banco A", TasaInteresMensualPorDefecto = 1.20m, PlazoMaximoMesesPorDefecto = 60, Activo = true },
                new Financiera { Nombre = "Banco B", TasaInteresMensualPorDefecto = 1.35m, PlazoMaximoMesesPorDefecto = 48, Activo = true },
                new Financiera { Nombre = "Financiera C", TasaInteresMensualPorDefecto = 1.50m, PlazoMaximoMesesPorDefecto = 36, Activo = true }
            );
            await db.SaveChangesAsync();

            // Act
            var comparativa = await service.ObtenerComparativaFinancierasAsync(750000m, 48);

            // Assert
            Assert.Equal(3, comparativa.Count);
            Assert.True(comparativa[0].CuotaMensualCalculada < comparativa[1].CuotaMensualCalculada);
        }
    }
}
