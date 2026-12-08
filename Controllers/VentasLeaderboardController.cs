using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Models.ViewModels;
using Facturapro.Services.Comisiones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VentasLeaderboardController : Controller
    {
        private readonly IVendedorMetaService _metaService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VentasLeaderboardController(
            IVendedorMetaService metaService,
            UserManager<ApplicationUser> userManager)
        {
            _metaService = metaService;
            _userManager = userManager;
        }

        // GET: /VentasLeaderboard?anio=2026&mes=9
        public async Task<IActionResult> Index(int? anio, int? mes)
        {
            var year = anio ?? DateTime.Today.Year;
            var month = mes ?? DateTime.Today.Month;

            var leaderboard = await _metaService.ObtenerLeaderboardAsync(month, year);

            ViewBag.UsuariosDisponibles = await _userManager.Users
                .Where(u => u.Activo)
                .OrderBy(u => u.Nombre)
                .ToListAsync();

            return View(leaderboard);
        }

        // POST: /VentasLeaderboard/GuardarMeta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarMeta(string usuarioId, int anio, int mes, int metaUnidades, decimal metaMonto, decimal bono, string? notas)
        {
            try
            {
                await _metaService.GuardarMetaAsync(usuarioId, mes, anio, metaUnidades, metaMonto, bono, notas);
                TempData["Success"] = "¡Meta comercial asignada correctamente!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { anio, mes });
        }
    }
}
