using System.Text.RegularExpressions;
using Facturapro.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace Facturapro.Tests.Services;

public class ConfiguracionGastosLegalesMigrationTests
{
    private const string PreviousMigration = "20260822021516_ConfigureRemainingDecimalPrecision";
    private const string Migration = "20260910132458_AddConfiguracionGastosLegalesAndFinancieras";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SqlGenerado_AdoptaColumnasTablasEIndicesCreadosManualmente(bool idempotent)
    {
        var sql = GenerateScript(idempotent);

        // Validar todas las altas: proteger solo EsPreEvaluacion dejaría fallar la siguiente columna.
        var columns = Regex.Matches(sql, @"ALTER TABLE \[([^\]]+)\] ADD \[([^\]]+)\]");
        Assert.Equal(20, columns.Count);
        foreach (Match column in columns)
        {
            Assert.Contains(
                $"IF COL_LENGTH(N'[{column.Groups[1].Value}]', N'{column.Groups[2].Value}') IS NULL",
                sql[..column.Index]);
        }

        var tables = Regex.Matches(sql, @"CREATE TABLE \[([^\]]+)\]");
        Assert.Equal(12, tables.Count);
        foreach (Match table in tables)
        {
            Assert.Contains($"IF OBJECT_ID(N'[{table.Groups[1].Value}]', N'U') IS NULL", sql[..table.Index]);
        }

        var indexes = Regex.Matches(sql, @"CREATE (?:UNIQUE )?INDEX \[([^\]]+)\] ON \[([^\]]+)\]");
        Assert.NotEmpty(indexes);
        foreach (Match index in indexes)
        {
            Assert.Contains(
                $"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[{index.Groups[2].Value}]') AND name = N'{index.Groups[1].Value}')",
                sql[..index.Index]);
        }

        Assert.Contains("ADD [EsPreEvaluacion] bit NOT NULL DEFAULT CAST(0 AS bit)", sql);
        Assert.Contains("ADD [CostoActoVentaDefecto] decimal(18,2) NOT NULL DEFAULT 3500.0", sql);
        Assert.Contains(Migration, sql); // EF todavía registra la migración al completarla.
        Assert.DoesNotContain("DROP TABLE", sql);
        Assert.DoesNotContain("DROP COLUMN", sql);
        Assert.DoesNotContain("UPDATE [WhatsAppPlantillas]", sql);
        Assert.DoesNotContain("DELETE FROM [WhatsAppPlantillas]", sql);
    }

    [Fact]
    public void SqlGenerado_ConservaPlantillasExistentesYAgregaLasFaltantes()
    {
        var sql = GenerateScript(false);
        var codes = new[]
        {
            "BienvenidaLead", "ConfirmacionTestDrive", "FelicidadesEntrega", "RecordatorioMarbeteMantenimiento"
        };

        for (var i = 0; i < codes.Length; i++)
        {
            Assert.Contains(
                $"IF NOT EXISTS (SELECT 1 FROM [WhatsAppPlantillas] WHERE [Id] = {i + 1} OR [Codigo] = N'{codes[i]}')",
                sql);
        }

        Assert.Equal(4, Regex.Matches(sql, @"INSERT INTO \[WhatsAppPlantillas\]").Count);
        Assert.Contains("SET IDENTITY_INSERT [WhatsAppPlantillas] ON;", sql);
        Assert.Contains("SET IDENTITY_INSERT [WhatsAppPlantillas] OFF;", sql);
    }

    private static string GenerateScript(bool idempotent)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=MigrationScriptTests;Integrated Security=True")
            .Options;
        using var context = new ApplicationDbContext(options);
        return context.GetService<IMigrator>().GenerateScript(
            PreviousMigration,
            Migration,
            idempotent ? MigrationsSqlGenerationOptions.Idempotent : MigrationsSqlGenerationOptions.Default);
    }
}
