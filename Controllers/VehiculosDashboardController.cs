using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    [Authorize]
    public class VehiculosDashboardController : Controller
    {
        private readonly IVehiculoDashboardService _dashboardService;

        public VehiculosDashboardController(IVehiculoDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public async Task<IActionResult> Index()
        {
            var vm = await _dashboardService.ObtenerMetricasAsync();
            return View(vm);
        }
    }
}
