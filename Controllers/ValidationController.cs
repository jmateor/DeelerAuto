using Microsoft.AspNetCore.Mvc;
using Facturapro.Services.DGII;
using Microsoft.AspNetCore.Authorization;

namespace Facturapro.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ValidationController : ControllerBase
    {
        private readonly IRncCacheService _rncCacheService;

        public ValidationController(IRncCacheService rncCacheService)
        {
            _rncCacheService = rncCacheService;
        }

        /// <summary>
        /// Valida un RNC o Cédula. Primero consulta el cache local (TTL 30 días).
        /// Si el cache está vencido o no existe, va a la DGII y persiste.
        /// Use <c>?forceRefresh=true</c> para invalidar el cache manualmente.
        /// </summary>
        [HttpGet("rnc/{documento}")]
        public async Task<IActionResult> ValidarRnc(
            string documento,
            [FromQuery(Name = "forceRefresh")] bool forceRefresh = false)
        {
            if (string.IsNullOrEmpty(documento))
                return BadRequest("El documento es requerido");

            var result = await _rncCacheService.ConsultarAsync(documento, forzarRefresco: forceRefresh);
            return Ok(result);
        }
    }
}
