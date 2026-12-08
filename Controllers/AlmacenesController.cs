using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    [Authorize]
    public class AlmacenesController : Controller
    {
        // Redirección y compatibilidad hacia el gestor unificado de Sucursales y Almacenes / Patios
        public IActionResult Index() => RedirectToAction("Index", "Sucursales");
        public IActionResult Create() => RedirectToAction("Create", "Sucursales");
        public IActionResult Details(int? id) => RedirectToAction("Details", "Sucursales", new { id });
        public IActionResult Edit(int? id) => RedirectToAction("Edit", "Sucursales", new { id });
        public IActionResult Gestionar() => RedirectToAction("Gestionar", "Sucursales");
        public IActionResult Transferencias() => RedirectToAction("Transferencias", "Sucursales");
    }
}
