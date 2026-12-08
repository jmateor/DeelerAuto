using Facturapro.Models;
using Facturapro.Models.Entities;
using Facturapro.Services.Vehiculos;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class DocumentoExpedienteTests
    {
        [Fact]
        public void DocumentoTokenResolver_GeneraTokensCompletosYCaseInsensitive()
        {
            // Arrange
            var vehiculo = new Vehiculo
            {
                Id = 1,
                VIN = "1HGBH41JXMN109186",
                NumeroChasis = "1HGBH41JXMN109186",
                Placa = "PL1121",
                Anio = 2020,
                Marca = new Marca { Nombre = "Honda" },
                Modelo = new Modelo { Nombre = "Civic" },
                Color = new Color { Nombre = "Blanco" },
                NumeroMotor = "K20C1-884920"
            };

            var cliente = new Cliente
            {
                Id = 1,
                Nombre = "Jose Miguel",
                RNC = "00201286654",
                NIF = "002-0128665-4",
                Direccion = "Calle Central #4",
                Ciudad = "San Cristobal",
                Telefono = "829-726-5548",
                Email = "jose@test.com",
                EstadoCivil = Facturapro.Models.Entities.Enums.EstadoCivilCliente.Soltero,
                Nacionalidad = "Dominicana"
            };

            var empresa = new ConfiguracionEmpresa
            {
                NombreComercial = "AutoDealer Pro SRL",
                RNCEmisor = "130998877",
                DireccionEmisor = "Av. 27 de Febrero #100",
                TelefonoEmisor = "809-555-1234"
            };

            var usuario = new ApplicationUser
            {
                Nombre = "Carlos",
                Apellido = "Vargas"
            };

            // Act
            var tokens = DocumentoTokenResolver.ConstruirTokens(
                vehiculo: vehiculo,
                cliente: cliente,
                empresa: empresa,
                usuario: usuario,
                precio: 850000m,
                metodoPago: "Contado");

            // Assert
            Assert.NotNull(tokens);
            Assert.Equal("Jose Miguel", tokens["cliente_nombre"]);
            Assert.Equal("002-0128665-4", tokens["cedula"]);
            Assert.Equal("002-0128665-4", tokens["cliente_rnc"]);
            Assert.Equal("Calle Central", tokens["calle"]);
            Assert.Equal("4", tokens["numero"]);
            Assert.Equal("Calle Central No. 4", tokens["calle_no"]);
            Assert.Equal("Soltero(a)", tokens["estado_civil"]);
            Assert.Equal("Dominicana", tokens["nacionalidad"]);
            Assert.Equal("Honda", tokens["vehiculo_marca"]);
            Assert.Equal("Civic", tokens["vehiculo_modelo"]);
            Assert.Equal("1HGBH41JXMN109186", tokens["vehiculo_vin"]);
            Assert.Equal("1HGBH41JXMN109186", tokens["chasis"]);
            Assert.Equal("PL1121", tokens["placa"]);
            Assert.Contains("850,000.00", tokens["precio_numero"]);
            Assert.Contains("OCHOCIENTOS", tokens["precio_en_letras"]);
            Assert.Equal("AutoDealer Pro SRL", tokens["empresa_nombre"]);
            Assert.Equal("Carlos Vargas", tokens["vendedor_nombre"]);
        }

        [Fact]
        public void PlantillaDocumentoService_GeneraDocxYRenderHtml_Correctamente()
        {
            // Arrange
            var service = new PlantillaDocumentoService(null!);
            var variables = new Dictionary<string, string?>
            {
                { "cliente_nombre", "Juan Perez" },
                { "cedula", "001-0000000-1" },
                { "vehiculo_marca", "Toyota" },
                { "vehiculo_modelo", "Corolla" },
                { "precio_numero", "RD$ 900,000.00" }
            };

            string plantilla = "ACTO DE VENTA\n\nEl comprador {{cliente_nombre}}, portador de la cedula {{cedula}}, adquiere el vehiculo {{vehiculo_marca}} {{vehiculo_modelo}} por el precio de {{precio_numero}}.";

            // Act
            var docxBytes = service.GenerarDocxDesdeTexto("Acto de Venta", plantilla, variables);

            // Assert
            Assert.NotNull(docxBytes);
            Assert.True(docxBytes.Length > 0);

            // Render HTML
            var html = DocumentoHtmlRenderer.ConvertDocxToHtml(docxBytes);
            Assert.NotNull(html);
            Assert.Contains("Juan Perez", html);
            Assert.Contains("001-0000000-1", html);
            Assert.Contains("Toyota", html);
            Assert.Contains("Corolla", html);
            Assert.Contains("900,000.00", html);
        }

        [Fact]
        public void DocumentoHtmlRenderer_ConvertTextToHtml_FormateaParesClaveValorYTitulos()
        {
            // Arrange
            string texto = "ACTO DE VENTA DE VEHICULO\n\nVendedor: AutoDealer Pro\nComprador: Maria Lopez\nPrecio: RD$ 1,200,000.00";

            // Act
            var html = DocumentoHtmlRenderer.ConvertTextToHtml(texto);

            // Assert
            Assert.NotNull(html);
            Assert.Contains("<h4 class=\"doc-title text-center text-primary fw-bold", html);
            Assert.Contains("<strong>Vendedor:</strong>", html);
            Assert.Contains("<strong>Comprador:</strong>", html);
            Assert.Contains("<strong>Precio:</strong>", html);
        }

        [Fact]
        public void DocxTokenScannerService_ProcesaPlantillaDocxReal_YRenderizaHtml()
        {
            // Arrange
            var scanner = new DocxTokenScannerService();
            var rutaPlantilla = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "wwwroot", "uploads", "plantillas", "expediente", "ActoVenta", "9284a051c9e74995b7be0bd09e5440a8.docx");
            if (!File.Exists(rutaPlantilla))
            {
                rutaPlantilla = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "plantillas", "expediente", "ActoVenta", "9284a051c9e74995b7be0bd09e5440a8.docx");
            }

            if (File.Exists(rutaPlantilla))
            {
                var variables = new Dictionary<string, string?>
                {
                    { "cliente_nombre", "Jose Bolivar Mateo" },
                    { "cedula", "002-0129886-6" },
                    { "vehiculo_marca", "Hyundai" },
                    { "vehiculo_modelo", "Tucson" },
                    { "vehiculo_anio", "2022" },
                    { "vehiculo_vin", "1HGBH41JXMN109183" },
                    { "precio_numero", "RD$ 1,593,000.00" }
                };

                // Act
                var docxBytes = scanner.GenerarConFormato(rutaPlantilla, variables);
                Assert.NotNull(docxBytes);
                Assert.True(docxBytes.Length > 0);

                var html = DocumentoHtmlRenderer.ConvertDocxToHtml(docxBytes);
                Assert.NotNull(html);
                Assert.Contains("Jose Bolivar Mateo", html);
                Assert.Contains("002-0129886-6", html);
            }
        }

        [Theory]
        [InlineData("ActoVenta")]
        [InlineData("ContratoCompraventa")]
        [InlineData("CartaRuta")]
        [InlineData("CartaCompromiso")]
        [InlineData("AcuerdoPago")]
        public void DocumentoExpediente_TodosLosTiposGeneranTokensYRenderizan(string tipoDoc)
        {
            var vehiculo = new Vehiculo
            {
                Id = 1,
                VIN = "1HGBH41JXMN109186",
                NumeroChasis = "1HGBH41JXMN109186",
                Placa = "PL1121",
                Anio = 2020,
                Marca = new Marca { Nombre = "Honda" },
                Modelo = new Modelo { Nombre = "Civic" },
                Color = new Color { Nombre = "Blanco" },
                NumeroMotor = "K20C1-884920"
            };

            var cliente = new Cliente
            {
                Id = 1,
                Nombre = "Jose Miguel",
                RNC = "00201286654",
                NIF = "002-0128665-4",
                Direccion = "Calle Central #4",
                Ciudad = "San Cristobal",
                Telefono = "829-726-5548",
                Email = "jose@test.com"
            };

            var empresa = new ConfiguracionEmpresa
            {
                NombreComercial = "AutoDealer Pro SRL",
                RNCEmisor = "130998877",
                DireccionEmisor = "Av. 27 de Febrero #100",
                TelefonoEmisor = "809-555-1234"
            };

            var tokens = DocumentoTokenResolver.ConstruirTokens(
                vehiculo: vehiculo,
                cliente: cliente,
                empresa: empresa,
                usuario: null,
                precio: 750000m,
                metodoPago: "Contado");

            var service = new PlantillaDocumentoService(null!);
            var docxBytes = service.GenerarDocxDesdeTexto(tipoDoc, $"Documento: {tipoDoc}\nCliente: {{{{cliente_nombre}}}}\nVehiculo: {{{{vehiculo_marca}}}} {{{{vehiculo_modelo}}}}\nPrecio: {{{{precio_numero}}}}", tokens);

            Assert.NotNull(docxBytes);
            Assert.True(docxBytes.Length > 0);

            var html = DocumentoHtmlRenderer.ConvertDocxToHtml(docxBytes);
            Assert.NotNull(html);
            Assert.Contains("Jose Miguel", html);
            Assert.Contains("Honda", html);
            Assert.Contains("Civic", html);
            Assert.Contains("750,000.00", html);
        }
    }
}
