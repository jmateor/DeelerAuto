using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.DGII;
using Facturapro.Models.Entities;
using Facturapro.Services.Currency;
using Facturapro.Services.DGII;
using Facturapro.Services.Security;
using Facturapro.Services.Contabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Facturapro.Controllers
{
    [Authorize]
    public class ConfiguracionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<ConfiguracionController> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IExchangeRateService _exchangeRate;
        private readonly ICertificadoProtector _certificadoProtector;

        public ConfiguracionController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<ConfiguracionController> logger,
            IWebHostEnvironment env,
            IHttpClientFactory httpClientFactory,
            IExchangeRateService exchangeRate,
            ICertificadoProtector certificadoProtector)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
            _env = env;
            _httpClientFactory = httpClientFactory;
            _exchangeRate = exchangeRate;
            _certificadoProtector = certificadoProtector;
        }

        // GET: Configuracion
        public IActionResult Index()
        {
            return View();
        }

        // GET: Configuracion/Empresa
        public async Task<IActionResult> Empresa()
        {
            var config = await _context.ConfiguracionEmpresas
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();

            if (config == null)
            {
                config = new ConfiguracionEmpresa
                {
                    RNCEmisor = "",
                    RazonSocialEmisor = "",
                    DireccionEmisor = ""
                };
            }

            return View(config);
        }

        // GET: Configuracion/Ventas
        public async Task<IActionResult> Ventas()
        {
            var config = await _context.ConfiguracionEmpresas
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();

            if (config == null)
            {
                config = new ConfiguracionEmpresa
                {
                    PermitirVentasCredito = true,
                    ImprimirAutomático = true,
                    ClienteObligatorio = false,
                    DescuentoCantidad = true,
                    StockNegativo = false,
                    UsarValoresDefecto = true,
                    DecimalesPrecios = 2,
                    RedondeoTotales = "none",
                    Moneda = "DOP",
                    SimboloMoneda = "prefix",
                    TipoComprobanteDefecto = "E31",
                    TipoIngresoPorDefecto = "01",
                    TipoPagoPorDefecto = 1,
                    ITBISPorDefecto = 18,
                    MontoVentaMinima = 0,
                    MontoVentaMaxima = 0,
                    MontoCreditoMaximo = 0,
                    DiasPlazoCredito = 30
                };
            }

            return View(config);
        }

        // POST: Configuracion/Ventas
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ventas(ConfiguracionEmpresa configuracion)
        {
            ModelState.Remove(nameof(ConfiguracionEmpresa.RNCEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.RazonSocialEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.DireccionEmisor));

            if (ModelState.IsValid)
            {
                var existente = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

                if (existente != null)
                {
                    // Actualizar solo los campos de configuración de ventas
                    existente.PermitirVentasCredito = configuracion.PermitirVentasCredito;
                    existente.ImprimirAutomático = configuracion.ImprimirAutomático;
                    existente.ClienteObligatorio = configuracion.ClienteObligatorio;
                    existente.DescuentoCantidad = configuracion.DescuentoCantidad;
                    existente.StockNegativo = configuracion.StockNegativo;
                    existente.UsarValoresDefecto = configuracion.UsarValoresDefecto;
                    existente.DecimalesPrecios = configuracion.DecimalesPrecios;
                    existente.RedondeoTotales = configuracion.RedondeoTotales ?? "none";
                    existente.Moneda = configuracion.Moneda ?? "DOP";
                    existente.SimboloMoneda = configuracion.SimboloMoneda ?? "prefix";
                    existente.TipoComprobanteDefecto = configuracion.TipoComprobanteDefecto ?? "E31";
                    existente.TipoIngresoPorDefecto = configuracion.TipoIngresoPorDefecto ?? "01";
                    existente.TipoPagoPorDefecto = configuracion.TipoPagoPorDefecto;
                    existente.ITBISPorDefecto = configuracion.ITBISPorDefecto;
                    existente.MontoVentaMinima = configuracion.MontoVentaMinima;
                    existente.MontoVentaMaxima = configuracion.MontoVentaMaxima;
                    existente.MontoCreditoMaximo = configuracion.MontoCreditoMaximo;
                    existente.DiasPlazoCredito = configuracion.DiasPlazoCredito;

                    // Gastos Legales y Gestoría Automotriz
                    existente.PorcentajeTraspasoDGII = configuracion.PorcentajeTraspasoDGII;
                    existente.CostoActoVentaDefecto = configuracion.CostoActoVentaDefecto;
                    existente.CostoCartaRutaDefecto = configuracion.CostoCartaRutaDefecto;
                    existente.CostoOtrosGastosLegalesDefecto = configuracion.CostoOtrosGastosLegalesDefecto;
                    existente.CobrarGastosLegalesPorDefecto = configuracion.CobrarGastosLegalesPorDefecto;
                    existente.FacturarGastosLegalesPorDefecto = configuracion.FacturarGastosLegalesPorDefecto;

                    existente.FechaActualizacion = DateTime.Now;

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Configuración de ventas guardada exitosamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "No hay configuración de empresa. Configure primero los datos de la empresa.";
                }
            }
            else
            {
                var errores = string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Where(m => !string.IsNullOrEmpty(m)));
                TempData["ErrorMessage"] = "Error al validar la configuración de ventas: " + errores;
            }

            return RedirectToAction(nameof(Ventas));
        }

        // GET: Configuracion/Impresion
        public async Task<IActionResult> Impresion()
        {
            var config = await _context.ConfiguracionEmpresas
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();

            if (config == null)
            {
                config = new ConfiguracionEmpresa
                {
                    TipoTicket = "thermal",
                    MostrarLogo = true,
                    MostrarDescripcion = true,
                    MostrarCodigoBarras = true,
                    MostrarImpuestos = true,
                    MostrarNCF = false,
                    PiePagina = "¡Gracias por su compra!",
                    TamanoFuentePie = "medium"
                };
            }

            return View(config);
        }

        // POST: Configuracion/Impresion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Impresion(ConfiguracionEmpresa configuracion)
        {
            ModelState.Remove(nameof(ConfiguracionEmpresa.RNCEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.RazonSocialEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.DireccionEmisor));

            if (ModelState.IsValid)
            {
                var existente = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

                if (existente != null)
                {
                    // Actualizar solo los campos de impresión
                    existente.TipoTicket = configuracion.TipoTicket ?? "thermal";
                    existente.MostrarLogo = configuracion.MostrarLogo;
                    existente.MostrarDescripcion = configuracion.MostrarDescripcion;
                    existente.MostrarCodigoBarras = configuracion.MostrarCodigoBarras;
                    existente.MostrarNCF = configuracion.MostrarNCF;
                    existente.MostrarImpuestos = configuracion.MostrarImpuestos;
                    existente.PiePagina = configuracion.PiePagina;
                    existente.TamanoFuentePie = configuracion.TamanoFuentePie ?? "medium";
                    existente.FechaActualizacion = DateTime.Now;

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Configuración de impresión guardada exitosamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "No hay configuración de empresa. Configure primero los datos de la empresa.";
                }
            }
            else
            {
                var errores = string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Where(m => !string.IsNullOrEmpty(m)));
                TempData["ErrorMessage"] = "Error al validar la configuración de impresión: " + errores;
            }

            return RedirectToAction(nameof(Impresion));
        }

        // GET: Configuracion/Backup
        public IActionResult Backup()
        {
            var backupDir = Path.Combine(_env.ContentRootPath, "App_Data", "Backups");
            Directory.CreateDirectory(backupDir);

            var archivos = Directory.GetFiles(backupDir, "*.bak")
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.CreationTime)
                .Select(f => new
                {
                    Nombre = f.Name,
                    Fecha = f.CreationTime,
                    Tamaño = f.Length
                })
                .ToList();

            ViewBag.Archivos = archivos;
            return View();
        }

        // POST: Configuracion/Backup
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EjecutarBackup()
        {
            try
            {
                var backupDir = Path.Combine(_env.ContentRootPath, "App_Data", "Backups");
                Directory.CreateDirectory(backupDir);

                var fileName = $"FacturaproDB_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                var filePath = Path.Combine(backupDir, fileName);

                // Obtener connection string y extraer nombre de base de datos
                var connectionString = _context.Database.GetConnectionString();
                var dbName = "FacturaproDb"; // fallback
                if (!string.IsNullOrEmpty(connectionString))
                {
                    var parts = connectionString.Split(';');
                    foreach (var part in parts)
                    {
                        if (part.Trim().StartsWith("Database=", StringComparison.OrdinalIgnoreCase))
                        {
                            dbName = part.Trim().Substring("Database=".Length);
                            break;
                        }
                    }
                }

                await _context.Database.ExecuteSqlRawAsync(
                    "BACKUP DATABASE [{0}] TO DISK = {1} WITH FORMAT, INIT;",
                    dbName, filePath);

                TempData["SuccessMessage"] = $"Backup creado exitosamente: {fileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear backup");
                TempData["ErrorMessage"] = $"Error al crear backup: {ex.Message}";
            }

            return RedirectToAction(nameof(Backup));
        }

        // GET: Configuracion/DescargarBackup
        public IActionResult DescargarBackup(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return NotFound();

            var backupDir = Path.Combine(_env.ContentRootPath, "App_Data", "Backups");
            var filePath = Path.Combine(backupDir, nombre);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            return PhysicalFile(filePath, "application/octet-stream", nombre);
        }

        // GET: Configuracion/Alertas
        public async Task<IActionResult> Alertas()
        {
            var config = await _context.ConfiguracionEmpresas
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();

            if (config == null)
            {
                config = new ConfiguracionEmpresa
                {
                    PorcentajeAlertaAgotamiento = 80,
                    StockMinimoAlerta = 5,
                    DiasAlertaVencimiento = 30,
                    AlertaCreditoMaximo = true,
                    AlertaVentaMaxima = true,
                    NotificacionSonido = true,
                    NotificacionPopup = true,
                    NotificacionEmail = false
                };
            }

            return View(config);
        }

        // POST: Configuracion/Alertas
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Alertas(ConfiguracionEmpresa configuracion)
        {
            ModelState.Remove(nameof(ConfiguracionEmpresa.RNCEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.RazonSocialEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.DireccionEmisor));

            if (ModelState.IsValid)
            {
                var existente = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

                if (existente != null)
                {
                    existente.PorcentajeAlertaAgotamiento = configuracion.PorcentajeAlertaAgotamiento;
                    existente.StockMinimoAlerta = configuracion.StockMinimoAlerta;
                    existente.DiasAlertaVencimiento = configuracion.DiasAlertaVencimiento;
                    existente.AlertaCreditoMaximo = configuracion.AlertaCreditoMaximo;
                    existente.AlertaVentaMaxima = configuracion.AlertaVentaMaxima;
                    existente.NotificacionSonido = configuracion.NotificacionSonido;
                    existente.NotificacionPopup = configuracion.NotificacionPopup;
                    existente.NotificacionEmail = configuracion.NotificacionEmail;
                    existente.FechaActualizacion = DateTime.Now;

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Configuración de alertas guardada exitosamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "No hay configuración de empresa. Configure primero los datos de la empresa.";
                }
            }
            else
            {
                var errores = string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Where(m => !string.IsNullOrEmpty(m)));
                TempData["ErrorMessage"] = "Error al validar la configuración de alertas: " + errores;
            }

            return RedirectToAction(nameof(Alertas));
        }

        // ============================================================
        // BLOQUE 3.3 — Configuración Contable (mapeo evento → cuenta)
        // ============================================================

        // GET: Configuracion/Contable
        public async Task<IActionResult> Contable()
        {
            var configs = await _context.ConfiguracionesContables
                .Include(c => c.CuentaContable)
                .OrderBy(c => c.TipoAsiento)
                .ToListAsync();

            var cuentasDisponibles = await _context.CuentasContables
                .Where(c => c.Activo)
                .OrderBy(c => c.Codigo)
                .Select(c => new { c.Id, c.Codigo, c.Nombre, c.Tipo })
                .ToListAsync();

            ViewBag.CuentasDisponibles = cuentasDisponibles;
            return View(configs);
        }

        // POST: Configuracion/Contable
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contable(IFormCollection form)
        {
            var userId = _userManager.GetUserId(User);

            foreach (var key in form.Keys.Where(k => k.StartsWith("cuenta_")))
            {
                var tipoAsiento = key.Substring("cuenta_".Length);
                if (!int.TryParse(form[key], out int cuentaId) || cuentaId == 0) continue;

                // Verificar que la cuenta existe
                var existe = await _context.CuentasContables.AnyAsync(c => c.Id == cuentaId);
                if (!existe) continue;

                var descripcion = form.ContainsKey($"desc_{tipoAsiento}")
                    ? form[$"desc_{tipoAsiento}"].ToString()
                    : null;

                var configExistente = await _context.ConfiguracionesContables
                    .FirstOrDefaultAsync(c => c.TipoAsiento == tipoAsiento);

                if (configExistente == null)
                {
                    _context.ConfiguracionesContables.Add(new ConfiguracionContable
                    {
                        TipoAsiento = tipoAsiento,
                        CuentaContableId = cuentaId,
                        Descripcion = descripcion,
                        Activo = true,
                        FechaModificacion = DateTime.Now,
                        ModificadoPorId = userId
                    });
                }
                else
                {
                    configExistente.CuentaContableId = cuentaId;
                    configExistente.Descripcion = descripcion;
                    configExistente.FechaModificacion = DateTime.Now;
                    configExistente.ModificadoPorId = userId;
                    _context.ConfiguracionesContables.Update(configExistente);
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Configuración contable guardada exitosamente.";
            return RedirectToAction(nameof(Contable));
        }

        // GET: Configuracion/MetodosPago
        public async Task<IActionResult> MetodosPago()
        {
            var config = await _context.ConfiguracionEmpresas
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();

            if (config == null)
            {
                config = new ConfiguracionEmpresa
                {
                    AceptarEfectivo = true,
                    AceptarTarjeta = true,
                    AceptarTransferencia = true,
                    AceptarSinpe = false,
                    AceptarCredito = true,
                    AceptarMixto = true,
                    MetodoPagoPorDefecto = 1,
                    MostrarOpcionesPago = true,
                    PermitirCambio = true,
                    PreguntarCambio = false,
                    MontoMaximoCambio = 0
                };
            }

            return View(config);
        }

        // POST: Configuracion/MetodosPago
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MetodosPago(ConfiguracionEmpresa configuracion)
        {
            ModelState.Remove(nameof(ConfiguracionEmpresa.RNCEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.RazonSocialEmisor));
            ModelState.Remove(nameof(ConfiguracionEmpresa.DireccionEmisor));

            if (ModelState.IsValid)
            {
                var existente = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

                if (existente != null)
                {
                    existente.AceptarEfectivo = configuracion.AceptarEfectivo;
                    existente.AceptarTarjeta = configuracion.AceptarTarjeta;
                    existente.AceptarTransferencia = configuracion.AceptarTransferencia;
                    existente.AceptarSinpe = configuracion.AceptarSinpe;
                    existente.AceptarCredito = configuracion.AceptarCredito;
                    existente.AceptarMixto = configuracion.AceptarMixto;
                    existente.MetodoPagoPorDefecto = configuracion.MetodoPagoPorDefecto;
                    existente.MostrarOpcionesPago = configuracion.MostrarOpcionesPago;
                    existente.PermitirCambio = configuracion.PermitirCambio;
                    existente.PreguntarCambio = configuracion.PreguntarCambio;
                    existente.MontoMaximoCambio = configuracion.MontoMaximoCambio;
                    existente.FechaActualizacion = DateTime.Now;

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Configuración de métodos de pago guardada exitosamente.";
                }
                else
                {
                    TempData["ErrorMessage"] = "No hay configuración de empresa. Configure primero los datos de la empresa.";
                }
            }
            else
            {
                var errores = string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Where(m => !string.IsNullOrEmpty(m)));
                TempData["ErrorMessage"] = "Error al validar la configuración de métodos de pago: " + errores;
            }

            return RedirectToAction(nameof(MetodosPago));
        }

        // GET: Configuracion/Usuarios
        public async Task<IActionResult> Usuarios()
        {
            var usuarios = await _userManager.Users
                .OrderByDescending(u => u.FechaRegistro)
                .ToListAsync();
            return View(usuarios);
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerUsuario(string id)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest();
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario == null) return NotFound();

            return Json(new
            {
                id = usuario.Id,
                nombre = usuario.Nombre,
                apellido = usuario.Apellido,
                email = usuario.Email,
                rol = usuario.Rol,
                activo = usuario.Activo,
                puedeFacturar = usuario.PuedeFacturar,
                puedeVerReportes = usuario.PuedeVerReportes,
                puedeGestionarInventario = usuario.PuedeGestionarInventario,
                puedeConfigurarSistema = usuario.PuedeConfigurarSistema,
                puedeAnularFacturas = usuario.PuedeAnularFacturas,
                puedeVerCostos = usuario.PuedeVerCostos,
                puedeGestionarClientes = usuario.PuedeGestionarClientes,
                puedeGestionarUsuarios = usuario.PuedeGestionarUsuarios,
                puedeGestionarVehiculos = usuario.PuedeGestionarVehiculos,
                puedeAprobarPreciosVehiculo = usuario.PuedeAprobarPreciosVehiculo,
                puedeGenerarContratos = usuario.PuedeGenerarContratos
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GuardarUsuario(string Nombre, string Apellido, string Email, string Password, string Rol)
        {
            try
            {
                if (string.IsNullOrEmpty(Nombre) || string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Password))
                {
                    return BadRequest(new { success = false, message = "Nombre, Email y Contraseña son campos obligatorios." });
                }

                var userExistente = await _userManager.FindByEmailAsync(Email);
                if (userExistente != null)
                {
                    return BadRequest(new { success = false, message = "Ya existe un usuario registrado con este correo electrónico." });
                }

                var user = new ApplicationUser
                {
                    UserName = Email,
                    Email = Email,
                    Nombre = Nombre,
                    Apellido = Apellido,
                    Rol = Rol ?? "Vendedor",
                    FechaRegistro = DateTime.Now,
                    Activo = true,
                    // Permisos iniciales
                    PuedeFacturar = true,
                    PuedeGestionarClientes = true,
                    PuedeVerReportes = (Rol == "Admin" || Rol == "Gerente"),
                    PuedeGestionarInventario = (Rol == "Admin" || Rol == "Gerente"),
                    PuedeConfigurarSistema = (Rol == "Admin"),
                    PuedeAnularFacturas = (Rol == "Admin" || Rol == "Gerente"),
                    PuedeVerCostos = (Rol == "Admin" || Rol == "Gerente"),
                    PuedeGestionarUsuarios = (Rol == "Admin"), // Solo el Admin crea usuarios por defecto
                    PuedeGestionarVehiculos = (Rol == "Admin" || Rol == "Gerente" || Rol == "Vendedor"),
                    PuedeAprobarPreciosVehiculo = (Rol == "Admin" || Rol == "Gerente"),
                    PuedeGenerarContratos = (Rol == "Admin" || Rol == "Gerente")
                };

                var result = await _userManager.CreateAsync(user, Password);
                if (result.Succeeded)
                {
                    if (!string.IsNullOrEmpty(user.Rol))
                    {
                        if (!await _roleManager.RoleExistsAsync(user.Rol))
                        {
                            await _roleManager.CreateAsync(new IdentityRole(user.Rol));
                        }
                        await _userManager.AddToRoleAsync(user, user.Rol);
                    }

                    TempData["SuccessMessage"] = $"Usuario {Nombre} creado correctamente.";
                    return Ok(new { success = true });
                }

                // Si hay errores de Identity (ej: contraseña débil), devolverlos todos
                var errores = string.Join(" ", result.Errors.Select(e => e.Description));
                return BadRequest(new { success = false, message = errores });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear usuario");
                return BadRequest(new { success = false, message = "Error interno: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditarUsuario(string Id, string Nombre, string Apellido, string Rol, bool Activo,
            bool PuedeFacturar, bool PuedeVerReportes, bool PuedeGestionarInventario, bool PuedeConfigurarSistema,
            bool PuedeAnularFacturas, bool PuedeVerCostos, bool PuedeGestionarClientes, bool PuedeGestionarUsuarios = false,
            bool PuedeGestionarVehiculos = false, bool PuedeAprobarPreciosVehiculo = false, bool PuedeGenerarContratos = false)
        {
            var user = await _userManager.FindByIdAsync(Id);
            if (user == null) return NotFound();

            user.Nombre = Nombre;
            user.Apellido = Apellido;
            user.Rol = Rol;
            user.Activo = Activo;
            user.PuedeFacturar = PuedeFacturar;
            user.PuedeVerReportes = PuedeVerReportes;
            user.PuedeGestionarInventario = PuedeGestionarInventario;
            user.PuedeConfigurarSistema = PuedeConfigurarSistema;
            user.PuedeAnularFacturas = PuedeAnularFacturas;
            user.PuedeVerCostos = PuedeVerCostos;
            user.PuedeGestionarClientes = PuedeGestionarClientes;
            user.PuedeGestionarUsuarios = PuedeGestionarUsuarios;
            user.PuedeGestionarVehiculos = PuedeGestionarVehiculos;
            user.PuedeAprobarPreciosVehiculo = PuedeAprobarPreciosVehiculo;
            user.PuedeGenerarContratos = PuedeGenerarContratos;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(Rol))
                {
                    var currentRoles = await _userManager.GetRolesAsync(user);
                    if (!currentRoles.Contains(Rol))
                    {
                        if (!await _roleManager.RoleExistsAsync(Rol))
                        {
                            await _roleManager.CreateAsync(new IdentityRole(Rol));
                        }
                        await _userManager.RemoveFromRolesAsync(user, currentRoles);
                        await _userManager.AddToRoleAsync(user, Rol);
                    }
                }

                TempData["SuccessMessage"] = "Usuario actualizado correctamente.";
                return Ok(new { success = true });
            }

            return BadRequest(new { success = false, message = "Error al actualizar usuario" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EliminarUsuario(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // Evitar eliminarse a sí mismo
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Id == user.Id)
            {
                return BadRequest(new { success = false, message = "No puedes eliminar tu propio usuario." });
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Usuario eliminado correctamente.";
                return Ok(new { success = true });
            }

            return BadRequest(new { success = false, message = "Error al eliminar usuario" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CambiarContrasena(string id, string nuevaContrasena)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, nuevaContrasena);

            if (result.Succeeded)
            {
                return Ok(new { success = true, message = "Contraseña actualizada correctamente" });
            }

            return BadRequest(new { success = false, message = "Error al cambiar contraseña" });
        }

        // GET: Configuracion/DGII
        public async Task<IActionResult> DGII()
        {
            var config = await _context.ConfiguracionEmpresas
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();

            if (config == null)
            {
                config = new ConfiguracionEmpresa
                {
                    RNCEmisor = "",
                    RazonSocialEmisor = "",
                    DireccionEmisor = ""
                };
            }

            return View(config);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Empresa(ConfiguracionEmpresa configuracion, IFormFile? logo, IFormFile? loginBg, bool resetLoginBg = false)
        {
            // 1. Limpiar y sanitizar RNC
            if (!string.IsNullOrWhiteSpace(configuracion.RNCEmisor))
            {
                configuracion.RNCEmisor = configuracion.RNCEmisor.Replace("-", "").Replace(" ", "").Trim();
            }

            // 2. Truncar dirección si excede la longitud de columna en BD
            if (configuracion.DireccionEmisor?.Length > 100)
            {
                configuracion.DireccionEmisor = configuracion.DireccionEmisor.Substring(0, 100);
            }

            // 3. Remover errores de validación de campos que NO están en este formulario
            var camposPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                nameof(ConfiguracionEmpresa.RNCEmisor),
                nameof(ConfiguracionEmpresa.RazonSocialEmisor),
                nameof(ConfiguracionEmpresa.NombreComercial),
                nameof(ConfiguracionEmpresa.DireccionEmisor),
                nameof(ConfiguracionEmpresa.Municipio),
                nameof(ConfiguracionEmpresa.Provincia),
                nameof(ConfiguracionEmpresa.TelefonoEmisor),
                nameof(ConfiguracionEmpresa.CorreoEmisor),
                nameof(ConfiguracionEmpresa.ActividadEconomica),
                nameof(ConfiguracionEmpresa.UsarCaja),
                nameof(ConfiguracionEmpresa.CuentaIngresosEfectivo),
                nameof(ConfiguracionEmpresa.CuentaSalidasEfectivo),
                nameof(ConfiguracionEmpresa.Multimoneda),
                nameof(ConfiguracionEmpresa.LoginSlogan)
            };

            foreach (var key in ModelState.Keys.ToList())
            {
                if (!camposPermitidos.Contains(key))
                {
                    ModelState.Remove(key);
                }
            }

            // 4. Validar RNC explícitamente
            ModelState.Remove(nameof(configuracion.RNCEmisor));
            if (string.IsNullOrWhiteSpace(configuracion.RNCEmisor))
            {
                ModelState.AddModelError(nameof(configuracion.RNCEmisor), "El RNC Emisor es obligatorio.");
            }
            else if (configuracion.RNCEmisor.Length != 9 && configuracion.RNCEmisor.Length != 11)
            {
                ModelState.AddModelError(nameof(configuracion.RNCEmisor), "El RNC debe tener 9 dígitos (empresas) o 11 dígitos (cédula personal).");
            }
            else if (!configuracion.RNCEmisor.All(char.IsDigit))
            {
                ModelState.AddModelError(nameof(configuracion.RNCEmisor), "El RNC solo debe contener dígitos numéricos.");
            }

            // 5. Validar campos obligatorios
            if (string.IsNullOrWhiteSpace(configuracion.RazonSocialEmisor))
            {
                ModelState.AddModelError(nameof(configuracion.RazonSocialEmisor), "La Razón Social es obligatoria.");
            }
            if (string.IsNullOrWhiteSpace(configuracion.DireccionEmisor))
            {
                ModelState.AddModelError(nameof(configuracion.DireccionEmisor), "La Dirección es obligatoria.");
            }

            if (!ModelState.IsValid)
            {
                var errores = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => !string.IsNullOrWhiteSpace(e.ErrorMessage) ? e.ErrorMessage : e.Exception?.Message)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();

                var errorMsg = string.Join(" | ", errores);
                _logger.LogWarning("Error al validar empresa: {Errores}", errorMsg);
                TempData["ErrorMessage"] = "No se pudo guardar la empresa: " + (errores.Count > 0 ? errorMsg : "Revise los campos obligatorios.");
                return View(configuracion);
            }

            var existente = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

            if (existente != null)
            {
                existente.RNCEmisor = configuracion.RNCEmisor;
                existente.RazonSocialEmisor = configuracion.RazonSocialEmisor;
                existente.NombreComercial = string.IsNullOrWhiteSpace(configuracion.NombreComercial)
                    ? configuracion.RazonSocialEmisor
                    : configuracion.NombreComercial;
                existente.DireccionEmisor = configuracion.DireccionEmisor;
                existente.Municipio = configuracion.Municipio;
                existente.Provincia = configuracion.Provincia;
                existente.TelefonoEmisor = configuracion.TelefonoEmisor;
                existente.CorreoEmisor = configuracion.CorreoEmisor;
                existente.ActividadEconomica = configuracion.ActividadEconomica;
                existente.Multimoneda = configuracion.Multimoneda;
                existente.UsarCaja = configuracion.UsarCaja;
                existente.CuentaIngresosEfectivo = configuracion.CuentaIngresosEfectivo;
                existente.CuentaSalidasEfectivo = configuracion.CuentaSalidasEfectivo;
                existente.LoginSlogan = configuracion.LoginSlogan;
                existente.FechaActualizacion = DateTime.Now;

                // Procesar logo si se subió uno nuevo
                if (logo != null && logo.Length > 0)
                {
                    var allowedTypes = new[] { "image/png", "image/jpeg", "image/svg+xml", "image/webp" };
                    if (!allowedTypes.Contains(logo.ContentType))
                    {
                        TempData["ErrorMessage"] = "Formato de logo no válido. Use PNG, JPG, WEBP o SVG.";
                        return View(configuracion);
                    }
                    if (logo.Length > 2 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "El logo no puede pesar más de 2MB.";
                        return View(configuracion);
                    }

                    // Eliminar logo anterior si existe
                    if (!string.IsNullOrEmpty(existente.LogoPath))
                    {
                        var oldPath = Path.Combine(_env.WebRootPath, existente.LogoPath.TrimStart('/'));
                        if (System.IO.File.Exists(oldPath))
                        {
                            try { System.IO.File.Delete(oldPath); } catch { /* ignore */ }
                        }
                    }

                    // Guardar nuevo logo
                    var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "logo");
                    Directory.CreateDirectory(uploadsDir);

                    var ext = Path.GetExtension(logo.FileName).ToLowerInvariant();
                    if (string.IsNullOrEmpty(ext) || (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".svg" && ext != ".webp"))
                    {
                        ext = logo.ContentType == "image/png" ? ".png" :
                              logo.ContentType == "image/svg+xml" ? ".svg" :
                              logo.ContentType == "image/webp" ? ".webp" : ".jpg";
                    }
                    var fileName = $"logo_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    var filePath = Path.Combine(uploadsDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await logo.CopyToAsync(stream);
                    }

                    existente.LogoPath = $"/uploads/logo/{fileName}";
                }

                // Procesar Imagen de Fondo de Login
                if (resetLoginBg)
                {
                    if (!string.IsNullOrEmpty(existente.LoginBgPath))
                    {
                        var oldBgPath = Path.Combine(_env.WebRootPath, existente.LoginBgPath.TrimStart('/'));
                        if (System.IO.File.Exists(oldBgPath))
                        {
                            try { System.IO.File.Delete(oldBgPath); } catch { /* ignore */ }
                        }
                    }
                    existente.LoginBgPath = null;
                }
                else if (loginBg != null && loginBg.Length > 0)
                {
                    var allowedBgTypes = new[] { "image/png", "image/jpeg", "image/webp" };
                    if (!allowedBgTypes.Contains(loginBg.ContentType))
                    {
                        TempData["ErrorMessage"] = "Formato de imagen de login no válido. Use PNG, JPG o WEBP.";
                        return View(configuracion);
                    }
                    if (loginBg.Length > 6 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "La imagen de login no puede pesar más de 6MB.";
                        return View(configuracion);
                    }

                    // Eliminar imagen anterior si existe
                    if (!string.IsNullOrEmpty(existente.LoginBgPath))
                    {
                        var oldBgPath = Path.Combine(_env.WebRootPath, existente.LoginBgPath.TrimStart('/'));
                        if (System.IO.File.Exists(oldBgPath))
                        {
                            try { System.IO.File.Delete(oldBgPath); } catch { /* ignore */ }
                        }
                    }

                    var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "login");
                    Directory.CreateDirectory(uploadsDir);

                    var ext = Path.GetExtension(loginBg.FileName).ToLowerInvariant();
                    if (string.IsNullOrEmpty(ext) || (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".webp"))
                    {
                        ext = loginBg.ContentType == "image/png" ? ".png" :
                              loginBg.ContentType == "image/webp" ? ".webp" : ".jpg";
                    }
                    var fileName = $"login_bg_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    var filePath = Path.Combine(uploadsDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await loginBg.CopyToAsync(stream);
                    }

                    existente.LoginBgPath = $"/uploads/login/{fileName}";
                }
            }
            else
            {
                // Crear nueva configuración (no hay existente)
                configuracion.FechaActualizacion = DateTime.Now;
                if (string.IsNullOrWhiteSpace(configuracion.NombreComercial))
                    configuracion.NombreComercial = configuracion.RazonSocialEmisor;
                if (string.IsNullOrWhiteSpace(configuracion.TipoIngresosPorDefecto))
                    configuracion.TipoIngresosPorDefecto = "01";
                if (string.IsNullOrWhiteSpace(configuracion.TipoTicket))
                    configuracion.TipoTicket = "thermal";
                if (string.IsNullOrWhiteSpace(configuracion.AmbienteDGII))
                    configuracion.AmbienteDGII = "Test";
                if (string.IsNullOrWhiteSpace(configuracion.TamanoFuentePie))
                    configuracion.TamanoFuentePie = "medium";
                if (string.IsNullOrWhiteSpace(configuracion.Moneda))
                    configuracion.Moneda = "DOP";
                if (string.IsNullOrWhiteSpace(configuracion.SimboloMoneda))
                    configuracion.SimboloMoneda = "prefix";
                if (string.IsNullOrWhiteSpace(configuracion.TipoComprobanteDefecto))
                    configuracion.TipoComprobanteDefecto = "E31";
                if (string.IsNullOrWhiteSpace(configuracion.TipoIngresoPorDefecto))
                    configuracion.TipoIngresoPorDefecto = "01";
                if (string.IsNullOrWhiteSpace(configuracion.RedondeoTotales))
                    configuracion.RedondeoTotales = "none";
                if (configuracion.ITBISPorDefecto <= 0)
                    configuracion.ITBISPorDefecto = 18;
                if (configuracion.PorcentajeTraspasoDGII <= 0)
                    configuracion.PorcentajeTraspasoDGII = 2.0m;
                if (configuracion.CostoActoVentaDefecto <= 0)
                    configuracion.CostoActoVentaDefecto = 3500.0m;
                if (configuracion.CostoCartaRutaDefecto <= 0)
                    configuracion.CostoCartaRutaDefecto = 1500.0m;

                if (logo != null && logo.Length > 0)
                {
                    var allowedTypes = new[] { "image/png", "image/jpeg", "image/svg+xml", "image/webp" };
                    if (!allowedTypes.Contains(logo.ContentType))
                    {
                        TempData["ErrorMessage"] = "Formato de logo no válido. Use PNG, JPG, WEBP o SVG.";
                        return View(configuracion);
                    }
                    if (logo.Length > 2 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "El logo no puede pesar más de 2MB.";
                        return View(configuracion);
                    }

                    var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "logo");
                    Directory.CreateDirectory(uploadsDir);

                    var ext = Path.GetExtension(logo.FileName).ToLowerInvariant();
                    if (string.IsNullOrEmpty(ext) || (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".svg" && ext != ".webp"))
                    {
                        ext = logo.ContentType == "image/png" ? ".png" :
                              logo.ContentType == "image/svg+xml" ? ".svg" :
                              logo.ContentType == "image/webp" ? ".webp" : ".jpg";
                    }
                    var fileName = $"logo_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    var filePath = Path.Combine(uploadsDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await logo.CopyToAsync(stream);
                    }

                    configuracion.LogoPath = $"/uploads/logo/{fileName}";
                }

                if (loginBg != null && loginBg.Length > 0)
                {
                    var allowedBgTypes = new[] { "image/png", "image/jpeg", "image/webp" };
                    if (!allowedBgTypes.Contains(loginBg.ContentType))
                    {
                        TempData["ErrorMessage"] = "Formato de imagen de login no válido. Use PNG, JPG o WEBP.";
                        return View(configuracion);
                    }
                    if (loginBg.Length > 6 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "La imagen de login no puede pesar más de 6MB.";
                        return View(configuracion);
                    }

                    var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "login");
                    Directory.CreateDirectory(uploadsDir);

                    var ext = Path.GetExtension(loginBg.FileName).ToLowerInvariant();
                    if (string.IsNullOrEmpty(ext) || (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".webp"))
                    {
                        ext = loginBg.ContentType == "image/png" ? ".png" :
                              loginBg.ContentType == "image/webp" ? ".webp" : ".jpg";
                    }
                    var fileName = $"login_bg_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    var filePath = Path.Combine(uploadsDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await loginBg.CopyToAsync(stream);
                    }

                    configuracion.LoginBgPath = $"/uploads/login/{fileName}";
                }

                _context.ConfiguracionEmpresas.Add(configuracion);
            }

            try
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Configuración de empresa e identidad visual guardada exitosamente.";
                return RedirectToAction(nameof(Empresa));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la configuración de empresa en la base de datos.");
                TempData["ErrorMessage"] = $"Error al guardar en la base de datos: {ex.Message}";
                return View(configuracion);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarConfiguracion(ConfiguracionEmpresa configuracion)
        {
            if (!string.IsNullOrWhiteSpace(configuracion.RNCEmisor))
            {
                configuracion.RNCEmisor = configuracion.RNCEmisor.Replace("-", "").Replace(" ", "").Trim();
            }

            if (configuracion.DireccionEmisor?.Length > 100)
            {
                configuracion.DireccionEmisor = configuracion.DireccionEmisor.Substring(0, 100);
            }

            var camposPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                nameof(ConfiguracionEmpresa.RNCEmisor),
                nameof(ConfiguracionEmpresa.RazonSocialEmisor),
                nameof(ConfiguracionEmpresa.NombreComercial),
                nameof(ConfiguracionEmpresa.DireccionEmisor),
                nameof(ConfiguracionEmpresa.Municipio),
                nameof(ConfiguracionEmpresa.Provincia),
                nameof(ConfiguracionEmpresa.TelefonoEmisor),
                nameof(ConfiguracionEmpresa.CorreoEmisor),
                nameof(ConfiguracionEmpresa.ActividadEconomica)
            };

            foreach (var key in ModelState.Keys.ToList())
            {
                if (!camposPermitidos.Contains(key))
                {
                    ModelState.Remove(key);
                }
            }

            ModelState.Remove(nameof(configuracion.RNCEmisor));
            if (string.IsNullOrWhiteSpace(configuracion.RNCEmisor))
            {
                ModelState.AddModelError(nameof(configuracion.RNCEmisor), "El RNC Emisor es obligatorio.");
            }
            else if (configuracion.RNCEmisor.Length != 9 && configuracion.RNCEmisor.Length != 11)
            {
                ModelState.AddModelError(nameof(configuracion.RNCEmisor), "El RNC debe tener 9 dígitos (empresas) o 11 dígitos (cédula personal).");
            }
            else if (!configuracion.RNCEmisor.All(char.IsDigit))
            {
                ModelState.AddModelError(nameof(configuracion.RNCEmisor), "El RNC solo debe contener dígitos numéricos.");
            }

            if (string.IsNullOrWhiteSpace(configuracion.RazonSocialEmisor))
            {
                ModelState.AddModelError(nameof(configuracion.RazonSocialEmisor), "La Razón Social es obligatoria.");
            }
            if (string.IsNullOrWhiteSpace(configuracion.DireccionEmisor))
            {
                ModelState.AddModelError(nameof(configuracion.DireccionEmisor), "La Dirección es obligatoria.");
            }

            if (!ModelState.IsValid)
            {
                var errores = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => !string.IsNullOrWhiteSpace(e.ErrorMessage) ? e.ErrorMessage : e.Exception?.Message)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();

                TempData["ErrorMessage"] = "No se pudo guardar la configuración: " + string.Join(" | ", errores);
                return RedirectToAction(nameof(DGII));
            }

            var existente = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();

            if (existente != null)
            {
                existente.RNCEmisor = configuracion.RNCEmisor;
                existente.RazonSocialEmisor = configuracion.RazonSocialEmisor;
                existente.NombreComercial = string.IsNullOrWhiteSpace(configuracion.NombreComercial)
                    ? configuracion.RazonSocialEmisor
                    : configuracion.NombreComercial;
                existente.DireccionEmisor = configuracion.DireccionEmisor;
                existente.Municipio = configuracion.Municipio;
                existente.Provincia = configuracion.Provincia;
                existente.TelefonoEmisor = configuracion.TelefonoEmisor;
                existente.CorreoEmisor = configuracion.CorreoEmisor;
                existente.ActividadEconomica = configuracion.ActividadEconomica;
                existente.FechaActualizacion = DateTime.Now;
            }
            else
            {
                configuracion.FechaActualizacion = DateTime.Now;
                if (string.IsNullOrWhiteSpace(configuracion.NombreComercial))
                    configuracion.NombreComercial = configuracion.RazonSocialEmisor;
                if (string.IsNullOrWhiteSpace(configuracion.TipoIngresosPorDefecto))
                    configuracion.TipoIngresosPorDefecto = "01";
                if (string.IsNullOrWhiteSpace(configuracion.TipoTicket))
                    configuracion.TipoTicket = "thermal";
                if (string.IsNullOrWhiteSpace(configuracion.AmbienteDGII))
                    configuracion.AmbienteDGII = "Test";
                if (string.IsNullOrWhiteSpace(configuracion.TamanoFuentePie))
                    configuracion.TamanoFuentePie = "medium";
                if (string.IsNullOrWhiteSpace(configuracion.Moneda))
                    configuracion.Moneda = "DOP";
                if (string.IsNullOrWhiteSpace(configuracion.SimboloMoneda))
                    configuracion.SimboloMoneda = "prefix";
                if (string.IsNullOrWhiteSpace(configuracion.TipoComprobanteDefecto))
                    configuracion.TipoComprobanteDefecto = "E31";
                if (string.IsNullOrWhiteSpace(configuracion.TipoIngresoPorDefecto))
                    configuracion.TipoIngresoPorDefecto = "01";
                if (string.IsNullOrWhiteSpace(configuracion.RedondeoTotales))
                    configuracion.RedondeoTotales = "none";
                if (configuracion.ITBISPorDefecto <= 0)
                    configuracion.ITBISPorDefecto = 18;
                if (configuracion.PorcentajeTraspasoDGII <= 0)
                    configuracion.PorcentajeTraspasoDGII = 2.0m;
                if (configuracion.CostoActoVentaDefecto <= 0)
                    configuracion.CostoActoVentaDefecto = 3500.0m;
                if (configuracion.CostoCartaRutaDefecto <= 0)
                    configuracion.CostoCartaRutaDefecto = 1500.0m;

                _context.ConfiguracionEmpresas.Add(configuracion);
            }

            try
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Configuración guardada exitosamente.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar configuración DGII en la base de datos.");
                TempData["ErrorMessage"] = $"Error al guardar en la base de datos: {ex.Message}";
            }

            return RedirectToAction(nameof(DGII));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubirCertificado(IFormFile certificado, string passwordCertificado)
        {
            if (certificado == null || certificado.Length == 0)
            {
                TempData["ErrorMessage"] = "Debe seleccionar un archivo de certificado.";
                return RedirectToAction(nameof(DGII));
            }

            if (string.IsNullOrEmpty(passwordCertificado))
            {
                TempData["ErrorMessage"] = "Debe proporcionar la contraseña del certificado.";
                return RedirectToAction(nameof(DGII));
            }

            try
            {
                // Crear directorio para certificados FUERA de wwwroot (seguridad)
                var certPath = Path.Combine(_env.ContentRootPath, "App_Data", "certificados");
                Directory.CreateDirectory(certPath);

                // Guardar archivo
                var fileName = $"certificado_{DateTime.Now:yyyyMMddHHmmss}.pfx";
                var filePath = Path.Combine(certPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await certificado.CopyToAsync(stream);
                }

                // Validar certificado
                var x509 = new X509Certificate2(filePath, passwordCertificado);

                if (!x509.HasPrivateKey)
                {
                    System.IO.File.Delete(filePath);
                    TempData["ErrorMessage"] = "El certificado no contiene la clave privada.";
                    return RedirectToAction(nameof(DGII));
                }

                // Generar huella digital
                var huella = x509.Thumbprint;

                // Actualizar configuración
                var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                if (config != null)
                {
                    // Eliminar certificado anterior si existe
                    if (!string.IsNullOrEmpty(config.RutaCertificado) && System.IO.File.Exists(config.RutaCertificado))
                    {
                        System.IO.File.Delete(config.RutaCertificado);
                    }

                    config.RutaCertificado = filePath;
                    // Cifrar el password antes de persistir. Idempotente: si ya viene cifrado
                    // (migración de un password antiguo plano ya cifrado), Protect() lo retorna igual.
                    config.PasswordCertificado = _certificadoProtector.Protect(passwordCertificado);
                    config.HuellaCertificado = huella;
                    config.FechaVencimientoCertificado = x509.NotAfter;
                    config.FechaActualizacion = DateTime.Now;

                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = $"Certificado subido exitosamente. Válido hasta: {x509.NotAfter:dd/MM/yyyy}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al subir certificado");
                TempData["ErrorMessage"] = "Error al procesar el certificado. Verifique la contraseña.";
            }

            return RedirectToAction(nameof(DGII));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarModo(bool modoPruebas)
        {
            var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (config != null)
            {
                config.ModoPruebas = modoPruebas;
                config.FechaActualizacion = DateTime.Now;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = modoPruebas
                    ? "Sistema configurado en MODO PRUEBAS. Los comprobantes no tienen validez fiscal."
                    : "Sistema configurado en MODO PRODUCCIÓN. Los comprobantes son reales.";
            }

            return RedirectToAction(nameof(DGII));
        }

        /// <summary>
        /// Cambia el ambiente DGII entre TesteCF / CerteCF / Producción.
        /// Acepta valores: "Test" | "Certificacion" | "Produccion".
        /// Sincroniza automáticamente el flag binario ModoPruebas para mantener
        /// compat con código existente.
        /// Solo Admin (los demás no deberían tocar la integración con DGII).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CambiarAmbienteDGII(string ambiente)
        {
            var permitidos = new[] { "Test", "Certificacion", "Produccion" };
            if (string.IsNullOrWhiteSpace(ambiente) || Array.IndexOf(permitidos, ambiente) < 0)
            {
                TempData["ErrorMessage"] = $"Ambiente inválido. Use: {string.Join(" / ", permitidos)}.";
                return RedirectToAction(nameof(DGII));
            }

            var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (config == null)
            {
                TempData["ErrorMessage"] = "No existe configuración de empresa. Complete los datos fiscales primero.";
                return RedirectToAction(nameof(DGII));
            }

            config.AmbienteDGII = ambiente;
            config.SincronizarModoPruebas();
            config.FechaActualizacion = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = ambiente switch
            {
                "Produccion"    => "Ambiente DGII: PRODUCCIÓN (e-CF). Los comprobantes son reales. Verifique rangos vigentes antes de facturar.",
                "Certificacion" => "Ambiente DGII: CERTIFICACIÓN (CerteCF). Use este ambiente solo para las pruebas oficiales DGII.",
                _               => "Ambiente DGII: PRUEBAS (TesteCF). Comprobantes sin validez fiscal."
            };

            return RedirectToAction(nameof(DGII));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarImpuestos(ConfiguracionEmpresa configuracion)
        {
            var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
            if (config != null)
            {
                config.ITBISPorDefecto = configuracion.ITBISPorDefecto;
                config.TipoIngresosPorDefecto = configuracion.TipoIngresosPorDefecto;
                config.FechaActualizacion = DateTime.Now;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Configuración de impuestos actualizada.";
            }

            return RedirectToAction(nameof(DGII));
        }

        // GET: Configuracion/VerificarServiciosDGII
        [HttpGet]
        public async Task<IActionResult> VerificarServiciosDGII()
        {
            try
            {
                var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                if (config == null)
                {
                    return Json(new { disponible = false, mensaje = "Configuración no encontrada" });
                }

                // Crear instancia temporal del servicio DGII
                var dgiiConfig = new ConfiguracionAPIDGII
                {
                    Ambiente = config.ModoPruebas ? AmbienteDGII.Test : AmbienteDGII.Produccion,
                    RncEmisor = config.RNCEmisor,
                    RutaCertificadoP12 = config.RutaCertificado ?? string.Empty,
                    // Descifrar el password antes de enviarlo al cliente DGII. Compat con
                    // passwords antiguos en plano: Unprotect() retorna el valor tal cual
                    // si no tiene el prefijo "DP1:".
                    PasswordCertificado = _certificadoProtector.Unprotect(config.PasswordCertificado ?? string.Empty)
                };

                var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
                var dgiiLogger = loggerFactory.CreateLogger<DGIIService>();
                var dgiiService = new DGIIService(_httpClientFactory, dgiiLogger, dgiiConfig);

                var resultado = await dgiiService.VerificarEstatusServiciosAsync();

                return Json(new
                {
                    disponible = resultado.Success && resultado.Data?.AutenticacionDisponible == true,
                    autenticacion = resultado.Data?.AutenticacionDisponible ?? false,
                    recepcion = resultado.Data?.RecepcionDisponible ?? false,
                    mensaje = resultado.Success ? "Servicios disponibles" : "Servicios no disponibles"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al verificar servicios DGII");
                return Json(new { disponible = false, mensaje = ex.Message });
            }
        }

        // GET: Configuracion/ValidarCertificado
        [HttpGet]
        public async Task<IActionResult> ValidarCertificado()
        {
            try
            {
                var config = await _context.ConfiguracionEmpresas.FirstOrDefaultAsync();
                if (config == null || string.IsNullOrEmpty(config.RutaCertificado))
                {
                    return Json(new { valido = false, mensaje = "No hay certificado configurado" });
                }

                if (!System.IO.File.Exists(config.RutaCertificado))
                {
                    return Json(new { valido = false, mensaje = "El archivo de certificado no existe" });
                }

                // Descifrar el password antes de cargar el certificado. Compat con
                // passwords antiguos en plano: Unprotect() retorna el valor tal cual
                // si no tiene el prefijo "DP1:".
                var passwordPlano = _certificadoProtector.Unprotect(config.PasswordCertificado ?? string.Empty);

                var certificado = new System.Security.Cryptography.X509Certificates.X509Certificate2(
                    config.RutaCertificado,
                    passwordPlano);

                var valido = certificado.HasPrivateKey && certificado.NotAfter > DateTime.Now;

                return Json(new
                {
                    valido = valido,
                    huella = certificado.Thumbprint,
                    emisor = certificado.Issuer,
                    sujeto = certificado.Subject,
                    vigenteDesde = certificado.NotBefore,
                    vigenteHasta = certificado.NotAfter,
                    diasRestantes = (certificado.NotAfter - DateTime.Now).Days,
                    mensaje = valido ? "Certificado válido" : "Certificado inválido o expirado"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al validar certificado");
                return Json(new { valido = false, mensaje = $"Error: {ex.Message}" });
            }
        }
        // GET: Configuracion/Integraciones
        public async Task<IActionResult> Integraciones()
        {
            var config = await _context.ConfiguracionIntegraciones.FirstOrDefaultAsync();
            if (config == null)
            {
                config = new ConfiguracionIntegracion();
                _context.ConfiguracionIntegraciones.Add(config);
                await _context.SaveChangesAsync();
            }
            return View(config);
        }

        // POST: Configuracion/Integraciones
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Integraciones(ConfiguracionIntegracion config)
        {
            if (ModelState.IsValid)
            {
                var existente = await _context.ConfiguracionIntegraciones.FirstOrDefaultAsync();
                if (existente != null)
                {
                    existente.EmailHabilitado = config.EmailHabilitado;
                    existente.SmtpServer = config.SmtpServer;
                    existente.SmtpPort = config.SmtpPort;
                    existente.SmtpUser = config.SmtpUser;
                    existente.SmtpPassword = config.SmtpPassword;
                    existente.SmtpUseSSL = config.SmtpUseSSL;
                    existente.WhatsAppHabilitado = config.WhatsAppHabilitado;
                    existente.WhatsAppApiKey = config.WhatsAppApiKey;
                    existente.WhatsAppPhoneId = config.WhatsAppPhoneId;
                    existente.DgiiValidacionHabilitada = config.DgiiValidacionHabilitada;
                    existente.TasaUSD = config.TasaUSD;
                    existente.FechaActualizacion = DateTime.Now;

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Configuración de integraciones actualizada correctamente.";
                }
            }
            return RedirectToAction(nameof(Integraciones));
        }

        // ============================================================
        // BCRD - Sincronización manual de tasa de cambio
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SincronizarBcrd(int? dias)
        {
            try
            {
                dias ??= 30;
                var n = await _exchangeRate.SyncHistoryAsync(dias);
                if (n > 0)
                {
                    TempData["SuccessMessage"] = $"Sincronización BCRD exitosa. {n} tasa(s) actualizada(s).";
                }
                else
                {
                    TempData["ErrorMessage"] = "BCRD no devolvió tasas. Verifica el token, la IP autorizada y la conectividad.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al sincronizar BCRD");
                TempData["ErrorMessage"] = $"Error al sincronizar con BCRD: {ex.Message}";
            }
            return RedirectToAction(nameof(Integraciones));
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> HistorialBcrd()
        {
            var status = await _exchangeRate.GetStatusAsync();
            var desde = DateTime.Today.AddDays(-30);
            var hasta = DateTime.Today;
            var historial = await _exchangeRate.GetHistoryAsync(desde, hasta);

            ViewData["Status"] = status;
            ViewData["Desde"] = desde;
            ViewData["Hasta"] = hasta;
            return View(historial);
        }
    }
}
