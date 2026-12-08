using Facturapro.Models.Entities;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoGastoServiceTests
    {
        [Fact]
        public void Vehiculo_CalculaCostoTotalRealYMargenNeto_Correctamente()
        {
            // Arrange
            var vehiculo = new Vehiculo
            {
                VIN = "1HGCR2F83HA123456",
                PrecioCompra = 1000000m,       // RD$ 1,000,000
                PrecioVentaPublico = 1350000m,  // RD$ 1,350,000
                Gastos = new List<VehiculoGasto>
                {
                    new()
                    {
                        Concepto = "Pintura y Detailing Bumper",
                        TipoGasto = TiposGastoVehiculo.PinturaDetailing,
                        Monto = 35000m,
                        Moneda = "DOP",
                        TasaCambio = 1.0m,
                        MontoDOP = 35000m,
                        EsCapitalizableAlCosto = true
                    },
                    new()
                    {
                        Concepto = "4 Neumáticos Nuevos",
                        TipoGasto = TiposGastoVehiculo.NeumaticosBateria,
                        Monto = 25000m,
                        Moneda = "DOP",
                        TasaCambio = 1.0m,
                        MontoDOP = 25000m,
                        EsCapitalizableAlCosto = true
                    },
                    new()
                    {
                        Concepto = "Lavado Semanal en Patio",
                        TipoGasto = TiposGastoVehiculo.LavadoEstetica,
                        Monto = 500m,
                        Moneda = "DOP",
                        TasaCambio = 1.0m,
                        MontoDOP = 500m,
                        EsCapitalizableAlCosto = false // Gasto operativo, NO capitalizable
                    }
                }
            };

            // Act & Assert
            Assert.Equal(60000m, vehiculo.TotalGastosCapitalizables);
            Assert.Equal(500m, vehiculo.TotalGastosNoCapitalizables);
            Assert.Equal(60500m, vehiculo.TotalGastos);
            
            // Costo Total Real = 1,000,000 + 60,000 = 1,060,000
            Assert.Equal(1060000m, vehiculo.CostoTotalReal);

            // Margen Bruto Simple = 1,350,000 - 1,000,000 = 350,000
            Assert.Equal(350000m, vehiculo.MargenBruto);

            // Margen Neto Real = 1,350,000 - 1,060,000 = 290,000
            Assert.Equal(290000m, vehiculo.MargenNetoReal);

            // Margen Neto % = (290,000 / 1,350,000) * 100 = 21.48%
            Assert.Equal(21.48m, vehiculo.MargenNetoPorcentaje);
        }

        [Fact]
        public void Vehiculo_SinGastos_CostoTotalEsIgualAPrecioCompra()
        {
            var vehiculo = new Vehiculo
            {
                VIN = "2T1BURHE5KC123456",
                PrecioCompra = 800000m,
                PrecioVentaPublico = 950000m,
                Gastos = new List<VehiculoGasto>()
            };

            Assert.Equal(0m, vehiculo.TotalGastosCapitalizables);
            Assert.Equal(800000m, vehiculo.CostoTotalReal);
            Assert.Equal(150000m, vehiculo.MargenNetoReal);
            Assert.Equal(15.79m, vehiculo.MargenNetoPorcentaje);
        }
    }
}
