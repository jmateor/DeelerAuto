using System.Security.Claims;
using Facturapro.Controllers;
using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Facturapro.Tests.Services;

public class VehiculoRecepcionFotosTests
{
    [Fact]
    public async Task Recepcion_NormalGuardaFotosEnLaUnidadYLasIncluyeEnElInventario()
    {
        using var f = new Fixture();
        var result = Assert.IsType<RedirectToActionResult>(await f.Controller.Recibir(f.Model()));
        var id = (int)result.RouteValues!["id"]!;
        f.Context.ChangeTracker.Clear();
        var listado = await f.Vehicles.ListarAsync();
        var vehicle = Assert.Single(listado);
        Assert.Equal(id, vehicle.Id);
        Assert.Equal("CompraDirecta", vehicle.Origen);
        Assert.Equal("Recibido", vehicle.Estado);
        Assert.Equal("Rayón en puerta izquierda", vehicle.NotasGenerales);
        Assert.Equal(7, vehicle.Fotos.Count);
        Assert.All(vehicle.Fotos, photo => { Assert.Equal(id, photo.VehiculoId); Assert.StartsWith("Recepción · ", photo.Descripcion); });
        foreach (var photo in vehicle.Fotos)
            Assert.Equal(new byte[] { 255, 216, 255, 217 }, await f.Photos.ObtenerBytesAsync(photo.Id));
        Assert.Single(f.Sync.Ids);
    }

    [Theory]
    [InlineData("ausente")]
    [InlineData("vacio")]
    [InlineData("extension")]
    [InlineData("mime")]
    [InlineData("grande")]
    public async Task Recepcion_NoCreaUnidadSiFaltaUnaFotoOEsInvalida(string scenario)
    {
        using var f = new Fixture();
        var model = f.Model();
        model.FotosRecepcion.Motor = scenario switch
        {
            "ausente" => null,
            "vacio" => Image(0),
            "extension" => Image(4, "motor.exe"),
            "mime" => Image(4, "motor.jpg", "text/html"),
            _ => Image(VehiculoFotoService.MaxBytes + 1)
        };
        Assert.IsType<ViewResult>(await f.Controller.Recibir(model));
        Assert.Empty(f.Context.Vehiculos);
        Assert.Empty(f.Context.VehiculoFotos);
        Assert.NotEmpty(f.Controller.ModelState["FotosRecepcion.Motor"]!.Errors);
        Assert.Empty(f.Sync.Ids);
    }

