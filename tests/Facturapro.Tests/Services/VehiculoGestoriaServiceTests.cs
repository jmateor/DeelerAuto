using Facturapro.Models.Entities;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoGestoriaServiceTests
    {
        [Fact]
        public void TramiteGestoria_CalculaTotalCosto_Correctamente()
        {
            // Arrange: Traspaso con impuesto 2% de RD$ 1,200,000 + honorarios de RD$ 6,000
            var tramite = new VehiculoGestoriaTramite
            {
                VehiculoId = 1,
                TipoTramite = TiposTramiteGestoria.TraspasoMatricula,
                EstadoTramite = EstadosTramiteGestoria.DepositadoDGII,
                MontoImpuestoDGII = 24000m, // 2% de 1.2M
                HonorariosGestoria = 6000m
            };

            // Act & Assert
            Assert.Equal(30000m, tramite.TotalCosto);
            Assert.Equal(TiposTramiteGestoria.TraspasoMatricula, tramite.TipoTramite);
            Assert.Equal(EstadosTramiteGestoria.DepositadoDGII, tramite.EstadoTramite);
        }

        [Fact]
        public void CatalogoTramitesYEstados_ContieneTodosLosTiposOficiales()
        {
            // Assert
            Assert.True(TiposTramiteGestoria.Catalogo.ContainsKey(TiposTramiteGestoria.TraspasoMatricula));
            Assert.True(TiposTramiteGestoria.Catalogo.ContainsKey(TiposTramiteGestoria.PrimeraPlaca));
            Assert.True(TiposTramiteGestoria.Catalogo.ContainsKey(TiposTramiteGestoria.OposicionPrendaria));
            Assert.True(TiposTramiteGestoria.Catalogo.ContainsKey(TiposTramiteGestoria.LevantamientoOposicion));
            Assert.True(TiposTramiteGestoria.Catalogo.ContainsKey(TiposTramiteGestoria.RenovacionMarbete));

            Assert.True(EstadosTramiteGestoria.Catalogo.ContainsKey(EstadosTramiteGestoria.PendienteDocumentos));
            Assert.True(EstadosTramiteGestoria.Catalogo.ContainsKey(EstadosTramiteGestoria.DepositadoDGII));
            Assert.True(EstadosTramiteGestoria.Catalogo.ContainsKey(EstadosTramiteGestoria.EnRevision));
            Assert.True(EstadosTramiteGestoria.Catalogo.ContainsKey(EstadosTramiteGestoria.Completado));
            Assert.True(EstadosTramiteGestoria.Catalogo.ContainsKey(EstadosTramiteGestoria.Rechazado));
        }
    }
}
