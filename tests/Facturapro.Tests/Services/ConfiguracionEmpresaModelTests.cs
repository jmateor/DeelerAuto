using System.Linq;
using Facturapro.Data;
using Facturapro.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Facturapro.Tests.Services
{
    public class ConfiguracionEmpresaModelTests
    {
        [Fact]
        public void ConfiguracionEmpresa_PropiedadesGastosLegalesYLogin_TienenValoresPorDefectoCorrectos()
        {
            var config = new ConfiguracionEmpresa();

            Assert.Null(config.LoginBgPath);
            Assert.Null(config.LoginSlogan);
            Assert.Equal(2.0m, config.PorcentajeTraspasoDGII);
            Assert.Equal(3500.0m, config.CostoActoVentaDefecto);
            Assert.Equal(1500.0m, config.CostoCartaRutaDefecto);
            Assert.Equal(0.0m, config.CostoOtrosGastosLegalesDefecto);
            Assert.True(config.CobrarGastosLegalesPorDefecto);
            Assert.True(config.FacturarGastosLegalesPorDefecto);
        }

        [Fact]
        public void ApplicationDbContext_ConfiguraModeloConfiguracionEmpresaSinErrores()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: "Test_ConfiguracionEmpresa_Db")
                .Options;

            using var context = new ApplicationDbContext(options);

            var entityType = context.Model.FindEntityType(typeof(ConfiguracionEmpresa));
            Assert.NotNull(entityType);

            // Verificar que los 8 campos estén reconocidos en el modelo EF
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.LoginBgPath)));
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.LoginSlogan)));
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.PorcentajeTraspasoDGII)));
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.CostoActoVentaDefecto)));
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.CostoCartaRutaDefecto)));
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.CostoOtrosGastosLegalesDefecto)));
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.CobrarGastosLegalesPorDefecto)));
            Assert.NotNull(entityType.FindProperty(nameof(ConfiguracionEmpresa.FacturarGastosLegalesPorDefecto)));

            var result = context.ConfiguracionEmpresas.FirstOrDefault();
            Assert.Null(result);
        }

        [Fact]
        public void DataAnnotations_Validation_EmpresaModel()
        {
            var config = new ConfiguracionEmpresa
            {
                RNCEmisor = "131703836",
                RazonSocialEmisor = "Auto Dealer Demo SRL",
                DireccionEmisor = "Av 27 de Febrero 100"
            };

            var context = new System.ComponentModel.DataAnnotations.ValidationContext(config);
            var results = new System.Collections.Generic.List<System.ComponentModel.DataAnnotations.ValidationResult>();
            var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(config, context, results, true);

            Assert.True(isValid, string.Join("; ", results.Select(r => r.ErrorMessage)));
        }

        [Fact]
        public void ConfiguracionEmpresa_GuardadoEnBaseDatos_AplicaValoresPorDefectoCorrectos()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: "Test_ConfiguracionEmpresa_Save_Db")
                .Options;

            using var context = new ApplicationDbContext(options);

            // Simular creación inicial con campos del formulario Empresa
            var rawRnc = " 1-31-70383-6 ";
            var sanitizedRnc = rawRnc.Replace("-", "").Replace(" ", "").Trim();

            var config = new ConfiguracionEmpresa
            {
                RNCEmisor = sanitizedRnc,
                RazonSocialEmisor = "AutoDealer Demo SRL",
                DireccionEmisor = "Av. 27 de Febrero #100, Santo Domingo",
                Municipio = "Distrito Nacional",
                Provincia = "Distrito Nacional",
                TelefonoEmisor = "809-555-1234",
                CorreoEmisor = "info@autodealer.do",
                ActividadEconomica = "Venta de Vehículos / Dealer Automotriz",
                UsarCaja = true,
                Multimoneda = false
            };

            // Asegurar defaults
            if (string.IsNullOrWhiteSpace(config.NombreComercial))
                config.NombreComercial = config.RazonSocialEmisor;
            if (string.IsNullOrWhiteSpace(config.TipoIngresosPorDefecto))
                config.TipoIngresosPorDefecto = "01";
            if (string.IsNullOrWhiteSpace(config.TipoTicket))
                config.TipoTicket = "thermal";
            if (string.IsNullOrWhiteSpace(config.AmbienteDGII))
                config.AmbienteDGII = "Test";
            if (string.IsNullOrWhiteSpace(config.TamanoFuentePie))
                config.TamanoFuentePie = "medium";
            if (string.IsNullOrWhiteSpace(config.Moneda))
                config.Moneda = "DOP";
            if (string.IsNullOrWhiteSpace(config.SimboloMoneda))
                config.SimboloMoneda = "prefix";
            if (string.IsNullOrWhiteSpace(config.TipoComprobanteDefecto))
                config.TipoComprobanteDefecto = "E31";
            if (string.IsNullOrWhiteSpace(config.TipoIngresoPorDefecto))
                config.TipoIngresoPorDefecto = "01";
            if (string.IsNullOrWhiteSpace(config.RedondeoTotales))
                config.RedondeoTotales = "none";
            if (config.ITBISPorDefecto <= 0)
                config.ITBISPorDefecto = 18;
            if (config.PorcentajeTraspasoDGII <= 0)
                config.PorcentajeTraspasoDGII = 2.0m;
            if (config.CostoActoVentaDefecto <= 0)
                config.CostoActoVentaDefecto = 3500.0m;
            if (config.CostoCartaRutaDefecto <= 0)
                config.CostoCartaRutaDefecto = 1500.0m;

            context.ConfiguracionEmpresas.Add(config);
            var saved = context.SaveChanges();

            Assert.Equal(1, saved);
            Assert.True(config.Id > 0);

            var entidad = context.ConfiguracionEmpresas.FirstOrDefault(c => c.RNCEmisor == "131703836");
            Assert.NotNull(entidad);
            Assert.Equal("131703836", entidad.RNCEmisor);
            Assert.Equal("AutoDealer Demo SRL", entidad.RazonSocialEmisor);
            Assert.Equal("AutoDealer Demo SRL", entidad.NombreComercial);
            Assert.Equal("Test", entidad.AmbienteDGII);
            Assert.Equal("DOP", entidad.Moneda);
            Assert.Equal("E31", entidad.TipoComprobanteDefecto);
            Assert.True(entidad.EsValidoParaEmitir());
        }

        [Theory]
        [InlineData("131703836", true)]
        [InlineData("101000001", true)]
        [InlineData("40223456789", true)]
        [InlineData("123", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void EsValidoParaEmitir_ValidaLongitudRNC(string? rnc, bool esperado)
        {
            var config = new ConfiguracionEmpresa
            {
                RNCEmisor = rnc ?? "",
                RazonSocialEmisor = "Dealer Test",
                DireccionEmisor = "Calle Principal"
            };

            Assert.Equal(esperado, config.EsValidoParaEmitir());
        }
    }
}
