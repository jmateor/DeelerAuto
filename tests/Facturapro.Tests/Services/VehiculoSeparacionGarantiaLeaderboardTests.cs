using System;
using Facturapro.Models.Entities;
using Facturapro.Models.ViewModels;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoSeparacionGarantiaLeaderboardTests
    {
        [Fact]
        public void VehiculoSeparacion_CalculaBalancePendienteYEstadoVencido_Correctamente()
        {
            // Arrange: Separación de RD$ 1,000,000 con abono de RD$ 100,000
            var separacion = new VehiculoSeparacion
            {
                VehiculoId = 10,
                ClienteId = 5,
                NumeroRecibo = "SEP-2026-0001",
                PrecioTotalPactado = 1000000m,
                MontoAbono = 100000m,
                FechaSeparacion = DateTime.Now.AddDays(-10),
                FechaLimite = DateTime.Now.AddDays(-2), // Venció hace 2 días
                Estado = "Activa"
            };

            // Act & Assert
            Assert.Equal(900000m, separacion.MontoPendiente);
            Assert.True(separacion.EstaVencida);
        }

        [Fact]
        public void VehiculoSeparacion_Vigente_NoFiguraComoVencida()
        {
            // Arrange
            var separacion = new VehiculoSeparacion
            {
                VehiculoId = 11,
                ClienteId = 6,
                PrecioTotalPactado = 850000m,
                MontoAbono = 50000m,
                FechaSeparacion = DateTime.Now,
                FechaLimite = DateTime.Now.AddDays(5),
                Estado = "Activa"
            };

            // Act & Assert
            Assert.Equal(800000m, separacion.MontoPendiente);
            Assert.False(separacion.EstaVencida);
        }

        [Fact]
        public void VehiculoGarantia_CalculaKilometrajeTopeYVigencia_Correctamente()
        {
            // Arrange: Entrega con 50,000 KM y garantía de 5,000 KM / 3 Meses
            var garantia = new VehiculoGarantia
            {
                VehiculoId = 20,
                ClienteId = 8,
                NumeroCertificado = "GAR-2026-0001",
                TipoCobertura = "Motor & Transmisión",
                MesesGarantia = 3,
                KilometrajeInicial = 50000,
                KilometrajeLimite = 5000,
                FechaInicio = DateTime.Today,
                FechaVencimiento = DateTime.Today.AddMonths(3),
                Estado = "Vigente"
            };

            // Act & Assert
            var kmTope = garantia.KilometrajeInicial + garantia.KilometrajeLimite;
            Assert.Equal(55000, kmTope);
            Assert.Equal("Vigente", garantia.Estado);
            Assert.True(garantia.FechaVencimiento >= DateTime.Today);
        }

        [Fact]
        public void VehiculoGarantiaReclamo_TransicionDeEstadosYCosto_Correctamente()
        {
            // Arrange
            var reclamo = new VehiculoGarantiaReclamo
            {
                VehiculoGarantiaId = 1,
                NumeroOrden = "REC-2026-0001",
                FechaReclamo = DateTime.Now,
                KilometrajeActual = 52000,
                FallaReportada = "Fuga leve en empaque de cárter",
                Estado = "Abierto",
                CostoReparacion = 0m
            };

            // Act: Taller repara y cierra reclamo
            reclamo.Estado = "Resuelto";
            reclamo.SolucionAplicada = "Cambio de empaque y sellado hermético";
            reclamo.CostoReparacion = 3500m;
            reclamo.FechaResolucion = DateTime.Now;

            // Assert
            Assert.Equal("Resuelto", reclamo.Estado);
            Assert.Equal(3500m, reclamo.CostoReparacion);
            Assert.NotNull(reclamo.FechaResolucion);
            Assert.False(string.IsNullOrEmpty(reclamo.SolucionAplicada));
        }

        [Fact]
        public void VendedorRankingItem_CalculaPorcentajesYCumplimiento_Correctamente()
        {
            // Arrange
            var rankingCumplido = new VendedorRankingItemViewModel
            {
                Posicion = 1,
                UsuarioId = "user-123",
                NombreCompleto = "Asesor Estrella",
                UnidadesVendidas = 6,
                MetaUnidades = 5,
                MontoFacturado = 4500000m,
                MetaMonto = 3000000m,
                BonoGanado = 15000m,
                ComisionesGanadas = 75000m
            };

            var rankingEnProgreso = new VendedorRankingItemViewModel
            {
                Posicion = 2,
                UsuarioId = "user-456",
                NombreCompleto = "Asesor Nuevo",
                UnidadesVendidas = 2,
                MetaUnidades = 4
            };

            // Assert
            Assert.True(rankingCumplido.MetaCumplida);
            Assert.Equal(120.0m, rankingCumplido.PorcentajeCumplimientoUnidades);
            Assert.False(rankingEnProgreso.MetaCumplida);
            Assert.Equal(50.0m, rankingEnProgreso.PorcentajeCumplimientoUnidades);
        }

        [Theory]
        [InlineData(10, "success", "Fresco")]
        [InlineData(45, "warning", "Atención")]
        [InlineData(75, "danger", "Estancado")]
        public void VehiculoAgingItem_CategorizaSemafotoSegunDias(int diasEnPatio, string colorEsperado, string textoEsperado)
        {
            // Arrange & Act
            var item = new VehiculoAgingItemViewModel
            {
                VehiculoId = 1,
                VIN = "JH4CU2F68CC000000",
                Resumen = "Honda CR-V 2022",
                DiasEnPatio = diasEnPatio,
                CostoTotalReal = 800000m,
                PrecioVentaPublico = 950000m
            };

            // Assert
            Assert.Equal(colorEsperado, item.SemaforoColor);
            Assert.Equal(textoEsperado, item.SemaforoTexto);
        }
    }
}
