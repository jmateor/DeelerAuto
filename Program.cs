using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.DGII;
using Facturapro.Models.Entities;
using Facturapro.Services;
using Facturapro.Services.DGII;
using Facturapro.Services.PDF;
using Facturapro.Services.Vehiculos;
using Facturapro.Services.Portal;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

using Facturapro.Services.Contabilidad;

var builder = WebApplication.CreateBuilder(args);

// Secretos locales (contraseñas iniciales, tokens) fuera de appsettings.json.
// appsettings.{Environment}.local.json está en .gitignore. Las variables de entorno siguen teniendo prioridad.
builder.Configuration
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.local.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

// Evita que una cuenta de servicio sin permisos sobre Windows Event Log impida
// iniciar la aplicación. Consola funciona en IIS, Windows Service y contenedores.
builder.Logging.ClearProviders();
builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add services to the container.
var mvcBuilder = builder.Services.AddControllersWithViews();

// Registrar el filtro de auditoría global
mvcBuilder.AddMvcOptions(options =>
{
    options.Filters.Add<Facturapro.Filters.AuditActionFilter>();
});

// Habilitar Razor Runtime Compilation solo en Development
// Esto permite que los cambios en archivos .cshtml se reflejen sin reiniciar la app
if (builder.Environment.IsDevelopment())
{
    mvcBuilder.AddRazorRuntimeCompilation();
}

// Add Session for POS Cart
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// Add Entity Framework
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var useInMemoryDatabase = databaseProvider.Equals("InMemory", StringComparison.OrdinalIgnoreCase);
if (!useInMemoryDatabase && !builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection es obligatoria fuera de Development. " +
        "Configúrela mediante variables de entorno o un almacén de secretos.");
}
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useInMemoryDatabase)
        options.UseInMemoryDatabase(builder.Configuration["Database:Name"] ?? "AutoDealerPro");
    else if (!string.IsNullOrEmpty(connectionString))
        options.UseSqlServer(connectionString);
    else
        options.UseInMemoryDatabase("FacturaproDb");
});

