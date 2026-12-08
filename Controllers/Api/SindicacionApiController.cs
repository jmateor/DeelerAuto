using Facturapro.Services.Vehiculos;
using Microsoft.AspNetCore.Mvc;

namespace Facturapro.Controllers.Api
{
    [ApiController]
    [Route("api/sindicacion")]
    public class SindicacionApiController : ControllerBase
    {
        private readonly IVehiculoSindicacionService _sindicacionService;

        public SindicacionApiController(IVehiculoSindicacionService sindicacionService)
        {
            _sindicacionService = sindicacionService;
        }

        // GET: /api/sindicacion/supercarros.xml
        [HttpGet("supercarros.xml")]
        [Produces("application/xml")]
        public async Task<IActionResult> GetSuperCarrosFeed()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var xml = await _sindicacionService.GenerarSuperCarrosFeedXmlAsync(baseUrl);
            return Content(xml, "application/xml", System.Text.Encoding.UTF8);
        }

        // GET: /api/sindicacion/facebook-catalog.xml
        [HttpGet("facebook-catalog.xml")]
        [Produces("application/xml")]
        public async Task<IActionResult> GetFacebookCatalogFeed()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var xml = await _sindicacionService.GenerarMetaAutomotiveFeedXmlAsync(baseUrl);
            return Content(xml, "application/xml", System.Text.Encoding.UTF8);
        }

        // GET: /api/sindicacion/corotos.json
        [HttpGet("corotos.json")]
        [Produces("application/json")]
        public async Task<IActionResult> GetCorotosFeed()
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var json = await _sindicacionService.GenerarCorotosFeedJsonAsync(baseUrl);
            return Content(json, "application/json", System.Text.Encoding.UTF8);
        }
    }
}
