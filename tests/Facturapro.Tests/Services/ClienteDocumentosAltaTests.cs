using System.Security.Claims;
using System.Text;
using Facturapro.Controllers;
using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities.Enums;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Clientes;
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

public class ClienteDocumentosAltaTests
{
    [Fact]
    public async Task Crear_GuardaLasCuatroCarasEnElExpedienteDelNuevoCliente()
    {
        using var fixture = new UploadFixture();
        var vm = CompleteModel();

        var result = Assert.IsType<RedirectToActionResult>(await fixture.Controller.Create(vm));

        var client = await fixture.Context.Clientes.SingleAsync();
        var documents = await fixture.Context.ClienteDocumentos.OrderBy(d => d.TipoDocumento).ToListAsync();
        Assert.Equal(4, documents.Count);
        Assert.Equal(new[] { TipoDocumentoCliente.CedulaAnverso, TipoDocumentoCliente.CedulaReverso,
            TipoDocumentoCliente.LicenciaAnverso, TipoDocumentoCliente.LicenciaReverso }, documents.Select(d => d.TipoDocumento));
        foreach (var document in documents)
        {
            Assert.Equal(client.Id, document.ClienteId);
            Assert.Equal("qa-user", document.SubidoPorId);
            Assert.Equal(EstadoDocumentoCliente.Pendiente, document.Estado);
            Assert.Equal(Encoding.UTF8.GetBytes("%PDF-1.4\nDocumento de prueba"), await fixture.Documents.ObtenerBytesAsync(document.Id));
            if (document.TipoDocumento is TipoDocumentoCliente.LicenciaAnverso or TipoDocumentoCliente.LicenciaReverso)
                Assert.Equal(vm.FechaVencimientoLicencia, document.FechaVencimiento);
            else
                Assert.Null(document.FechaVencimiento);
        }
        Assert.Equal(client.Id, result.RouteValues!["id"]);
        Assert.Equal("documentos", result.RouteValues["tab"]);
    }

    [Fact]
    public async Task Crear_SinArchivosSolicitaAmbasCarasYNoCreaElCliente()
    {
        using var fixture = new UploadFixture();

        Assert.IsType<ViewResult>(await fixture.Controller.Create(new ClienteKycViewModel { Nombre = "Cliente de prueba" }));

        Assert.Empty(fixture.Context.Clientes);
        Assert.Equal(4, fixture.Controller.ModelState.ErrorCount);
        Assert.False(fixture.Controller.ModelState.IsValid);
    }

    [Fact]
    public async Task Crear_DocumentosPendientesPermiteGuardarLosAdjuntosDisponibles()
    {
        using var fixture = new UploadFixture();
        var vm = new ClienteKycViewModel { Nombre = "Cliente de prueba", CompletarDocumentosDespues = true, CedulaFrente = Pdf("cedula-frente.pdf") };

        Assert.IsType<RedirectToActionResult>(await fixture.Controller.Create(vm));

        Assert.Single(fixture.Context.Clientes);
        Assert.Equal(TipoDocumentoCliente.CedulaAnverso, (await fixture.Context.ClienteDocumentos.SingleAsync()).TipoDocumento);
    }

    [Theory]
    [InlineData("cedula.exe", "application/pdf", 25)]
    [InlineData("cedula.pdf", "text/html", 25)]
    [InlineData("cedula.pdf", "application/pdf", 0)]
    [InlineData("cedula.pdf", "application/pdf", ClienteDocumentoService.MaxBytes + 1)]
    public async Task Crear_ArchivoInvalidoNoGuardaNiClienteNiDocumentos(string name, string mime, int length)
    {
        using var fixture = new UploadFixture();
        var vm = CompleteModel();
        vm.CedulaFrente = new FormFile(new MemoryStream(new byte[length]), 0, length, "CedulaFrente", name) { Headers = new HeaderDictionary(), ContentType = mime };

        Assert.IsType<ViewResult>(await fixture.Controller.Create(vm));

        Assert.Empty(fixture.Context.Clientes);
        Assert.Empty(fixture.Context.ClienteDocumentos);
        Assert.NotEmpty(fixture.Controller.ModelState[nameof(vm.CedulaFrente)]!.Errors);
        Assert.Empty(Directory.EnumerateFiles(fixture.Root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Crear_PersonaJuridicaNoSolicitaLicenciaPersonal()
    {
        using var fixture = new UploadFixture();

        Assert.IsType<RedirectToActionResult>(await fixture.Controller.Create(new ClienteKycViewModel { Nombre = "Empresa de prueba", TipoPersona = TipoPersonaCliente.PersonaJuridica }));

        Assert.Single(fixture.Context.Clientes);
        Assert.Empty(fixture.Context.ClienteDocumentos);
    }

    private static ClienteKycViewModel CompleteModel() => new()
    {
        Nombre = "Cliente de prueba", CedulaFrente = Pdf("cedula-frente.pdf"), CedulaReverso = Pdf("cedula-reverso.pdf"),
        LicenciaFrente = Pdf("licencia-frente.pdf"), LicenciaReverso = Pdf("licencia-reverso.pdf"),
        FechaEmisionLicencia = DateTime.Today.AddYears(-1), FechaVencimientoLicencia = DateTime.Today.AddYears(1)
    };

    private static FormFile Pdf(string name)
    {
        var bytes = Encoding.UTF8.GetBytes("%PDF-1.4\nDocumento de prueba");
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, name, name) { Headers = new HeaderDictionary(), ContentType = "application/pdf" };
    }

    private sealed class UploadFixture : IDisposable
    {
        private readonly ServiceProvider provider;
        private readonly IServiceScope scope;
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "AutoDealerPro-ClienteUpload-" + Guid.NewGuid().ToString("N"));
        public ApplicationDbContext Context { get; }
        public ClienteDocumentoService Documents { get; }
        public ClientesController Controller { get; }

        public UploadFixture()
        {
            Directory.CreateDirectory(Root);
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
            services.AddIdentityCore<ApplicationUser>().AddEntityFrameworkStores<ApplicationDbContext>();
            provider = services.BuildServiceProvider();
            scope = provider.CreateScope();
            Context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var timeline = new ClienteTimelineService(Context);
            Documents = new ClienteDocumentoService(Context, timeline, new UploadEnvironment { WebRootPath = Root, ContentRootPath = Root });
            var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "qa-user") }, "Test")) };
            Controller = new ClientesController(Context, scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), Documents,
                timeline, null!, null!, null!, NullLogger<ClientesController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = new TempDataDictionary(httpContext, new TestTempDataProvider())
            };
        }

        public void Dispose()
        {
            scope.Dispose();
            provider.Dispose();
            var fullPath = Path.GetFullPath(Root);
            if (!fullPath.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("La carpeta de pruebas debe permanecer en el directorio temporal.");
            Directory.Delete(fullPath, recursive: true);
        }
    }

    private sealed class UploadEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "UploadTests";
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