// Add ASP.NET Core Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Configuración de contraseñas
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;

    // Configuración de usuario
    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

    // Configuración de bloqueo
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(30);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // Configuración de confirmación
    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configuración de cookies de autenticación
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// Registrar HttpClientFactory para servicios DGII
builder.Services.AddHttpClient("DGII", client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Data Protection API para cifrar secretos sensibles (certificado PFX, API secrets).
// Persistencia en App_Data/Keys/ para que las claves sobrevivan reinicios de la app.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(
        Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Keys")))
    .SetApplicationName("Facturapro");
builder.Services.AddScoped<Facturapro.Services.Security.ICertificadoProtector,
                          Facturapro.Services.Security.CertificadoProtector>();

// Registrar servicios de Negocio y Utilidades
builder.Services.AddScoped<IBarcodeService, BarcodeService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<Facturapro.Services.Notifications.IWhatsAppService, Facturapro.Services.Notifications.WhatsAppService>();
builder.Services.AddScoped<Facturapro.Services.Notifications.IEmailService, Facturapro.Services.Notifications.EmailService>();
builder.Services.AddScoped<Facturapro.Services.Intelligence.IOcrService, Facturapro.Services.Intelligence.OcrService>();

// Configuración de API DGII
builder.Services.AddScoped<ConfiguracionAPIDGII>(provider =>
{
    var context = provider.GetRequiredService<ApplicationDbContext>();
    var protector = provider.GetRequiredService<Facturapro.Services.Security.ICertificadoProtector>();
    var config = context.ConfiguracionEmpresas.FirstOrDefault();

    return new ConfiguracionAPIDGII
    {
        // Resolución del ambiente: leer AmbienteDGII (3 estados) y caer al legacy
        // ModoPruebas para compat con registros aún no migrados.
        Ambiente = MapearAmbienteDGII(config),
        RncEmisor = config?.RNCEmisor ?? "000000000",
        RutaCertificadoP12 = config?.RutaCertificado ?? string.Empty,
        // Descifrar el password al construir el cliente. Compat con passwords antiguos
        // en plano: si no tiene prefijo "DP1:", Unprotect() retorna el valor tal cual.
        PasswordCertificado = protector.Unprotect(config?.PasswordCertificado ?? string.Empty)
    };
});

// ====================================================================
// AutoDealer Pro - Switch de ambiente DGII
// ====================================================================
AmbienteDGII MapearAmbienteDGII(ConfiguracionEmpresa? config)
{
    if (config == null) return AmbienteDGII.Test;
    var raw = (config.AmbienteDGII ?? string.Empty).Trim();
    return raw switch
    {
        "Produccion"   => AmbienteDGII.Produccion,
        "Certificacion" => AmbienteDGII.Certificacion,
        "Test"         => AmbienteDGII.Test,
        _ => config.ModoPruebas ? AmbienteDGII.Test : AmbienteDGII.Produccion
    };
}

// Registrar servicios de API DGII y Fiscal
builder.Services.AddScoped<RangoNumeracionService>();
builder.Services.AddScoped<IDGIIService, DGIIService>();
builder.Services.AddScoped<IRncValidationService, RncValidationService>();
builder.Services.AddScoped<Facturapro.Services.DGII.IRncCacheService, Facturapro.Services.DGII.RncCacheService>();
builder.Services.AddScoped<Facturapro.Services.DGII.IFiscalService, Facturapro.Services.DGII.FiscalService>();
builder.Services.AddScoped<IFacturacionElectronicaAPIService, FacturacionElectronicaAPIService>();
builder.Services.AddScoped<FacturacionElectronicaAPIService>();
builder.Services.AddScoped<DGIIXmlOfflineValidator>();
builder.Services.AddScoped<DGIISmokeTestService>();

// Registrar servicios Externos (Moneda / Tasas de cambio)
builder.Services.AddScoped<Facturapro.Services.Currency.IExchangeRateService, Facturapro.Services.Currency.ExchangeRateService>();

// === AutoDealer Pro - Integración API BCRD (tasas de cambio) ===
builder.Services.Configure<Facturapro.Services.Currency.Bcrd.BcrdApiOptions>(
    builder.Configuration.GetSection(Facturapro.Services.Currency.Bcrd.BcrdApiOptions.SectionName));
builder.Services.AddHttpClient<Facturapro.Services.Currency.Bcrd.IBcrdApiClient, Facturapro.Services.Currency.Bcrd.BcrdApiClient>();
builder.Services.AddHostedService<Facturapro.Services.Currency.Bcrd.BcrdSyncBackgroundService>();

// Servicio de contabilidad automática
builder.Services.AddScoped<IContabilidadService, ContabilidadService>();

// === AutoDealer Pro - Fase 3: Contabilidad Autónoma ===
builder.Services.AddScoped<IPlanCuentasDGIISeedService, PlanCuentasDGIISeedService>();
builder.Services.AddScoped<IPeriodoContableService, PeriodoContableService>();
builder.Services.AddScoped<IConfiguracionContableService, ConfiguracionContableService>();
builder.Services.AddScoped<IAsientoExtendidoService, AsientoExtendidoService>();
builder.Services.AddScoped<IReportesContablesService, ReportesContablesService>();
builder.Services.AddScoped<IDepreciacionService, DepreciacionService>();
builder.Services.AddHostedService<DepreciacionBackgroundService>();

// === AutoDealer Pro - Módulo de Vehículos ===
builder.Services.AddScoped<IVehiculoTimelineService, VehiculoTimelineService>();
builder.Services.AddScoped<IVehiculoService, VehiculoService>();
builder.Services.AddScoped<IVehiculoFotoService, VehiculoFotoService>();
builder.Services.AddScoped<IVehiculoDocumentoService, VehiculoDocumentoService>();
builder.Services.AddScoped<IVehiculoReporteDocumentalService, VehiculoReporteDocumentalService>();
builder.Services.AddScoped<IPlantillaDocumentoService, PlantillaDocumentoService>();
builder.Services.AddScoped<IGeneradorActoVentaService, GeneradorActoVentaService>();
builder.Services.AddScoped<IGeneradorContratoCompraventaService, GeneradorContratoCompraventaService>();
builder.Services.AddScoped<IVehiculoDashboardService, VehiculoDashboardService>();
builder.Services.AddScoped<IVehiculoProductoSyncService, VehiculoProductoSyncService>();
builder.Services.AddScoped<IVehiculoExpedienteService, VehiculoExpedienteService>();
builder.Services.AddScoped<IGeneradorCartaRutaService, GeneradorCartaRutaService>();
builder.Services.AddScoped<IGeneradorCartaCompromisoService, GeneradorCartaCompromisoService>();
builder.Services.AddScoped<IGeneradorAcuerdoPagoService, GeneradorAcuerdoPagoService>();
builder.Services.AddScoped<IVehiculoExpedienteAutoDocService, VehiculoExpedienteAutoDocService>();
builder.Services.AddScoped<IVehiculoGastoService, VehiculoGastoService>();
builder.Services.AddScoped<IVehiculoVentaWizardService, VehiculoVentaWizardService>();
builder.Services.AddScoped<IVehiculoGestoriaService, VehiculoGestoriaService>();
builder.Services.AddScoped<IVehiculoCrmService, VehiculoCrmService>();
builder.Services.AddScoped<IVehiculoInspeccionService, VehiculoInspeccionService>();
builder.Services.AddScoped<IVehiculoSindicacionService, VehiculoSindicacionService>();
builder.Services.AddScoped<IRadarPreciosMercadoService, RadarPreciosMercadoService>();
builder.Services.AddScoped<IWhatsAppAutomacionService, WhatsAppAutomacionService>();
builder.Services.AddScoped<IVehiculoCustodiaService, VehiculoCustodiaService>();
builder.Services.AddScoped<IVehiculoSeparacionService, VehiculoSeparacionService>();
builder.Services.AddScoped<IVehiculoGarantiaService, VehiculoGarantiaService>();
builder.Services.AddScoped<Facturapro.Services.Comisiones.IVendedorMetaService, Facturapro.Services.Comisiones.VendedorMetaService>();

// Portal Web Comercial
builder.Services.AddScoped<IPortalWebService, PortalWebService>();

// === AutoDealer Pro - Gestión de Plantillas de Expedientes (.docx por Admin) ===
builder.Services.AddScoped<Facturapro.Services.Vehiculos.IDocxTokenScannerService, Facturapro.Services.Vehiculos.DocxTokenScannerService>();
builder.Services.AddScoped<Facturapro.Services.Vehiculos.IExpedientePlantillaService, Facturapro.Services.Vehiculos.ExpedientePlantillaService>();

// Módulo de Comisiones (2026-07-23)
builder.Services.AddScoped<Facturapro.Services.Comisiones.IComisionReglaService, Facturapro.Services.Comisiones.ComisionReglaService>();
builder.Services.AddScoped<Facturapro.Services.Comisiones.IComisionService, Facturapro.Services.Comisiones.ComisionService>();
builder.Services.AddScoped<Facturapro.Services.Comisiones.IComisionPagoService, Facturapro.Services.Comisiones.ComisionPagoService>();
builder.Services.AddScoped<Facturapro.Services.Comisiones.IComisionReporteService, Facturapro.Services.Comisiones.ComisionReporteService>();

// KYC del Cliente (expediente documental + validación bloqueante)
builder.Services.AddScoped<Facturapro.Services.Clientes.IClienteService, Facturapro.Services.Clientes.ClienteService>();
builder.Services.AddScoped<Facturapro.Services.Clientes.IClienteDocumentoService, Facturapro.Services.Clientes.ClienteDocumentoService>();
builder.Services.AddScoped<Facturapro.Services.Clientes.IClienteKycValidator, Facturapro.Services.Clientes.ClienteKycValidator>();
builder.Services.AddScoped<Facturapro.Services.Clientes.IClienteTimelineService, Facturapro.Services.Clientes.ClienteTimelineService>();

// === AutoDealer Pro - Módulo de Financieras y Solicitudes de Financiamiento ===
builder.Services.AddScoped<Facturapro.Services.Financieras.IFinancieraService, Facturapro.Services.Financieras.FinancieraService>();
builder.Services.AddScoped<Facturapro.Services.Financieras.ISolicitudFinanciamientoService, Facturapro.Services.Financieras.SolicitudFinanciamientoService>();
builder.Services.AddScoped<Facturapro.Services.Financieras.IPaqueteFinanciamientoPdfService, Facturapro.Services.Financieras.PaqueteFinanciamientoPdfService>();

// Servicio en background para consultar estados DGII
builder.Services.AddHostedService<DGIIBackgroundService>();

// Job nocturno de refresco del cache RNC (corre a las 02:00 hora RD).
builder.Services.AddHostedService<Facturapro.Services.DGII.RncCacheRefreshBackgroundService>();

// Registrar servicio de generación de PDFs
QuestPDF.Settings.License = LicenseType.Community;
builder.Services.AddScoped<FacturacionElectronicaService>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<FacturacionElectronicaService>>();
    var context = provider.GetRequiredService<ApplicationDbContext>();

    // Obtener configuración de empresa
    var config = context.ConfiguracionEmpresas.FirstOrDefault()
        ?? new ConfiguracionEmpresa
        {
            RNCEmisor = "000000000",
            RazonSocialEmisor = "SIN CONFIGURAR",
            DireccionEmisor = "SIN CONFIGURAR"
        };

    return new FacturacionElectronicaService(logger, config);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseSession();

// Configurar Localización Global (es-DO)
string[] supportedCultures = ["es-DO", "es-ES", "en-US"];
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);

