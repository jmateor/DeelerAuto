using Facturapro.Models.Entities;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoCrmServiceTests
    {
        [Fact]
        public void TestDrive_CalculaKilometrosRecorridos_Correctamente()
        {
            // Arrange
            var testDrive = new VehiculoTestDrive
            {
                VehiculoId = 1,
                NombreConductor = "Carlos Pérez",
                NumeroLicencia = "001-1234567-8",
                KilometrajeInicial = 45200,
                KilometrajeFinal = 45235,
                Estado = EstadosTestDrive.Finalizado,
                CalificacionInteres = 5
            };

            // Act & Assert
            Assert.Equal(35, testDrive.KilometrosRecorridos);
            Assert.Equal(5, testDrive.CalificacionInteres);
            Assert.Equal(EstadosTestDrive.Finalizado, testDrive.Estado);
        }

        [Fact]
        public void CatalogoEtapasPipeline_ContieneSieteEtapasOrdenadas()
        {
            // Assert
            Assert.True(EtapasPipelineLead.Catalogo.ContainsKey(EtapasPipelineLead.NuevoLead));
            Assert.True(EtapasPipelineLead.Catalogo.ContainsKey(EtapasPipelineLead.Contactado));
            Assert.True(EtapasPipelineLead.Catalogo.ContainsKey(EtapasPipelineLead.CitaVisita));
            Assert.True(EtapasPipelineLead.Catalogo.ContainsKey(EtapasPipelineLead.TestDrive));
            Assert.True(EtapasPipelineLead.Catalogo.ContainsKey(EtapasPipelineLead.Negociacion));
            Assert.True(EtapasPipelineLead.Catalogo.ContainsKey(EtapasPipelineLead.Ganado));
            Assert.True(EtapasPipelineLead.Catalogo.ContainsKey(EtapasPipelineLead.Perdido));
        }

        [Fact]
        public void CatalogoCanalesOrigen_ContieneCanalesDominicanos()
        {
            Assert.True(CanalesOrigenLead.Catalogo.ContainsKey(CanalesOrigenLead.SuperCarros));
            Assert.True(CanalesOrigenLead.Catalogo.ContainsKey(CanalesOrigenLead.Corotos));
            Assert.True(CanalesOrigenLead.Catalogo.ContainsKey(CanalesOrigenLead.Instagram));
            Assert.True(CanalesOrigenLead.Catalogo.ContainsKey(CanalesOrigenLead.WhatsApp));
            Assert.True(CanalesOrigenLead.Catalogo.ContainsKey(CanalesOrigenLead.VisitaPatio));
        }
    }
}