    [Fact]
    public async Task Custodia_NoPermiteRecibirSinFotosDeCondiciones()
    {
        using var f = new Fixture();
        var service = new VehiculoCustodiaService(f.Context, f.Timeline, f.Sync, f.Environment);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegistrarRecepcionCustodiaAsync(new CustodiaRecepcionViewModel { VIN = "1HGCM82633A004352" }, "qa"));
        Assert.Empty(f.Context.Vehiculos);
        Assert.Empty(f.Context.VehiculoCustodiaRegistros);
    }

    [Fact]
    public async Task Custodia_ConservaFotosYDiagnosticoDeLaRecepcionFinanciera()
    {
        using var f = new Fixture();
        f.Context.Financieras.Add(new Financiera { Id = 1, Nombre = "Financiera de prueba" });
        await f.Context.SaveChangesAsync();
        var fotos = f.Model().FotosRecepcion;
        var model = new CustodiaRecepcionViewModel
        {
            VIN = "1HGCM82633A004352", MarcaId = 1, ModeloId = 1, AlmacenId = 1, FinancieraId = 1,
            ClienteDeudorNombre = "Deudor de prueba", MotorEnciende = false, CondicionMecanica = "NoPrende",
            FechaVencimientoGracia = DateTime.Today.AddDays(15),
            FotoExteriorFrenteFile = fotos.Frente, FotoExteriorTraseraFile = fotos.Trasera,
            FotoExteriorLateralIzqFile = fotos.LateralIzquierdo, FotoExteriorLateralDerFile = fotos.LateralDerecho,
            FotoInteriorTableroFile = fotos.Tablero, FotoInteriorAsientosFile = fotos.Asientos, FotoMotorFile = fotos.Motor
        };
        var service = new VehiculoCustodiaService(f.Context, f.Timeline, f.Sync, f.Environment);
        var registro = await service.RegistrarRecepcionCustodiaAsync(model, "qa");
        Assert.False(registro.MotorEnciende);
        Assert.Equal("NoPrende", registro.CondicionMecanica);
        Assert.Equal("EnCustodia", registro.EstadoCustodia);
        Assert.NotNull(registro.FotoExteriorFrente);
        Assert.NotNull(registro.FotoInteriorTablero);
        f.Context.ChangeTracker.Clear();
        var vehicle = Assert.Single(await f.Vehicles.ListarAsync());
        Assert.Equal(7, vehicle.Fotos.Count);
        Assert.All(vehicle.Fotos, photo => Assert.Equal(registro.VehiculoId, photo.VehiculoId));
    }

    [Fact]
    public async Task PartePago_NoProcesaUnaVentaSinEvidenciasAntesDeAbrirLaTransaccion()
    {
        using var f = new Fixture();
        var service = new VehiculoVentaWizardService(f.Context, f.Vehicles, f.Timeline, null!, null!, null!, null!,
            NullLogger<VehiculoVentaWizardService>.Instance, f.Photos, f.Environment);
        var result = await service.ProcesarCierreVentaAsync(new VehiculoVentaWizardViewModel { TieneTradeIn = true }, "qa");
        Assert.False(result.Success);
        Assert.Contains("foto", result.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(f.Context.Facturas);
        Assert.Empty(f.Context.Vehiculos);
    }

    [Fact]
    public async Task Inventario_DevuelveTodosLosEstadosConSusFotosYFiltraDisponibles()
    {
        using var f = new Fixture();
        foreach (var estado in new[] { "Disponible", "Recibido", "EnCustodia" })
            f.Context.Vehiculos.Add(new Vehiculo { VIN = estado.PadRight(17, '0'), MarcaId = 1, ModeloId = 1, SucursalId = 1, AlmacenId = 1, Estado = estado });
        await f.Context.SaveChangesAsync();
        f.Context.ChangeTracker.Clear();
        Assert.Equal(3, (await f.Vehicles.ListarAsync()).Count);
        Assert.Equal("Disponible", Assert.Single(await f.Vehicles.ListarAsync(estado: "Disponible")).Estado);
    }

    [Fact]
    public async Task PartePago_GuardaModeloPropioFotosYVinculoConLaVenta()
    {
        using var f = new Fixture();
        f.Context.Marcas.Add(new Marca { Id = 2, Nombre = "Toyota" });
        f.Context.Modelos.Add(new Modelo { Id = 2, MarcaId = 2, Nombre = "RAV4" });
        f.Context.Clientes.Add(new Cliente { Id = 1, Nombre = "Comprador de prueba" });
        var vendido = new Vehiculo { VIN = "JTMBD31V675004352", MarcaId = 2, ModeloId = 2, SucursalId = 1, AlmacenId = 1, Estado = "Disponible" };
        f.Context.Vehiculos.Add(vendido);
        await f.Context.SaveChangesAsync();
        var service = new VehiculoVentaWizardService(f.Context, f.Vehicles, f.Timeline, null!, null!, null!, null!,
            NullLogger<VehiculoVentaWizardService>.Instance, f.Photos, f.Environment);
        var model = new VehiculoVentaWizardViewModel
        {
            VehiculoId = vendido.Id, ClienteId = 1, CrearNuevoCliente = false, PrecioAcordado = 1000000,
            TieneTradeIn = true, TradeInVIN = "1HGCM82633A004352", TradeInMarca = "Honda", TradeInModelo = "Accord",
            TradeInAnio = 2018, TradeInKilometraje = 42000, TradeInValorTasacion = 400000,
            FotosTradeIn = f.Model().FotosRecepcion, MontoEfectivo = 600000, TipoECF = "00",
            GenerarFacturaFiscal = false, GenerarDocumentosLegales = false, EmitirGarantia = false, CobrarGastosLegales = false
        };
        var result = await service.ProcesarCierreVentaAsync(model, "qa");
        Assert.True(result.Success, result.Mensaje);
        var recibido = await f.Context.Vehiculos.Include(v => v.Fotos).Include(v => v.TradeIn).SingleAsync(v => v.Origen == "TradeIn");
        Assert.Equal(1, recibido.MarcaId);
        Assert.Equal(1, recibido.ModeloId);
        Assert.Equal(42000, recibido.Kilometraje);
        Assert.Equal(7, recibido.Fotos.Count);
        Assert.Equal(1, recibido.TradeIn!.ClienteOrigenId);
        Assert.Equal(vendido.Id, recibido.TradeIn.AplicadoAVehiculoNuevoId);
        Assert.Equal(400000, recibido.TradeIn.ValoracionTradeIn);
        Assert.Equal("Vendido", vendido.Estado);
        Assert.Equal("Recibido", recibido.Estado);
        Assert.Single(f.Context.Facturas);
    }

    private static FormFile Image(int length = 4, string name = "foto.jpg", string mime = "image/jpeg")
    {
        var bytes = length == 4 ? new byte[] { 255, 216, 255, 217 } : new byte[length];
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "foto", name) { Headers = new HeaderDictionary(), ContentType = mime };
    }

    private sealed class Fixture : IDisposable
    {
        private readonly ServiceProvider provider;
        private readonly IServiceScope scope;
        private readonly string root = Path.Combine(Path.GetTempPath(), "AutoDealerPro-Recepcion-" + Guid.NewGuid().ToString("N"));
        public ApplicationDbContext Context { get; }
        public VehiculoService Vehicles { get; }
        public VehiculoFotoService Photos { get; }
        public VehiculoTimelineService Timeline { get; }
        public SyncStub Sync { get; } = new();
        public IWebHostEnvironment Environment { get; }
        public VehiculosController Controller { get; }
        public Fixture()
        {
            Directory.CreateDirectory(root);
            var services = new ServiceCollection();
            services.AddLogging();
            // InMemory permite comprobar los vínculos; la transacción SQL no se simula en esta prueba.
            services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));
            services.AddIdentityCore<ApplicationUser>().AddEntityFrameworkStores<ApplicationDbContext>();
            provider = services.BuildServiceProvider(); scope = provider.CreateScope();
            Context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Context.Marcas.Add(new Marca { Id = 1, Nombre = "Honda" });
            Context.Modelos.Add(new Modelo { Id = 1, MarcaId = 1, Nombre = "Accord" });
            Context.Sucursales.Add(new Sucursal { Id = 1, Nombre = "Dealer" });
            Context.Almacenes.Add(new Almacen { Id = 1, SucursalId = 1, Nombre = "Patio" });
            Context.Users.Add(new ApplicationUser { Id = "qa", UserName = "qa" });
            Context.SaveChanges();
            Environment = new UploadEnvironment { WebRootPath = root, ContentRootPath = root };
            Timeline = new VehiculoTimelineService(Context); Vehicles = new VehiculoService(Context, Timeline);
            Photos = new VehiculoFotoService(Context, Timeline, Environment);
            var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "qa") }, "Test")) };
            Controller = new VehiculosController(Context, Vehicles, Sync, scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), null!, Photos)
            { ControllerContext = new ControllerContext { HttpContext = http }, TempData = new TempDataDictionary(http, new TempProvider()) };
        }
        public VehiculoRecepcionViewModel Model() => new()
        {
            VIN = "1HGCM82633A004352", MarcaId = 1, ModeloId = 1, SucursalId = 1, AlmacenId = 1,
            NotasGenerales = "Rayón en puerta izquierda", Origen = "CompraDirecta",
            FotosRecepcion = new FotosRecepcionViewModel { Frente = Image(), Trasera = Image(), LateralIzquierdo = Image(), LateralDerecho = Image(), Tablero = Image(), Asientos = Image(), Motor = Image() }
        };
        public void Dispose()
        {
            scope.Dispose(); provider.Dispose();
            var full = Path.GetFullPath(root);
            if (!full.StartsWith(Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Ruta temporal inválida");
            Directory.Delete(full, true);
        }
    }
    private sealed class SyncStub : IVehiculoProductoSyncService
    {
        public List<int> Ids { get; } = new();
        public Task<int> SincronizarProductoEspejoAsync(int id) { Ids.Add(id); return Task.FromResult(id); }
        public Task<int> SincronizarTodosAsync() => Task.FromResult(0);
        public Task<Producto?> ObtenerProductoEspejoAsync(int id) => Task.FromResult<Producto?>(null);
        public Task<Producto?> ObtenerProductoEspejoPorVinAsync(string vin) => Task.FromResult<Producto?>(null);
        public Task<int?> ObtenerVehiculoIdPorProductoIdAsync(int id) => Task.FromResult<int?>(null);
    }
    private sealed class UploadEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
    private sealed class TempProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
