using Facturapro.Data;
using Facturapro.Models;
using Facturapro.Services.Comisiones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Dashboard principal del módulo de Comisiones.
    /// </summary>
    [Authorize(Roles = "Admin,Gerente")]
    public class ComisionesController : Controller
    {
        private readonly IComisionService _comisionService;

        public ComisionesController(IComisionService comisionService)
        {
            _comisionService = comisionService;
        }

        public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta)
        {
            var d = desde ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var h = hasta ?? DateTime.Today;
            var vm = await _comisionService.ObtenerDashboardAsync(d, h);
            return View(vm);
        }
    }
}
