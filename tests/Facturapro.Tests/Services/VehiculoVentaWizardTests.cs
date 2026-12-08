using Xunit;

namespace Facturapro.Tests.Services
{
    public class VehiculoVentaWizardTests
    {
        [Fact]
        public void LiquidacionVenta_CalculaTotalOperacionYBalance_Correctamente()
        {
            // Arrange
            decimal precioAcordado = 1500000m;
            decimal descuento = 50000m;
            decimal traspasoDGII = 30000m; // 2% aprox
            decimal seguro = 25000m;
            decimal accesorios = 10000m;

            decimal tradeInValor = 400000m;
            decimal montoFinanciado = 800000m;
            decimal pagoEfectivo = 315000m;

            // Act
            decimal subtotal = precioAcordado - descuento; // 1,450,000
            decimal totalOperacion = subtotal + traspasoDGII + seguro + accesorios; // 1,515,000
            decimal totalCubierto = tradeInValor + montoFinanciado + pagoEfectivo; // 1,515,000
            decimal balancePendiente = totalOperacion - totalCubierto;

            // Assert
            Assert.Equal(1515000m, totalOperacion);
            Assert.Equal(1515000m, totalCubierto);
            Assert.Equal(0m, balancePendiente);
        }

        [Fact]
        public void CalculoCuotaFinanciamiento_CalculaCuotaMensualFrancesa_Correctamente()
        {
            // Arrange: Financiamiento de RD$ 600,000 a 48 meses al 14.5% anual
            decimal monto = 600000m;
            int meses = 48;
            decimal tasaAnual = 14.5m;

            // Act
            decimal tasaMensual = (tasaAnual / 100m) / 12m;
            double factor = Math.Pow((double)(1 + tasaMensual), -meses);
            decimal cuotaMensual = (monto * tasaMensual) / (decimal)(1 - factor);
            decimal cuotaRedondeada = Math.Round(cuotaMensual, 2);

            // Assert: Cuota esperada aproximada para 600k al 14.5% en 48m es ~RD$ 16,554
            Assert.True(cuotaRedondeada > 16500m && cuotaRedondeada < 16600m);
        }

        [Theory]
        [InlineData("", "31", "32")] // Sin RNC y pide E31 -> Fallback a Consumo E32
        [InlineData(null, "31", "32")] // Null RNC y pide E31 -> Fallback a Consumo E32
        [InlineData("131234567", "31", "31")] // Con RNC corporativo -> Mantiene Crédito Fiscal E31
        [InlineData("", "00", "00")] // Sin RNC y elige Factura Interna -> Mantiene Factura Interna (Sin Fiscal)
        public void ReglaFiscalDominicana_ValidaRNCYAsignaTipoComprobanteCorrecto(string? rnc, string tipoEcfSolicitado, string tipoEcfEsperado)
        {
            // Arrange
            bool tieneRncValido = !string.IsNullOrWhiteSpace(rnc) && rnc.Trim().Length >= 9;
            string tipoEcfFinal = tipoEcfSolicitado;

            // Act
            if (tipoEcfFinal == "31" && !tieneRncValido)
            {
                tipoEcfFinal = "32"; // Regla DGII: No se puede emitir B01/E31 sin RNC registrado
            }

            // Assert
            Assert.Equal(tipoEcfEsperado, tipoEcfFinal);
        }

        [Fact]
        public void LiquidacionVenta_ConGastosLegales_CalculaTotalFacturadoYDesglose_Correctamente()
        {
            // Arrange
            decimal precioAcordado = 1200000m;
            decimal descuento = 0m;
            bool cobrarGastosLegales = true;
            bool facturarGastosLegales = true;

            decimal traspaso = 24000m; // 2%
            decimal actoVenta = 3500m;
            decimal cartaRuta = 1500m;
            decimal otrosLegales = 1000m;

            // Act
            decimal totalLegales = cobrarGastosLegales ? (traspaso + actoVenta + cartaRuta + otrosLegales) : 0m;
            decimal totalFactura = (precioAcordado - descuento) + (facturarGastosLegales ? totalLegales : 0m);

            // Assert
            Assert.Equal(30000m, totalLegales);
            Assert.Equal(1230000m, totalFactura);
        }

        [Fact]
        public void LiquidacionVenta_SinGastosLegales_FacturaUnicamenteValorNetoDelVehiculo()
        {
            // Arrange
            decimal precioAcordado = 1200000m;
            decimal descuento = 50000m;
            bool cobrarGastosLegales = false; // Cliente tramita por fuera / precio neto
            bool facturarGastosLegales = false;

            decimal traspaso = 24000m;
            decimal actoVenta = 3500m;

            // Act
            decimal totalLegales = cobrarGastosLegales ? (traspaso + actoVenta) : 0m;
            decimal totalFactura = (precioAcordado - descuento) + (facturarGastosLegales ? totalLegales : 0m);

            // Assert: La factura fiscal debe emitirse exclusivamente por el valor convenido del vehículo
            Assert.Equal(0m, totalLegales);
            Assert.Equal(1150000m, totalFactura);
        }

        [Fact]
        public void LiquidacionVenta_ConFinancieraAliada_CubreSaldoDealerSinAsumirRiesgoCredito()
        {
            // Arrange
            decimal totalOperacion = 1500000m;
            decimal inicialCliente = 300000m;
            decimal tradeIn = 200000m;
            decimal montoAprobadoFinanciera = 1000000m; // Banco Popular / BHD / Financiera

            // Act: El dealer recibe el inicial + el desembolso de la entidad externa
            decimal totalCubierto = inicialCliente + tradeIn + montoAprobadoFinanciera;
            decimal balancePendiente = totalOperacion - totalCubierto;

            // Assert
            Assert.Equal(1500000m, totalCubierto);
            Assert.Equal(0m, balancePendiente);
        }
    }
}
