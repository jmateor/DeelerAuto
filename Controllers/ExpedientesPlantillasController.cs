using Facturapro.Models.Entities.Enums;
using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers
{
    /// <summary>
    /// Administración de plantillas .docx para los documentos del expediente.
    /// Solo Admin: sube, escanea tokens, edita descripciones, activa, desactiva y elimina.
    ///
    /// Flujo end-to-end:
    /// 1. Subir (POST Subir) → archivo a disco + tokens auto-detectados.
    /// 2. Tokens (GET/POST Tokens) → admin revisa/edita descripciones y descarta.
    /// 3. Activar (POST Activar) → marca esta plantilla como activa de su categoría.
    /// 4. Generar documento del expediente → usa la plantilla activa (preserva formato).
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class ExpedientesPlantillasController : Controller
    {
        private readonly IExpedientePlantillaService _servicio;
        private readonly UserManager<Facturapro.Models.ApplicationUser> _userManager;
        private readonly ILogger<ExpedientesPlantillasController> _logger;

        public ExpedientesPlantillasController(
            IExpedientePlantillaService servicio,
            UserManager<Facturapro.Models.ApplicationUser> userManager,
            ILogger<ExpedientesPlantillasController> logger)
        {
            _servicio = servicio;
            _userManager = userManager;
            _logger = logger;
        }

        // --------------------------------------------------------------------
        // GET: /ExpedientesPlantillas
        // Listado agrupado por categoría. Cada categoría muestra su plantilla
        // activa + cantidad de tokens.
        // --------------------------------------------------------------------
        public async Task<IActionResult> Index()
        {
            var items = await _servicio.ListarPorCategoriaAsync();
            var categorias = TipoDocumentoExpedienteCatalog.GetAll();
            var vm = new Models.ViewModels.ExpedientesPlantillasIndexViewModel
            {
                Items = items,
                Categorias = categorias.ToList()
            };
            return View(vm);
        }

        // --------------------------------------------------------------------
        // GET: /ExpedientesPlantillas/Subir?categoria=ActoVenta
        // Form para subir una nueva plantilla a la categoría indicada.
        // --------------------------------------------------------------------
        [HttpGet]
        public IActionResult Subir(string categoria)
        {
            var meta = TipoDocumentoExpedienteCatalog.GetBySlug(categoria);
            if (meta == null)
            {
                TempData["ErrorMessage"] = $"Categoría '{categoria}' no existe.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["CategoriaSlug"] = meta.Slug;
            ViewData["CategoriaNombre"] = meta.Nombre;
            ViewData["CategoriaColor"] = meta.Color;
            ViewData["CategoriaIcono"] = meta.Icono;

            var vm = new Models.ViewModels.ExpedientesPlantillasSubirViewModel
            {
                CategoriaSlug = meta.Slug
            };
            return View(vm);
        }

        // --------------------------------------------------------------------
        // POST: /ExpedientesPlantillas/Subir
        // Sube el archivo a disco, escanea tokens, persiste plantilla + tokens.
        // --------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(11 * 1024 * 1024)] // 11 MB (10 MB de archivo + margen)
        public async Task<IActionResult> Subir(Models.ViewModels.ExpedientesPlantillasSubirViewModel vm)
        {
            if (string.IsNullOrWhiteSpace(vm.CategoriaSlug))
            {
                var routeCat = Request.Query["categoria"].ToString();
                if (!string.IsNullOrWhiteSpace(routeCat))
                {
                    vm.CategoriaSlug = routeCat;
                }
            }

            if (vm.Archivo == null || vm.Archivo.Length == 0)
            {
                TempData["ErrorMessage"] = "Debe seleccionar un archivo .docx.";
                return RedirectToAction(nameof(Subir), new { categoria = vm.CategoriaSlug });
            }

            var meta = TipoDocumentoExpedienteCatalog.GetBySlug(vm.CategoriaSlug);
            if (meta == null)
            {
                TempData["ErrorMessage"] = $"Categoría '{vm.CategoriaSlug}' no existe.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var usuarioId = _userManager.GetUserId(User) ?? string.Empty;
                var dto = new SubirPlantillaDto(vm.CategoriaSlug, vm.Archivo, vm.Descripcion);
                var id = await _servicio.SubirAsync(dto, usuarioId);

                TempData["SuccessMessage"] =
                    $"Plantilla subida correctamente. {vm.Archivo.FileName} — {vm.Archivo.Length / 1024:N0} KB. " +
                    "Revise los tokens detectados antes de activarla.";
                return RedirectToAction(nameof(Tokens), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al subir plantilla {Archivo}", vm.Archivo.FileName);
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Subir), new { categoria = vm.CategoriaSlug });
            }
        }

        // --------------------------------------------------------------------
        // GET: /ExpedientesPlantillas/Tokens/5
        // Pantalla principal de revisión: muestra plantilla + tabla editable
        // de tokens (descripción + flag descartado). Aquí también se activa.
        // --------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Tokens(int id)
        {
            var plantilla = await _servicio.ObtenerPorIdAsync(id);
            if (plantilla == null) return NotFound();

            var meta = TipoDocumentoExpedienteCatalog.GetBySlug(plantilla.CategoriaSlug);
            ViewData["CategoriaSlug"] = plantilla.CategoriaSlug;
            ViewData["CategoriaNombre"] = meta?.Nombre ?? plantilla.CategoriaSlug;
            ViewData["CategoriaColor"] = meta?.Color ?? "secondary";
            ViewData["CategoriaIcono"] = meta?.Icono ?? "ri-file-line";
            return View(plantilla);
        }

        // --------------------------------------------------------------------
        // POST: /ExpedientesPlantillas/Tokens/5
        // Aplica cambios de descripción y descartado, y opcionalmente activa.
        // --------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tokens(
            int id,
            List<Models.ViewModels.TokenEditPostModel> tokens,
            string? descripcion,
            string accion)
        {
            var plantilla = await _servicio.ObtenerPorIdAsync(id);
            if (plantilla == null) return NotFound();

            var usuarioId = _userManager.GetUserId(User) ?? string.Empty;

            try
            {
                // 1. Actualizar descripción general
                if (accion == "GuardarDescripcion" || accion == "GuardarYActivar" || accion == "Guardar")
                {
                    await _servicio.ActualizarDescripcionAsync(id, descripcion, usuarioId);
                }

                // 2. Aplicar diff de tokens
                if (tokens != null && tokens.Count > 0)
                {
                    var dtos = tokens.Select(t => new TokenEditDto(t.Token, t.Descripcion, t.Descartado)).ToList();
                    await _servicio.ActualizarTokensAsync(id, dtos, usuarioId);
                }

                // 3. Activar si corresponde
                if (accion == "GuardarYActivar" || accion == "Activar")
                {
                    await _servicio.ActivarAsync(id, usuarioId);
                    TempData["SuccessMessage"] = "Plantilla guardada y activada. Los nuevos documentos usarán esta plantilla.";
                }
                else
                {
                    TempData["SuccessMessage"] = "Cambios guardados.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al guardar plantilla {Id}", id);
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Tokens), new { id });
        }

        // --------------------------------------------------------------------
        // POST: /ExpedientesPlantillas/Desactivar/5
        // --------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Desactivar(int id)
        {
            try
            {
                var usuarioId = _userManager.GetUserId(User) ?? string.Empty;
                await _servicio.DesactivarAsync(id, usuarioId);
                TempData["SuccessMessage"] = "Plantilla desactivada. Los nuevos documentos volverán a usar la plantilla .txt por defecto.";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al desactivar plantilla {Id}", id);
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // --------------------------------------------------------------------
        // POST: /ExpedientesPlantillas/Eliminar/5
        // --------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            try
            {
                var usuarioId = _userManager.GetUserId(User) ?? string.Empty;
                var ok = await _servicio.EliminarAsync(id, usuarioId);
                if (!ok)
                {
                    TempData["ErrorMessage"] = "No se pudo eliminar la plantilla.";
                }
                else
                {
                    TempData["SuccessMessage"] = "Plantilla eliminada correctamente.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al eliminar plantilla {Id}", id);
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        // --------------------------------------------------------------------
        // GET: /ExpedientesPlantillas/Descargar/5
        // Sirve el archivo .docx original para previsualizar antes de activar.
        // --------------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Descargar(int id)
        {
            var result = await _servicio.ObtenerBytesOriginalAsync(id);
            if (result == null) return NotFound();

            var (bytes, nombre, mime) = result.Value;
            return File(bytes, mime, nombre);
        }
    }
}
