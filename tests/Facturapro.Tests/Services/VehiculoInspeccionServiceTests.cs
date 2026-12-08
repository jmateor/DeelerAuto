using Facturapro.Models.Entities;
using System.Text.Json;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoInspeccionServiceTests
    {
        [Fact]
        public void DiagramaDanos_SerializaYDeserializaPines_Correctamente()
        {
            // Arrange: 2 marcas de daños en carrocería (Frente y Lateral)
            var danos = new List<DanoDiagramaItem>
            {
                new DanoDiagramaItem { Vista = "Frente", X = 120, Y = 65, TipoDano = "Rayon", Severidad = "Leve", Descripcion = "Rayón leve en parachoque" },
                new DanoDiagramaItem { Vista = "LateralIzquierdo", X = 250, Y = 110, TipoDano = "Abolladura", Severidad = "Moderado", Descripcion = "Abolladura en puerta trasera" }
            };

            var json = JsonSerializer.Serialize(danos);

            var inspeccion = new VehiculoInspeccion
            {
                VehiculoId = 1,
                TipoInspeccion = TiposInspeccionVehiculo.RecepcionCompra,
                Kilometraje = 35000,
                PuntuacionGeneral = 88,
                ResultadoAprobacion = ResultadosInspeccionVehiculo.AprobadoConDetalles,
                DiagramaDanosJson = json
            };

            // Act
            var danosDeserializados = JsonSerializer.Deserialize<List<DanoDiagramaItem>>(inspeccion.DiagramaDanosJson);

            // Assert
            Assert.NotNull(danosDeserializados);
            Assert.Equal(2, danosDeserializados.Count);
            Assert.Equal("Rayon", danosDeserializados[0].TipoDano);
            Assert.Equal("Abolladura", danosDeserializados[1].TipoDano);
            Assert.Equal("Moderado", danosDeserializados[1].Severidad);
            Assert.Equal(88, inspeccion.PuntuacionGeneral);
        }

        [Fact]
        public void CatalogoInspeccion_ContieneTodosLosTiposYResultados()
        {
            // Assert
            Assert.True(TiposInspeccionVehiculo.Catalogo.ContainsKey(TiposInspeccionVehiculo.RecepcionCompra));
            Assert.True(TiposInspeccionVehiculo.Catalogo.ContainsKey(TiposInspeccionVehiculo.IngresoTradeIn));
            Assert.True(TiposInspeccionVehiculo.Catalogo.ContainsKey(TiposInspeccionVehiculo.EntregaCliente));
            Assert.True(TiposInspeccionVehiculo.Catalogo.ContainsKey(TiposInspeccionVehiculo.SalidaTaller));
            Assert.True(TiposInspeccionVehiculo.Catalogo.ContainsKey(TiposInspeccionVehiculo.AuditoriaPatio));

            Assert.True(ResultadosInspeccionVehiculo.Catalogo.ContainsKey(ResultadosInspeccionVehiculo.Aprobado));
            Assert.True(ResultadosInspeccionVehiculo.Catalogo.ContainsKey(ResultadosInspeccionVehiculo.AprobadoConDetalles));
            Assert.True(ResultadosInspeccionVehiculo.Catalogo.ContainsKey(ResultadosInspeccionVehiculo.Rechazado));
        }
    }
}
