using Facturapro.Services.DGII;
using Xunit;

namespace Facturapro.Tests.Services;

public sealed class FacturacionElectronicaServiceTests
{
    [Theory]
    [InlineData("31", 1, "E310000000001")]
    [InlineData("34", 9876543210, "E349876543210")]
    public void GenerarNumeroECF_AplicaFormatoDGII(string tipo, long secuencia, string esperado)
    {
        Assert.Equal(esperado, FacturacionElectronicaService.GenerarNumeroECF(tipo, secuencia));
    }
}