app.UseRequestLocalization(localizationOptions);

// Crear base de datos automáticamente si no existe (solo desarrollo)
// y seed de usuario admin inicial
try
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    if (!context.Database.IsRelational())
    {
        await context.Database.EnsureCreatedAsync();
    }
    else if (builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
    {
        await context.Database.MigrateAsync();
    }
    else
    {
        var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
        if (pendingMigrations.Any())
        {
            throw new InvalidOperationException(
                "La base de datos tiene migraciones pendientes. " +
                "Aplíquelas durante el despliegue o habilite Database:ApplyMigrationsOnStartup.");
        }
    }

    // Verificar si las tablas de Identity existen
    bool tableExists = !context.Database.IsRelational();
    if (context.Database.IsRelational())
    {
        var connection = context.Database.GetDbConnection();
        try
        {
            await connection.OpenAsync();
            var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetRoles'";
            var result = await command.ExecuteScalarAsync();
            tableExists = Convert.ToInt32(result) > 0;
        }
        finally
        {
            if (connection.State == System.Data.ConnectionState.Open)
                await connection.CloseAsync();
        }
    }

    if (tableExists)
    {
        // Seed roles
        string[] roles = { "Admin", "Vendedor", "Cajero", "Gerente" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // Seed admin user
        var adminEmail = builder.Configuration["InitialSetup:AdminEmail"];
        if (string.IsNullOrWhiteSpace(adminEmail)) adminEmail = "admin@facturapro.com";
        // Sin contraseña por defecto: si no está configurada, no se crea el usuario.
        var adminPassword = builder.Configuration["InitialSetup:AdminPassword"];

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Nombre = "Administrador",
                    Apellido = "Sistema",
                    Rol = "Admin",
                    Activo = true,
                    FechaRegistro = DateTime.Now,
                    EmailConfirmed = true,
                    PuedeGestionarVehiculos = true,
                    PuedeAprobarPreciosVehiculo = true,
                    PuedeGenerarContratos = true
                };

                var userResult = await userManager.CreateAsync(adminUser, adminPassword);
                if (!userResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el administrador inicial: {string.Join("; ", userResult.Errors.Select(e => e.Description))}");
                }

                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // Seed super administrador
        var superAdminEmail = builder.Configuration["InitialSetup:SuperAdminEmail"];
        var superAdminPassword = builder.Configuration["InitialSetup:SuperAdminPassword"];

        ApplicationUser? superAdminUser = null;
        if (!string.IsNullOrWhiteSpace(superAdminEmail) && !string.IsNullOrWhiteSpace(superAdminPassword))
        {
            superAdminUser = await userManager.FindByEmailAsync(superAdminEmail);
            if (superAdminUser == null)
            {
                superAdminUser = new ApplicationUser
                {
                    UserName = superAdminEmail,
                    Email = superAdminEmail,
                    Nombre = "Super",
                    Apellido = "Administrador",
                    Rol = "Admin",
                    Activo = true,
                    FechaRegistro = DateTime.Now,
                    EmailConfirmed = true,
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

                var superAdminResult = await userManager.CreateAsync(superAdminUser, superAdminPassword);
                if (!superAdminResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el superadministrador inicial: {string.Join("; ", superAdminResult.Errors.Select(e => e.Description))}");
                }

                await userManager.AddToRoleAsync(superAdminUser, "Admin");
            }
        }

        if (superAdminUser != null)
        {
            // Actualizar permisos del super admin si ya existe
            bool needsUpdate = !superAdminUser.PuedeFacturar || !superAdminUser.PuedeVerReportes ||
                               !superAdminUser.PuedeGestionarInventario || !superAdminUser.PuedeConfigurarSistema ||
                               !superAdminUser.PuedeAnularFacturas || !superAdminUser.PuedeVerCostos ||
                               !superAdminUser.PuedeGestionarClientes || !superAdminUser.PuedeGestionarUsuarios;

            if (needsUpdate)
            {
                superAdminUser.PuedeFacturar = true;
                superAdminUser.PuedeVerReportes = true;
                superAdminUser.PuedeGestionarInventario = true;
                superAdminUser.PuedeConfigurarSistema = true;
                superAdminUser.PuedeAnularFacturas = true;
                superAdminUser.PuedeVerCostos = true;
                superAdminUser.PuedeGestionarClientes = true;
                superAdminUser.PuedeGestionarUsuarios = true;

                await userManager.UpdateAsync(superAdminUser);
                Console.WriteLine("Permisos del super admin actualizados correctamente.");
            }

            // AutoDealer Pro: asignar permisos de vehículos
            if (!superAdminUser.PuedeGestionarVehiculos || !superAdminUser.PuedeAprobarPreciosVehiculo || !superAdminUser.PuedeGenerarContratos)
            {
                superAdminUser.PuedeGestionarVehiculos = true;
                superAdminUser.PuedeAprobarPreciosVehiculo = true;
                superAdminUser.PuedeGenerarContratos = true;
                await userManager.UpdateAsync(superAdminUser);
                Console.WriteLine("Permisos de vehículos asignados al super admin.");
            }
        }

        // AutoDealer Pro: asignar permisos de vehículos a usuarios Admin/Gerente existentes
        var usuariosVehiculos = await userManager.Users
            .Where(u => u.Rol == "Admin" || u.Rol == "Gerente")
            .ToListAsync();
        foreach (var u in usuariosVehiculos)
        {
            if (!u.PuedeGestionarVehiculos || !u.PuedeAprobarPreciosVehiculo || !u.PuedeGenerarContratos)
            {
                u.PuedeGestionarVehiculos = true;
                u.PuedeAprobarPreciosVehiculo = true;
                u.PuedeGenerarContratos = true;
                await userManager.UpdateAsync(u);
            }
        }
    }
    else
    {
        Console.WriteLine("ADVERTENCIA: Las tablas de Identity no existen. Ejecute 'dotnet ef database update' o el script SQL create_identity_tables.sql");
    }

    // ============================================================
    // AutoDealer Pro — Fase 3: Seed de contabilidad autónoma
    // ============================================================
    try
    {
        // 1) Cargar las 80 cuentas madre DGII desde el archivo .txt
        var seedCuentas = scope.ServiceProvider.GetRequiredService<IPlanCuentasDGIISeedService>();
        var cuentasActuales = await seedCuentas.ContarCuentasAsync();
        if (cuentasActuales < 80)
        {
            var insertadas = await seedCuentas.SeedAsync();
            Console.WriteLine($"[Fase 3] Plan de cuentas DGII: {insertadas} cuentas nuevas (total: {cuentasActuales + insertadas}).");
        }

        // 2) Asegurar que existan registros de períodos contables desde 2024-01
        var periodoSvc = scope.ServiceProvider.GetRequiredService<IPeriodoContableService>();
        var periodosCreados = await periodoSvc.AsegurarPeriodosExistentesAsync();
        if (periodosCreados > 0)
            Console.WriteLine($"[Fase 3] Períodos contables: {periodosCreados} períodos nuevos creados.");

        // 3) Sembrar configuración contable por defecto si está vacía
        var configContable = scope.ServiceProvider.GetRequiredService<IConfiguracionContableService>();
        await configContable.SeedDefaultsAsync();
    }
    catch (Exception exSeed)
    {
        Console.WriteLine($"ADVERTENCIA [Fase 3]: Error en seed de contabilidad: {exSeed.Message}");
        Console.WriteLine("Las funciones de contabilidad seguirán funcionando con cuentas hardcodeadas legacy.");
    }

    // ============================================================
    // Portal Web Comercial - Seed de configuración inicial
    // ============================================================
    try
    {
        var portalConfig = await context.ConfiguracionPortal.FirstOrDefaultAsync();
        if (portalConfig == null)
        {
            portalConfig = new Facturapro.Models.Entities.Portal.ConfiguracionPortal
            {
                NombreDealer = "AutoDealer Pro",
                Eslogan = "Tu vehículo ideal al mejor precio",
                EmailContacto = "ventas@autodealerpro.com",
                TelefonoContacto = "+1 (809) 555-0123",
                Direccion = "Av. Principal #123, Santo Domingo",
                Ciudad = "Santo Domingo",
                Provincia = "Distrito Nacional",
                ColorPrimario = "#2563eb",
                ColorSecundario = "#1e40af",
                VehiculosPorPagina = 12,
                Activo = true,
                MostrarPrecios = true,
                FiltroPorMarca = true,
                FiltroPorModelo = true,
                FiltroPorAnio = true,
                FiltroPorPrecio = true,
                FiltroPorCombustible = true,
                FiltroPorTransmision = true,
                BusquedaTexto = true,
                MostrarFormularioContacto = true,
                MostrarBotonWhatsApp = true,
                WhatsAppNumero = "+18095550123",
                WhatsAppMensaje = "Hola, estoy interesado en este vehículo",
                FechaActualizacion = DateTime.Now
            };
            context.ConfiguracionPortal.Add(portalConfig);
            await context.SaveChangesAsync();
            Console.WriteLine("[Portal Web] Configuración inicial creada correctamente.");
        }
    }
    catch (Exception exSeed)
    {
        Console.WriteLine($"ADVERTENCIA [Portal Web]: Error en seed de configuración: {exSeed.Message}");
    }
}
catch (Exception ex)
{
    app.Logger.LogCritical(ex, "No fue posible inicializar la base de datos");
    throw;
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

await app.RunAsync();
