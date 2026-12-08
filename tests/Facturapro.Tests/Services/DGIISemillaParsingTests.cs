using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml.Linq;
using Facturapro.Models.DGII;
using Facturapro.Services.DGII;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Facturapro.Tests.Services;

public class DGIISemillaParsingTests
{
    [Fact]
    public void Test_SemillaXmlParsing_WithValorTag()
    {
        string dgiiXmlResponse = @"<?xml version=""1.0"" encoding=""utf-8""?>
<SemillaModel xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"" xmlns:xsd=""http://www.w3.org/2001/XMLSchema"">
  <valor>ujSyVHIuDKq5CKGU123456</valor>
  <fecha>2026-09-10T13:00:14.3989345-04:00</fecha>
</SemillaModel>";

        var doc = XDocument.Parse(dgiiXmlResponse);
        
        var semilla = doc.Descendants().FirstOrDefault(x => 
            x.Name.LocalName.Equals("valor", StringComparison.OrdinalIgnoreCase) || 
            x.Name.LocalName.Equals("semilla", StringComparison.OrdinalIgnoreCase))?.Value;

        var fecha = doc.Descendants().FirstOrDefault(x => 
            x.Name.LocalName.Equals("fecha", StringComparison.OrdinalIgnoreCase) || 
            x.Name.LocalName.Equals("fechageneracion", StringComparison.OrdinalIgnoreCase))?.Value;

        Assert.Equal("ujSyVHIuDKq5CKGU123456", semilla);
        Assert.NotNull(fecha);
    }

    private class SimpleHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new HttpClient();
    }

    [Fact]
    public async Task Test_DGIIService_ObtenerSemilla_Y_VerificarEstatusServicios_Live()
    {
        var config = new ConfiguracionAPIDGII
        {
            Ambiente = AmbienteDGII.Test,
            RncEmisor = "131234567"
        };

        var service = new DGIIService(
            new SimpleHttpClientFactory(),
            NullLogger<DGIIService>.Instance,
            config);

        // 1. Obtener Semilla real de TesteCF
        var resultadoSemilla = await service.ObtenerSemillaAsync();
        Assert.True(resultadoSemilla.Success, $"Fallo al obtener semilla: {resultadoSemilla.Message}");
        Assert.NotNull(resultadoSemilla.Data);
        Assert.False(string.IsNullOrEmpty(resultadoSemilla.Data.Valor));

        // 2. Health check de estatus de servicios
        var resultadoEstatus = await service.VerificarEstatusServiciosAsync();
        Assert.True(resultadoEstatus.Success, $"Fallo en estatus: {resultadoEstatus.Message}");
        Assert.NotNull(resultadoEstatus.Data);
        Assert.True(resultadoEstatus.Data.AutenticacionDisponible);
        Assert.True(resultadoEstatus.Data.RecepcionDisponible);
    }
}
