using Facturapro.Data;
using Facturapro.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Facturapro.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MaintenanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<MaintenanceController> _logger;

        public MaintenanceController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<MaintenanceController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: Maintenance/ResetDatabase
        public IActionResult ResetDatabase()
        {
            return View();
        }

        // POST: Maintenance/ResetDatabase
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetDatabase(string confirmacion)
        {
            if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }

            if (confirmacion != "ELIMINAR TODO")
            {
                TempData["ErrorMessage"] = "Debe escribir 'ELIMINAR TODO' para confirmar la operación.";
                return RedirectToAction(nameof(ResetDatabase));
            }

            try
            {
                // Identificar el super admin a conservar: el configurado en InitialSetup,
                // o en su defecto el administrador que ejecuta el reseteo.
                var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
                var superAdminEmail = config["InitialSetup:SuperAdminEmail"];
                var superAdmin = string.IsNullOrWhiteSpace(superAdminEmail)
                    ? null
                    : await _userManager.FindByEmailAsync(superAdminEmail);

                superAdmin ??= await _userManager.GetUserAsync(User);

                if (superAdmin == null)
                {
                    // Fallback: buscar cualquier usuario con rol Admin
                    var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
                    superAdmin = adminUsers.FirstOrDefault();
                }

                if (superAdmin == null)
                {
                    TempData["ErrorMessage"] = "No se encontró un usuario administrador para conservar.";
                    return RedirectToAction(nameof(ResetDatabase));
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                // 1. Limpiar tablas transaccionales (orden importante por FK: hijas antes que padres).
                //    Solo se borran las tablas que existen en la BD; si una FK lo impide,
                //    la transacción se revierte completa y no se pierde nada.
                string[] tablas =
                {
                    "ComisionCalculos", "ComisionPagos",
                    "PagosCuentasPorCobrar", "CuentasPorCobrar",
                    "PagosCuentasPorPagar", "CuentasPorPagar",
                    "FacturaAudits", "FacturaLineas", "Facturas",
                    "RecibosPago", "SesionesCaja", "MovimientosInventario",
                    "CompraLineas", "Compras",
                    "CotizacionLineas", "Cotizaciones",
                    "AsientosContablesLineas", "AsientosContables",
                    "MovimientosBancarios", "ExtractosBancarios",
                    "TransferenciasInventario", "StocksAlmacen", "HistorialPrecios",
                    "LogsAuditoria", "LogEnvioFiscales", "FacturasRecurrentes", "PadronRNC"
                };
                foreach (var tabla in tablas)
                {
                    // Nombres fijos de la lista anterior (no vienen del usuario).
#pragma warning disable EF1002
                    await _context.Database.ExecuteSqlRawAsync(
                        $"IF OBJECT_ID(N'dbo.{tabla}', N'U') IS NOT NULL DELETE FROM [dbo].[{tabla}]");
#pragma warning restore EF1002
                }

                // 2. Resetear contadores de productos (stock a 0)
                await _context.Database.ExecuteSqlRawAsync("UPDATE Productos SET Stock = 0");

                // 3. Eliminar todos los usuarios excepto el super admin
                var allUsers = await _userManager.Users.ToListAsync();
                foreach (var user in allUsers)
                {
                    if (user.Id == superAdmin.Id) continue;

                    // Eliminar claims, roles, tokens y logins primero
                    var userClaims = await _userManager.GetClaimsAsync(user);
                    if (userClaims.Any())
                        await _userManager.RemoveClaimsAsync(user, userClaims);

                    var userLogins = await _userManager.GetLoginsAsync(user);
                    foreach (var login in userLogins)
                    {
                        await _userManager.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey);
                    }

                    var userTokens = await _userManager.GetAuthenticationTokenAsync(user, "Facturapro", "refresh_token");
                    if (userTokens != null)
                    {
                        await _userManager.RemoveAuthenticationTokenAsync(user, "Facturapro", "refresh_token");
                    }

                    var result = await _userManager.DeleteAsync(user);
                    if (!result.Succeeded)
                    {
                        _logger.LogWarning("No se pudo eliminar usuario {Email}: {Errors}", user.Email,
                            string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }

                // 4. Asegurar que el super admin tenga rol Admin y todos los permisos
                var superAdminRoles = await _userManager.GetRolesAsync(superAdmin);
                if (!superAdminRoles.Contains("Admin"))
                {
                    await _userManager.AddToRoleAsync(superAdmin, "Admin");
                }

                superAdmin.Rol = "Admin";
                superAdmin.Activo = true;
                superAdmin.PuedeFacturar = true;
                superAdmin.PuedeVerReportes = true;
                superAdmin.PuedeGestionarInventario = true;
                superAdmin.PuedeConfigurarSistema = true;
                superAdmin.PuedeAnularFacturas = true;
                superAdmin.PuedeVerCostos = true;
                superAdmin.PuedeGestionarClientes = true;
                superAdmin.PuedeGestionarUsuarios = true;

                await _userManager.UpdateAsync(superAdmin);

                // 5. Sincronizar claims del super admin
                var existingClaims = (await _userManager.GetClaimsAsync(superAdmin))
                    .Where(c => c.Type == "Permission")
                    .ToList();
                if (existingClaims.Any())
                    await _userManager.RemoveClaimsAsync(superAdmin, existingClaims);

                var newClaims = new List<System.Security.Claims.Claim>
                {
                    new System.Security.Claims.Claim("Permission", "Facturar"),
                    new System.Security.Claims.Claim("Permission", "VerReportes"),
                    new System.Security.Claims.Claim("Permission", "GestionarInventario"),
                    new System.Security.Claims.Claim("Permission", "ConfigurarSistema"),
                    new System.Security.Claims.Claim("Permission", "AnularFacturas"),
                    new System.Security.Claims.Claim("Permission", "VerCostos"),
                    new System.Security.Claims.Claim("Permission", "GestionarClientes"),
                    new System.Security.Claims.Claim("Permission", "GestionarUsuarios")
                };
                await _userManager.AddClaimsAsync(superAdmin, newClaims);

                // 6. Reiniciar sesiones de caja abiertas (por si acaso)
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM SesionesCaja WHERE Estado = 'Abierta'");

                // 7. Limpiar caché de identidad
                await _context.Database.ExecuteSqlRawAsync(@"
                    DELETE FROM AspNetUserTokens WHERE UserId != {0}", superAdmin.Id);

                await transaction.CommitAsync();

                _logger.LogInformation("Base de datos reseteada exitosamente por {User}. Super admin conservado: {Email}",
                    User.Identity?.Name, superAdmin.Email);

                TempData["SuccessMessage"] = $"Base de datos limpiada exitosamente. Usuario conservado: {superAdmin.Email}. Debe cerrar sesión y volver a iniciar.";
                return RedirectToAction("Login", "Account");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al resetear base de datos");
                TempData["ErrorMessage"] = "Error al limpiar la base de datos: " + ex.Message;
                return RedirectToAction(nameof(ResetDatabase));
            }
        }
    }
}
