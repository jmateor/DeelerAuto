using Facturapro.Services.Vehiculos;
using Xunit;

namespace Facturapro.Tests.Services;

public sealed class NumeroALetrasHelperTests
{
    [Theory]
    [InlineData(0, "CERO PESOS")]
    [InlineData(1, "UN PESOS CON 00/100 CENTAVOS")]
    [InlineData(100, "CIEN PESOS CON 00/100 CENTAVOS")]
    [InlineData(1_250_000.50, "UN MILLÓN DOSCIENTOS CINCUENTA MIL PESOS CON CINCUENTA/100 CENTAVOS")]
    public void Convertir_DevuelveTextoEsperado(decimal monto, string esperado)
    {
        Assert.Equal(esperado, NumeroALetrasHelper.Convertir(monto));
    }

    [Fact]
    public void Convertir_ArrastreDeCentavos_RedondeaAlSiguienteEntero()
    {
        Assert.Equal("ONCE PESOS CON 00/100 CENTAVOS", NumeroALetrasHelper.Convertir(10.999m));
    }
}
