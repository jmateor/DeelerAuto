using System.Security.Claims;
using Facturapro.Controllers;
using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Facturapro.Tests.Services;

public class VentaNavigationTests
{
    [Theory]
    [InlineData(12, 12)]
    [InlineData(999, 7)]
    [InlineData(null, 7)]
    public async Task Cerrar_ConservaElClienteDelRecorridoSoloSiEstaDisponible(int? clienteId, int expected)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<ApplicationUser>().AddEntityFrameworkStores<ApplicationDbContext>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var model = new VehiculoVentaWizardViewModel
        {
            VehiculoId = 4,
            ClienteId = 7,
            ClientesDisponibles = new List<Cliente> { new() { Id = 7 }, new() { Id = 12 } }
        };
        var wizard = new PreparedWizard(model);
        var controller = new VehiculosVentaController(
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), wizard,
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            NullLogger<VehiculosVentaController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) }
            }
        };

        var result = Assert.IsType<ViewResult>(await controller.Cerrar(4, clienteId));

        var renderedModel = Assert.IsType<VehiculoVentaWizardViewModel>(result.Model);
        Assert.Equal(expected, renderedModel.ClienteId);
        Assert.Equal(4, wizard.RequestedVehicleId);
        Assert.Equal(4, renderedModel.VehiculoId);
    }

    private sealed class PreparedWizard(VehiculoVentaWizardViewModel model) : IVehiculoVentaWizardService
    {
        public int RequestedVehicleId { get; private set; }

        public Task<VehiculoVentaWizardViewModel> PrepararWizardAsync(int vehiculoId, string usuarioId)
        {
            RequestedVehicleId = vehiculoId;
            return Task.FromResult(model);
        }

        public Task<ResultadoCierreVentaDto> ProcesarCierreVentaAsync(VehiculoVentaWizardViewModel model, string usuarioId)
            => throw new NotSupportedException("Esta prueba solamente navega al cierre; no registra ventas.");
    }
}
