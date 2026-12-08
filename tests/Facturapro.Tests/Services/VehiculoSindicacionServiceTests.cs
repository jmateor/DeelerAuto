using Facturapro.Models.Entities;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoSindicacionServiceTests
    {
        [Fact]
        public void CatalogoPortales_ContieneSuperCarrosCorotosYMeta()
        {
            // Assert
            Assert.True(PortalesSindicacion.Catalogo.ContainsKey(PortalesSindicacion.SuperCarros));
            Assert.True(PortalesSindicacion.Catalogo.ContainsKey(PortalesSindicacion.Corotos));
            Assert.True(PortalesSindicacion.Catalogo.ContainsKey(PortalesSindicacion.MetaMarketplace));
            Assert.True(PortalesSindicacion.Catalogo.ContainsKey(PortalesSindicacion.AutoTraderRD));
        }

        [Fact]
        public void PlantillaWhatsApp_ReemplazaVariables_Correctamente()
        {
            // Arrange
            var plantilla = "¡Hola {NombreCliente}! Tu {Marca} {Modelo} {Anio} está listo. Precio: {Precio}.";
            var variables = new Dictionary<string, string>
            {
                { "{NombreCliente}", "Juan Pérez" },
                { "{Marca}", "Honda" },
                { "{Modelo}", "CR-V" },
                { "{Anio}", "2023" },
                { "{Precio}", "US$ 32,500.00" }
            };

            // Act
            var resultado = plantilla;
            foreach (var kvp in variables)
            {
                resultado = resultado.Replace(kvp.Key, kvp.Value);
            }

            // Assert
            Assert.Equal("¡Hola Juan Pérez! Tu Honda CR-V 2023 está listo. Precio: US$ 32,500.00.", resultado);
        }
    }
}
