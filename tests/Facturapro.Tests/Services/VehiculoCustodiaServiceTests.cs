using Facturapro.Models.Entities;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoCustodiaServiceTests
    {
        [Fact]
        public void CustodiaRegistro_CalculaDiasTranscurridosYPlazos_Correctamente()
        {
            // Arrange
            var fechaIngreso = DateTime.Now.AddDays(-10);
            var fechaVencimiento = DateTime.Now.AddDays(5);

            var registro = new VehiculoCustodiaRegistro
            {
                VehiculoId = 1,
                FinancieraId = 2,
                ClienteDeudorNombre = "Juan Perez",
                FechaIngreso = fechaIngreso,
                FechaVencimientoGracia = fechaVencimiento,
                TarifaDiariaParqueo = 250m,
                MotorEnciende = true,
                CondicionMecanica = "Operativo"
            };

            // Act & Assert
            Assert.Equal(10, registro.DiasTranscurridos);
            Assert.Equal(5, registro.DiasRestantesGracia);
            Assert.True(registro.EstaPorVencer);
            Assert.False(registro.EstaVencido);
            Assert.Equal(2500m, registro.MontoAcumuladoParqueo); // 10 días * 250
            Assert.True(registro.MotorEnciende);
        }

        [Fact]
        public void CustodiaRegistro_IdentificaVehiculoVencidoParaVenta_Correctamente()
        {
            // Arrange: Ingresó hace 30 días con plazo de 15 días (vencido hace 15 días)
            var fechaIngreso = DateTime.Now.AddDays(-30);
            var fechaVencimiento = DateTime.Now.AddDays(-15);

            var registro = new VehiculoCustodiaRegistro
            {
                VehiculoId = 10,
                FinancieraId = 3,
                ClienteDeudorNombre = "Empresa Morosa SRL",
                FechaIngreso = fechaIngreso,
                FechaVencimientoGracia = fechaVencimiento,
                TarifaDiariaParqueo = 300m,
                MotorEnciende = false,
                CondicionMecanica = "NoPrende"
            };

            // Act & Assert
            Assert.Equal(30, registro.DiasTranscurridos);
            Assert.True(registro.DiasRestantesGracia < 0);
            Assert.True(registro.EstaVencido);
            Assert.False(registro.EstaPorVencer);
            Assert.Equal(9000m, registro.MontoAcumuladoParqueo); // 30 días * 300
            Assert.False(registro.MotorEnciende);
        }

        [Fact]
        public void CustodiaRegistro_LiberadoODevuelto_NoFiguraComoVencido()
        {
            // Arrange
            var registroDevuelto = new VehiculoCustodiaRegistro
            {
                VehiculoId = 5,
                FinancieraId = 1,
                ClienteDeudorNombre = "Maria Gomez",
                FechaIngreso = DateTime.Now.AddDays(-40),
                FechaVencimientoGracia = DateTime.Now.AddDays(-20),
                EstadoCustodia = "DevueltoACliente",
                FechaLiberacionReal = DateTime.Now.AddDays(-25)
            };

            var registroVendido = new VehiculoCustodiaRegistro
            {
                VehiculoId = 6,
                FinancieraId = 1,
                ClienteDeudorNombre = "Carlos Santana",
                FechaIngreso = DateTime.Now.AddDays(-40),
                FechaVencimientoGracia = DateTime.Now.AddDays(-20),
                EstadoCustodia = "ComercializadoEnVenta",
                FechaLiberacionReal = DateTime.Now.AddDays(-15)
            };

            // Act & Assert
            Assert.False(registroDevuelto.EstaVencido);
            Assert.False(registroVendido.EstaVencido);
        }
    }
}
