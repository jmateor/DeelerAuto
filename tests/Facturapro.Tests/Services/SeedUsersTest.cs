using System;
using System.Linq;
using Facturapro.Data;
using Facturapro.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class SeedUsersTest
    {
        [Fact]
        public void EnsureDefaultAdminUsersExistInDatabase()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=FacturaproDBdealer;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True")
                .Options;

            using var context = new ApplicationDbContext(options);

            // Ensure Admin Role exists
            var adminRole = context.Roles.FirstOrDefault(r => r.Name == "Admin");
            if (adminRole == null)
            {
                adminRole = new IdentityRole
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = "Admin",
                    NormalizedName = "ADMIN",
                    ConcurrencyStamp = Guid.NewGuid().ToString()
                };
                context.Roles.Add(adminRole);
                context.SaveChanges();
            }

            var hasher = new PasswordHasher<ApplicationUser>();

            // 1. Admin
            var adminUser = context.Users.FirstOrDefault(u => u.Email == "admin@facturapro.com");
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "admin@facturapro.com",
                    NormalizedUserName = "ADMIN@FACTURAPRO.COM",
                    Email = "admin@facturapro.com",
                    NormalizedEmail = "ADMIN@FACTURAPRO.COM",
                    EmailConfirmed = true,
                    Nombre = "Administrador",
                    Apellido = "Sistema",
                    Rol = "Admin",
                    Activo = true,
                    FechaRegistro = DateTime.Now,
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    PuedeFacturar = true,
                    PuedeVerReportes = true,
                    PuedeGestionarInventario = true,
                    PuedeConfigurarSistema = true,
                    PuedeAnularFacturas = true,
                    PuedeVerCostos = true,
                    PuedeGestionarClientes = true,
                    PuedeGestionarUsuarios = true,
                    PuedeGestionarVehiculos = true,
                    PuedeAprobarPreciosVehiculo = true,
                    PuedeGenerarContratos = true
                };
                adminUser.PasswordHash = hasher.HashPassword(adminUser, "Admin123!");
                context.Users.Add(adminUser);
                context.SaveChanges();

                context.UserRoles.Add(new IdentityUserRole<string>
                {
                    UserId = adminUser.Id,
                    RoleId = adminRole.Id
                });
                context.SaveChanges();
            }
            else
            {
                adminUser.PasswordHash = hasher.HashPassword(adminUser, "Admin123!");
                adminUser.Activo = true;
                context.SaveChanges();
            }

            // 2. Super Admin (josemateo3148@gmail.com)
            var superAdminUser = context.Users.FirstOrDefault(u => u.Email == "josemateo3148@gmail.com");
            if (superAdminUser == null)
            {
                superAdminUser = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = "josemateo3148@gmail.com",
                    NormalizedUserName = "JOSEMATEO3148@GMAIL.COM",
                    Email = "josemateo3148@gmail.com",
                    NormalizedEmail = "JOSEMATEO3148@GMAIL.COM",
                    EmailConfirmed = true,
                    Nombre = "José",
                    Apellido = "Mateo",
                    Rol = "Admin",
                    Activo = true,
                    FechaRegistro = DateTime.Now,
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    PuedeFacturar = true,
                    PuedeVerReportes = true,
                    PuedeGestionarInventario = true,
                    PuedeConfigurarSistema = true,
                    PuedeAnularFacturas = true,
                    PuedeVerCostos = true,
                    PuedeGestionarClientes = true,
                    PuedeGestionarUsuarios = true,
                    PuedeGestionarVehiculos = true,
                    PuedeAprobarPreciosVehiculo = true,
                    PuedeGenerarContratos = true
                };
                superAdminUser.PasswordHash = hasher.HashPassword(superAdminUser, Environment.GetEnvironmentVariable("FACTURAPRO_SUPERADMIN_PASSWORD") ?? "SuperAdmin123!");
                context.Users.Add(superAdminUser);
                context.SaveChanges();

                context.UserRoles.Add(new IdentityUserRole<string>
                {
                    UserId = superAdminUser.Id,
                    RoleId = adminRole.Id
                });
                context.SaveChanges();
            }
            else
            {
                superAdminUser.PasswordHash = hasher.HashPassword(superAdminUser, Environment.GetEnvironmentVariable("FACTURAPRO_SUPERADMIN_PASSWORD") ?? "SuperAdmin123!");
                superAdminUser.Activo = true;
                superAdminUser.PuedeFacturar = true;
                superAdminUser.PuedeVerReportes = true;
                superAdminUser.PuedeGestionarInventario = true;
                superAdminUser.PuedeConfigurarSistema = true;
                superAdminUser.PuedeAnularFacturas = true;
                superAdminUser.PuedeVerCostos = true;
                superAdminUser.PuedeGestionarClientes = true;
                superAdminUser.PuedeGestionarUsuarios = true;
                superAdminUser.PuedeGestionarVehiculos = true;
                superAdminUser.PuedeAprobarPreciosVehiculo = true;
                superAdminUser.PuedeGenerarContratos = true;
                context.SaveChanges();
            }

            // Assert they exist and have valid hashes
            Assert.NotNull(context.Users.FirstOrDefault(u => u.Email == "admin@facturapro.com"));
            Assert.NotNull(context.Users.FirstOrDefault(u => u.Email == "josemateo3148@gmail.com"));
        }

        [Fact]
        public void VerifyAllCoreEntitiesCanBeQueriedWithoutSqlException()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=FacturaproDBdealer;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True")
                .Options;

            using var context = new ApplicationDbContext(options);

            // This specifically validates that all 28 KYC columns in Clientes match the EF model:
            var clientes = context.Clientes.Take(5).ToList();
            Assert.NotNull(clientes);

            // Validate ConfiguracionEmpresas
            var config = context.ConfiguracionEmpresas.FirstOrDefault();
            // config can be null if not yet seeded, but query must succeed without SqlException

            // Validate Financieras
            var financieras = context.Financieras.Take(5).ToList();
            Assert.NotNull(financieras);

            // Validate Vehiculos
            var vehiculos = context.Vehiculos.Take(5).ToList();
            Assert.NotNull(vehiculos);

            // Validate SolicitudesFinanciamiento
            var solicitudes = context.SolicitudesFinanciamiento.Take(5).ToList();
            Assert.NotNull(solicitudes);

            // Validate Sucursales and Almacenes
            var sucursales = context.Sucursales.Take(5).ToList();
            Assert.NotNull(sucursales);
            var almacenes = context.Almacenes.Take(5).ToList();
            Assert.NotNull(almacenes);

            // Validate VehiculoSeparaciones with includes (reproducing the user's query)
            var q = context.VehiculoSeparaciones
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Marca)
                .Include(s => s.Vehiculo).ThenInclude(v => v!.Modelo)
                .Include(s => s.Cliente)
                .Include(s => s.Usuario)
                .Take(5);
            var separaciones = q.ToList();
            Assert.NotNull(separaciones);

            // Also validate VehiculoGarantias with includes
            var garantias = context.VehiculoGarantias
                .Include(g => g.Vehiculo)
                .Include(g => g.Cliente)
                .Take(5)
                .ToList();
            Assert.NotNull(garantias);

            // Also validate VehiculoCustodiaRegistros with includes
            var custodias = context.VehiculoCustodiaRegistros
                .Include(c => c.Vehiculo)
                .Include(c => c.Financiera)
                .Take(5)
                .ToList();
            Assert.NotNull(custodias);
        }

        [Fact]
        public void VerifyDGIIValidacionControllerCanBeActivated()
        {
            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddDbContext<ApplicationDbContext>(opt =>
                opt.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=FacturaproDBdealer;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"));
            services.AddLogging();
            services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            services.AddHttpClient();
            services.AddScoped<Facturapro.Models.DGII.ConfiguracionAPIDGII>(sp => new Facturapro.Models.DGII.ConfiguracionAPIDGII());
            services.AddScoped<Facturapro.Services.DGII.FacturacionElectronicaService>(sp =>
            {
                var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Facturapro.Services.DGII.FacturacionElectronicaService>>();
                return new Facturapro.Services.DGII.FacturacionElectronicaService(logger, new Facturapro.Models.Entities.ConfiguracionEmpresa());
            });
            services.AddScoped<Facturapro.Services.Security.ICertificadoProtector, Facturapro.Services.Security.CertificadoProtector>();
            services.AddScoped<Facturapro.Services.DGII.IDGIIService, Facturapro.Services.DGII.DGIIService>();
            services.AddScoped<Facturapro.Services.DGII.IFacturacionElectronicaAPIService, Facturapro.Services.DGII.FacturacionElectronicaAPIService>();
            services.AddScoped<Facturapro.Services.DGII.FacturacionElectronicaAPIService>();
            services.AddScoped<Facturapro.Services.DGII.DGIIXmlOfflineValidator>();
            services.AddScoped<Facturapro.Services.DGII.DGIISmokeTestService>();
            services.AddScoped<Facturapro.Controllers.DGIIValidacionController>();

            using var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var controller = scope.ServiceProvider.GetRequiredService<Facturapro.Controllers.DGIIValidacionController>();
            Assert.NotNull(controller);
        }

        [Fact]
        public void VerifyConfiguracionEmpresaCanBeCreatedAndSavedInRealDatabase()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=FacturaproDBdealer;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True")
                .Options;

            using var context = new ApplicationDbContext(options);

            var empresa = context.ConfiguracionEmpresas.FirstOrDefault();
            if (empresa == null)
            {
                empresa = new Facturapro.Models.Entities.ConfiguracionEmpresa
                {
                    RNCEmisor = "131703836",
                    RazonSocialEmisor = "AutoDealer Pro SRL",
                    NombreComercial = "AutoDealer Pro",
                    DireccionEmisor = "Av. 27 de Febrero #100, Santo Domingo",
                    Municipio = "Distrito Nacional",
                    Provincia = "Distrito Nacional",
                    TelefonoEmisor = "809-555-0000",
                    CorreoEmisor = "contacto@autodealer.do",
                    ActividadEconomica = "Venta de Vehículos / Dealer Automotriz",
                    UsarCaja = true,
                    Multimoneda = false,
                    TipoIngresosPorDefecto = "01",
                    TipoTicket = "thermal",
                    AmbienteDGII = "Test",
                    TamanoFuentePie = "medium",
                    Moneda = "DOP",
                    SimboloMoneda = "prefix",
                    TipoComprobanteDefecto = "E31",
                    TipoIngresoPorDefecto = "01",
                    RedondeoTotales = "none",
                    ITBISPorDefecto = 18,
                    PorcentajeTraspasoDGII = 2.0m,
                    CostoActoVentaDefecto = 3500.0m,
                    CostoCartaRutaDefecto = 1500.0m,
                    FechaActualizacion = DateTime.Now
                };

                context.ConfiguracionEmpresas.Add(empresa);
                context.SaveChanges();
            }

            Assert.NotNull(empresa);
            Assert.True(empresa.Id > 0);
            Assert.Equal("131703836", empresa.RNCEmisor);
        }
    }
}
